// XF upscaler plug-in for Direct3D 12: DLSS and XeSS. Unity must load this file itself (it lives in the game's Plugins folder), because only then it hands over its queue.
// Everything is recorded into an own command list, which Unity submits in the right place and with the right resource states.
#include <windows.h>
#include <d3d12.h>
#include <dxgi1_6.h>
#include <wrl/client.h>
#include <cmath>
#include <cstdio>
#include <mutex>
#include <string>
#include <vector>
#include <functional>
#include "nvsdk_ngx.h"
#include "nvsdk_ngx_defs.h"
#include "nvsdk_ngx_params.h"
#include "nvsdk_ngx_helpers.h"
#include "dx12/ffx_api_dx12.h"
#define _WINDOWS
#include "ffx_api_loader.h"
#include "../../upscalers/include/ffx_upscale.h"
#include "before.h"
#include "after.h"
#include "bare.h"
using Microsoft::WRL::ComPtr;

// ---------------------------------------------------------------- what is used of Unity's plug-in interface
struct UnityGuid { unsigned long long a, b; };
struct UnityInterfaces { void* (__stdcall* Get)(UnityGuid); void (__stdcall* Register)(UnityGuid, void*); void* (__stdcall* GetSplit)(unsigned long long, unsigned long long); void (__stdcall* RegisterSplit)(unsigned long long, unsigned long long, void*); };
struct ResourceState { ID3D12Resource* resource; D3D12_RESOURCE_STATES expected, current; };
struct EventConfig { int queueAccess; UINT32 flags; bool boundTexture; };
struct UnityGfx { int (__stdcall* GetRenderer)(); void (__stdcall* AddCallback)(void*); void (__stdcall* RemoveCallback)(void*); int (__stdcall* ReserveEvents)(int); };
struct UnityD3D12v6 {
    ID3D12Device* (__stdcall* GetDevice)(); ID3D12Fence* (__stdcall* GetFrameFence)(); UINT64 (__stdcall* GetNextFrameFenceValue)();
    UINT64 (__stdcall* ExecuteCommandList)(ID3D12GraphicsCommandList*, int, ResourceState*); void (__stdcall* SetVideoMemory)(const void*); ID3D12CommandQueue* (__stdcall* GetCommandQueue)();
    ID3D12Resource* (__stdcall* FromRenderBuffer)(void*); ID3D12Resource* (__stdcall* FromTexture)(unsigned); void (__stdcall* ConfigureEvent)(int, const EventConfig*); bool (__stdcall* Recording)(void*);
};
static UnityInterfaces* g_unity; static UnityD3D12v6* g_d3d; static int g_event = -1;

struct Frame {                       // must match UpscaleFrame in Upscaler.cs
    void *color, *depth, *motion, *output;
    int renderW, renderH, outW, outH;
    float jitterX, jitterY, motionX, motionY, frameMs;
    int quality, preset, reset, finished; float sharp; int kind; float nearZ, farZ, fov, spare;   // kind: 0 DLSS, 1 XeSS, 2 FSR; the last ones describe the camera, only FSR asks for them
};
static_assert(sizeof(Frame) == 112, "layout");

static std::mutex g_lock; static std::wstring g_folder, g_logs; static std::string g_status = "not started"; static int g_state = 0; static unsigned g_frames = 0;
static void Say(int state, const char* what, unsigned code = 1) { char b[256]; snprintf(b, sizeof b, "%s (0x%08X) frames=%u", what, code, g_frames); std::lock_guard<std::mutex> l(g_lock); g_state = state; g_status = b; }

// ---------------------------------------------------------------- things the graphics card may still be using are kept until it is done with them
struct Later { UINT64 when; std::function<void()> free; };
static std::vector<Later>& g_later = *new std::vector<Later>; static UINT64 g_last = 0;
static UINT64 Done() { auto f = g_d3d ? g_d3d->GetFrameFence() : nullptr; return f ? f->GetCompletedValue() : 0; }
static void After(std::function<void()> f) { g_later.push_back({ g_last + 1, std::move(f) }); }
static void Sweep() { UINT64 d = Done(); for (size_t i = 0; i < g_later.size();) if (g_later[i].when <= d) { auto f = std::move(g_later[i].free); g_later.erase(g_later.begin() + i); f(); } else i++; }

