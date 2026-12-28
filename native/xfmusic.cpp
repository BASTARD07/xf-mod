// XF own music: turns a music file into plain sound in the background, with what Windows itself can decode (MP3, M4A/AAC, FLAC, WMA, WAV).
#include <windows.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <wrl/client.h>
#include <atomic>
#include <cmath>
#include <map>
#include <memory>
#include <mutex>
#include <new>
#include <string>
#include <thread>
#include <vector>
using Microsoft::WRL::ComPtr;

struct MusicInfo { int state, channels, rate, frames; float loud, peak; };   // state: 0 working, 1 ready, -1 cannot be read, -2 too long
struct Job
{
    std::wstring path; int maxSeconds = 0; std::atomic<bool> stop{ false }; std::atomic<int> state{ 0 }; int channels = 0, rate = 0; std::vector<short> pcm; double sum = 0; float peak = 0;
};
static std::mutex& lock_ = *new std::mutex; static auto& jobs = *new std::map<int, std::shared_ptr<Job>>;   // never destroyed: a song may still be read while the game closes
static int nextId = 1;

static int Decode(Job& j)
{
    ComPtr<IMFSourceReader> reader; if (FAILED(MFCreateSourceReaderFromURL(j.path.c_str(), nullptr, &reader))) return -1;
    const DWORD audio = (DWORD)MF_SOURCE_READER_FIRST_AUDIO_STREAM; reader->SetStreamSelection((DWORD)MF_SOURCE_READER_ALL_STREAMS, FALSE); if (FAILED(reader->SetStreamSelection(audio, TRUE))) return -1;   // a cover picture is a stream too
    ComPtr<IMFMediaType> want; if (FAILED(MFCreateMediaType(&want))) return -1; want->SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Audio); want->SetGUID(MF_MT_SUBTYPE, MFAudioFormat_Float);
    if (FAILED(reader->SetCurrentMediaType(audio, nullptr, want.Get()))) return -1;
    auto readType = [&]() -> bool { ComPtr<IMFMediaType> t; if (FAILED(reader->GetCurrentMediaType(audio, &t))) return false; UINT32 c = 0, r = 0; t->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS, &c); t->GetUINT32(MF_MT_AUDIO_SAMPLES_PER_SECOND, &r); if (c < 1 || c > 16 || r < 4000 || r > 384000) return false; if (j.rate && ((int)r != j.rate || (int)(c > 2 ? 2 : c) != j.channels)) return false; j.rate = (int)r; j.channels = c > 2 ? 2 : (int)c; return true; };
    if (!readType()) return -1; UINT32 in = 0; { ComPtr<IMFMediaType> t; reader->GetCurrentMediaType(audio, &t); t->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS, &in); }
    PROPVARIANT len; PropVariantInit(&len); if (SUCCEEDED(reader->GetPresentationAttribute((DWORD)MF_SOURCE_READER_MEDIASOURCE, MF_PD_DURATION, &len)) && len.vt == VT_UI8) { double s = len.uhVal.QuadPart / 1e7; if (s > j.maxSeconds) return -2; j.pcm.reserve((size_t)((s + 1) * j.rate) * j.channels); } PropVariantClear(&len);
    const size_t most = (size_t)j.maxSeconds * j.rate * j.channels;
    while (!j.stop)
    {
        DWORD flags = 0; ComPtr<IMFSample> sample; if (FAILED(reader->ReadSample(audio, 0, nullptr, &flags, nullptr, &sample))) return j.pcm.empty() ? -1 : 1;   // a damaged end still leaves the rest
        if (flags & MF_SOURCE_READERF_ERROR) return j.pcm.empty() ? -1 : 1; if (flags & MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED) { if (!readType()) return j.pcm.empty() ? -1 : 1; ComPtr<IMFMediaType> t; reader->GetCurrentMediaType(audio, &t); t->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS, &in); }
        if (sample)
        {
            ComPtr<IMFMediaBuffer> b; BYTE* p = nullptr; DWORD n = 0; if (FAILED(sample->ConvertToContiguousBuffer(&b)) || FAILED(b->Lock(&p, nullptr, &n))) return -1; const float* f = (const float*)p; size_t frames = n / sizeof(float) / in;
            for (size_t i = 0; i < frames; i++) for (int c = 0; c < j.channels; c++) { float v = f[i * in + c]; if (!(v > -8.f && v < 8.f)) v = 0; v = v > 1 ? 1 : v < -1 ? -1 : v; float a = fabsf(v); if (a > j.peak) j.peak = a; j.sum += (double)v * v; j.pcm.push_back((short)lrintf(v * 32767.f)); }
            b->Unlock(); if (j.pcm.size() > most) return -2;
        }
        if (flags & MF_SOURCE_READERF_ENDOFSTREAM) break;
    }
    return j.pcm.empty() ? -1 : 1;
}
static void Work(std::shared_ptr<Job> j)
{
    int r = -1; HRESULT com = CoInitializeEx(nullptr, COINIT_MULTITHREADED); if (SUCCEEDED(MFStartup(MF_VERSION, MFSTARTUP_LITE))) { try { r = Decode(*j); } catch (const std::bad_alloc&) { r = -2; } catch (...) { r = -1; } MFShutdown(); } if (SUCCEEDED(com)) CoUninitialize();
    if (r != 1) { j->pcm.clear(); j->pcm.shrink_to_fit(); } j->state = r;
}
static std::shared_ptr<Job> Find(int id) { std::lock_guard<std::mutex> g(lock_); auto i = jobs.find(id); return i == jobs.end() ? nullptr : i->second; }

extern "C"
{
    __declspec(dllexport) int XF_MusicOpen(const wchar_t* path, int maxSeconds)
    {
        try { auto j = std::make_shared<Job>(); j->path = path; j->maxSeconds = maxSeconds; int id; { std::lock_guard<std::mutex> g(lock_); id = nextId++; jobs[id] = j; } std::thread t(Work, j); SetThreadPriority(t.native_handle(), THREAD_PRIORITY_BELOW_NORMAL); t.detach(); return id; } catch (...) { return 0; }
    }
    __declspec(dllexport) void XF_MusicState(int id, MusicInfo* out)
    {
        *out = {}; auto j = Find(id); if (!j) { out->state = -1; return; } out->state = j->state; if (out->state != 1) return; out->channels = j->channels; out->rate = j->rate; out->frames = (int)(j->pcm.size() / j->channels); out->loud = (float)(10 * log10(j->sum / j->pcm.size() + 1e-12)); out->peak = j->peak;
    }
    __declspec(dllexport) int XF_MusicRead(int id, int frame, int frames, float* to)
    {
        auto j = Find(id); if (!j || j->state != 1 || frame < 0 || frames < 0) return 0; size_t at = (size_t)frame * j->channels, n = (size_t)frames * j->channels, have = j->pcm.size(); size_t k = 0; for (; k < n && at + k < have; k++) to[k] = j->pcm[at + k] / 32768.f; for (size_t z = k; z < n; z++) to[z] = 0; return (int)(k / j->channels);
    }
    __declspec(dllexport) void XF_MusicClose(int id) { std::lock_guard<std::mutex> g(lock_); auto i = jobs.find(id); if (i != jobs.end()) { i->second->stop = true; jobs.erase(i); } }
}
BOOL APIENTRY DllMain(HMODULE, DWORD, LPVOID) { return TRUE; }
