// XF upscaler plug-in: runs NVIDIA DLSS on textures handed over by the mod. Direct3D 11, called on Unity's render thread.
#include <d3d11.h>
#include <wrl/client.h>
#include <cmath>
#include <cstdio>
#include <mutex>
#include <string>
#include "nvsdk_ngx.h"
#include "nvsdk_ngx_defs.h"
#include "nvsdk_ngx_params.h"
#include "nvsdk_ngx_helpers.h"
#include "before.h"
#include "after.h"
using Microsoft::WRL::ComPtr;

struct Frame {                       // must match UpscaleFrame in Upscaler.cs
    void *color, *depth, *motion, *output;
    int renderW, renderH, outW, outH;
    float jitterX, jitterY, motionX, motionY, frameMs;
    int quality, preset, reset, finished;   // finished: the picture has already been through the game's effects
    float sharp; int kind; float nearZ, farZ, fov, spare;   // 0 DLSS, 1 XeSS
};
static_assert(sizeof(Frame) == 112, "layout");

static std::mutex g_lock;
static std::wstring g_folder, g_logs;
static std::string g_status = "not started";
static int g_state = 0;              // 0 not started, 1 working, -1 this PC cannot do it, -2 something went wrong and may work again after a stop
static ComPtr<ID3D11Device>& g_device = *new ComPtr<ID3D11Device>;
static NVSDK_NGX_Parameter* g_params = nullptr;
static NVSDK_NGX_Handle* g_feature = nullptr;
static Frame g_made{};
static unsigned g_frames = 0;