struct Slot { ComPtr<ID3D12CommandAllocator> memory; UINT64 busy = 0; };
/* never destroyed, on purpose: at the end of the game Windows unloads this file after all other threads are gone, and giving things back to the graphics card then can hang */ static Slot (&g_slots)[6] = *reinterpret_cast<Slot(*)[6]>(new Slot[6]); static ComPtr<ID3D12GraphicsCommandList>& g_list = *new ComPtr<ID3D12GraphicsCommandList>; static ComPtr<ID3D12Device>& g_device = *new ComPtr<ID3D12Device>; static ComPtr<ID3D12DescriptorHeap>& g_heap = *new ComPtr<ID3D12DescriptorHeap>; static UINT g_step = 0, g_at = 0; const UINT SlotsInHeap = 64;
static ComPtr<ID3D12RootSignature>& g_root = *new ComPtr<ID3D12RootSignature>; static ComPtr<ID3D12PipelineState>& g_before = *new ComPtr<ID3D12PipelineState>; static ComPtr<ID3D12PipelineState>& g_after = *new ComPtr<ID3D12PipelineState>; static ComPtr<ID3D12PipelineState>& g_bare = *new ComPtr<ID3D12PipelineState>; static std::atomic<bool> g_wantBare{ false }; static ID3D12Resource* g_bareNow = nullptr;
struct Tex { ComPtr<ID3D12Resource> t; D3D12_RESOURCE_STATES state = D3D12_RESOURCE_STATE_COMMON; int w = 0, h = 0; };
static Tex& g_in = *new Tex; static Tex& g_out = *new Tex; static Tex& g_hud = *new Tex;

