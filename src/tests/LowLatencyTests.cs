using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.LowLevel;

// Tests for LowLatency.cs. Not part of the download.
public partial class XFPerfFix
{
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
