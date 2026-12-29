// NVIDIA's DLSS frame generation, through NVIDIA's own Streamline. Included by xfframes.cpp, which asks this part first on an NVIDIA card and Intel's otherwise.
// Streamline puts its own connection between the game and the screen, makes the pictures in between and paces them. It needs Reflex marks with the number of every picture, the camera, depth and movement.
#pragma once
#include <softpub.h>
#include <wintrust.h>
#include <cmath>
#include "sl.h"
#include "sl_consts.h"
#include "sl_dlss_g.h"
#include "sl_reflex.h"
#include "sl_pcl.h"
#include "sl_security.h"
#pragma comment(lib, "wintrust.lib")
#pragma comment(lib, "crypt32.lib")
namespace nv {
    static HMODULE dll; static bool ready = false, tried = false; static std::atomic<int> want{ 0 }, now{ 0 }, status{ 0 }, only{ 0 }; static std::atomic<unsigned> most{ 0 }, shown{ 0 }, real{ 0 }; static std::atomic<bool> hudless{ true }; static const sl::ViewportHandle view{ 0 }; static char why[160] = "";
#define SLFN(n) static PFun_##n* p_##n
    SLFN(slInit); SLFN(slShutdown); SLFN(slIsFeatureSupported); SLFN(slSetD3DDevice); SLFN(slUpgradeInterface); SLFN(slGetFeatureFunction); SLFN(slGetNewFrameToken); SLFN(slSetConstants); SLFN(slSetTagForFrame); SLFN(slFreeResources);
    static PFun_slDLSSGSetOptions* p_options; static PFun_slDLSSGGetState* p_state; static PFun_slReflexSleep* p_sleep; static PFun_slReflexSetOptions* p_reflex; static PFun_slPCLSetMarker* p_mark;
    static void Said(sl::LogType t, const char* m) { static int lines = 0; if (t == sl::LogType::eInfo || lines++ > 80) return; size_t n = strlen(m); while (n && (m[n - 1] == '\n' || m[n - 1] == '\r')) n--; Log("NVIDIA (%d): %.*s", (int)t, (int)(n > 400 ? 400 : n), m); }
    static bool Card() { ComPtr<IDXGIFactory1> f; ComPtr<IDXGIAdapter1> a; DXGI_ADAPTER_DESC1 d{}; if (FAILED(CreateDXGIFactory1(IID_PPV_ARGS(&f)))) return false; for (UINT i = 0; SUCCEEDED(f->EnumAdapters1(i, &a)); i++) { if (SUCCEEDED(a->GetDesc1(&d)) && d.VendorId == 0x10DE) return true; a.Reset(); } return false; }   // laptops have two: which one draws the game is asked later
    // Before the game has made anything of its graphics.
    static bool Begin() {
        if (tried) return ready; tried = true; if (!Card()) return false; auto file = g_folder + L"\\sl.interposer.dll"; if (GetFileAttributesW(file.c_str()) == INVALID_FILE_ATTRIBUTES) { Log("NVIDIA's files are not there"); return false; }
        if (!sl::security::verifyEmbeddedSignature(file.c_str())) { Log("NVIDIA's file has no valid signature, not used"); return false; } dll = LoadLibraryExW(file.c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH); if (!dll) { Log("NVIDIA's file not loaded, error %lu", GetLastError()); return false; }
        bool ok = true;
#define SLGET(n) ok &= (p_##n = (PFun_##n*)GetProcAddress(dll, #n)) != nullptr
        SLGET(slInit); SLGET(slShutdown); SLGET(slIsFeatureSupported); SLGET(slSetD3DDevice); SLGET(slUpgradeInterface); SLGET(slGetFeatureFunction); SLGET(slGetNewFrameToken); SLGET(slSetConstants); SLGET(slSetTagForFrame); SLGET(slFreeResources); if (!ok) { Log("NVIDIA's files do not fit"); return false; }
        static const wchar_t* paths[1]; paths[0] = g_folder.c_str(); static const sl::Feature list[] = { sl::kFeatureDLSS_G, sl::kFeatureReflex, sl::kFeaturePCL }; sl::Preferences p{}; p.logLevel = sl::LogLevel::eDefault; p.pathsToPlugins = paths; p.numPathsToPlugins = 1; p.logMessageCallback = Said;
        p.flags = sl::PreferenceFlags::eDisableCLStateTracking | sl::PreferenceFlags::eUseManualHooking | sl::PreferenceFlags::eUseFrameBasedResourceTagging;   // nothing is fetched from the internet: only the files that came with the mod
        p.featuresToLoad = list; p.numFeaturesToLoad = 3; p.engine = sl::EngineType::eUnity; p.engineVersion = "6000.0.31"; p.projectId = "5e1b7c52-6a0f-4c0e-9a7d-3f2f0d6b8c11"; p.renderAPI = sl::RenderAPI::eD3D12; auto r = p_slInit(p, sl::kSDKVersion); Log("NVIDIA's part begins: %d", (int)r); return ready = r == sl::Result::eOk;
    }
    template<class T> static bool Fn(sl::Feature f, const char* n, T*& to) { void* v = nullptr; auto r = p_slGetFeatureFunction(f, n, v); to = (T*)v; if (r != sl::Result::eOk || !v) Log("%s missing: %d", n, (int)r); return v != nullptr; }
    static void* oldLatency; static IDXGISwapChain3* raw = nullptr;
    static HRESULT __stdcall Latency(IDXGISwapChain2* c, UINT n) { return c != raw && oldLatency ? ((HRESULT(__stdcall*)(IDXGISwapChain2*, UINT))oldLatency)(c, n) : S_OK; }   // how many pictures may wait is NVIDIA's business now
    // The game's connection to the screen, with NVIDIA's part in between. False leaves everything as it was.
    static bool Take(IDXGIFactory2* factory, ID3D12CommandQueue* queue, HWND w, const DXGI_SWAP_CHAIN_DESC1* own, const DXGI_SWAP_CHAIN_FULLSCREEN_DESC* fs, ComPtr<IDXGISwapChain3>& out) {
        if (!Begin()) return false; ComPtr<ID3D12Device> dev; queue->GetDevice(IID_PPV_ARGS(&dev)); LUID id = dev->GetAdapterLuid(); sl::AdapterInfo a{}; a.deviceLUID = (uint8_t*)&id; a.deviceLUIDSizeInBytes = sizeof id; auto s = p_slIsFeatureSupported(sl::kFeatureDLSS_G, a), x = p_slIsFeatureSupported(sl::kFeatureReflex, a), r = s == sl::Result::eOk && x == sl::Result::eOk ? p_slSetD3DDevice(dev.Get()) : s;   /* only told about the card if it can do it */ Log("NVIDIA: device %d, frame generation %d, Reflex %d", (int)r, (int)s, (int)x);
        if (r != sl::Result::eOk || s != sl::Result::eOk || x != sl::Result::eOk) { g_code = 1000 + (int)(s != sl::Result::eOk ? s : x != sl::Result::eOk ? x : r); return false; }
        if (!Fn(sl::kFeatureDLSS_G, "slDLSSGSetOptions", p_options) || !Fn(sl::kFeatureDLSS_G, "slDLSSGGetState", p_state) || !Fn(sl::kFeatureReflex, "slReflexSleep", p_sleep) || !Fn(sl::kFeatureReflex, "slReflexSetOptions", p_reflex) || !Fn(sl::kFeaturePCL, "slPCLSetMarker", p_mark)) return false;
        sl::ReflexOptions o{}; o.mode = sl::ReflexMode::eLowLatency; auto z = p_reflex(o); IDXGIFactory2* f = factory; f->AddRef(); auto u = p_slUpgradeInterface((void**)&f); ComPtr<IDXGISwapChain1> c; HRESULT h = u == sl::Result::eOk ? f->CreateSwapChainForHwnd(queue, w, own, fs, nullptr, &c) : E_FAIL; Log("NVIDIA: Reflex on %d, factory %d (another one=%d), connection 0x%lX", (int)z, (int)u, f != factory, h); f->Release();
        if (FAILED(h) || FAILED(c.As(&out))) return false; raw = out.Get(); sl::DLSSGState st{}; auto g = p_state(view, st, nullptr); most = st.numFramesToGenerateMax ? st.numFramesToGenerateMax : 1; Log("NVIDIA: most extra pictures %u, status %u (%d), smallest side %u", most.load(), (unsigned)st.status, (int)g, st.minWidthOrHeight); return true;
    }
    static sl::FrameToken* Token(unsigned id) { sl::FrameToken* t = nullptr; uint32_t n = id; return p_slGetNewFrameToken(t, &n) == sl::Result::eOk ? t : nullptr; }
    static void Mark(unsigned id, sl::PCLMarker m) { if (auto t = Token(id)) p_mark(m, *t); }
    static void Set(int extra) { if (extra == now) return; sl::DLSSGOptions o{}; o.mode = extra > 0 ? sl::DLSSGMode::eOn : sl::DLSSGMode::eOff; o.numFramesToGenerate = extra > 0 ? extra : 1; o.flags = sl::DLSSGFlags::eRetainResourcesWhenOff; if (only) o.flags |= sl::DLSSGFlags::eShowOnlyInterpolatedFrame; auto r = p_options(view, o); Log("NVIDIA: %d extra: %d", extra, (int)r); now = extra; if (r != sl::Result::eOk) status = 0x100 + (int)r; }
       // asked once per picture for its place, because the game counts by itself and NVIDIA's part insists on the question
    static void Before(unsigned id) { if (auto c = raw) c->GetCurrentBackBufferIndex(); static bool low = true; bool lw = !(g_idle && want <= 0 && now <= 0); if (lw != low) { low = lw; sl::ReflexOptions o{}; o.mode = low ? sl::ReflexMode::eLowLatency : sl::ReflexMode::eOff; Log("NVIDIA: Reflex %s: %d", low ? "on" : "asleep", (int)p_reflex(o)); } Set(want); Mark(id, sl::PCLMarker::eRenderSubmitEnd); Mark(id, sl::PCLMarker::ePresentStart); }
    static void AfterShow(unsigned id) { Mark(id, sl::PCLMarker::ePresentEnd); sl::DLSSGState s{}; if (p_state(view, s, nullptr) == sl::Result::eOk) { shown += s.numFramesActuallyPresented; int bad = (int)s.status; if (now > 0 && status.exchange(bad) != bad) Log("picture %u: NVIDIA's status 0x%X, shown %u", id, bad, s.numFramesActuallyPresented); } real++; }

