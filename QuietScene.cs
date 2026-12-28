using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opens one of the game's scenes beside the running one, only to read something from it, without the running game noticing.
// Scripts in a scene run a little as it opens and closes, and some put themselves in shared places: the current camera, the current world with its air and gravity, the current race display. All of those are noted down before and put back at once.
public partial class XFPerfFix
{
    static readonly string[] sharedPlaces = { "CarCamera.MainCamera", "CarCamera.SecondCamera", "CarCamera.ThirdCamera", "CarCamera.FourthCamera", "CarObjectInteraction.DontResetHullOnNewLap", "CarUI.Player1_UI", "CarUI.Player2_UI", "CarUI.Player3_UI", "CarUI.Player4_UI", "CutsceneRepo.ConvoScene", "DayAndGoals.ConvoToPlay", "InputDevice.DualShockIconsRef", "InputDevice.KeyboardIconsRef", "InputDevice.NinIconsRef", "InputDevice.XboxIconsRef",
        "InterludeMusicSettings.StopPlayer", "RaceManager.BypassCoursePreview", "RaceManager.CurrentRaceManager", "RandomActivator.DateSeed", "ProvingGrounds.Progress", "SaveData.Data", "StageIntro.Player1Intro", "StageIntro.Player2Intro", "SteamManager.s_instance", "SteamManager.s_EverInitialized", "StopMusicAtWorldMap.Stop", "StoryData.Instance", "World.WorldInfo", "WorldMapMusicPlayerSpecialSettings.StopPlayer", "Music.Manager", "Tourney.CurrentTourney", "SplitScreenManager.SplitScreenOn", "SplitScreenManager.RaceFinished", "CharacterCamera.Main" };
    // Shared lists, whose contents matter. Closing any track empties the list of cameras near the cars, and a car with no camera near it switches off its effects and its engine sound.
    static readonly string[] sharedLists = { "CarCamera.CurrentlyActiveCameras", "EnemySpawner.Characters", "EnemySpawner.Enemies", "TargetData.Targets", "AiParameters.Instances", "LoadingScreen.Messages" }; static List<IList> lists; static object[][] listsWas;
    static void HoldLists() { if (lists == null) { lists = new List<IList>(); foreach (var s in sharedLists) { var p = s.Split('.'); var t = typeof(CarCamera).Assembly.GetType(p[0]); var f = t == null ? null : t.GetField(p[1], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); var l = f == null ? null : f.GetValue(null) as IList; if (l != null) lists.Add(l); else I.W("shared list not found: " + s); } } listsWas = lists.Select(q => q.Cast<object>().ToArray()).ToArray(); }
    static int PutListsBack() { int n = 0; for (int i = 0; i < lists.Count; i++) { var l = lists[i]; var was = listsWas[i].Where(q => !(q is UnityEngine.Object) || (UnityEngine.Object)q != null).ToArray(); if (l.Count == was.Length && l.Cast<object>().SequenceEqual(was)) continue; l.Clear(); foreach (var o in was) l.Add(o); n++; } return n; }
    static List<FieldInfo> shared; static object[] sharedWas; static bool sharedHeld, sharedStory;
    static void HoldShared()
    {
        if (shared == null) { shared = new List<FieldInfo>(); var asm = typeof(CarCamera).Assembly; foreach (var s in sharedPlaces) { var p = s.Split('.'); var t = asm.GetType(p[0]); var f = t == null ? null : t.GetField(p[1], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); if (f != null) shared.Add(f); else I.W("shared place not found: " + s); } }
        HoldLists(); sharedWas = shared.Select(f => f.GetValue(null)).ToArray(); sharedStory = StoryData.Instance != null && StoryData.Instance.StoryMode; sharedHeld = true;
    }
    static int PutSharedBack() { if (!sharedHeld) return 0; sharedHeld = false; int n = 0; for (int i = 0; i < shared.Count; i++) { var now = shared[i].GetValue(null); if (ReferenceEquals(now, sharedWas[i]) || now != null && now.GetType().IsValueType && now.Equals(sharedWas[i])) continue; shared[i].SetValue(null, sharedWas[i]); n++; } if (StoryData.Instance != null) StoryData.Instance.StoryMode = sharedStory; return n + PutListsBack(); }

