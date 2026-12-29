// XF frame generation, Direct3D 12 only: NVIDIA's DLSS on its cards (xfdlssg.h), Intel's XeSS-FG with Xe Low Latency on all others. Loaded before the game's graphics start, because the connection to the screen has to be made by Intel's part from the beginning.
// Whatever fails here: the game gets its normal connection, as if this file were not there.
#include <windows.h>
#include <d3d12.h>
#include <dxgi1_6.h>
#include <wrl/client.h>
#include <atomic>
#include <cstdarg>
#include <cstdio>
#include <share.h>
#include <mutex>
#include <string>
#define XELL_TYPES_ONLY
#include "xell/xell.h"
#include "xell/xell_d3d12.h"
#include "xess_fg/xefg_swapchain.h"
#include "xess_fg/xefg_swapchain_d3d12.h"
#include "xess_fg/xefg_swapchain_debug.h"
using Microsoft::WRL::ComPtr;

static FILE* g_log; static LARGE_INTEGER g_t0, g_hz; static std::mutex& g_lock = *new std::mutex;   /* never taken away: others may still write while the game closes */ static std::wstring g_folder; static int g_lines = 0;
static void Log(const char* f, ...) { std::lock_guard<std::mutex> l(g_lock); if (!g_log || g_lines++ > 400) return; LARGE_INTEGER n; QueryPerformanceCounter(&n); fprintf(g_log, "%.3f ", double(n.QuadPart - g_t0.QuadPart) / g_hz.QuadPart); va_list a; va_start(a, f); vfprintf(g_log, f, a); va_end(a); fputc('\n', g_log); fflush(g_log); }

#define FN(n) static decltype(&n) p_##n
FN(xellD3D12CreateContext); FN(xellDestroyContext); FN(xellSetSleepMode); FN(xellSleep); FN(xellAddMarkerData);
FN(xefgSwapChainD3D12CreateContext); FN(xefgSwapChainD3D12InitFromSwapChainDesc); FN(xefgSwapChainD3D12GetSwapChainPtr); FN(xefgSwapChainD3D12TagFrameResource); FN(xefgSwapChainTagFrameConstants); FN(xefgSwapChainSetEnabled); FN(xefgSwapChainSetPresentId); FN(xefgSwapChainGetLastPresentStatus); FN(xefgSwapChainSetLoggingCallback); FN(xefgSwapChainDestroy); FN(xefgSwapChainSetLatencyReduction); FN(xefgSwapChainGetProperties); FN(xefgSwapChainSetNumInterpolatedFrames); FN(xefgSwapChainEnableDebugFeature); FN(xefgSwapChainSetUiCompositionState);
static bool Libraries() {
    auto lib = [](const wchar_t* n) { auto m = LoadLibraryExW((g_folder + L"\\" + n).c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH); if (!m) Log("%ls not loaded, error %lu", n, GetLastError()); return m; }; HMODULE l = lib(L"libxell.dll"), f = l ? lib(L"libxess_fg.dll") : nullptr; if (!f) return false; bool ok = true;
#define GET(m, n) ok &= (p_##n = (decltype(&n))GetProcAddress(m, #n)) != nullptr
    GET(l, xellD3D12CreateContext); GET(l, xellDestroyContext); GET(l, xellSetSleepMode); GET(l, xellSleep); GET(l, xellAddMarkerData);
    GET(f, xefgSwapChainD3D12CreateContext); GET(f, xefgSwapChainD3D12InitFromSwapChainDesc); GET(f, xefgSwapChainD3D12GetSwapChainPtr); GET(f, xefgSwapChainD3D12TagFrameResource); GET(f, xefgSwapChainTagFrameConstants); GET(f, xefgSwapChainSetEnabled); GET(f, xefgSwapChainSetPresentId); GET(f, xefgSwapChainGetLastPresentStatus); GET(f, xefgSwapChainSetLoggingCallback); GET(f, xefgSwapChainDestroy); GET(f, xefgSwapChainSetLatencyReduction); GET(f, xefgSwapChainGetProperties); GET(f, xefgSwapChainSetNumInterpolatedFrames);
    p_xefgSwapChainSetUiCompositionState = (decltype(&xefgSwapChainSetUiCompositionState))GetProcAddress(f, "xefgSwapChainSetUiCompositionState");
    p_xefgSwapChainEnableDebugFeature = (decltype(&xefgSwapChainEnableDebugFeature))GetProcAddress(f, "xefgSwapChainEnableDebugFeature");
    if (!ok) Log("Intel's files do not fit"); return ok;
}

