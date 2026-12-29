using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.LowLevel;

// Less delay between pressing a button and seeing it: a later start of each frame on any graphics card, NVIDIA Reflex where available.
public partial class XFPerfFix
{
    // How long this thread has really worked, in milliseconds.
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern IntPtr GetCurrentThread(); [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool QueryThreadCycleTime(IntPtr thread, out ulong ticks); static double ticksPerMs;
    static bool noBusy;   // some systems, such as Proton on Linux, do not count this
    static double Busy() { ulong t; if (noBusy) return 0; if (!QueryThreadCycleTime(GetCurrentThread(), out t)) { noBusy = true; return 0; } if (ticksPerMs <= 0) { ulong a, b; var w = System.Diagnostics.Stopwatch.StartNew(); QueryThreadCycleTime(GetCurrentThread(), out a); while (w.Elapsed.TotalMilliseconds < 20) { } double ms = w.Elapsed.TotalMilliseconds; QueryThreadCycleTime(GetCurrentThread(), out b); if (b <= a) { noBusy = true; return 0; } ticksPerMs = (b - a) / ms; QueryThreadCycleTime(GetCurrentThread(), out t); } return t / ticksPerMs; }
    internal static ConfigEntry<int> LatencyMode;   // 0 off, 1 short queue, 2 Reflex, 3 Reflex + Boost
    [DllImport("xflatency")] static extern int XF_LatencyStart(IntPtr anyTexture);
    [DllImport("xflatency")] static extern int XF_LatencyMode(int on, int boost, int minIntervalUs);
    [DllImport("xflatency")] static extern void XF_LatencySleep();
    [DllImport("xflatency")] static extern void XF_LatencyMark(int frame, int type);
    [DllImport("xflatency")] static extern IntPtr XF_LatencyBeginEvent();
    [DllImport("xflatency")] static extern IntPtr XF_LatencyEndEvent();
    [DllImport("xflatency")] static extern float XF_LatencyRead(out float queueMs, out int lastError);

    static bool fgPaced; static int reflexState; static int gameQueue = -1, modeSet = -1, latencyFrame; static IntPtr beginEvent, endEvent;
    static float latencyMs = -1, queueMs = -1; static int latencyError;
    static readonly string[] latencyNames = { "OFF", "ON", "REFLEX", "REFLEX + BOOST" };
    static int LatencyNow { get { return !On ? 0 : LatencyMode.Value >= 2 && reflexState < 0 ? 1 : LatencyMode.Value; } }

    static void SetupLatency(ConfigFile cfg)
    {
        LatencyMode = cfg.Bind("Look", "LowLatency", 0, new ConfigDescription("0 off, 1 any graphics card, 2 NVIDIA Reflex, 3 Reflex with Boost.", new AcceptableValueRange<int>(0, 3)));
        string[] notes = { "Off, as in the original.", "Works on every card. Helps most when the graphics card is the limit.", "NVIDIA only. Best when the graphics card is at its limit.", "Like REFLEX, but keeps the card at high speed. Uses more power." };
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Low latency", count = 4, at = () => LatencyMode.Value, lowestName = "OFF", wholeNote = true, tag = "NEW", origin = "Added by this mod.", defaultName = () => "OFF",
            help = "Reduces input lag. Costs almost no FPS.", value = () => latencyNames[LatencyMode.Value],
            note = () => (LatencyMode.Value >= 2 && reflexState < 0 ? "Reflex isn't available here. Using ON instead." : notes[LatencyMode.Value]) + (latencyMs > 0 ? "  Delay now: " + latencyMs.ToString("F1") + " ms." : ""),
            change = d => { StartCost(); LatencyMode.Value = Mathf.Clamp(LatencyMode.Value + d, 0, 3); }, reset = () => LatencyMode.Value = 0 });
        // Reflex must hold the frame back before the game reads any input, so hook the very start of Unity's frame.
        var loop = PlayerLoop.GetCurrentPlayerLoop();
        for (int i = 0; i < loop.subSystemList.Length; i++)
            if (loop.subSystemList[i].type == typeof(UnityEngine.PlayerLoop.Initialization))
            { loop.subSystemList[i].subSystemList = new[] { new PlayerLoopSystem { type = typeof(XFPerfFix), updateDelegate = FrameStart } }.Concat(loop.subSystemList[i].subSystemList ?? new PlayerLoopSystem[0]).ToArray(); PlayerLoop.SetPlayerLoop(loop); break; }
        I.StartCoroutine(FrameEnd());
    }
    static bool Measuring { get { return LatencyMode.Value > 0 || PerfLevel.Value >= 2 || menuOpen; } }
    static void FrameStart()
    {
        try
        {
            if (LatencyMode == null || PerfLevel == null) return; if (Dx12 && FrameGen != null) FgFrameStart();
            if (reflexState == 0 && Measuring && Time.frameCount > 30)
            {
                reflexState = -1; string dll = Path.Combine(Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location), "xflatency.dll");
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 && File.Exists(dll) && LoadLibraryW(dll) != IntPtr.Zero) { reflexState = XF_LatencyStart(Texture2D.whiteTexture.GetNativeTexturePtr()); beginEvent = XF_LatencyBeginEvent(); endEvent = XF_LatencyEndEvent(); if (reflexState == 1) modeSet = -1; }
                I.W("REFLEX state " + reflexState);
            }
            int want = LatencyNow; bool made = Dx12 && FrameGen != null && FrameGen.Value > 0; if (made != fgPaced) { fgPaced = made; modeSet = -1; }   // made pictures bring their own pacing: the two must not wait on top of each other
            if (want != modeSet)
            {
                modeSet = want; if (gameQueue < 0) gameQueue = QualitySettings.maxQueuedFrames;
                QualitySettings.maxQueuedFrames = want == 1 && (oldQueue || Dx12 && FrameGen != null && FrameGen.Value > 0) ? 1 : gameQueue; paceMs = paceWait = paceGpu = 0; paceAt = 0;   // Reflex keeps the queue short by itself, and faster
                if (reflexState == 1) latencyError = XF_LatencyMode(want >= 2 ? 1 : 0, want == 3 ? 1 : 0, 0);
            }
            if (want == 1 && QualitySettings.maxQueuedFrames != 1 && !(Dx12 && FrameGen != null && FrameGen.Value > 0 && FgReady)) Pace();   // whoever makes the extra pictures already does the waiting, also while there are none
            if (reflexState != 1 || !Measuring) return;
            if (want >= 2) XF_LatencySleep();
            latencyFrame++; XF_LatencyMark(latencyFrame, 0); XF_LatencyMark(latencyFrame, 6);   // the frame starts and reads input
            GL.IssuePluginEvent(beginEvent, latencyFrame);
        }
        catch (Exception e) { reflexState = -1; I.Logger.LogError("Low latency: " + e.Message); }
    }
    // ON: a queue of one picture makes the processor stand still while the graphics card draws, so both work one after the other: that cost 4 of 10 FPS, and the picture came later, not sooner.
    // Instead every frame starts a little later, by most of the time the processor would only have waited anyway. Input is read after that, so it is fresher, and nobody stands still.
    static bool oldQueue; static float paceMs, paceWait, paceGpu; static double paceAt; static readonly FrameTiming[] paceFt = new FrameTiming[1]; static IntPtr paceTimer;
    [DllImport("kernel32")] static extern IntPtr CreateWaitableTimerExW(IntPtr sec, IntPtr name, uint flags, uint access); [DllImport("kernel32")] static extern bool SetWaitableTimer(IntPtr t, ref long due, int period, IntPtr done, IntPtr arg, bool resume); [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    const float PaceSpare = 1.5f;   // ms of waiting that are normal and cannot be saved
    static void Pace()
    {
        // Unity does not say how long the processor waited (always 0 in DirectX 11), so: the length of the last frame minus the time the main thread really worked.
        double at = Busy(); float work = (float)(at - paceAt), frame = Time.unscaledDeltaTime * 1000f; bool first = paceAt == 0; paceAt = at; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, paceFt) == 0 || first || travelling || frame > 60 || work <= 0) { paceMs = paceWait = 0; return; }
        float g = (float)paceFt[0].gpuFrameTime; paceGpu = paceGpu <= 0 ? g : Mathf.Lerp(paceGpu, g, 0.1f); paceWait = paceWait <= 0 ? frame - work : Mathf.Lerp(paceWait, frame - work, 0.1f);
        float want = Mathf.Min(0.8f * (paceWait - PaceSpare), paceGpu - work - 0.5f); paceMs = Mathf.Clamp(want < paceMs ? want : Mathf.Lerp(paceMs, want, 0.1f), 0f, 20f); if (paceMs < 0.3f) return;   // never so late that the graphics card runs out of work: it is still busy with the last picture then
        if (paceTimer == IntPtr.Zero) { paceTimer = CreateWaitableTimerExW(IntPtr.Zero, IntPtr.Zero, 2, 0x1F0003); if (paceTimer == IntPtr.Zero) paceTimer = new IntPtr(-1); } if (paceTimer == new IntPtr(-1)) return;   // 2: the exact kind, Windows 10 and later
        long due = -(long)(paceMs * 10000); if (SetWaitableTimer(paceTimer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) WaitForSingleObject(paceTimer, 40);
    }
    static IEnumerator FrameEnd()
    {
        var wait = new WaitForEndOfFrame(); float next = 0;
        while (true)
        {
            yield return wait; if (Dx12 && FrameGen != null) FgFrameEnd(); if (reflexState != 1 || !Measuring || latencyFrame == 0) continue;
            XF_LatencyMark(latencyFrame, 1); GL.IssuePluginEvent(endEvent, latencyFrame);
            if (Time.unscaledTime > next) { next = Time.unscaledTime + 0.5f; int err; latencyMs = XF_LatencyRead(out queueMs, out err); if (err != 0) latencyError = err; }
        }
    }
}