    static bool sceneBusy; static int lastPutBack, readScene = -1;
    IEnumerator ReadScene(int index, Action<Scene> read)
    {
        while (sceneBusy) yield return null; sceneBusy = true; hushAll = true; readScene = index; try { var from = SceneManager.GetActiveScene();
        var load = SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive); if (load == null) { Logger.LogError("Scene " + index + " is not there"); yield break; } load.allowSceneActivation = false; while (load.progress < 0.9f) yield return null;   // everything slow happens first, so the shared places are only held for the moment it opens
        HoldShared(); load.allowSceneActivation = true; while (!load.isDone) yield return null; lastPutBack = PutSharedBack();
        Scene scene = default(Scene); for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); if (c.buildIndex == index && c != from) scene = c; }
        if (scene.IsValid())
        {
            try { read(scene); } catch (Exception e) { Logger.LogError("Reading scene " + index + ": " + e); } HoldShared(); foreach (var o in scene.GetRootGameObjects()) DestroyImmediate(o); lastPutBack += PutSharedBack();   // closing it runs scripts as well: do that in one go
            var gone = SceneManager.UnloadSceneAsync(scene); while (gone != null && !gone.isDone) yield return null;
        }
        } finally { hushAll = false; sceneBusy = false; readScene = -1; }
    }

    // What the player hears and sees of the own car: running sounds and live effects.
    static string CarAlive(out int sounds, out int effects) { sounds = MyCar.GetComponentsInChildren<AudioSource>().Count(q => q.isPlaying && q.volume > 0.01f && !q.mute); effects = MyCar.GetComponentsInChildren<ParticleSystem>().Count(q => q.isPlaying && q.particleCount > 0); return "sounds=" + sounds + " effects=" + effects + " cameras near=" + CarCamera.CurrentlyActiveCameras.Count(q => q != null); }
    IEnumerator AliveTest()
    {
        int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 5; PracticeCar.Value = "0,0"; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && (MyCar == null || !RaceManager.CurrentRaceManager.Started)) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(4f); int s0, e0, s1, e1; string a = CarAlive(out s0, out e0); W("  ALIVE driving: " + a); float loud0 = 0; yield return Loudness(v => loud0 = v);
        foreach (var s in songs.Where(q => q.b == null && q.path == null && q.group == "RACES").GroupBy(q => q.scene).Select(q => q.First()).Where(q => q.scene != SceneManager.GetActiveScene().buildIndex).Take(3)) { PlaySong(s); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(3f); string b = CarAlive(out s1, out e1); W("  ALIVE after changing to " + s.title + ": " + b + (s1 > 0 && e1 > 0 ? "  ok" : "  WRONG")); }
        JukeSwitch(false); yield return new WaitForSecondsRealtime(1f); float loud1 = 0; yield return Loudness(v => loud1 = v); W("  ALIVE car and effects without music: before " + loud0.ToString("F1") + " dB, after three songs " + loud1.ToString("F1") + " dB"); PracticeCar.Value = "9,0"; yield return SwapCar(); yield return new WaitForSecondsRealtime(3f); W("  ALIVE after changing the car too: " + CarAlive(out s1, out e1) + (s1 > 0 && e1 > 0 ? "  ok" : "  WRONG")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "alive.png")); yield return new WaitForSecondsRealtime(0.4f);
        autopilot = false; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator Loudness(Action<float> done) { Mix.SetFloat("MusicVolume", -80); var buf = new float[1024]; double sum = 0; int n = 0; for (float t = Time.unscaledTime; Time.unscaledTime - t < 1.5f;) { yield return new WaitForEndOfFrame(); AudioListener.GetOutputData(buf, 0); foreach (var v in buf) sum += v * v; n += buf.Length; } MusicApply(); done((float)(10 * Math.Log10(sum / n + 1e-12))); }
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
