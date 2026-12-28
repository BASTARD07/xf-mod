using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Which regular hiccups there are while driving, and what happens in the same moment.
public partial class XFPerfFix
{
    IEnumerator StutterMeasure(string track, string kinds, float seconds)
    {
        LoadPlanets(false); yield return NetWait(10, () => tracks.Count > 0); bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; int racers = PracticeRacers.Value, mode0 = RivalMode.Value, perf0 = PerfLevel.Value; W("  STUTTER memory cleaned in small steps=" + UnityEngine.Scripting.GarbageCollector.isIncremental + ", " + UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds / 1e6 + " ms each");
        foreach (char kind in kinds)
        {
            PracticeRacers.Value = kind == 'n' || kind == 'v' ? 0 : 12; RivalMode.Value = kind == 'o' ? 0 : 1; if (kind == 'd' || kind == 'v') PerfLevel.Value = 0; UnityEngine.Random.InitState(7); yield return TravelNow(tracks.First(q => q.EndsWith(track, StringComparison.OrdinalIgnoreCase)), null); yield return NetWait(20, () => RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started && MyCar != null); autopilot = true; yield return new WaitForSecondsRealtime(4f); if (kind == '3') Time.timeScale = 3f; ulong slice0 = UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds; if (kind >= '5' && kind <= '8') UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = kind == '5' ? 1500000UL : kind == '6' ? 1000000UL : kind == '7' ? 500000UL : 250000UL;
            Array.Clear(memBy, 0, memBy.Length); memWatch = kind == 'w' || kind == 'v'; long all0 = Mem; if (kind == 'm') enabled = false; var dt = new List<float>(20000); var gcs = new List<int>(20000); var steps = new List<int>(20000); var heap = new List<long>(20000); float t0 = Time.unscaledTime; int g0 = GC.CollectionCount(0), f0 = fixedSteps; while (Time.unscaledTime - t0 < seconds) { yield return null; int g = GC.CollectionCount(0); dt.Add(Time.unscaledDeltaTime * 1000f); gcs.Add(g - g0); steps.Add(fixedSteps - f0); heap.Add(GC.GetTotalMemory(false)); g0 = g; f0 = fixedSteps; }
            long all1 = Mem; bool told = memWatch; memWatch = false; enabled = true; Time.timeScale = 1f; autopilot = false; var order = dt.OrderBy(q => q).ToList(); float mid = order[order.Count / 2]; var at = new List<float>(); var big = new List<int>(); float now = 0, lastAt = -1; for (int i = 0; i < dt.Count; i++) { now += dt[i]; if (dt[i] > mid * 1.7f && dt[i] > mid + 3f) { big.Add(i); if (now - lastAt > 100f) at.Add(now); lastAt = now; } }
            var gaps = at.Skip(1).Zip(at, (a, b) => a - b).OrderBy(q => q).ToList(); long made = 0; for (int i = 1; i < heap.Count; i++) if (heap[i] > heap[i - 1]) made += heap[i] - heap[i - 1]; int near = big.Count(i => Enumerable.Range(Mathf.Max(0, i - 1), 3).Any(k => k < gcs.Count && gcs[k] > 0));
            W("  STUTTER " + track + " " + (kind == '1' ? "12 racers" : kind == 'o' ? "12 racers, driving as in the game" : kind == 'n' || kind == 'v' ? "alone" : kind == 'm' ? "12 racers, the mod's own work paused" : kind == 'w' ? "12 racers, watched" : kind == 'd' ? "12 racers, numbers off" : kind >= '5' && kind <= '8' ? "12 racers, cleaning in steps of " + (kind == '5' ? "1.5" : kind == '6' ? "1" : kind == '7' ? "0.5" : "0.25") + " ms" : "12 racers, triple speed") + ": usual " + mid.ToString("F2") + " ms, spikes " + at.Count + " in " + seconds.ToString("F0") + " s, worst " + order.Last().ToString("F1") + ", next " + string.Join("/", order.Skip(Mathf.Max(0, order.Count - 6)).Take(5).Reverse().Select(q => q.ToString("F0")).ToArray()) + ", between two " + (gaps.Count == 0 ? "-" : (gaps[gaps.Count / 2] / 1000f).ToString("F2") + " s (" + (gaps[gaps.Count / 4] / 1000f).ToString("F2") + " to " + (gaps[gaps.Count * 3 / 4] / 1000f).ToString("F2") + ")") + ", memory cleaned " + gcs.Sum() + " times, spikes beside a cleaning " + near + " of " + big.Count + ", new memory " + (made / 1048576f / seconds).ToString("F1") + " MB a second, physics steps in a spike " + (big.Count == 0 ? 0 : big.Average(i => steps[i])).ToString("F1") + " usual " + steps.Average().ToString("F1"));
            if (told) W("  STUTTER memory by part, bytes in a frame: whole game " + (made / dt.Count) + ", " + string.Join(", ", Enumerable.Range(0, memBy.Length).Where(q => memBy[q] > 0).Select(q => (q == 24 ? "all of Update" : q == 20 ? "drawing, layout" : q == 21 ? "drawing, picture" : q == 22 ? "drawing, keys" : "part " + q) + " " + memBy[q] / dt.Count).ToArray()));
            UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = slice0; PerfLevel.Value = perf0; yield return null;
        }
        PracticeRacers.Value = racers; RivalMode.Value = mode0; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
