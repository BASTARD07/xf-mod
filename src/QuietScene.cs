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
        while (sceneBusy) yield return null; sceneBusy = true; hushAll = true; readScene = index; Scene scene = default(Scene); UnityEngine.Events.UnityAction<Scene, LoadSceneMode> came = (s, how) => { if (how == LoadSceneMode.Additive && s.buildIndex == index) scene = s; }; SceneManager.sceneLoaded += came; try {
        var load = SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive); if (load == null) { Logger.LogError("Scene " + index + " is not there"); yield break; } load.allowSceneActivation = false; while (load.progress < 0.9f) yield return null;   // everything slow happens first, so the shared places are only held for the moment it opens
        HoldShared(); load.allowSceneActivation = true; while (!load.isDone) yield return null; lastPutBack = PutSharedBack();
        if (scene.IsValid() && scene.isLoaded && scene != SceneManager.GetActiveScene())   // only the copy opened here: the player may have gone to the same place meanwhile
        {
            try { read(scene); } catch (Exception e) { Logger.LogError("Reading scene " + index + ": " + e); } HoldShared(); foreach (var o in scene.GetRootGameObjects()) DestroyImmediate(o); lastPutBack += PutSharedBack();   // closing it runs scripts as well: do that in one go
            var gone = SceneManager.UnloadSceneAsync(scene); while (gone != null && !gone.isDone) yield return null;
        }
        } finally { SceneManager.sceneLoaded -= came; hushAll = false; sceneBusy = false; readScene = -1; }
    }
    IEnumerator Loudness(Action<float> done) { Mix.SetFloat("MusicVolume", -80); var buf = new float[1024]; double sum = 0; int n = 0; for (float t = Time.unscaledTime; Time.unscaledTime - t < 1.5f;) { yield return new WaitForEndOfFrame(); AudioListener.GetOutputData(buf, 0); foreach (var v in buf) sum += v * v; n += buf.Length; } MusicApply(); done((float)(10 * Math.Log10(sum / n + 1e-12))); }
}