static xell_context_handle_t g_xell; static xefg_swapchain_handle_t g_fg; static std::atomic<int> g_state{ 0 }, g_code{ 0 }, g_result{ 0 }; static std::atomic<unsigned> g_shown{ 0 }, g_real{ 0 }, g_most{ 0 }, g_id{ 0 }, g_tagged{ 0 }; static std::atomic<bool> g_on{ false };   // state: 0 not used, 1 ready, -1 not possible here
static int g_quiet = 0;   // 1: loaded only so that it can be switched on without a restart. Then only NVIDIA's part is used: it costs 0 to 3 of 100 FPS while it is off, but Intel's took 8 on a handheld. 2: Intel's too, if the player wants that
static std::atomic<bool> g_idle{ false };   // switched off by the player: then nobody waits, marks or counts, as if none of this were here
static bool g_nv = false; static int g_maker = 0;   // whose pictures: g_maker is the wish (0 by the card, 1 NVIDIA, 2 Intel), g_nv what it became
#include "xfdlssg.h"
typedef HRESULT (__stdcall* HwndFn)(IDXGIFactory2*, IUnknown*, HWND, const DXGI_SWAP_CHAIN_DESC1*, const DXGI_SWAP_CHAIN_FULLSCREEN_DESC*, IDXGIOutput*, IDXGISwapChain1**); static HwndFn g_make; static thread_local bool g_inside = false;
typedef HRESULT (__stdcall* ShowFn)(IDXGISwapChain*, UINT, UINT); typedef HRESULT (__stdcall* Show1Fn)(IDXGISwapChain1*, UINT, UINT, const DXGI_PRESENT_PARAMETERS*); typedef HRESULT (__stdcall* SizeFn)(IDXGISwapChain*, UINT, UINT, UINT, DXGI_FORMAT, UINT); typedef HRESULT (__stdcall* Size1Fn)(IDXGISwapChain3*, UINT, UINT, UINT, DXGI_FORMAT, UINT, const UINT*, IUnknown* const*); typedef HANDLE (__stdcall* WaitFn)(IDXGISwapChain2*); static SizeFn g_size; static Size1Fn g_size1; static WaitFn g_wait;
static ShowFn g_present; static Show1Fn g_present1; static IDXGISwapChain* g_chain; static HWND g_window; static std::atomic<unsigned> g_wide{ 0 }, g_high{ 0 };
// How big the buffers are and whether they hold ordinary colors: asked on the thread that changes them, so nobody else has to touch the connection.
static void Measure(IDXGISwapChain* c) { DXGI_SWAP_CHAIN_DESC d{}; bool ok = SUCCEEDED(c->GetDesc(&d)) && (d.BufferDesc.Format == DXGI_FORMAT_R8G8B8A8_UNORM || d.BufferDesc.Format == DXGI_FORMAT_R8G8B8A8_UNORM_SRGB); g_wide = ok ? d.BufferDesc.Width : 0; g_high = ok ? d.BufferDesc.Height : 0; }
// The game waits for the screen before each picture. That signal is meant for one picture at a time, so with pictures in between it would wait for ever: it gets one that is always ready, and Intel's part does the waiting.
const UINT Waits = DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT; static HANDLE g_ready;
// Switched off, that signal is a real one again: a new picture may begin once the last but one is drawn, so at most two are on their way, as in the game itself.
static ComPtr<ID3D12CommandQueue>& g_queue = *new ComPtr<ID3D12CommandQueue>; static ComPtr<ID3D12Fence>& g_drawn = *new ComPtr<ID3D12Fence>; static UINT64 g_drawnNo = 0;
static void Queue2() {
    static bool held = false; if (!g_ready || !g_queue) return; if (!g_idle) { if (held) { held = false; SetEvent(g_ready); } return; }
    if (!g_drawn) { ComPtr<ID3D12Device> d; if (FAILED(g_queue->GetDevice(IID_PPV_ARGS(&d))) || FAILED(d->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&g_drawn)))) return; }
    UINT64 n = g_drawnNo + 1; if (FAILED(g_queue->Signal(g_drawn.Get(), n))) { SetEvent(g_ready); return; } g_drawnNo = n; held = true; ResetEvent(g_ready); if (FAILED(g_drawn->SetEventOnCompletion(n - 1, g_ready))) SetEvent(g_ready);
}
static HRESULT __stdcall Resize(IDXGISwapChain* c, UINT n, UINT w, UINT h, DXGI_FORMAT f, UINT flags) { if (c != g_chain) return g_size(c, n, w, h, f, flags); if (g_nv) nv::Set(0); HRESULT r = g_size(c, n, w, h, f, flags & ~Waits); Measure(c); Log("new size %ux%u flags=0x%X -> 0x%lX", w, h, flags, r); return r; }
static HRESULT __stdcall Resize1(IDXGISwapChain3* c, UINT n, UINT w, UINT h, DXGI_FORMAT f, UINT flags, const UINT* m, IUnknown* const* q) { if (c != g_chain) return g_size1(c, n, w, h, f, flags, m, q); if (g_nv) nv::Set(0); HRESULT r = g_size1(c, n, w, h, f, flags & ~Waits, m, q); Measure(c); Log("new size (1) %ux%u flags=0x%X -> 0x%lX", w, h, flags, r); return r; }
static HANDLE __stdcall Waitable(IDXGISwapChain2* c) { if (c != g_chain && g_wait) return g_wait(c); if (!g_ready) g_ready = CreateEventW(nullptr, TRUE, TRUE, nullptr); HANDLE h = nullptr; DuplicateHandle(GetCurrentProcess(), g_ready, GetCurrentProcess(), &h, 0, FALSE, DUPLICATE_SAME_ACCESS); Log("asked for the ready signal"); return h; }