static void Say(int state, const char* what, unsigned code = 1) {
    char b[256]; snprintf(b, sizeof b, "%s (0x%08X) frames=%u", what, code, g_frames);
    std::lock_guard<std::mutex> l(g_lock); g_state = state; g_status = b;
}
// Without an NVIDIA card nothing of DLSS is touched: a file of another program can be registered in its place, and starting that one ended in a crash.
static bool Nvidia(ID3D11Device* d) { ComPtr<IDXGIDevice> x; ComPtr<IDXGIAdapter> a; DXGI_ADAPTER_DESC k{}; return SUCCEEDED(d->QueryInterface(IID_PPV_ARGS(&x))) && SUCCEEDED(x->GetAdapter(&a)) && SUCCEEDED(a->GetDesc(&k)) && k.VendorId == 0x10DE; }
static bool Start(ID3D11Device* device) {
    if (!Nvidia(device)) { Say(-1, "DLSS needs an NVIDIA graphics card"); return false; }
    if (g_params) return true;
    static const wchar_t* paths[1]; paths[0] = g_folder.c_str();
    NVSDK_NGX_FeatureCommonInfo info{}; info.PathListInfo.Path = const_cast<wchar_t const**>(paths); info.PathListInfo.Length = 1;
    auto r = NVSDK_NGX_D3D11_Init_with_ProjectID("5e1b7c52-6a0f-4c0e-9a7d-3f2f0d6b8c11", NVSDK_NGX_ENGINE_TYPE_CUSTOM, "1.0", g_logs.c_str(), device, &info);
    if (NVSDK_NGX_FAILED(r)) { Say(-1, "DLSS start failed", r); return false; }
    r = NVSDK_NGX_D3D11_GetCapabilityParameters(&g_params);
    if (NVSDK_NGX_FAILED(r) || !g_params) { g_params = nullptr; Say(-1, "DLSS capabilities failed", r); return false; }
    int available = 0, why = 0; g_params->Get(NVSDK_NGX_Parameter_SuperSampling_Available, &available);
    g_params->Get(NVSDK_NGX_Parameter_SuperSampling_FeatureInitResult, &why);
    if (!available) { NVSDK_NGX_D3D11_DestroyParameters(g_params); g_params = nullptr;   /* asked again next time, instead of taken for a yes */ Say(-1, "DLSS not available on this graphics card or driver", (unsigned)why); return false; }
    g_device = device; return true;
}
static NVSDK_NGX_PerfQuality_Value Quality(int q) {
    switch (q) { case 1: return NVSDK_NGX_PerfQuality_Value_MaxQuality; case 2: return NVSDK_NGX_PerfQuality_Value_Balanced;
                 case 3: return NVSDK_NGX_PerfQuality_Value_MaxPerf; case 4: return NVSDK_NGX_PerfQuality_Value_UltraPerformance; default: return NVSDK_NGX_PerfQuality_Value_DLAA; }
}
static ComPtr<ID3D11ComputeShader>& g_before = *new ComPtr<ID3D11ComputeShader>; static ComPtr<ID3D11ComputeShader>& g_after = *new ComPtr<ID3D11ComputeShader>; static ComPtr<ID3D11Buffer>& g_consts = *new ComPtr<ID3D11Buffer>;
struct Tex { ComPtr<ID3D11Texture2D> t; ComPtr<ID3D11ShaderResourceView> s; ComPtr<ID3D11UnorderedAccessView> u; int w = 0, h = 0; };
static Tex& g_in = *new Tex; static Tex& g_out = *new Tex;
static bool Need(ID3D11Device* d, Tex& x, int w, int h) {
    if (x.t && x.w == w && x.h == h) return true; x = {}; D3D11_TEXTURE2D_DESC t{}; t.Width = w; t.Height = h; t.MipLevels = t.ArraySize = 1; t.Format = DXGI_FORMAT_R16G16B16A16_FLOAT; t.SampleDesc.Count = 1; t.BindFlags = D3D11_BIND_SHADER_RESOURCE | D3D11_BIND_UNORDERED_ACCESS;
    if (FAILED(d->CreateTexture2D(&t, nullptr, &x.t)) || FAILED(d->CreateShaderResourceView(x.t.Get(), nullptr, &x.s)) || FAILED(d->CreateUnorderedAccessView(x.t.Get(), nullptr, &x.u))) return false; x.w = w; x.h = h; return true;
}
static bool Pass(ID3D11Device* d, ID3D11DeviceContext* c, ID3D11ComputeShader* shader, ID3D11ShaderResourceView* from, ID3D11UnorderedAccessView* to, int w, int h, float sharp) {
    float k[4]{ sharp }; if (!g_consts) { D3D11_BUFFER_DESC b{}; b.ByteWidth = 16; b.BindFlags = D3D11_BIND_CONSTANT_BUFFER; if (FAILED(d->CreateBuffer(&b, nullptr, &g_consts))) return false; }
    c->UpdateSubresource(g_consts.Get(), 0, nullptr, k, 0, 0); c->OMSetRenderTargets(0, nullptr, nullptr);
    ComPtr<ID3D11Buffer> was; c->CSGetConstantBuffers(0, 1, &was); ID3D11Buffer* cb = g_consts.Get(); c->CSSetShader(shader, nullptr, 0); c->CSSetConstantBuffers(0, 1, &cb); c->CSSetShaderResources(0, 1, &from); c->CSSetUnorderedAccessViews(0, 1, &to, nullptr); c->Dispatch((w + 7) / 8, (h + 7) / 8, 1);
    ID3D11ShaderResourceView* ns = nullptr; ID3D11UnorderedAccessView* nu = nullptr; c->CSSetShaderResources(0, 1, &ns); c->CSSetUnorderedAccessViews(0, 1, &nu, nullptr); c->CSSetShader(nullptr, nullptr, 0); ID3D11Buffer* back = was.Get(); c->CSSetConstantBuffers(0, 1, &back); return true;
}
static bool Views(ID3D11Device* d, ID3D11Resource* r, ComPtr<ID3D11ShaderResourceView>* s, ComPtr<ID3D11UnorderedAccessView>* u) {
    if (s) { D3D11_SHADER_RESOURCE_VIEW_DESC v{}; v.Format = DXGI_FORMAT_R16G16B16A16_FLOAT; v.ViewDimension = D3D11_SRV_DIMENSION_TEXTURE2D; v.Texture2D.MipLevels = 1; if (FAILED(d->CreateShaderResourceView(r, &v, s->ReleaseAndGetAddressOf()))) return false; }
    if (u) { D3D11_UNORDERED_ACCESS_VIEW_DESC v{}; v.Format = DXGI_FORMAT_R16G16B16A16_FLOAT; v.ViewDimension = D3D11_UAV_DIMENSION_TEXTURE2D; if (FAILED(d->CreateUnorderedAccessView(r, &v, u->ReleaseAndGetAddressOf()))) return false; } return true;
}
// ---------------------------------------------------------------- Intel XeSS. The library is looked up by name while running, so the plug-in also works without it.
namespace xess {
    struct Size { unsigned x, y; }; struct Init { Size out; int quality; unsigned flags; };
#pragma pack(push, 8)
    struct Run { ID3D11Resource *color, *velocity, *depth, *exposure, *mask, *output; float jitterX, jitterY, exposureScale; unsigned reset, inW, inH; Size colorBase, motionBase, depthBase, maskBase, reserved, outBase; };
#pragma pack(pop)
    typedef int (*CreateFn)(ID3D11Device*, void**); typedef int (*InitFn)(void*, const Init*); typedef int (*RunFn)(void*, const Run*); typedef int (*FreeFn)(void*); typedef int (*ScaleFn)(void*, float, float); typedef int (*InputFn)(void*, const Size*, int, Size*, Size*, Size*);
    static HMODULE dll; static CreateFn create; static InitFn init; static RunFn run; static FreeFn free_; static ScaleFn scale; static InputFn input; static void* context; static Frame made{}; static int warned = 0;
    // Which XeSS runs: the one in Intel's driver, which uses the special cores of an Arc chip, or the general one for every card. Intel's own answer: 0.0.0 means the general one.
    struct Version { unsigned short major, minor, patch, reserved; }; static char path[240] = "";
    static void Ask(const Frame& f, int setting) { typedef int (*VerFn)(Version*); typedef int (*FxFn)(void*, Version*); typedef int (*OptFn)(void*); auto a = (VerFn)GetProcAddress(dll, "xessGetVersion"); auto b = (FxFn)GetProcAddress(dll, "xessGetIntelXeFXVersion"); auto c = (OptFn)GetProcAddress(dll, "xessIsOptimalDriver"); Version v{}, x{}; int rv = a ? a(&v) : -99, rx = b ? b(context, &x) : -99, ro = c ? c(context) : -99;
        snprintf(path, sizeof path, "library %u.%u.%u (%d), from Intel's driver %u.%u.%u (%d), driver check %d, setting %d, %dx%d to %dx%d", v.major, v.minor, v.patch, rv, x.major, x.minor, x.patch, rx, ro, setting, f.renderW, f.renderH, f.outW, f.outH); }
    static bool Load() {
        if (dll) return run != nullptr; dll = LoadLibraryExW((g_folder + L"\\libxess_dx11.dll").c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH); if (!dll) { Say(-1, "XeSS file missing or refused", GetLastError()); return false; }
        create = (CreateFn)GetProcAddress(dll, "xessD3D11CreateContext"); init = (InitFn)GetProcAddress(dll, "xessD3D11Init"); auto r = (RunFn)GetProcAddress(dll, "xessD3D11Execute"); free_ = (FreeFn)GetProcAddress(dll, "xessDestroyContext"); scale = (ScaleFn)GetProcAddress(dll, "xessSetVelocityScale"); input = (InputFn)GetProcAddress(dll, "xessGetOptimalInputResolution");
        if (!create || !init || !r || !free_ || !scale || !input) { Say(-1, "XeSS file does not fit"); return false; } run = r; return true;
    }
    static void Free() { if (context && free_) free_(context); context = nullptr; made = {}; }
    // The setting whose range holds this size, starting with the closest one.
    static int Setting(const Frame& f) {
        float k = (float)f.renderW / f.outW; static const int all[] = { 106, 105, 104, 103, 102, 101, 100 }; static const float at[] = { 1.f, 1 / 1.3f, 1 / 1.5f, 1 / 1.7f, 1 / 2.f, 1 / 2.3f, 1 / 3.f }; int best = 0; for (int i = 1; i < 7; i++) if (fabsf(at[i] - k) < fabsf(at[best] - k)) best = i;
        Size out{ (unsigned)f.outW, (unsigned)f.outH }; for (int step = 0; step < 7; step++) for (int side = 0; side < 2; side++) { int i = best + (side ? step : -step); if (i < 0 || i > 6) continue; Size o{}, lo{}, hi{}; if (input(context, &out, all[i], &o, &lo, &hi) < 0) continue; if ((unsigned)f.renderW >= lo.x && (unsigned)f.renderW <= hi.x && (unsigned)f.renderH >= lo.y && (unsigned)f.renderH <= hi.y) return all[i]; } return all[best];
    }
    static int Failed(int r) { return r == -1 || r == -2 || r == -7 || r == -10 || r == -11 ? -1 : -2; }   // the first ones will not change by trying again
    static bool Go(ID3D11Device* device, Frame& f) {
        if (!Load()) { if (g_state >= 0) Say(-1, "XeSS file missing or refused"); return false; } if (!context) { int r = create(device, &context); if (r < 0 || !context) { context = nullptr; Say(Failed(r), "XeSS could not start", (unsigned)r); return false; } warned = r; }
        if (made.outW != f.outW || made.outH != f.outH || made.renderW != f.renderW || made.renderH != f.renderH) { Init p{}; p.out = { (unsigned)f.outW, (unsigned)f.outH }; p.quality = Setting(f); p.flags = (1u << 1) | (1u << 6); int r = init(context, &p); if (r < 0) { Free(); Say(Failed(r), "XeSS could not be set up", (unsigned)r); return false; } made = f; f.reset = 1; Ask(f, p.quality); }   // inverted depth, finished picture
        scale(context, f.motionX, f.motionY); Run e{}; e.color = g_in.t.Get(); e.velocity = static_cast<ID3D11Resource*>(f.motion); e.depth = static_cast<ID3D11Resource*>(f.depth); e.output = g_out.t.Get(); e.jitterX = f.jitterX; e.jitterY = f.jitterY; e.exposureScale = 1; e.reset = f.reset; e.inW = f.renderW; e.inH = f.renderH; int r = run(context, &e); if (r < 0) { Free(); Say(Failed(r), "XeSS frame failed", (unsigned)r); return false; } return true;
    }
}
static int g_kind = 0;
static void Drop() { if (g_feature) { NVSDK_NGX_D3D11_ReleaseFeature(g_feature); g_feature = nullptr; } }