static bool Tools(ID3D12Device* d) {
    if (g_root) return true; g_device = d; D3D12_DESCRIPTOR_HEAP_DESC hd{}; hd.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV; hd.NumDescriptors = SlotsInHeap; hd.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE; if (FAILED(d->CreateDescriptorHeap(&hd, IID_PPV_ARGS(&g_heap)))) return false; g_step = d->GetDescriptorHandleIncrementSize(hd.Type);
    D3D12_DESCRIPTOR_RANGE r[2]{}; r[0].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV; r[0].NumDescriptors = 1; r[1].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_UAV; r[1].NumDescriptors = 1; r[1].OffsetInDescriptorsFromTableStart = 1;
    D3D12_ROOT_PARAMETER p[2]{}; p[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS; p[0].Constants.Num32BitValues = 4; p[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE; p[1].DescriptorTable.NumDescriptorRanges = 2; p[1].DescriptorTable.pDescriptorRanges = r;
    D3D12_ROOT_SIGNATURE_DESC rd{}; rd.NumParameters = 2; rd.pParameters = p; ComPtr<ID3DBlob> blob, err; if (FAILED(D3D12SerializeRootSignature(&rd, D3D_ROOT_SIGNATURE_VERSION_1, &blob, &err)) || FAILED(d->CreateRootSignature(0, blob->GetBufferPointer(), blob->GetBufferSize(), IID_PPV_ARGS(&g_root)))) return false;
    D3D12_COMPUTE_PIPELINE_STATE_DESC c{}; c.pRootSignature = g_root.Get(); c.CS = { g_Before, sizeof g_Before }; if (FAILED(d->CreateComputePipelineState(&c, IID_PPV_ARGS(&g_before)))) { g_root.Reset(); return false; } c.CS = { g_After, sizeof g_After }; if (FAILED(d->CreateComputePipelineState(&c, IID_PPV_ARGS(&g_after)))) { g_root.Reset(); return false; } c.CS = { g_Bare, sizeof g_Bare }; d->CreateComputePipelineState(&c, IID_PPV_ARGS(&g_bare)); return true;
}
static bool Need(ID3D12Device* d, Tex& x, int w, int h, DXGI_FORMAT form = DXGI_FORMAT_R16G16B16A16_FLOAT) {
    if (x.t && x.w == w && x.h == h) return true; if (x.t) { auto old = x.t; After([old] {}); } x = {}; D3D12_HEAP_PROPERTIES hp{}; hp.Type = D3D12_HEAP_TYPE_DEFAULT; D3D12_RESOURCE_DESC t{}; t.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D; t.Width = w; t.Height = h; t.DepthOrArraySize = t.MipLevels = 1; t.Format = form; t.SampleDesc.Count = 1; t.Flags = D3D12_RESOURCE_FLAG_ALLOW_UNORDERED_ACCESS;
    if (FAILED(d->CreateCommittedResource(&hp, D3D12_HEAP_FLAG_NONE, &t, D3D12_RESOURCE_STATE_UNORDERED_ACCESS, nullptr, IID_PPV_ARGS(&x.t)))) return false; x.state = D3D12_RESOURCE_STATE_UNORDERED_ACCESS; x.w = w; x.h = h; return true;
}
static void To(ID3D12GraphicsCommandList* c, Tex& x, D3D12_RESOURCE_STATES s) { D3D12_RESOURCE_BARRIER b{}; if (x.state == s) { if (s != D3D12_RESOURCE_STATE_UNORDERED_ACCESS) return; b.Type = D3D12_RESOURCE_BARRIER_TYPE_UAV; b.UAV.pResource = x.t.Get(); } else { b.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION; b.Transition = { x.t.Get(), D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES, x.state, s }; } c->ResourceBarrier(1, &b); x.state = s; }
static void Pass(ID3D12Device* d, ID3D12GraphicsCommandList* c, ID3D12PipelineState* shader, ID3D12Resource* from, ID3D12Resource* to, int w, int h, float sharp, DXGI_FORMAT form = DXGI_FORMAT_R16G16B16A16_FLOAT) {
    UINT at = g_at; g_at = (g_at + 2) % SlotsInHeap; auto cpu = g_heap->GetCPUDescriptorHandleForHeapStart(); cpu.ptr += (SIZE_T)at * g_step; D3D12_SHADER_RESOURCE_VIEW_DESC s{}; s.Format = DXGI_FORMAT_R16G16B16A16_FLOAT; s.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D; s.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING; s.Texture2D.MipLevels = 1; d->CreateShaderResourceView(from, &s, cpu);
    cpu.ptr += g_step; D3D12_UNORDERED_ACCESS_VIEW_DESC u{}; u.Format = form; u.ViewDimension = D3D12_UAV_DIMENSION_TEXTURE2D; d->CreateUnorderedAccessView(to, nullptr, &u, cpu);
    ID3D12DescriptorHeap* hs[] = { g_heap.Get() }; c->SetDescriptorHeaps(1, hs); c->SetComputeRootSignature(g_root.Get()); c->SetPipelineState(shader); float k[4]{ sharp }; c->SetComputeRoot32BitConstants(0, 4, k, 0); auto gpu = g_heap->GetGPUDescriptorHandleForHeapStart(); gpu.ptr += (UINT64)at * g_step; c->SetComputeRootDescriptorTable(1, gpu); c->Dispatch((w + 7) / 8, (h + 7) / 8, 1);
}

// ---------------------------------------------------------------- NVIDIA DLSS
static NVSDK_NGX_Parameter* g_params; static NVSDK_NGX_Handle* g_feature; static Frame g_made{};
// Without an NVIDIA card nothing of DLSS is touched: a file of another program can be registered in its place, and starting that one ended in a crash.
static bool Nvidia(ID3D12Device* d) { ComPtr<IDXGIFactory4> f; ComPtr<IDXGIAdapter1> a; DXGI_ADAPTER_DESC1 k{}; return SUCCEEDED(CreateDXGIFactory1(IID_PPV_ARGS(&f))) && SUCCEEDED(f->EnumAdapterByLuid(d->GetAdapterLuid(), IID_PPV_ARGS(&a))) && SUCCEEDED(a->GetDesc1(&k)) && k.VendorId == 0x10DE; }
static bool Start(ID3D12Device* device) {
    if (!Nvidia(device)) { Say(-1, "DLSS needs an NVIDIA graphics card"); return false; } if (g_params) return true; static const wchar_t* paths[1]; paths[0] = g_folder.c_str(); NVSDK_NGX_FeatureCommonInfo info{}; info.PathListInfo.Path = const_cast<wchar_t const**>(paths); info.PathListInfo.Length = 1;
    auto r = NVSDK_NGX_D3D12_Init_with_ProjectID("5e1b7c52-6a0f-4c0e-9a7d-3f2f0d6b8c11", NVSDK_NGX_ENGINE_TYPE_CUSTOM, "1.0", g_logs.c_str(), device, &info); if (NVSDK_NGX_FAILED(r)) { Say(-1, "DLSS start failed", r); return false; }
    r = NVSDK_NGX_D3D12_GetCapabilityParameters(&g_params); if (NVSDK_NGX_FAILED(r) || !g_params) { g_params = nullptr; Say(-1, "DLSS capabilities failed", r); return false; }
    int available = 0, why = 0; g_params->Get(NVSDK_NGX_Parameter_SuperSampling_Available, &available); g_params->Get(NVSDK_NGX_Parameter_SuperSampling_FeatureInitResult, &why); if (!available) { NVSDK_NGX_D3D12_DestroyParameters(g_params); g_params = nullptr;   /* asked again next time, instead of taken for a yes */ Say(-1, "DLSS not available on this graphics card or driver", (unsigned)why); return false; } return true;
}
static NVSDK_NGX_PerfQuality_Value Quality(int q) { switch (q) { case 1: return NVSDK_NGX_PerfQuality_Value_MaxQuality; case 2: return NVSDK_NGX_PerfQuality_Value_Balanced; case 3: return NVSDK_NGX_PerfQuality_Value_MaxPerf; case 4: return NVSDK_NGX_PerfQuality_Value_UltraPerformance; default: return NVSDK_NGX_PerfQuality_Value_DLAA; } }
static void Drop() { if (g_feature) { auto f = g_feature; After([f] { NVSDK_NGX_D3D12_ReleaseFeature(f); }); g_feature = nullptr; } g_made = {}; }
static bool Dlss(ID3D12Device* d, ID3D12GraphicsCommandList* c, Frame& f) {
    if (!Start(d)) return false;
    if (!g_feature || g_made.renderW != f.renderW || g_made.renderH != f.renderH || g_made.outW != f.outW || g_made.outH != f.outH || g_made.quality != f.quality || g_made.preset != f.preset) {
        Drop(); for (auto name : { NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_DLAA, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Quality, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Balanced, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Performance, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_UltraPerformance }) NVSDK_NGX_Parameter_SetUI(g_params, name, (unsigned)f.preset);
        NVSDK_NGX_DLSS_Create_Params p{}; p.Feature.InWidth = f.renderW; p.Feature.InHeight = f.renderH; p.Feature.InTargetWidth = f.outW; p.Feature.InTargetHeight = f.outH; p.Feature.InPerfQualityValue = Quality(f.quality); p.InFeatureCreateFlags = NVSDK_NGX_DLSS_Feature_Flags_MVLowRes | NVSDK_NGX_DLSS_Feature_Flags_DepthInverted;
        auto r = NGX_D3D12_CREATE_DLSS_EXT(c, 1, 1, &g_feature, g_params, &p); if (NVSDK_NGX_FAILED(r)) { g_feature = nullptr; Say(-2, "DLSS could not be created", r); return false; } g_made = f; f.reset = 1;
    }
    NVSDK_NGX_D3D12_DLSS_Eval_Params e{}; e.Feature.pInColor = g_in.t.Get(); e.Feature.pInOutput = g_out.t.Get(); e.pInDepth = (ID3D12Resource*)f.depth; e.pInMotionVectors = (ID3D12Resource*)f.motion; e.InJitterOffsetX = f.jitterX; e.InJitterOffsetY = f.jitterY; e.InMVScaleX = f.motionX; e.InMVScaleY = f.motionY; e.InRenderSubrectDimensions = { (unsigned)f.renderW, (unsigned)f.renderH }; e.InReset = f.reset; e.InFrameTimeDeltaInMsec = f.frameMs;
    auto r = NGX_D3D12_EVALUATE_DLSS_EXT(c, g_feature, g_params, &e); if (NVSDK_NGX_FAILED(r)) { Say(-2, "DLSS frame failed", r); return false; } return true;
}
// ---------------------------------------------------------------- Intel XeSS, looked up while running. In Direct3D 12 it runs on cards of every maker.
namespace xess {
    struct Size { unsigned x, y; };
#pragma pack(push, 8)
    struct Init { Size out; int quality; unsigned flags, node, visible; ID3D12Heap* b; UINT64 bo; ID3D12Heap* t; UINT64 to; void* lib; };
    struct Run { ID3D12Resource *color, *velocity, *depth, *exposure, *mask, *output; float jitterX, jitterY, exposureScale; unsigned reset, inW, inH; Size colorBase, motionBase, depthBase, maskBase, reserved, outBase; ID3D12DescriptorHeap* heap; unsigned heapAt; };
#pragma pack(pop)
    typedef int (*CreateFn)(ID3D12Device*, void**); typedef int (*InitFn)(void*, const Init*); typedef int (*RunFn)(void*, ID3D12GraphicsCommandList*, const Run*); typedef int (*FreeFn)(void*); typedef int (*ScaleFn)(void*, float, float); typedef int (*InputFn)(void*, const Size*, int, Size*, Size*, Size*);
    static HMODULE dll; static CreateFn create; static InitFn init; static RunFn run; static FreeFn free_; static ScaleFn scale; static InputFn input; static void* context; static Frame made{}; static int warned = 0;
    // Which XeSS runs: the one in Intel's driver, which uses the special cores of an Arc chip, or the general one for every card. Intel's own answer: 0.0.0 means the general one.
    struct Version { unsigned short major, minor, patch, reserved; }; static char path[240] = "";
    static void Ask(const Frame& f, int setting) { typedef int (*VerFn)(Version*); typedef int (*FxFn)(void*, Version*); typedef int (*OptFn)(void*); auto a = (VerFn)GetProcAddress(dll, "xessGetVersion"); auto b = (FxFn)GetProcAddress(dll, "xessGetIntelXeFXVersion"); auto c = (OptFn)GetProcAddress(dll, "xessIsOptimalDriver"); Version v{}, x{}; int rv = a ? a(&v) : -99, rx = b ? b(context, &x) : -99, ro = c ? c(context) : -99;
        snprintf(path, sizeof path, "library %u.%u.%u (%d), from Intel's driver %u.%u.%u (%d), driver check %d, setting %d, %dx%d to %dx%d", v.major, v.minor, v.patch, rv, x.major, x.minor, x.patch, rx, ro, setting, f.renderW, f.renderH, f.outW, f.outH); }
    static bool Load() {
        if (dll) return run != nullptr; dll = LoadLibraryExW((g_folder + L"\\libxess.dll").c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH); if (!dll) { Say(-1, "XeSS file missing or refused", GetLastError()); return false; }
        create = (CreateFn)GetProcAddress(dll, "xessD3D12CreateContext"); init = (InitFn)GetProcAddress(dll, "xessD3D12Init"); auto r = (RunFn)GetProcAddress(dll, "xessD3D12Execute"); free_ = (FreeFn)GetProcAddress(dll, "xessDestroyContext"); scale = (ScaleFn)GetProcAddress(dll, "xessSetVelocityScale"); input = (InputFn)GetProcAddress(dll, "xessGetOptimalInputResolution");
        if (!create || !init || !r || !free_ || !scale || !input) { Say(-1, "XeSS file does not fit"); return false; } run = r; return true;
    }
    static void Free() { if (context && free_) { auto c = context; auto f = free_; After([c, f] { f(c); }); } context = nullptr; made = {}; }
    static int Setting(const Frame& f) {
        float k = (float)f.renderW / f.outW; static const int all[] = { 106, 105, 104, 103, 102, 101, 100 }; static const float at[] = { 1.f, 1 / 1.3f, 1 / 1.5f, 1 / 1.7f, 1 / 2.f, 1 / 2.3f, 1 / 3.f }; int best = 0; for (int i = 1; i < 7; i++) if (fabsf(at[i] - k) < fabsf(at[best] - k)) best = i;
        Size out{ (unsigned)f.outW, (unsigned)f.outH }; for (int step = 0; step < 7; step++) for (int side = 0; side < 2; side++) { int i = best + (side ? step : -step); if (i < 0 || i > 6) continue; Size o{}, lo{}, hi{}; if (input(context, &out, all[i], &o, &lo, &hi) < 0) continue; if ((unsigned)f.renderW >= lo.x && (unsigned)f.renderW <= hi.x && (unsigned)f.renderH >= lo.y && (unsigned)f.renderH <= hi.y) return all[i]; } return all[best];
    }
    static int Failed(int r) { return r == -1 || r == -2 || r == -7 || r == -10 || r == -11 ? -1 : -2; }
    static bool Go(ID3D12Device* d, ID3D12GraphicsCommandList* c, Frame& f) {
        if (!Load()) { if (g_state >= 0) Say(-1, "XeSS file missing or refused"); return false; } bool other = made.outW != f.outW || made.outH != f.outH || made.renderW != f.renderW || made.renderH != f.renderH; if (context && other) Free();   // setting up again would need an idle graphics card
        if (!context) { int r = create(d, &context); if (r < 0 || !context) { context = nullptr; Say(Failed(r), "XeSS could not start", (unsigned)r); return false; } warned = r; Init p{}; p.out = { (unsigned)f.outW, (unsigned)f.outH }; p.quality = Setting(f); p.flags = (1u << 1) | (1u << 6); r = init(context, &p); if (r < 0) { Free(); Say(Failed(r), "XeSS could not be set up", (unsigned)r); return false; } made = f; f.reset = 1; Ask(f, p.quality); }
        scale(context, f.motionX, f.motionY); Run e{}; e.color = g_in.t.Get(); e.velocity = (ID3D12Resource*)f.motion; e.depth = (ID3D12Resource*)f.depth; e.output = g_out.t.Get(); e.jitterX = f.jitterX; e.jitterY = f.jitterY; e.exposureScale = 1; e.reset = f.reset; e.inW = f.renderW; e.inH = f.renderH; int r = run(context, c, &e); if (r < 0) { Free(); Say(Failed(r), "XeSS frame failed", (unsigned)r); return false; } return true;
    }
}

// ---------------------------------------------------------------- AMD FSR. AMD's own file decides which one runs: FSR 4 where the card can do it, the calculated FSR 3.1 on every other.
namespace fsr {
    static ffxFunctions fn{}; static bool looked = false; static ffxContext context; static Frame made{}; static char path[400] = "", said[160] = "", offered[160] = "";
    static void Heard(uint32_t, const wchar_t* m) { if (m) snprintf(said, sizeof said, "%ls", m); }
    static bool Load() {
        if (looked) return fn.Dispatch != nullptr; looked = true; auto lib = [](const wchar_t* n) { return LoadLibraryExW((g_folder + L"\\" + n).c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH); }; auto work = lib(L"amd_fidelityfx_upscaler_dx12.dll"); auto door = work ? lib(L"amd_fidelityfx_loader_dx12.dll") : nullptr;
        if (!door) { Say(-1, "FSR file missing or refused", GetLastError()); return false; } fn.CreateContext = (PfnFfxCreateContext)GetProcAddress(door, "ffxCreateContext"); fn.DestroyContext = (PfnFfxDestroyContext)GetProcAddress(door, "ffxDestroyContext"); fn.Query = (PfnFfxQuery)GetProcAddress(door, "ffxQuery"); fn.Dispatch = (PfnFfxDispatch)GetProcAddress(door, "ffxDispatch"); if (!fn.CreateContext || !fn.DestroyContext || !fn.Query || !fn.Dispatch) { fn = {}; Say(-1, "FSR file does not fit"); return false; } return true;
    }
    static void Free() { if (context) { auto c = context; After([c] { ffxContext z = c; fn.DestroyContext(&z, nullptr); }); } context = nullptr; made = {}; }
    static bool Go(ID3D12Device* d, ID3D12GraphicsCommandList* c, Frame& f) {
        if (!Load()) { if (g_state >= 0) Say(-1, "FSR file missing or refused"); return false; } if (context && (made.outW != f.outW || made.outH != f.outH || made.renderW != f.renderW || made.renderH != f.renderH)) Free();
        if (!context) {
            // what this file offers on this card, in AMD's own words
            uint64_t n = 0, ids[16]{}; const char* names[16]{}; ffxQueryDescGetVersions q0{}; q0.header.type = FFX_API_QUERY_DESC_TYPE_GET_VERSIONS; q0.createDescType = FFX_API_CREATE_CONTEXT_DESC_TYPE_UPSCALE; q0.device = d; q0.outputCount = &n; if (fn.Query(nullptr, &q0.header) == FFX_API_RETURN_OK && n) { if (n > 16) n = 16; q0.versionIds = ids; q0.versionNames = names; fn.Query(nullptr, &q0.header); } offered[0] = 0; for (uint64_t k = 0; k < n; k++) if (names[k]) { strncat_s(offered, k ? ", " : "", _TRUNCATE); strncat_s(offered, names[k], _TRUNCATE); }
            ffxCreateBackendDX12Desc b{}; b.header.type = FFX_API_CREATE_CONTEXT_DESC_TYPE_BACKEND_DX12; b.device = d; ffxCreateContextDescUpscale u{}; u.header.type = FFX_API_CREATE_CONTEXT_DESC_TYPE_UPSCALE; u.header.pNext = &b.header; u.flags = FFX_UPSCALE_ENABLE_DEPTH_INVERTED | FFX_UPSCALE_ENABLE_NON_LINEAR_COLORSPACE; u.maxRenderSize = { (unsigned)f.renderW, (unsigned)f.renderH }; u.maxUpscaleSize = { (unsigned)f.outW, (unsigned)f.outH }; u.fpMessage = Heard;
            auto r = fn.CreateContext(&context, &u.header, nullptr); if (r != FFX_API_RETURN_OK || !context) { context = nullptr; Say(r == FFX_API_RETURN_NO_PROVIDER ? -1 : -2, "FSR could not start", r); return false; } made = f; f.reset = 1;
            ffxQueryGetProviderVersion v{}; v.header.type = FFX_API_QUERY_DESC_TYPE_GET_PROVIDER_VERSION; auto q = fn.Query(&context, &v.header); snprintf(path, sizeof path, "version %s (%u), %dx%d to %dx%d, offered here: %s", q == FFX_API_RETURN_OK && v.versionName ? v.versionName : "not told", q, f.renderW, f.renderH, f.outW, f.outH, offered[0] ? offered : "not told");
        }
        ffxDispatchDescUpscale e{}; e.header.type = FFX_API_DISPATCH_DESC_TYPE_UPSCALE; e.commandList = c; e.color = ffxApiGetResourceDX12(g_in.t.Get(), FFX_API_RESOURCE_STATE_COMPUTE_READ); e.depth = ffxApiGetResourceDX12((ID3D12Resource*)f.depth, FFX_API_RESOURCE_STATE_COMPUTE_READ); e.motionVectors = ffxApiGetResourceDX12((ID3D12Resource*)f.motion, FFX_API_RESOURCE_STATE_COMPUTE_READ); e.output = ffxApiGetResourceDX12(g_out.t.Get(), FFX_API_RESOURCE_STATE_UNORDERED_ACCESS);
        e.jitterOffset = { f.jitterX, f.jitterY }; e.motionVectorScale = { f.motionX, f.motionY }; e.renderSize = { (unsigned)f.renderW, (unsigned)f.renderH }; e.upscaleSize = { (unsigned)f.outW, (unsigned)f.outH }; e.frameTimeDelta = f.frameMs; e.preExposure = 1; e.reset = f.reset != 0; e.cameraNear = f.nearZ; e.cameraFar = f.farZ; e.cameraFovAngleVertical = f.fov; e.viewSpaceToMetersFactor = 1; e.flags = FFX_UPSCALE_FLAG_NON_LINEAR_COLOR_SRGB;
        auto r = fn.Dispatch(&context, &e.header); if (r != FFX_API_RETURN_OK) { Free(); Say(-2, "FSR frame failed", r); return false; } return true;
    }
}

static int g_kind = 0;
// The graphics card was restarted: everything made with the old one is worthless, and must not be given back to it either.
static void Forget() { g_later.clear(); for (auto& s : g_slots) s = {}; g_list.Reset(); g_heap.Reset(); g_root.Reset(); g_before.Reset(); g_after.Reset(); g_bare.Reset(); g_in = {}; g_out = {}; g_hud = {}; g_device.Reset(); g_feature = nullptr; g_params = nullptr; g_made = {}; xess::context = nullptr; xess::made = {}; fsr::context = nullptr; fsr::made = {}; g_last = 0; }
static void __stdcall Run(int, void* data) {
    if (!data || !g_d3d) return; Frame f = *static_cast<Frame*>(data); { std::lock_guard<std::mutex> l(g_lock); if (g_state < 0 && f.kind != g_kind) { g_state = 0; g_status = "not started"; } if (g_state < 0) return; }   /* that one failed, not this one */ auto color = (ID3D12Resource*)f.color, depth = (ID3D12Resource*)f.depth, motion = (ID3D12Resource*)f.motion, output = (ID3D12Resource*)f.output; if (!color || !depth || !motion || !output) return;
    ID3D12Device* d = g_d3d->GetDevice(); if (!d) return; g_bareNow = nullptr; if (Done() == UINT64_MAX) return;   /* the graphics card was reset: nothing works until the game has a new one */ if (g_device && g_device.Get() != d) Forget(); Sweep(); if (!Tools(d)) { Say(-2, "upscaler tools failed"); return; } if (f.kind != g_kind) { Drop(); xess::Free(); fsr::Free(); g_kind = f.kind; }
    Slot* s = nullptr; UINT64 done = Done(); for (auto& q : g_slots) if (q.busy <= done) { s = &q; break; } if (!s) {   // the graphics card is far behind: wait for the oldest one, for a short time, otherwise the last picture would be shown again
        static HANDLE ready = CreateEventW(nullptr, FALSE, FALSE, nullptr); Slot* old = &g_slots[0]; for (auto& q : g_slots) if (q.busy < old->busy) old = &q; auto fence = g_d3d->GetFrameFence();
        if (!fence || !ready || FAILED(fence->SetEventOnCompletion(old->busy, ready))) return; WaitForSingleObject(ready, 100); if (Done() < old->busy) return; s = old;
    }
    if (!s->memory && FAILED(d->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, IID_PPV_ARGS(&s->memory)))) { Say(-2, "upscaler memory failed"); return; } s->memory->Reset();
    if (!g_list) { if (FAILED(d->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, s->memory.Get(), nullptr, IID_PPV_ARGS(&g_list)))) { Say(-2, "upscaler list failed"); return; } } else if (FAILED(g_list->Reset(s->memory.Get(), nullptr))) { Say(-2, "upscaler list busy"); return; }
    auto c = g_list.Get(); bool ok = Need(d, g_in, f.renderW, f.renderH) && Need(d, g_out, f.outW, f.outH); if (!ok) Say(-2, "upscaler textures failed");
    if (ok) {
        To(c, g_in, D3D12_RESOURCE_STATE_UNORDERED_ACCESS); Pass(d, c, g_before.Get(), color, g_in.t.Get(), f.renderW, f.renderH, 0); To(c, g_in, D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE); To(c, g_out, D3D12_RESOURCE_STATE_UNORDERED_ACCESS);
        ok = f.kind == 2 ? fsr::Go(d, c, f) : f.kind == 1 ? xess::Go(d, c, f) : Dlss(d, c, f); if (ok) { To(c, g_out, D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE); Pass(d, c, g_after.Get(), g_out.t.Get(), output, f.outW, f.outH, f.sharp); g_bareNow = nullptr; if (g_wantBare && g_bare && Need(d, g_hud, f.outW, f.outH, DXGI_FORMAT_R8G8B8A8_UNORM)) { To(c, g_hud, D3D12_RESOURCE_STATE_UNORDERED_ACCESS); Pass(d, c, g_bare.Get(), g_out.t.Get(), g_hud.t.Get(), f.outW, f.outH, f.sharp, DXGI_FORMAT_R8G8B8A8_UNORM); To(c, g_hud, D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE); g_bareNow = g_hud.t.Get(); } }
    }
    if (FAILED(c->Close())) { Say(-2, "upscaler list is broken"); g_list.Reset(); return; }
    const auto in = D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE, out = D3D12_RESOURCE_STATE_UNORDERED_ACCESS; ResourceState st[] = { { color, in, in }, { depth, in, in }, { motion, in, in }, { output, out, out } }; g_last = s->busy = g_d3d->ExecuteCommandList(c, 4, st);
    if (ok) { ++g_frames; if (g_frames < 3 || g_frames % 60 == 0) Say(1, f.kind == 1 ? xess::warned == 2 ? "XeSS working in DirectX 12, driver is old" : "XeSS working in DirectX 12" : f.kind == 2 ? "FSR working in DirectX 12" : "DLSS working in DirectX 12", 0); }
}
static void __stdcall Stop(int, void*) { if (g_d3d && Done() == UINT64_MAX) { Forget(); g_bareNow = nullptr; std::lock_guard<std::mutex> l(g_lock); if (g_state != -1) { g_state = 0; g_status = "stopped"; } return; }   /* the graphics card was reset */ if (g_d3d) Sweep(); Drop(); xess::Free(); fsr::Free(); g_bareNow = nullptr; for (auto* x : { &g_in, &g_out, &g_hud }) { if (x->t) { auto old = x->t; After([old] {}); } *x = {}; } std::lock_guard<std::mutex> l(g_lock); if (g_state != -1) { g_state = 0; g_status = "stopped"; } }