static bool Put(void** at, void* to, void** old) { DWORD p; if (*at == to) return true; if (!VirtualProtect(at, sizeof(void*), PAGE_EXECUTE_READWRITE, &p)) { Log("a place could not be changed, error %lu", GetLastError()); return false; } *old = *at; *at = to; VirtualProtect(at, sizeof(void*), p, &p); return true; }
static std::atomic<int> g_want{ 0 }, g_lay{ -1 };   // wishes of the game's thread. They are carried out here, where the pictures are shown, because Intel's part must not be changed while it works
static void Wishes() {
    static int now = 0, lay = -1, wait = 0, low = 1; int w = g_want, l = g_lay, lw = !(g_idle && !w && !now);
    if (lw != low) { low = lw; xell_sleep_params_t sl{}; sl.bLowLatencyMode = low; Log("low latency %s: %d", low ? "on" : "asleep", (int)p_xellSetSleepMode(g_xell, &sl)); }   // Intel wants it on before there are pictures in between
    if (l != lay) { lay = l; int r = p_xefgSwapChainSetUiCompositionState ? (int)p_xefgSwapChainSetUiCompositionState(g_fg, l ? XEFG_SWAPCHAIN_UI_COMPOSITION_STATE_ENABLED : XEFG_SWAPCHAIN_UI_COMPOSITION_STATE_DISABLED) : -99; Log("display laid over=%d: %d", l, r); }
    if (w == now) { wait = 0; return; } if (wait > 0) { wait--; return; } int r = w ? (int)p_xefgSwapChainSetNumInterpolatedFrames(g_fg, (unsigned)w) : 0, e = r < 0 ? r : (int)p_xefgSwapChainSetEnabled(g_fg, w ? 1u : 0u); Log("switched %s, %d extra: %d %d", w ? "on" : "off", w, r, e);
    if (e < 0) { wait = 15; if (w) g_result = e; return; } now = w; g_on = w != 0; g_result = 0;   // not possible: tried again a few pictures later, and the menu says so if it stays that way
}
static void Before(unsigned id) { if (g_nv) { nv::Before(id); return; } Wishes(); if (!g_idle) { p_xellAddMarkerData(g_xell, id, XELL_RENDERSUBMIT_END); p_xellAddMarkerData(g_xell, id, XELL_PRESENT_START); } p_xefgSwapChainSetPresentId(g_fg, id); }
static void AfterShow(unsigned id) { Queue2(); if (g_nv) { nv::AfterShow(id); return; } if (g_idle && !g_on) { g_shown++; g_real++; return; } p_xellAddMarkerData(g_xell, id, XELL_PRESENT_END); xefg_swapchain_present_status_t s{}; if (p_xefgSwapChainGetLastPresentStatus(g_fg, &s) >= 0) { g_shown += s.framesPresented; if (g_on && g_result.exchange((int)s.frameGenResult) != (int)s.frameGenResult) Log("frame %u: shown %u, result %d, on=%u", id, s.framesPresented, (int)s.frameGenResult, s.isFrameGenEnabled); } g_real++; }
static HRESULT __stdcall Show(IDXGISwapChain* c, UINT sync, UINT flags) { if (c != g_chain || (flags & DXGI_PRESENT_TEST)) return g_present(c, sync, flags); unsigned id = g_id; static int n = 0; bool say = n++ < 6; if (say) Log("show %u: begins, sync=%u flags=0x%X", id, sync, flags); Before(id); if (say) Log("show %u: marked", id); HRESULT r = g_present(c, sync, flags); if (say) Log("show %u: shown 0x%lX", id, r); AfterShow(id); return r; }
static HRESULT __stdcall Show1(IDXGISwapChain1* c, UINT sync, UINT flags, const DXGI_PRESENT_PARAMETERS* p) { if (c != g_chain || (flags & DXGI_PRESENT_TEST)) return g_present1(c, sync, flags, p); unsigned id = g_id; Before(id); HRESULT r = g_present1(c, sync, flags, p); AfterShow(id); return r; }
static void Said(const char* m, xefg_swapchain_logging_level_t l, void*) { Log("Intel (%d): %s", (int)l, m); }