static void __stdcall Run(int, void* data) {
    if (!data) return;
    Frame f = *static_cast<Frame*>(data); { std::lock_guard<std::mutex> l(g_lock); if (g_state < 0 && f.kind != g_kind) { g_state = 0; g_status = "not started"; } if (g_state < 0) return; }   // that one failed, not this one
    auto* color = static_cast<ID3D11Resource*>(f.color); auto* output = static_cast<ID3D11Resource*>(f.output);
    if (!color || !output || !f.depth || !f.motion) return;
    ComPtr<ID3D11Device> device; color->GetDevice(&device);
    ComPtr<ID3D11DeviceContext> context; device->GetImmediateContext(&context);
    if (g_device && g_device != device) { g_feature = nullptr; g_params = nullptr; xess::context = nullptr; xess::made = {}; g_in = {}; g_out = {}; g_before.Reset(); g_after.Reset(); g_consts.Reset(); g_made = {}; g_device.Reset(); }   // the graphics card was restarted: everything old is worthless
    if (f.kind != g_kind) { Drop(); xess::Free(); g_made = {}; g_kind = f.kind; }
    if (f.kind == 1) {
        g_device = device;   // XeSS has to notice a restarted graphics card too
        if (!g_before && (FAILED(device->CreateComputeShader(g_Before, sizeof g_Before, nullptr, &g_before)) || FAILED(device->CreateComputeShader(g_After, sizeof g_After, nullptr, &g_after)))) { Say(-2, "upscaler shaders failed"); return; }
        ComPtr<ID3D11ShaderResourceView> from; ComPtr<ID3D11UnorderedAccessView> to; if (!Need(device.Get(), g_in, f.renderW, f.renderH) || !Need(device.Get(), g_out, f.outW, f.outH) || !Views(device.Get(), color, &from, nullptr) || !Views(device.Get(), output, nullptr, &to)) { Say(-2, "upscaler textures failed"); return; }
        Pass(device.Get(), context.Get(), g_before.Get(), from.Get(), g_in.u.Get(), f.renderW, f.renderH, 0); if (!xess::Go(device.Get(), f)) return; Pass(device.Get(), context.Get(), g_after.Get(), g_out.s.Get(), to.Get(), f.outW, f.outH, f.sharp); ++g_frames; if (g_frames < 3 || g_frames % 60 == 0) Say(1, xess::warned == 2 ? "XeSS working, driver is old" : "XeSS working", 0); return;
    }
    if (!Start(device.Get())) return;
    if (!g_feature || g_made.renderW != f.renderW || g_made.renderH != f.renderH || g_made.outW != f.outW || g_made.outH != f.outH || g_made.quality != f.quality || g_made.preset != f.preset || g_made.finished != f.finished) {
        Drop();
        for (auto name : { NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_DLAA, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Quality, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Balanced,
                           NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Performance, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_UltraPerformance })
            NVSDK_NGX_Parameter_SetUI(g_params, name, (unsigned)f.preset);
        NVSDK_NGX_DLSS_Create_Params c{}; c.Feature.InWidth = f.renderW; c.Feature.InHeight = f.renderH; c.Feature.InTargetWidth = f.outW; c.Feature.InTargetHeight = f.outH;
        c.Feature.InPerfQualityValue = Quality(f.quality);
        c.InFeatureCreateFlags = (f.finished ? 0 : NVSDK_NGX_DLSS_Feature_Flags_IsHDR | NVSDK_NGX_DLSS_Feature_Flags_AutoExposure) | NVSDK_NGX_DLSS_Feature_Flags_MVLowRes | NVSDK_NGX_DLSS_Feature_Flags_DepthInverted;
        auto r = NGX_D3D11_CREATE_DLSS_EXT(context.Get(), &g_feature, g_params, &c);
        if (NVSDK_NGX_FAILED(r)) { g_feature = nullptr; Say(-2, "DLSS could not be created", r); return; }
        g_made = f; f.reset = 1;
    }
    if (f.finished) {
        if (!g_before && (FAILED(device->CreateComputeShader(g_Before, sizeof g_Before, nullptr, &g_before)) || FAILED(device->CreateComputeShader(g_After, sizeof g_After, nullptr, &g_after)))) { Say(-2, "upscaler shaders failed"); return; }
        ComPtr<ID3D11ShaderResourceView> from; if (!Need(device.Get(), g_in, f.renderW, f.renderH) || !Need(device.Get(), g_out, f.outW, f.outH) || !Views(device.Get(), color, &from, nullptr)) { Say(-2, "upscaler textures failed"); return; }
        Pass(device.Get(), context.Get(), g_before.Get(), from.Get(), g_in.u.Get(), f.renderW, f.renderH, 0);
    }
    NVSDK_NGX_D3D11_DLSS_Eval_Params e{};
    e.Feature.pInColor = f.finished ? g_in.t.Get() : color; e.Feature.pInOutput = f.finished ? g_out.t.Get() : output; e.pInDepth = static_cast<ID3D11Resource*>(f.depth); e.pInMotionVectors = static_cast<ID3D11Resource*>(f.motion);
    e.InJitterOffsetX = f.jitterX; e.InJitterOffsetY = f.jitterY; e.InMVScaleX = f.motionX; e.InMVScaleY = f.motionY;
    e.InRenderSubrectDimensions = { (unsigned)f.renderW, (unsigned)f.renderH }; e.InReset = f.reset; e.InFrameTimeDeltaInMsec = f.frameMs;
    auto r = NGX_D3D11_EVALUATE_DLSS_EXT(context.Get(), g_feature, g_params, &e);
    if (NVSDK_NGX_FAILED(r)) { Say(-2, "DLSS frame failed", r); return; }
    if (f.finished) { ComPtr<ID3D11UnorderedAccessView> to; if (!Views(device.Get(), output, nullptr, &to)) { Say(-2, "upscaler output failed"); return; } Pass(device.Get(), context.Get(), g_after.Get(), g_out.s.Get(), to.Get(), f.outW, f.outH, f.sharp); }
    ++g_frames; if (g_frames < 3 || g_frames % 60 == 0) Say(1, "DLSS working", r);
}
static void __stdcall Stop(int, void*) { Drop(); xess::Free(); g_in = {}; g_out = {}; g_made = {}; std::lock_guard<std::mutex> l(g_lock); if (g_state != -1) { g_state = 0; g_status = "stopped"; } }

extern "C" {
__declspec(dllexport) void __stdcall XF_XessPath(char* text, int size) { strncpy_s(text, size, xess::path, _TRUNCATE); }
__declspec(dllexport) void XF_Setup(const wchar_t* folder, const wchar_t* logs) { g_folder = folder; g_logs = logs; }
__declspec(dllexport) void* XF_RunEvent() { return reinterpret_cast<void*>(&Run); }
__declspec(dllexport) void* XF_StopEvent() { return reinterpret_cast<void*>(&Stop); }
__declspec(dllexport) void XF_Again() { std::lock_guard<std::mutex> l(g_lock); g_state = 0; g_status = "not started"; }   // another upscaler was chosen: what the last one could not do no longer counts
__declspec(dllexport) int XF_Status(char* text, int size) { std::lock_guard<std::mutex> l(g_lock); snprintf(text, size, "%s", g_status.c_str()); return g_state; }
}
