using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for LapTimes.cs. Not part of the download.
public partial class XFPerfFix
{
    // Several sections: mark two, go from one to the other, find them again after loading the track anew.
    // What the outside reviews found: a section left over from another track, and what a section keeps on the disk.
    IEnumerator LeftoverTest()
    {
        string a = tracks.First(q => q.EndsWith("Beach")), b = tracks.First(q => q != a && !File.Exists(SecFile(q))), file = SecFile(a), car0 = PracticeCar.Value; int racers = PracticeRacers.Value; bool had = File.Exists(file); if (had) { File.Copy(file, file + ".mine", true); File.Delete(file); } PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; secTrack = null;
        yield return TravelNow(a, null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(3f); var c = MyCar.Car; c.CurrentO2 = 4.25f; c.Hull = 0.62f; c.FuelAmmount = 0.8f; c.OverBoosting = 0.3f; MarkSection(); float o2 = partStart.o2; yield return new WaitForSecondsRealtime(1.3f); MarkSection(); yield return null;
        LoadSecs(a); c.CurrentO2 = 1; c.Hull = 1; c.FuelAmmount = 1; c.OverBoosting = 2; BackToStart(); W("  LEFT from the disk: O2 " + c.CurrentO2.ToString("F2") + " of " + o2.ToString("F2") + ", hull " + c.Hull.ToString("F2") + ", fuel " + c.FuelAmmount.ToString("F2") + ", built-up boost " + c.OverBoosting.ToString("F2") + ", numbers in the file " + File.ReadAllLines(file)[0].Split(' ').Length);
        var old = string.Join(" ", File.ReadAllLines(file)[0].Split(' ').Take(25).ToArray()); File.WriteAllText(file, old); LoadSecs(a); c.CurrentO2 = 3; BackToStart(); W("  LEFT a file of an older version still works=" + (secs.Count == 1) + ", O2 stays " + c.CurrentO2.ToString("F2")); partDone = false; bool here = part == Part.Closed;
        practice = false; bool inRace = SectionCatches(MyCar); practice = true; yield return TravelNow(b, null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; yield return null; yield return null; var p = MyCar.Car.rigid.position; BackToStart(); W("  LEFT on another track: section there before=" + here + ", caught in a normal race=" + inRace + ", now " + part + ", moved " + (MyCar.Car.rigid.position - p).magnitude.ToString("F0") + " m, catches=" + SectionCatches(MyCar));
        double n0 = NetNow; clockOff = 5; double n1 = NetNow; clockOff = 0; W("  LEFT the room's clock follows its offset=" + (Math.Abs(n1 - n0 - 5) < 0.1) + ", saving held back=" + SavesHeld); autopilot = false; secTrack = null; secs.Clear(); if (File.Exists(file)) File.Delete(file); if (had) { File.Move(file + ".mine", file); } PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator SecsTest()
    {
        int racers = PracticeRacers.Value; string car0 = PracticeCar.Value, scene = tracks.First(q => q.EndsWith("Beach")), file = SecFile(scene); PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; if (File.Exists(file)) { File.Copy(file, file + ".mine", true); File.Delete(file); } secTrack = null; yield return TravelNow(scene, null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(3f);
        var starts = new List<Vector3>(); for (int k = 0; k < 2; k++) { MarkSection(); starts.Add(partStart.pos); yield return new WaitForSecondsRealtime(1.3f); MarkSection(); yield return new WaitForSecondsRealtime(0.8f); } Func<int, string> off = i => (MyCar.Car.rigid.position - starts[i]).magnitude.ToString("F1") + " m"; W("  SECS marked " + secs.Count + ", in use " + (secAt + 1) + ", file=" + File.Exists(file)); float worst = 0; NextSection(-1); string o0 = off(0); bool ran = Time.timeScale == 1; for (int i = 0; i < 12; i++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime * 1000f); } float v = MyCar.Car.rigid.linearVelocity.magnitude; ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "secs.png")); yield return new WaitForSecondsRealtime(0.4f); NextSection(1); string o1 = off(1); yield return new WaitForSecondsRealtime(0.4f); BackToStart(); string o2 = off(1); W("  SECS previous: off " + o0 + ", time runs at once=" + ran + ", speed " + v.ToString("F0") + ", worst picture " + worst.ToString("F0") + " ms | next: off " + o1 + " | back to its start: off " + o2 + " | " + SecNumber);
        yield return TravelNow("MENU - MAIN MENU", null); secTrack = null; yield return TravelNow(scene, null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; yield return new WaitForSecondsRealtime(1f); int found = secs.Count; bool quiet = !secSeen; NextSection(1); string o3 = off(0); yield return new WaitForSecondsRealtime(0.5f); float v3 = MyCar.Car.rigid.linearVelocity.magnitude; ForgetSection(true); int left = secs.Count; ForgetSection(true); W("  SECS after loading again: found " + found + ", out of the way until used=" + quiet + ", next: off " + o3 + ", speed " + v3.ToString("F0") + " | forgotten one: " + left + " left, then " + secs.Count + ", file gone=" + !File.Exists(file)); if (File.Exists(file + ".mine")) File.Move(file + ".mine", file); secTrack = null; autopilot = false; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