static bool Take(IDXGIFactory2* factory, ID3D12CommandQueue* queue, HWND w, const DXGI_SWAP_CHAIN_DESC1* d, const DXGI_SWAP_CHAIN_FULLSCREEN_DESC* fs, IDXGISwapChain1** out) {
    unsigned card = 0; if (g_quiet) { ComPtr<ID3D12Device> one; ComPtr<IDXGIFactory4> f4; ComPtr<IDXGIAdapter1> ad; DXGI_ADAPTER_DESC1 ds{}; if (SUCCEEDED(queue->GetDevice(IID_PPV_ARGS(&one))) && SUCCEEDED(factory->QueryInterface(IID_PPV_ARGS(&f4))) && SUCCEEDED(f4->EnumAdapterByLuid(one->GetAdapterLuid(), IID_PPV_ARGS(&ad))) && SUCCEEDED(ad->GetDesc1(&ds))) card = ds.VendorId; if (card != 0x10DE && !(g_quiet == 2 && card == 0x8086)) { Log("switched off, and a card of maker 0x%X: left alone", card); return false; } }
    if (g_maker != 2 && nv::Begin()) {
        DXGI_SWAP_CHAIN_DESC1 plain = *d; plain.Flags &= ~Waits; ComPtr<IDXGISwapChain3> n; if (nv::Take(factory, queue, w, &plain, fs, n)) {
            void** v = *(void***)n.Get(); g_chain = n.Get(); Put(&v[8], (void*)Show, (void**)&g_present); Put(&v[22], (void*)Show1, (void**)&g_present1); Put(&v[13], (void*)Resize, (void**)&g_size); Put(&v[31], (void*)nv::Latency, &nv::oldLatency); if (d->Flags & Waits) Put(&v[33], (void*)Waitable, (void**)&g_wait); Put(&v[39], (void*)Resize1, (void**)&g_size1); g_nv = true; g_window = w; Measure(g_chain); g_queue = queue; g_most = nv::most.load(); *out = n.Detach(); g_state = 1; Log("frame generation by NVIDIA"); return true;
        } Log("NVIDIA's part is not possible here, trying Intel's");
    }
    if (g_quiet && card == 0x10DE) { Log("switched off, and NVIDIA's part is not there: left alone"); return false; }
    if (g_maker == 1 || !Libraries()) { g_state = -1; return false; } ComPtr<ID3D12Device> dev; queue->GetDevice(IID_PPV_ARGS(&dev)); auto a = p_xellD3D12CreateContext(dev.Get(), &g_xell); if (a < 0 || !g_xell) { g_code = a; g_state = -1; Log("low latency part: %d", (int)a); return false; }
    auto b = p_xefgSwapChainD3D12CreateContext(dev.Get(), &g_fg); if (b < 0 || !g_fg) { g_code = b; g_state = -1; Log("frame generation part: %d", (int)b); p_xellDestroyContext(g_xell); g_xell = nullptr; return false; } p_xefgSwapChainSetLoggingCallback(g_fg, XEFG_SWAPCHAIN_LOGGING_LEVEL_WARNING, Said, nullptr);
    xell_sleep_params_t sl{}; sl.bLowLatencyMode = 1; p_xellSetSleepMode(g_xell, &sl); auto c = p_xefgSwapChainSetLatencyReduction(g_fg, g_xell); xefg_swapchain_properties_t pr{}; p_xefgSwapChainGetProperties(g_fg, &pr); g_most = pr.maxSupportedInterpolations;
    DXGI_SWAP_CHAIN_DESC1 own = *d; own.Flags &= ~Waits; xefg_swapchain_d3d12_init_params_t p{}; p.initFlags = XEFG_SWAPCHAIN_INIT_FLAG_INVERTED_DEPTH; p.maxInterpolatedFrames = pr.maxSupportedInterpolations ? pr.maxSupportedInterpolations : 1; p.uiMode = XEFG_SWAPCHAIN_UI_MODE_AUTO; auto e = c < 0 ? c : p_xefgSwapChainD3D12InitFromSwapChainDesc(g_fg, w, &own, fs, queue, factory, &p); ComPtr<IDXGISwapChain1> s; auto f = e < 0 ? e : p_xefgSwapChainD3D12GetSwapChainPtr(g_fg, IID_PPV_ARGS(&s));
    Log("low latency linked %d, set up %d, connection %d, most extra pictures %u", (int)c, (int)e, (int)f, pr.maxSupportedInterpolations); if (c < 0 || e < 0 || f < 0 || !s) { g_code = c < 0 ? c : e < 0 ? e : f; g_state = -1; s.Reset(); p_xefgSwapChainDestroy(g_fg); g_fg = nullptr; p_xellDestroyContext(g_xell); g_xell = nullptr; return false; }
    ComPtr<IDXGISwapChain3> s3; if (FAILED(s.As(&s3))) { Log("the connection is of an older kind"); g_state = -1; s.Reset(); p_xefgSwapChainDestroy(g_fg); g_fg = nullptr; p_xellDestroyContext(g_xell); g_xell = nullptr; return false; }   // places 33 and 39 only exist in the newer kind
    void** v = *(void***)s3.Get(); g_chain = s3.Get(); Put(&v[8], (void*)Show, (void**)&g_present); Put(&v[22], (void*)Show1, (void**)&g_present1); Put(&v[13], (void*)Resize, (void**)&g_size); if (d->Flags & Waits) Put(&v[33], (void*)Waitable, (void**)&g_wait); Put(&v[39], (void*)Resize1, (void**)&g_size1); g_window = w; Measure(g_chain); g_queue = queue; *out = s.Detach(); g_state = 1; return true;
}
static HRESULT __stdcall Make(IDXGIFactory2* s, IUnknown* d, HWND w, const DXGI_SWAP_CHAIN_DESC1* c, const DXGI_SWAP_CHAIN_FULLSCREEN_DESC* fs, IDXGIOutput* o, IDXGISwapChain1** out) {
    ComPtr<ID3D12CommandQueue> q; if (!g_inside && g_state == 1 && w == g_window && d && c && c->Width >= 320 && SUCCEEDED(d->QueryInterface(IID_PPV_ARGS(&q)))) { Log("the game connects anew: no frame generation until the next start"); g_state = -1; g_chain = nullptr; nv::raw = nullptr; g_wide = g_high = 0; }   /* a window has one connection, so the old one is gone. Small ones belong to other programs that only look how things are done */ q.Reset(); if (g_inside || g_state != 0 || !d || !c || !out || FAILED(d->QueryInterface(IID_PPV_ARGS(&q))) || c->Width < 320) return g_make(s, d, w, c, fs, o, out); wchar_t n[64] = L""; GetClassNameW(w, n, 64); if (wcscmp(n, L"UnityWndClass")) return g_make(s, d, w, c, fs, o, out);
    Log("the game connects to the screen: %ux%u format=%d buffers=%u flags=0x%X", c->Width, c->Height, (int)c->Format, c->BufferCount, c->Flags); g_inside = true; bool ok = Take(s, q.Get(), w, c, fs, out); g_inside = false; if (ok) return S_OK; Log("using the normal connection"); return g_make(s, d, w, c, fs, o, out);
}

