using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for QuietScene.cs. Not part of the download.
public partial class XFPerfFix
{
    // What the player hears and sees of the own car: running sounds and live effects.
    static string CarAlive(out int sounds, out int effects) { sounds = MyCar.GetComponentsInChildren<AudioSource>().Count(q => q.isPlaying && q.volume > 0.01f && !q.mute); effects = MyCar.GetComponentsInChildren<ParticleSystem>().Count(q => q.isPlaying && q.particleCount > 0); return "sounds=" + sounds + " effects=" + effects + " cameras near=" + CarCamera.CurrentlyActiveCameras.Count(q => q != null); }
    IEnumerator AliveTest()
    {
        int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 5; PracticeCar.Value = "0,0"; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && (MyCar == null || !RaceManager.CurrentRaceManager.Started)) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(4f); int s0, e0, s1, e1; string a = CarAlive(out s0, out e0); W("  ALIVE driving: " + a); float loud0 = 0; yield return Loudness(v => loud0 = v);
        foreach (var s in songs.Where(q => q.b == null && q.path == null && q.group == "RACES").GroupBy(q => q.scene).Select(q => q.First()).Where(q => q.scene != SceneManager.GetActiveScene().buildIndex).Take(3)) { PlaySong(s); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(3f); string b = CarAlive(out s1, out e1); W("  ALIVE after changing to " + s.title + ": " + b + (s1 > 0 && e1 > 0 ? "  ok" : "  WRONG")); }
        JukeSwitch(false); yield return new WaitForSecondsRealtime(1f); float loud1 = 0; yield return Loudness(v => loud1 = v); W("  ALIVE car and effects without music: before " + loud0.ToString("F1") + " dB, after three songs " + loud1.ToString("F1") + " dB"); PracticeCar.Value = "9,0"; yield return SwapCar(); yield return new WaitForSecondsRealtime(3f); W("  ALIVE after changing the car too: " + CarAlive(out s1, out e1) + (s1 > 0 && e1 > 0 ? "  ok" : "  WRONG")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "alive.png")); yield return new WaitForSecondsRealtime(0.4f);
        autopilot = false; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator QuietTest()
    {
        string car0 = PracticeCar.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null;
        var world = typeof(CarCamera).Assembly.GetType("World").GetField("WorldInfo", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); var cam = CarCamera.MainCamera; var info = world.GetValue(null); var ui = CarUI.Player1_UI; float air = MyCar.Car.CurrentAtmoPressure; int heard = 0;
        foreach (var s in songs.Where(q => q.b == null).GroupBy(q => q.scene).Select(q => q.First()).Where(q => q.scene != SceneManager.GetActiveScene().buildIndex).Take(5)) { yield return FetchSong(s); heard++; bool same = CarCamera.MainCamera == cam && cam != null && ReferenceEquals(world.GetValue(null), info) && CarUI.Player1_UI == ui; W("  QUIET read " + s.title + " (scene " + s.scene + "): put back " + lastPutBack + ", camera, world and display are ours=" + same + ", found song=" + (s.b != null)); }
        yield return new WaitForSecondsRealtime(0.3f); W("  QUIET air for the car before/after=" + air.ToString("F3") + "/" + MyCar.Car.CurrentAtmoPressure.ToString("F3")); testBoost = true; yield return new WaitForSecondsRealtime(0.8f); int lit = MyCar.GetComponentsInChildren<ParticleSystem>().Count(q => q.isPlaying && q.particleCount > 0); W("  QUIET boosting=" + MyCar.Car.Boosting + ", effects showing=" + lit); testBoost = false;
        PracticeCar.Value = "9,0"; yield return SwapCar(); yield return new WaitForSecondsRealtime(1.5f); W("  QUIET after changing car: camera is " + (CarCamera.MainCamera.transform.position - MyCar.Car.transform.position).magnitude.ToString("F1") + " from " + MyCar.CarName + " at speed " + MyCar.Car.rigid.linearVelocity.magnitude.ToString("F0") + ", follows it=" + (CarCamera.MainCamera.Car == MyCar.Car) + ", scenes open=" + SceneManager.sceneCount); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "quiet.png")); yield return new WaitForSecondsRealtime(0.4f);
        testThrottle = false; PracticeCar.Value = car0; PracticeRacers.Value = racers; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
