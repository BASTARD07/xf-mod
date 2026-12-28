using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Measures "rubber banding": does the game's own clock keep step with real time, and does what is on screen ever move backwards or jump?
public partial class XFPerfFix
{
    // The game's own computer driver takes the wheel, so the car keeps moving along the track.
    static void DriveItself() { var m = RaceManager.CurrentRaceManager; var e = m.CurrentCars.First(q => q.CarInteraction == MyCar); e.CarInput.IsAi = true; if (!e.CarInput.IsInvoking("FakeUpdate")) e.CarInput.InvokeRepeating("FakeUpdate", 0.1f, Mathf.Max(0.02f, e.CarInput.FakeUpdateRepeatRate)); }
    IEnumerator BandTest()
    {
        int v0 = QualitySettings.vSyncCount, c0 = Application.targetFrameRate, racers = PracticeRacers.Value; var m0 = Screen.fullScreenMode; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; W("  BAND screen " + Screen.width + "x" + Screen.height + " at " + Screen.currentResolution.refreshRateRatio.value.ToString("F1") + " Hz, mode=" + m0 + ", physics step=" + Time.fixedDeltaTime);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t1 = Time.unscaledTime; while (Time.unscaledTime - t1 < 10f && MyCar == null) yield return null; DriveItself(); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; testBoost = true; int lit = 0; bool boosted = false; for (float z = Time.unscaledTime; Time.unscaledTime - z < 2f;) { yield return null; boosted |= MyCar.Car.Boosting; lit = Mathf.Max(lit, MyCar.GetComponentsInChildren<ParticleSystem>().Count(q => q.isPlaying && q.particleCount > 0)); } testBoost = false; W("  BAND boosting=" + boosted + ", most effects at once=" + lit + ", speed=" + MyCar.Car.rigid.linearVelocity.magnitude.ToString("F0")); W("  BAND car smoothed between steps=" + MyCar.Car.rigid.interpolation + ", step while driving=" + Time.fixedDeltaTime.ToString("F5"));
        // Everything the players on the forum suspect: V-Sync, exclusive full screen, a graphics card that cannot keep up, an uneven or low frame rate, and a full field of cars.
        int kind0 = UpscalerKind.Value, scale0 = RenderScale.Value, sleepAt = 0;
        foreach (var k in new[] { new { n = "original: V-Sync on", v = 1, cap = 240, ex = false, load = "" }, new { n = "V-Sync off", v = 0, cap = 240, ex = false, load = "" }, new { n = "V-Sync on, exclusive full screen", v = 1, cap = 240, ex = true, load = "" }, new { n = "V-Sync off, exclusive full screen", v = 0, cap = 240, ex = true, load = "" }, new { n = "V-Sync off, 90 limit", v = 0, cap = 90, ex = false, load = "" },
            new { n = "V-Sync on, graphics card overloaded", v = 1, cap = 240, ex = false, load = "gpu" }, new { n = "V-Sync off, graphics card overloaded", v = 0, cap = 240, ex = false, load = "gpu" }, new { n = "V-Sync on, uneven frames", v = 1, cap = 240, ex = false, load = "uneven" }, new { n = "V-Sync off, uneven frames", v = 0, cap = 240, ex = false, load = "uneven" }, new { n = "V-Sync on, 35 FPS", v = 1, cap = 240, ex = false, load = "slow" }, new { n = "V-Sync off, 35 FPS", v = 0, cap = 240, ex = false, load = "slow" },
            new { n = "V-Sync on, 29 other cars", v = 1, cap = 240, ex = false, load = "cars" }, new { n = "V-Sync off, 29 other cars", v = 0, cap = 240, ex = false, load = "cars" } })
        {
            if (k.load == "cars" && PracticeRacers.Value == 0) { PracticeRacers.Value = 29; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 10f && MyCar == null) yield return null; DriveItself(); while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; }
            UpscalerKind.Value = k.load == "gpu" ? 0 : kind0; RenderScale.Value = k.load == "gpu" ? 200 : scale0; Screen.fullScreenMode = k.ex ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow; QualitySettings.vSyncCount = k.v; Application.targetFrameRate = k.cap; yield return new WaitForSecondsRealtime(1.2f); for (float z = Time.unscaledTime; Time.unscaledTime - z < 8f && MyCar.Car.rigid.linearVelocity.magnitude < 15f;) yield return null; var watch = System.Diagnostics.Stopwatch.StartNew(); double last = 0; var off = new List<double>(); var real = new List<double>(); var pace = new List<double>(); double drift = 0, worstDrift = 0; int back = 0, still = 0, moves = 0; Vector3 was = MyCar.Car.transform.position; int steps = fixedSteps;
            yield return null; last = watch.Elapsed.TotalSeconds; double began = last; was = MyCar.Car.transform.position;
            while (watch.Elapsed.TotalSeconds - began < 4)
            {
                if (k.load == "slow") System.Threading.Thread.Sleep(24); else if (k.load == "uneven") System.Threading.Thread.Sleep(sleepAt++ % 25 == 0 ? 60 : sleepAt * 7 % 13);
                yield return null; double now = watch.Elapsed.TotalSeconds, dt = now - last; last = now; real.Add(dt); double d = Time.unscaledDeltaTime - dt; off.Add(Math.Abs(d)); drift += d; worstDrift = Math.Max(worstDrift, Math.Abs(drift)); var at = MyCar.Car.transform.position; var vel = MyCar.Car.rigid.linearVelocity; float along = Vector3.Dot(at - was, vel.normalized); was = at;
                if (vel.magnitude > 10f) { moves++; if (along < -0.02f) back++; else if (along < vel.magnitude * dt * 0.2) still++; pace.Add(along / (vel.magnitude * dt)); }
            }
            off.Sort(); real.Sort(); pace.Sort(); Func<List<double>, double, double> at99 = (l, p) => l.Count == 0 ? 0 : l[(int)((l.Count - 1) * p)];
            W("  BAND " + k.n + " (really " + Screen.fullScreenMode + "): fps=" + (1 / real.Average()).ToString("F0") + ", frame ms middle/99%/worst=" + (at99(real, 0.5) * 1000).ToString("F1") + "/" + (at99(real, 0.99) * 1000).ToString("F1") + "/" + (real.Last() * 1000).ToString("F1") + " | game clock wrong by, middle/99%/worst ms=" + (at99(off, 0.5) * 1000).ToString("F1") + "/" + (at99(off, 0.99) * 1000).ToString("F1") + "/" + (off.Last() * 1000).ToString("F1") + ", furthest from real time=" + (worstDrift * 1000).ToString("F0") + " ms | car: backwards " + back + ", nearly still " + still + " of " + moves + " frames, pace 1%/99%=" + at99(pace, 0.01).ToString("F2") + "/" + at99(pace, 0.99).ToString("F2"));
        }
        UpscalerKind.Value = kind0; RenderScale.Value = scale0; testThrottle = false; Screen.fullScreenMode = m0; QualitySettings.vSyncCount = v0; Application.targetFrameRate = c0; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