extern "C" {
__declspec(dllexport) void __stdcall XF_XessPath(char* text, int size) { strncpy_s(text, size, xess::path, _TRUNCATE); }
__declspec(dllexport) void __stdcall XF_FsrPath(char* text, int size) { strncpy_s(text, size, fsr::path, _TRUNCATE); }
__declspec(dllexport) void __stdcall UnityPluginLoad(UnityInterfaces* p) { g_unity = p; }
__declspec(dllexport) void __stdcall UnityPluginUnload() { g_unity = nullptr; g_d3d = nullptr; }
__declspec(dllexport) int XF_Setup(const wchar_t* folder, const wchar_t* logs) {   // gives the number Unity knows this work by, or a negative one
    g_folder = folder; g_logs = logs; if (!g_unity) return -1; g_d3d = (UnityD3D12v6*)g_unity->GetSplit(0xA396DCE58CAC4D78ull, 0xAFDD9B281F20B840ull); auto g = (UnityGfx*)g_unity->GetSplit(0x7CBA0A9CA4DDB544ull, 0x8C5AD4926EB17B11ull); if (!g_d3d || !g) return -2;
    if (g_event < 0) { g_event = g->ReserveEvents(2); EventConfig c{ 1, (1u << 1) | (1u << 2), false }; g_d3d->ConfigureEvent(g_event, &c); EventConfig n{ 0, 0, false }; g_d3d->ConfigureEvent(g_event + 1, &n); } return g_event;
}
// What the picture is shown with. Only looks.
struct UnityD3D12v7 { ID3D12Device* (__stdcall* GetDevice)(); IDXGISwapChain* (__stdcall* GetSwapChain)(); UINT32 (__stdcall* GetSyncInterval)(); UINT (__stdcall* GetPresentFlags)(); };
__declspec(dllexport) void XF_Screen(char* text, int size) {
    auto g = g_unity ? (UnityD3D12v7*)g_unity->GetSplit(0x4624B0DA41B64AACull, 0x915AABCB9BC3F0D3ull) : nullptr; auto s = g ? g->GetSwapChain() : nullptr; if (!s) { snprintf(text, size, "no swap chain"); return; } DXGI_SWAP_CHAIN_DESC d{}; s->GetDesc(&d); BOOL full = FALSE; ComPtr<IDXGIOutput> o; s->GetFullscreenState(&full, &o); ComPtr<IDXGISwapChain4> s4; HRESULT is4 = s->QueryInterface(IID_PPV_ARGS(&s4)); s->AddRef(); ULONG refs = s->Release(); void** vt = *(void***)s; HMODULE m = nullptr; wchar_t from[MAX_PATH] = L"?"; GetModuleHandleExW(6, (LPCWSTR)vt[8], &m); if (m) GetModuleFileNameW(m, from, MAX_PATH); const wchar_t* name = wcsrchr(from, L'\\');
    MONITORINFOEXW mi{}; mi.cbSize = sizeof mi; DEVMODEW dm{}; dm.dmSize = sizeof dm; if (GetMonitorInfoW(MonitorFromWindow(d.OutputWindow, MONITOR_DEFAULTTONEAREST), &mi)) EnumDisplaySettingsW(mi.szDevice, ENUM_CURRENT_SETTINGS, &dm);
    snprintf(text, size, "sync=%u presentFlags=0x%X buffers=%u %ux%u format=%d effect=%d flags=0x%X exclusive=%d v4=%d refs=%lu present in %ls, screen %lu Hz, window in front=%d", g->GetSyncInterval(), g->GetPresentFlags(), d.BufferCount, d.BufferDesc.Width, d.BufferDesc.Height, (int)d.BufferDesc.Format, (int)d.SwapEffect, d.Flags, full, SUCCEEDED(is4), refs - (SUCCEEDED(is4) ? 1 : 0), name ? name + 1 : from, dm.dmDisplayFrequency, GetForegroundWindow() == d.OutputWindow);
}
// The finished world without the game's display, for frame generation. Null when there is none for this picture.
__declspec(dllexport) void XF_WantBare(int on) { g_wantBare = on != 0; }
__declspec(dllexport) ID3D12Resource* XF_Bare() { return g_bareNow; }
__declspec(dllexport) void* XF_RunEvent() { return reinterpret_cast<void*>(&Run); }
__declspec(dllexport) void* XF_StopEvent() { return reinterpret_cast<void*>(&Stop); }
__declspec(dllexport) void XF_Again() { std::lock_guard<std::mutex> l(g_lock); g_state = 0; g_status = "not started"; }
__declspec(dllexport) int XF_Status(char* text, int size) { std::lock_guard<std::mutex> l(g_lock); snprintf(text, size, "%s", g_status.c_str()); return g_state; }
}
