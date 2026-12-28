using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for CarSwap.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator SwapTest()
    {
        string keep = PracticeCar.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 3; PracticeCar.Value = "0,0"; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; testThrottle = true;
        while (Time.unscaledTime - t0 < 20f && (CarCamera.MainCamera == null || CarCamera.MainCamera.Car == null || CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude < 20f)) yield return null;
        foreach (var k in new[] { "2,0", "0,5" })
        {
            var a = CarCamera.MainCamera.Car; var p = a.rigid.position; float v = a.rigid.linearVelocity.magnitude; int lap = RaceManager.CurrentRaceManager.Player1.Race_Lap; PracticeCar.Value = k; yield return SwapCar(); var m = RaceManager.CurrentRaceManager; yield return null;
            var c = CarCamera.MainCamera.Car; W("  SWAP to " + k + ": driving " + (c == null ? "nothing" : c.name) + ", moved " + (c == null ? -1 : (c.rigid.position - p).magnitude).ToString("F1") + ", speed " + v.ToString("F0") + " -> " + (c == null ? 0 : c.rigid.linearVelocity.magnitude).ToString("F0") + ", lap " + lap + " -> " + m.Player1.Race_Lap + ", cars=" + m.CurrentCars.Count + " camera follows it=" + (c != null && c.gameObject == m.PlayerCar1.gameObject) + " speed display=" + (FindAnyObjectByType<CarUI>() != null && FindAnyObjectByType<CarUI>().Car == c) + " scenes=" + SceneManager.sceneCount);
            yield return new WaitForSecondsRealtime(1.2f); W("  SWAP after 1.2 s: speed=" + (CarCamera.MainCamera.Car == null ? 0 : CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude).ToString("F0")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "swap_" + k.Replace(",", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        testThrottle = false; PracticeCar.Value = keep; PracticeRacers.Value = racers; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
