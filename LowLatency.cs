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
        string[] notes = { "Off, as in the original.", "Works on every card. Helps most when the graphics card is the limit.", "NVIDIA only. Best when the graphics card is at its limit.", "Like REFLEX, and keeps the card at high speed. Uses more power." };
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Low latency", count = 4, at = () => LatencyMode.Value, lowestName = "OFF", wholeNote = true, tag = "NEW", origin = "Added by this mod.", defaultName = () => "OFF",
            help = "Makes the game react faster to your buttons. Costs almost no FPS.", value = () => latencyNames[LatencyMode.Value],
            note = () => (LatencyMode.Value >= 2 && reflexState < 0 ? "Reflex is not available here. Using ON instead." : notes[LatencyMode.Value]) + (latencyMs > 0 ? "  Delay now: " + latencyMs.ToString("F1") + " ms." : ""),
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
            if (want == 1 && QualitySettings.maxQueuedFrames != 1 && !(Dx12 && FrameGen != null && FgReady)) Pace();   // whoever makes the extra pictures already does the waiting, also while there are none
            if (reflexState != 1 || !Measuring) return;
            if (want >= 2) XF_LatencySleep();
            latencyFrame++; XF_LatencyMark(latencyFrame, 0); XF_LatencyMark(latencyFrame, 6);   // the frame starts and reads input
            GL.IssuePluginEvent(beginEvent, latencyFrame);
        }
        catch (Exception e) { reflexState = -1; I.Logger.LogError("Low latency: " + e.Message); }
    }
    // ON: a queue of one picture (what this did up to 0.59) makes the processor stand still while the graphics card draws, so both work one after the other: that cost 4 of 10 FPS, and the picture came later, not sooner.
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
    // latetest <other cars>: how long a picture takes from its first moment to being finished, and what each kind of low latency costs. Standing and driving.
    IEnumerator LateTest(string v)
    {
        int cars = v == "" ? 29 : int.Parse(v), racers = PracticeRacers.Value, cap0 = Application.targetFrameRate, perf = PerfLevel.Value, lat = LatencyMode.Value; string car0 = PracticeCar.Value; bool saves = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; PerfLevel.Value = 0; yield return CpuTrack(cars); double hz = FrameTimingManager.GetCpuTimerFrequency(); W("  LATE timer " + hz + ", queue of the game " + QualitySettings.maxQueuedFrames);
        for (int round = 0; round < 1; round++) foreach (int k in new[] { 0, 1, 2 })
        {
            Time.timeScale = round == 0 ? 0 : 1; LatencyMode.Value = k == 0 ? 0 : 1; oldQueue = k == 1; modeSet = -1; for (float w = Time.unscaledTime; Time.unscaledTime - w < 1.5f;) { Application.targetFrameRate = -1; yield return null; }
            var dt = new System.Collections.Generic.List<float>(); var late = new System.Collections.Generic.List<float>(); double wait = 0, g = 0, sleep = 0; int n = 0; double b0 = Busy(); for (float s = Time.unscaledTime; Time.unscaledTime - s < 4f;) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; dt.Add(Time.unscaledDeltaTime * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, paceFt) == 0) continue; var f = paceFt[0]; n++; wait += f.cpuMainThreadPresentWaitTime; g += f.gpuFrameTime; sleep += paceMs; if (f.cpuTimeFrameComplete > f.frameStartTimestamp) late.Add((float)((f.cpuTimeFrameComplete - f.frameStartTimestamp) * 1000.0 / hz)); }
            double busy = (Busy() - b0) / Math.Max(1, dt.Count); dt.Sort(); n = Math.Max(1, n); W("  LATE " + (round == 0 ? "standing" : "driving " + round) + ", " + new[] { "off", "on the old way", "on the new way" }[k] + ": " + (1000f / dt.Average()).ToString("F0") + " FPS, 1% slowest " + dt[(int)(dt.Count * 0.99f)].ToString("F1") + " ms, start to finished " + (late.Count == 0 ? "not known" : MiddleOf(late).ToString("F1") + " ms, from reading the input " + (MiddleOf(late) - sleep / n).ToString("F1")) + ", waits " + (wait / n).ToString("F2") + ", starts later by " + (sleep / n).ToString("F2") + ", processor " + busy.ToString("F2") + ", graphics " + (g / n).ToString("F2"));
        }
        // Off and on in short turns over the same drive, so both see the same places and the same traffic.
        Time.timeScale = 1; oldQueue = false; var mixDt = new[] { new System.Collections.Generic.List<float>(), new System.Collections.Generic.List<float>() }; var mixLate = new[] { new System.Collections.Generic.List<float>(), new System.Collections.Generic.List<float>() };
        for (int turn = 0; turn < 28; turn++) { int k = (turn + turn / 2) % 2; LatencyMode.Value = k; modeSet = -1; for (float w = Time.unscaledTime; Time.unscaledTime - w < 0.4f;) { Application.targetFrameRate = -1; yield return null; } for (float w = Time.unscaledTime; Time.unscaledTime - w < 1f;) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; mixDt[k].Add(Time.unscaledDeltaTime * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, paceFt) > 0 && paceFt[0].cpuTimeFrameComplete > paceFt[0].frameStartTimestamp) mixLate[k].Add((float)((paceFt[0].cpuTimeFrameComplete - paceFt[0].frameStartTimestamp) * 1000.0 / hz) - paceMs); } }
        for (int k = 0; k < 2; k++) { mixDt[k].Sort(); W("  LATE in turns, " + (k == 0 ? "off" : "on") + ": " + (1000f / mixDt[k].Average()).ToString("F1") + " FPS, 1% slowest " + mixDt[k][(int)(mixDt[k].Count * 0.99f)].ToString("F1") + " ms, input to finished " + (mixLate[k].Count == 0 ? "not known" : MiddleOf(mixLate[k]).ToString("F1") + " ms") + ", pictures " + mixDt[k].Count); }
        Time.timeScale = 1; oldQueue = false; autopilot = false; Application.targetFrameRate = cap0; LatencyMode.Value = lat; modeSet = -1; PerfLevel.Value = perf; PracticeRacers.Value = racers; PracticeCar.Value = car0; Config.SaveOnConfigSet = saves; yield return TravelNow("MENU - MAIN MENU", null);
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
    IEnumerator LatencyTest()
    {
        int keep = LatencyMode.Value, up = UpscalerKind.Value, pl = PerfLevel.Value; PerfLevel.Value = 2;
        foreach (int u in new[] { 0, 1 })
            foreach (int m in new[] { 0, 1, 2, 3 })
            {
                UpscalerKind.Value = u; LatencyMode.Value = m; yield return new WaitForSecondsRealtime(2.2f); ResetWindow(); yield return new WaitForSecondsRealtime(1.5f);
                W("  LATENCY dlss=" + u + " " + latencyNames[m] + ": delay=" + latencyMs.ToString("F1") + " ms, queue=" + queueMs.ToString("F1") + " ms, fps=" + (1000f / frames.Average()).ToString("F0") + " state=" + reflexState + " error=" + latencyError + " queued=" + QualitySettings.maxQueuedFrames);
            }
        LatencyMode.Value = keep; UpscalerKind.Value = up; PerfLevel.Value = pl;
    }
}
