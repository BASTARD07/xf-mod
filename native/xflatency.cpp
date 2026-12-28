// XF low latency plug-in: NVIDIA Reflex through NVAPI (Direct3D 11). Does nothing on other graphics cards.
#include <d3d11.h>
#include <wrl/client.h>
#include <atomic>
#include "nvapi.h"
using Microsoft::WRL::ComPtr;
static ComPtr<ID3D11Device>& g_device = *new ComPtr<ID3D11Device>; static int g_state = 0;   // 0 not started, 1 ready, -1 not available
static std::atomic<int> g_error{ 0 };

static void Mark(NvU64 frame, NV_LATENCY_MARKER_TYPE type) {
    if (g_state != 1) return; NV_LATENCY_MARKER_PARAMS m{}; m.version = NV_LATENCY_MARKER_PARAMS_VER; m.frameID = frame; m.markerType = type; NvAPI_D3D_SetLatencyMarker(g_device.Get(), &m);
}
// Render thread: the first work of a frame comes right after the previous picture was handed over, the last work right before this one is.
static void __stdcall FrameBegins(int frame) { if (frame > 0) Mark(frame - 1, PRESENT_END); Mark(frame, RENDERSUBMIT_START); }
static void __stdcall FrameEnds(int frame) { Mark(frame, RENDERSUBMIT_END); Mark(frame, PRESENT_START); }

extern "C" {
__declspec(dllexport) int XF_LatencyStart(void* anyTexture) {
    if (g_state) return g_state; g_state = -1; ComPtr<IUnknown> t = static_cast<IUnknown*>(anyTexture); ComPtr<ID3D11Resource> r;
    if (!t || FAILED(t.As(&r))) return -1; r->GetDevice(&g_device);
    if (NvAPI_Initialize() != NVAPI_OK) return -1;
    NV_GET_SLEEP_STATUS_PARAMS s{}; s.version = NV_GET_SLEEP_STATUS_PARAMS_VER; auto e = NvAPI_D3D_GetSleepStatus(g_device.Get(), &s); g_error = e; if (e != NVAPI_OK) return -1;
    return g_state = 1;
}
__declspec(dllexport) int XF_LatencyMode(int on, int boost, int minIntervalUs) {
    if (g_state != 1) return -1; NV_SET_SLEEP_MODE_PARAMS p{}; p.version = NV_SET_SLEEP_MODE_PARAMS_VER; p.bLowLatencyMode = on != 0; p.bLowLatencyBoost = boost != 0; p.minimumIntervalUs = (NvU32)minIntervalUs; p.bUseMarkersToOptimize = 0;
    auto e = NvAPI_D3D_SetSleepMode(g_device.Get(), &p); g_error = e; return e;
}
__declspec(dllexport) void XF_LatencySleep() { if (g_state == 1) NvAPI_D3D_Sleep(g_device.Get()); }
__declspec(dllexport) void XF_LatencyMark(int frame, int type) { Mark(frame, (NV_LATENCY_MARKER_TYPE)type); }
__declspec(dllexport) void* XF_LatencyBeginEvent() { return reinterpret_cast<void*>(&FrameBegins); }
__declspec(dllexport) void* XF_LatencyEndEvent() { return reinterpret_cast<void*>(&FrameEnds); }
// Average time from the start of a frame (when input is read) until the graphics card has finished it, in milliseconds. -1 when unknown.
__declspec(dllexport) float XF_LatencyRead(float* queueMs, int* lastError) {
    *queueMs = -1; *lastError = g_error; if (g_state != 1) return -1;
    static NV_LATENCY_RESULT_PARAMS r; r = {}; r.version = NV_LATENCY_RESULT_PARAMS_VER; auto e = NvAPI_D3D_GetLatency(g_device.Get(), &r); if (e != NVAPI_OK) { *lastError = e; return -1; }
    double sum = 0, wait = 0; int n = 0;
    for (auto& f : r.frameReport) { if (!f.frameID || !f.simStartTime || f.gpuRenderEndTime <= f.simStartTime) continue; double ms = double(f.gpuRenderEndTime - f.simStartTime) / 1000.0; if (ms > 500) continue; sum += ms; if (f.osRenderQueueEndTime > f.osRenderQueueStartTime) wait += double(f.osRenderQueueEndTime - f.osRenderQueueStartTime) / 1000.0; n++; }
    if (n < 5) return -1; *queueMs = float(wait / n); return float(sum / n);
}
}
