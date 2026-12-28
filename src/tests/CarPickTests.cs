using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for CarPick.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator CarTest()
    {
        string keep = PracticeCar.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 0; var open = OpenCars; W("  CARPICK unlocked=" + string.Join(", ", open.Select(x => CarPart(x, 0, 0))) + " | locked=" + string.Join(", ", Enumerable.Range(0, carNames.Length).Where(x => !CarOpen(x)).Select(x => CarPart(x, 0, 0))));
        page = 3; selected = rows.FindIndex(q => q.label == "Pick a track"); OpenMenu(true); OpenGrid(); OpenCarGrid(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "cargrid.png")); yield return new WaitForSecondsRealtime(0.4f);
        carX = carY = 0; var seen = new HashSet<string>(); for (int k = 0; k < open.Count; k++) { for (int j = 0; j < 30; j++) { seen.Add(carX + "," + carY); MoveCar(0, 1); } MoveCar(1, 0); } W("  CARPICK reachable=" + seen.Count + " of " + open.Sum(x => carNames[x].Length)); OpenMenu(false);
        foreach (var t in new[] { "0,0", "0,5", "0,2", open.Last() + ",1", "14,0" })
        {
            PracticeCar.Value = t; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(3.2f); var m = RaceManager.CurrentRaceManager; var c = m.CurrentCars.First(q => q.CarInput != null && !q.CarInput.IsAi); var a = c.Instance.GetComponentInChildren<CarStatsApplier>();
            W("  CARPICK " + t + " (" + PickedCarText + "): driving " + c.Instance.name + ", name=" + c.CarName + ", paint=" + (a == null || a.LiveryMesh.Count == 0 ? "-" : a.LiveryMesh[0].sharedMaterial.name) + ", parts on=" + (a == null ? 0 : a.Parts.Count(q => q.gameObject.activeSelf))); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "car_" + t.Replace(",", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        PracticeCar.Value = keep; PracticeRacers.Value = racers;
    }
}
