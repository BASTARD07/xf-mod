// XF system readings: processor, memory and graphics card, for any brand, using only what Windows offers normal programs.
#include <windows.h>
#include <d3d11.h>
#include <dxgi1_4.h>
#include <pdh.h>
#include <pdhmsg.h>
#include <psapi.h>
#include <wrl/client.h>
#include <atomic>
#include <cstdio>
#include <mutex>
#include <string>
#include <thread>
#include <map>
#include <vector>
using Microsoft::WRL::ComPtr;

struct Stats { float cpu, cpuGame, gpu, gpuTemp, gpuPower, vramUsed, vramTotal, vramGame, ramUsed, ramTotal, ramGame, ready; };   // must match SystemStats in PerfDisplay.cs; -1 = unknown

// From the Windows driver kit: the same source Task Manager reads the temperature from.
typedef UINT KmtHandle;
struct OpenFromLuid { LUID luid; KmtHandle adapter; };
struct QueryInfo { KmtHandle adapter; int type; void* data; UINT size; };
struct CloseIt { KmtHandle adapter; };
struct PerfData { ULONG index; ULONGLONG memFreq, maxMemFreq, maxMemFreqOC, memBandwidth, pcieBandwidth; ULONG fanRpm, power, temperature; UCHAR powerState; };

static std::mutex g_lock; static Stats g_stats{}; static std::atomic<bool> g_run{ false };
// Never destroyed: when the game closes with the readings still on, Windows has already ended the thread, and tidying it up then would crash.
static std::thread& g_thread = *new std::thread; static ComPtr<IDXGIAdapter3>& g_adapter = *new ComPtr<IDXGIAdapter3>; static HANDLE g_wake = CreateEventW(nullptr, FALSE, FALSE, nullptr); static LUID g_luid{};