// The game can draw smaller than the screen's own buffers. Intel's part only takes the picture without the display when both have the same size.
static bool Fits(unsigned w, unsigned h) { return w && g_wide == w && g_high == h; }
struct Tag { ID3D12Resource *depth, *motion; int w, h; float view[16], proj[16], jx, jy, mx, my, ms; int reset; unsigned id; int pad; float nearZ, farZ, fov, aspect; };   // must match FrameTag in FrameGen.cs
static void __stdcall OnBegin(int id) { g_id = (unsigned)id; if (id < 7) Log("frame %d: drawing begins", id); if (g_state != 1) return; if (g_nv) { nv::Mark((unsigned)id, sl::PCLMarker::eRenderSubmitStart); return; } if (g_xell && !g_idle) p_xellAddMarkerData(g_xell, (unsigned)id, XELL_RENDERSUBMIT_START); }
static void __stdcall OnTag(int, void* data) {
    if (g_state != 1 || !data) return; Tag t = *(Tag*)data; if (!t.depth || !t.motion) return; typedef ID3D12Resource* (*BareFn)(); static BareFn bare = nullptr; static bool looked = false; if (!looked) { looked = true; if (auto h = GetModuleHandleW(L"xfup12.dll")) bare = (BareFn)GetProcAddress(h, "XF_Bare"); }
    if (g_nv) { ID3D12Resource* hud = nv::hudless && bare ? bare() : nullptr; if (hud) { auto e = hud->GetDesc(); if (!Fits((unsigned)e.Width, e.Height)) hud = nullptr; } nv::OnTag(t, hud); return; }
    xefg_swapchain_d3d12_resource_data_t r{}; r.validity = XEFG_SWAPCHAIN_RV_UNTIL_NEXT_PRESENT; r.resourceSize = { (unsigned)t.w, (unsigned)t.h }; r.incomingState = D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE;
    r.type = XEFG_SWAPCHAIN_RES_DEPTH; r.pResource = t.depth; auto a = p_xefgSwapChainD3D12TagFrameResource(g_fg, nullptr, t.id, &r); r.type = XEFG_SWAPCHAIN_RES_MOTION_VECTOR; r.pResource = t.motion; auto b = p_xefgSwapChainD3D12TagFrameResource(g_fg, nullptr, t.id, &r);
    if (auto hud = bare ? bare() : nullptr) if (auto e = hud->GetDesc(); Fits((unsigned)e.Width, e.Height)) { r.type = XEFG_SWAPCHAIN_RES_HUDLESS_COLOR; r.pResource = hud; r.resourceSize = { (unsigned)e.Width, e.Height }; auto h = p_xefgSwapChainD3D12TagFrameResource(g_fg, nullptr, t.id, &r); static int said = 0; if (said++ < 1 || h < 0 && said < 20) Log("picture without the display handed over: %d", (int)h); }
    xefg_swapchain_frame_constant_data_t k{}; memcpy(k.viewMatrix, t.view, 64); memcpy(k.projectionMatrix, t.proj, 64); k.jitterOffsetX = t.jx; k.jitterOffsetY = t.jy; k.motionVectorScaleX = t.mx; k.motionVectorScaleY = t.my; k.resetHistory = t.reset; k.frameRenderTime = t.ms; auto c = p_xefgSwapChainTagFrameConstants(g_fg, t.id, &k); if (g_tagged++ < 2 || a < 0 || b < 0 || c < 0) Log("frame %u handed over: %d %d %d", t.id, (int)a, (int)b, (int)c);
}