    // ---- the camera, in doubles: tracks are kilometers long, and the difference between two pictures is small
    struct M { double m[4][4]; };
    static M From(const float* f) { M r; for (int i = 0; i < 16; i++) r.m[i / 4][i % 4] = f[i]; return r; }   // Unity stores columns one after the other, which read as rows is the turned round matrix NVIDIA wants
    static M Mul(const M& a, const M& b) { M r{}; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) for (int k = 0; k < 4; k++) r.m[i][j] += a.m[i][k] * b.m[k][j]; return r; }
    static bool Inv(const M& a, M& out) { double t[4][8]{}; for (int i = 0; i < 4; i++) { for (int j = 0; j < 4; j++) t[i][j] = a.m[i][j]; t[i][4 + i] = 1; } for (int c = 0; c < 4; c++) { int p = c; for (int i = c + 1; i < 4; i++) if (fabs(t[i][c]) > fabs(t[p][c])) p = i; if (fabs(t[p][c]) < 1e-14) return false; if (p != c) for (int j = 0; j < 8; j++) std::swap(t[p][j], t[c][j]); double d = t[c][c]; for (int j = 0; j < 8; j++) t[c][j] /= d; for (int i = 0; i < 4; i++) if (i != c) { double k = t[i][c]; for (int j = 0; j < 8; j++) t[i][j] -= k * t[c][j]; } } for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) out.m[i][j] = t[i][4 + j]; return true; }
    static void Put4(sl::float4x4& to, const M& a) { for (int i = 0; i < 4; i++) to[i] = sl::float4((float)a.m[i][0], (float)a.m[i][1], (float)a.m[i][2], (float)a.m[i][3]); }
    template<class T> static void OnTag(const T& t, ID3D12Resource* bare) {
        auto token = Token(t.id); if (!token) return; static M viewWas, projWas; static bool have = false; M view_ = From(t.view), proj = From(t.proj), viewBack, projBack; if (!Inv(view_, viewBack) || !Inv(proj, projBack)) return; if (!have || t.reset) { viewWas = view_; projWas = proj; }
        M toPrev = Mul(Mul(projBack, Mul(viewBack, viewWas)), projWas), fromPrev; if (!Inv(toPrev, fromPrev)) return; sl::Constants c{}; Put4(c.cameraViewToClip, proj); Put4(c.clipToCameraView, projBack); Put4(c.clipToPrevClip, toPrev); Put4(c.prevClipToClip, fromPrev); M one{}; for (int i = 0; i < 4; i++) one.m[i][i] = 1; Put4(c.clipToLensClip, one);
        c.jitterOffset = { t.jx, t.jy }; c.mvecScale = { t.mx / t.w, t.my / t.h }; c.cameraPinholeOffset = { 0, 0 }; c.cameraPos = { (float)viewBack.m[3][0], (float)viewBack.m[3][1], (float)viewBack.m[3][2] }; c.cameraRight = { (float)viewBack.m[0][0], (float)viewBack.m[0][1], (float)viewBack.m[0][2] }; c.cameraUp = { (float)viewBack.m[1][0], (float)viewBack.m[1][1], (float)viewBack.m[1][2] }; c.cameraFwd = { -(float)viewBack.m[2][0], -(float)viewBack.m[2][1], -(float)viewBack.m[2][2] };
        c.cameraNear = t.nearZ; c.cameraFar = t.farZ; c.cameraFOV = t.fov; c.cameraAspectRatio = t.aspect; c.depthInverted = sl::Boolean::eTrue; c.cameraMotionIncluded = sl::Boolean::eTrue; c.motionVectors3D = sl::Boolean::eFalse; c.reset = t.reset || !have ? sl::Boolean::eTrue : sl::Boolean::eFalse; have = true; viewWas = view_; projWas = proj; auto a = p_slSetConstants(c, *token, view);
        const uint32_t in = D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE; sl::Resource depth(sl::ResourceType::eTex2d, t.depth, nullptr, nullptr, in), motion(sl::ResourceType::eTex2d, t.motion, nullptr, nullptr, in), hud(sl::ResourceType::eTex2d, bare, nullptr, nullptr, in); sl::Extent part{ 0, 0, (uint32_t)t.w, (uint32_t)t.h };
        sl::ResourceTag tags[3] = { sl::ResourceTag(&depth, sl::kBufferTypeDepth, sl::ResourceLifecycle::eValidUntilPresent, &part), sl::ResourceTag(&motion, sl::kBufferTypeMotionVectors, sl::ResourceLifecycle::eValidUntilPresent, &part), sl::ResourceTag(bare ? &hud : nullptr, sl::kBufferTypeHUDLessColor, sl::ResourceLifecycle::eValidUntilPresent) };
        auto b = p_slSetTagForFrame(*token, view, tags, 3, nullptr); static int said = 0; if (said < 3 || (a != sl::Result::eOk || b != sl::Result::eOk) && said < 30) { said++; Log("picture %u handed to NVIDIA: %d %d, without display=%d, reset=%d", t.id, (int)a, (int)b, bare != nullptr, t.reset); }
    }
}