static ULONGLONG U(FILETIME f) { return (ULONGLONG(f.dwHighDateTime) << 32) | f.dwLowDateTime; }
static float SumCounter(PDH_HCOUNTER c, const std::wstring& luid, bool busiestEngine) {
    DWORD size = 0, count = 0;
    if (PdhGetFormattedCounterArrayW(c, PDH_FMT_DOUBLE, &size, &count, nullptr) != PDH_MORE_DATA) return -1;
    std::vector<BYTE> b(size); auto* it = reinterpret_cast<PDH_FMT_COUNTERVALUE_ITEM_W*>(b.data());
    if (PdhGetFormattedCounterArrayW(c, PDH_FMT_DOUBLE, &size, &count, it) != ERROR_SUCCESS) return -1;
    double sum = 0; std::map<std::wstring, double> engines; bool any = false;
    for (DWORD i = 0; i < count; i++) {
        std::wstring n = it[i].szName; if (n.find(luid) == std::wstring::npos || it[i].FmtValue.CStatus > PDH_CSTATUS_NEW_DATA) continue;
        any = true; sum += it[i].FmtValue.doubleValue; auto e = n.find(L"_eng_"); if (e != std::wstring::npos) engines[n.substr(e)] += it[i].FmtValue.doubleValue;
    }
    if (!any) return -1; if (!busiestEngine) return (float)sum;
    double top = 0; for (auto& e : engines) if (e.second > top) top = e.second; return (float)(top > 100 ? 100 : top);
}
static void Loop() {
    auto gdi = GetModuleHandleW(L"gdi32.dll"); if (!gdi) gdi = LoadLibraryW(L"gdi32.dll");
    auto open = (LONG(WINAPI*)(OpenFromLuid*))GetProcAddress(gdi, "D3DKMTOpenAdapterFromLuid"); auto query = (LONG(WINAPI*)(QueryInfo*))GetProcAddress(gdi, "D3DKMTQueryAdapterInfo"); auto close = (LONG(WINAPI*)(CloseIt*))GetProcAddress(gdi, "D3DKMTCloseAdapter");
    OpenFromLuid a{ g_luid, 0 }; if (open && open(&a) != 0) a.adapter = 0;
    wchar_t tag[64]; swprintf(tag, 64, L"luid_0x%08X_0x%08X", (unsigned)g_luid.HighPart, (unsigned)g_luid.LowPart);
    PDH_HQUERY q{}; PDH_HCOUNTER use{}, mem{}; bool shares = false; if (g_adapter) { DXGI_ADAPTER_DESC d{}; g_adapter->GetDesc(&d); shares = d.DedicatedVideoMemory <= 536870912ull; }   // a chip inside the processor has no memory of its own: what counts there is its part of the normal memory
    if (PdhOpenQueryW(nullptr, 0, &q) == ERROR_SUCCESS) { PdhAddEnglishCounterW(q, L"\\GPU Engine(*)\\Utilization Percentage", 0, &use); PdhAddEnglishCounterW(q, shares ? L"\\GPU Adapter Memory(*)\\Shared Usage" : L"\\GPU Adapter Memory(*)\\Dedicated Usage", 0, &mem); PdhCollectQueryData(q); }
    FILETIME i0, k0, u0, c, e, pk0, pu0; GetSystemTimes(&i0, &k0, &u0); GetProcessTimes(GetCurrentProcess(), &c, &e, &pk0, &pu0);
    const double GB = 1073741824.0;
    while (g_run) {
        WaitForSingleObject(g_wake, 1000); if (!g_run) break;
        Stats s{}; s.gpu = s.gpuTemp = s.gpuPower = s.vramUsed = s.vramTotal = s.vramGame = -1;
        FILETIME i1, k1, u1, pk1, pu1; GetSystemTimes(&i1, &k1, &u1); GetProcessTimes(GetCurrentProcess(), &c, &e, &pk1, &pu1);
        double all = double(U(k1) - U(k0) + U(u1) - U(u0)), idle = double(U(i1) - U(i0)), mine = double(U(pk1) - U(pk0) + U(pu1) - U(pu0));
        if (all > 0) { s.cpu = float(100 * (all - idle) / all); s.cpuGame = float(100 * mine / all); } i0 = i1; k0 = k1; u0 = u1; pk0 = pk1; pu0 = pu1;
        MEMORYSTATUSEX m{ sizeof m }; if (GlobalMemoryStatusEx(&m)) { s.ramTotal = float(m.ullTotalPhys / GB); s.ramUsed = float((m.ullTotalPhys - m.ullAvailPhys) / GB); }
        PROCESS_MEMORY_COUNTERS_EX pm{}; if (GetProcessMemoryInfo(GetCurrentProcess(), (PROCESS_MEMORY_COUNTERS*)&pm, sizeof pm)) s.ramGame = float(pm.WorkingSetSize / GB);
        if (g_adapter) { DXGI_ADAPTER_DESC d{}; g_adapter->GetDesc(&d); s.vramTotal = float((d.DedicatedVideoMemory > 536870912ull ? d.DedicatedVideoMemory : d.SharedSystemMemory) / GB); DXGI_QUERY_VIDEO_MEMORY_INFO v{}; if (SUCCEEDED(g_adapter->QueryVideoMemoryInfo(0, DXGI_MEMORY_SEGMENT_GROUP_LOCAL, &v))) s.vramGame = float(v.CurrentUsage / GB); }
        if (q && PdhCollectQueryData(q) == ERROR_SUCCESS) { s.gpu = SumCounter(use, tag, true); float b = SumCounter(mem, tag, false); s.vramUsed = b < 0 ? -1 : float(b / GB); }
        if (a.adapter && query) { PerfData p{}; QueryInfo i{ a.adapter, 62, &p, sizeof p }; if (query(&i) == 0) { if (p.temperature) s.gpuTemp = p.temperature / 10.f; if (p.power) s.gpuPower = p.power / 10.f; } }
        s.ready = 1; std::lock_guard<std::mutex> l(g_lock); g_stats = s;
    }
    if (q) PdhCloseQuery(q); if (a.adapter && close) { CloseIt x{ a.adapter }; close(&x); }
}
extern "C" {
__declspec(dllexport) int XF_StatsStart(void* anyTexture) {
    if (g_run) return 1; ComPtr<IUnknown> t = static_cast<IUnknown*>(anyTexture); ComPtr<ID3D11Resource> r; ComPtr<IDXGIDevice> x; ComPtr<IDXGIAdapter> ad;
    if (t && SUCCEEDED(t.As(&r))) { ComPtr<ID3D11Device> d; r->GetDevice(&d); if (SUCCEEDED(d.As(&x)) && SUCCEEDED(x->GetAdapter(&ad))) { ad.As(&g_adapter); DXGI_ADAPTER_DESC q{}; ad->GetDesc(&q); g_luid = q.AdapterLuid; } }
    ResetEvent(g_wake); g_run = true; g_thread = std::thread(Loop); return 1;
}
// Without a Direct3D 11 texture (DirectX 12): the card the game says it uses, found by its maker and model.
__declspec(dllexport) int XF_StatsStart12(unsigned vendor, unsigned device) {
    if (g_run) return 1; ComPtr<IDXGIFactory1> f; if (SUCCEEDED(CreateDXGIFactory1(IID_PPV_ARGS(&f)))) { ComPtr<IDXGIAdapter1> a; for (UINT i = 0; f->EnumAdapters1(i, a.ReleaseAndGetAddressOf()) == S_OK; i++) { DXGI_ADAPTER_DESC1 q{}; if (FAILED(a->GetDesc1(&q)) || q.VendorId != vendor || q.DeviceId != device) continue; a.As(&g_adapter); g_luid = q.AdapterLuid; break; } }
    ResetEvent(g_wake); g_run = true; g_thread = std::thread(Loop); return g_adapter ? 1 : 0;
}
__declspec(dllexport) void XF_StatsStop() { if (!g_run) return; g_run = false; SetEvent(g_wake); if (g_thread.joinable()) g_thread.join(); }
__declspec(dllexport) void XF_StatsRead(Stats* out) { std::lock_guard<std::mutex> l(g_lock); *out = g_stats; }
}