extern "C" {
__declspec(dllexport) void XF_Early(const wchar_t* folder, const wchar_t* log) {
    QueryPerformanceFrequency(&g_hz); QueryPerformanceCounter(&g_t0); g_folder = folder; g_log = _wfsopen(log, L"w", _SH_DENYNO); ComPtr<IDXGIFactory4> x; if (FAILED(CreateDXGIFactory2(0, IID_PPV_ARGS(&x)))) { Log("no factory"); return; } void** v = *(void***)x.Get(); Put(&v[15], (void*)Make, (void**)&g_make); Log("waiting for the game"); if (g_maker != 2) nv::Begin();
}
__declspec(dllexport) void XF_FramesIdle(int on) { g_idle = on != 0; }
__declspec(dllexport) void XF_Quiet(int how) { g_quiet = how; }
__declspec(dllexport) void XF_Maker(int who) { g_maker = who; }
__declspec(dllexport) int XF_FramesMaker() { return g_state != 1 ? 0 : g_nv ? 1 : 2; }
__declspec(dllexport) int XF_FramesState(int* most, int* code, int* result, unsigned* shown, unsigned* real) { if (g_nv) { *most = (int)nv::most.load(); *code = g_code; *result = -nv::status.load(); *shown = nv::shown; *real = nv::real; return g_state; } *most = (int)g_most.load(); *code = g_code; *result = g_result; *shown = g_shown; *real = g_real; return g_state; }
__declspec(dllexport) int XF_FramesSwitch(int on, int extra) { if (g_state != 1) return -1; if (g_nv) { nv::status = 0; nv::want = on ? extra : 0; return 0; } /* takes effect with the next picture, on the thread that shows it */ if (on) g_result = 0; g_want = on ? extra : 0; return 0; }
__declspec(dllexport) int XF_FramesFits(int w, int h) { return g_state == 1 && Fits((unsigned)w, (unsigned)h) ? 1 : 0; }
__declspec(dllexport) void XF_FramesSleep(unsigned id) { if (g_state != 1) return; if (id < 7) Log("frame %u: game begins", id); if (g_nv) { if (auto t = nv::Token(id)) { nv::p_sleep(*t); nv::p_mark(sl::PCLMarker::eSimulationStart, *t); } return; } if (g_idle) return; p_xellSleep(g_xell, id); if (id < 7) Log("frame %u: waited", id); p_xellAddMarkerData(g_xell, id, XELL_SIMULATION_START); }
__declspec(dllexport) void XF_FramesSimEnd(unsigned id) { if (g_state != 1) return; if (g_nv) nv::Mark(id, sl::PCLMarker::eSimulationEnd); else if (!g_idle) p_xellAddMarkerData(g_xell, id, XELL_SIMULATION_END); }
// 1: the display is lifted off and laid over the pictures in between unchanged. 0: it is calculated along with the rest.
__declspec(dllexport) int XF_FramesDisplay(int on) { if (g_nv) { nv::hudless = on != 0; return 0; } if (g_state != 1 || !p_xefgSwapChainSetUiCompositionState) return -99; g_lay = on != 0; return 0; }
// For tests: show only the pictures in between, and keep what the screen shows, but never anything other than the game itself.
__declspec(dllexport) int XF_FramesOnly(int on) { if (g_nv) { nv::only = on; nv::now = -1; return 0; } return g_state == 1 && p_xefgSwapChainEnableDebugFeature ? (int)p_xefgSwapChainEnableDebugFeature(g_fg, XEFG_SWAPCHAIN_DEBUG_FEATURE_SHOW_ONLY_INTERPOLATION, on ? 1u : 0u, nullptr) : -99; }
__declspec(dllexport) int XF_FramesSnap(const wchar_t* path) {
    HWND w = GetForegroundWindow(); DWORD who = 0; GetWindowThreadProcessId(w, &who); if (who != GetCurrentProcessId()) return -1; RECT r; GetClientRect(w, &r); POINT p{ 0, 0 }; ClientToScreen(w, &p); int W = r.right, H = r.bottom; HDC s = GetDC(nullptr), m = CreateCompatibleDC(s); BITMAPINFO bi{}; bi.bmiHeader = { sizeof(BITMAPINFOHEADER), W, -H, 1, 32, BI_RGB }; void* bits = nullptr; HBITMAP b = CreateDIBSection(s, &bi, DIB_RGB_COLORS, &bits, nullptr, 0); auto old = SelectObject(m, b); BOOL ok = BitBlt(m, 0, 0, W, H, s, p.x, p.y, SRCCOPY); GdiFlush();
    FILE* f = nullptr; _wfopen_s(&f, path, L"wb"); if (f && ok) { BITMAPFILEHEADER h{ 0x4D42, (DWORD)(54 + W * H * 4), 0, 0, 54 }; fwrite(&h, 14, 1, f); fwrite(&bi.bmiHeader, 40, 1, f); fwrite(bits, 4, (size_t)W * H, f); } if (f) fclose(f); SelectObject(m, old); DeleteObject(b); DeleteDC(m); ReleaseDC(nullptr, s); return ok ? 1 : 0;
}
__declspec(dllexport) void* XF_FramesBegin() { return (void*)&OnBegin; }
__declspec(dllexport) void* XF_FramesTag() { return (void*)&OnTag; }
}
