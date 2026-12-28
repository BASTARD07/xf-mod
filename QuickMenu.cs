using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// "Go to" page: jump to any mode or track without backing out through every menu.
public partial class XFPerfFix
{
    static readonly List<string> tracks = new List<string>();
    static string sure; static float sureAt; static bool travelling;

    static void SetupQuickMenu(Harmony h)
    {
        I.Patch(h, typeof(LoadingScreen), "Start", nameof(NeverStuck), null);
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string n = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (new[] { "MERCURY - ", "VENUS - ", "MOON - ", "EARTH - ", "MARS - ", "JUPITER - ", "SATURN - ", "OUTER CUP - " }.Any(n.StartsWith)) tracks.Add(n);
        }
        Go("MODES", "Single race", "Pick a car and a track, then race.", () => Travel("MENU - SINGLE RACE", SingleRaceMenu.Type.SingleRace));
        Go("MODES", "Time trial", "Race the clock and set records.", () => Travel("MENU - SINGLE RACE", SingleRaceMenu.Type.TimeTrial));
        Go("MODES", "Cups", "Pick a cup.", () => Travel("MENU - CUP SELECT", SingleRaceMenu.Type.Tournament));
        Go("PRACTICE", "Proving grounds", "Walk and drive around freely. Nothing here changes your story.", () => Travel("NOMAD - ProvingGrounds Outside", null));
        rows.Add(new Row { page = 3, section = "PRACTICE", label = "Pick a track", help = "Practice on any track for as long as you like, with any car and other racers if you want them.", value = () => { LoadPlanets(false); return planetTracks.Count + (planetTracks.Count == 1 ? " track" : " TRACKS"); }, press = OpenGrid });
        rows.Add(new Row { page = 3, section = "PRACTICE", label = "Start practice", help = "Pick a track, a car and other racers, then practice for as long as you like.", value = () => "PICK A TRACK", press = OpenGrid });
        Go("CURRENT GAME", "Restart", "Loads the current race or area again.", () => { if (netRace) { Toast("NOT POSSIBLE", "Not available in an online race: the others keep driving."); return; } I.OpenMenu(false); SceneController.LoadStageLoading(SceneManager.GetActiveScene().name); });
        Go("CURRENT GAME", "Quit to main menu", "Goes back to the main menu.", () => Travel("MENU - MAIN MENU", null));
    }
    static void Go(string section, string label, string help, Action go) { rows.Add(new Row { page = 3, section = section, label = label, help = help, value = () => sure == label && Time.unscaledTime - sureAt < 4f ? "PRESS AGAIN TO LEAVE" : "", press = () => Sure(label, go) }); }
    // Leaving a race or the story loses what has not been saved, so ask once. In menus, go at once.
    static void Sure(string label, Action go)
    {
        if (travelling) return; string now = SceneManager.GetActiveScene().name;
        if (now.StartsWith("MENU") && !now.Contains("STORY") || sure == label && Time.unscaledTime - sureAt < 4f) { sure = null; go(); } else { sure = label; sureAt = Time.unscaledTime; Bubble(Tell.Ask, "ARE YOU SURE?", "You will leave this race or area. Press again to go.", 4f); }
    }
    static void Travel(string scene, SingleRaceMenu.Type? type) { I.OpenMenu(false); I.StartCoroutine(I.TravelNow(scene, type)); }
    static int travelTrip;
    IEnumerator TravelNow(string scene, SingleRaceMenu.Type? type)
    {
        if (!SavesHeld && !scene.StartsWith("MENU")) { Toast("NOT POSSIBLE", "Practice is off to protect your story. The game is newer than this mod."); yield break; }
        int trip = ++travelTrip; for (float w = Time.unscaledTime; (sceneBusy || travelling) && trip == travelTrip && Time.unscaledTime - w < 25f;) yield return null; if (trip != travelTrip) yield break; /* the newest wish counts: who leaves a room while its track loads must not end up on that track */ if (sceneBusy || travelling) { W("travel: still busy, not going to " + scene); Toast("NOT NOW", "The game is still loading. Try again in a moment."); yield break; } travelling = true; try { W("TRAVEL to " + scene); const string main = "MENU - MAIN MENU";
        // By way of the main menu: that is where the game itself leaves story mode and loads the right progress.
        if (SceneManager.GetActiveScene().name != main) { SceneController.LoadStageLoading(main); float t = Time.unscaledTime; while (SceneManager.GetActiveScene().name != main && Time.unscaledTime - t < 60f) yield return null; if (SceneManager.GetActiveScene().name != main) { W("travel: the main menu did not come"); yield break; } }
        yield return null; yield return null; if (trip != travelTrip) { W("travel: given up for a newer wish"); yield break; }
        if (type.HasValue) SingleRaceMenu.MenuType = type.Value;
        FinishUI.ToGoWhenOver = FinishUI.EndType.SingleRace; if (IsPlace(scene)) { PracticeMode(); yield return FetchCar(); PracticeMode(); }
        if (scene.StartsWith("MENU")) { if (scene != main) SceneController.LoadStageLoading(scene); } else
        {
            // Tracks bring their own music. The proving grounds have none: the normal way in is from the story's city map, and its song simply carries on.
            Song city = IsPlace(scene) ? null : songs.First(q => q.title == "City Map"); if (city != null) yield return FetchSong(city);
            if (trip != travelTrip) { W("travel: given up for a newer wish"); LeavePractice(); yield break; } practice = true; Time.timeScale = 1f; if (Music.Manager != null) { if (city != null && city.b != null) Music.Manager.PlayNextSong(city.a, city.b, 1f, 1f, 0.7f, false); else Music.Manager.StopMusic(1f); } SceneManager.LoadScene(scene);
        }   // practice starts directly; afterwards the game returns to the main menu
        } finally { travelling = false; }
    }
    static void NeverStuck() { if (string.IsNullOrWhiteSpace(SceneController.LevelToLoad)) { I.W("loading screen had nowhere to go, using the main menu"); SceneController.LevelToLoad = "MENU - MAIN MENU"; } }

    // Practice skips the menus that fill in the cars, so the track uses the list stored in the game, which can hold a second human player and turns on split screen.
    static RaceManager lineupChecked; static bool testSplit;
    static void PracticeLineup(RaceManager __instance)
    {
        if (testLate && __instance.Racecontainer != null && __instance.Racecontainer.Race != null && __instance.Racecontainer.Race.Racers != null) { var l = __instance.Racecontainer.Race.Racers; var p1 = l.FirstOrDefault(q => !q.Is_AI && q.PlayerID == 0); if (p1 != null) { l.Remove(p1); l.Add(p1); } }
        if (testSplit || !practice || __instance.Racecontainer == null || __instance.Racecontainer.Race == null) return; var all = __instance.Racecontainer.Race.Racers; if (all == null) return;
        bool first = lineupChecked != __instance; lineupChecked = __instance;
        if (first) I.W("practice cars=" + all.Count + " people=" + all.Count(q => !q.Is_AI) + " player 2=" + all.Count(q => q.PlayerID == 1));
        if (all.Any(q => !q.Is_AI && q.PlayerID == 0)) all.RemoveAll(q => q.PlayerID == 1); else foreach (var q in all.Where(q => q.PlayerID == 1).Take(1)) q.PlayerID = 0;
        if (first && practiceSolo) { UseCar(all); TrimLineup(all); }
    }
    IEnumerator SplitTest()
    {
        foreach (var t in tracks.Where(q => q.Contains("Course_02 - Mountain")).Concat(tracks.Where((q, i) => i % Mathf.Max(1, tracks.Count / 5) == 0)).Distinct().ToList())
        {
            yield return TravelNow(t, null); yield return new WaitForSecondsRealtime(6f);
            var m = RaceManager.CurrentRaceManager; W("  SPLIT " + t + ": now at " + SceneManager.GetActiveScene().name + " split screen=" + SplitScreenManager.SplitScreenOn + " cars=" + (m == null || m.CurrentCars == null ? -1 : m.CurrentCars.Count) + " player 2 cars=" + (m == null || m.CurrentCars == null ? -1 : m.CurrentCars.Count(q => q.PlayerID == 1)) + " cameras=" + Camera.allCameras.Count(q => q.GetComponent<CarCamera>() != null));
        }
        yield return TravelNow("MENU - MAIN MENU", null);
    }

    IEnumerator TravelTest()
    {
        Func<string> at = () => SceneManager.GetActiveScene().name + " practice=" + practice + " story=" + (StoryData.Instance != null && StoryData.Instance.StoryMode) + " type=" + SingleRaceMenu.MenuType;
        foreach (var l in new[] { "Time trial", "Cups", "Proving grounds", "Restart", "Proving grounds", "Single race", "Quit to main menu" })
        {
            page = 3; selected = rows.FindIndex(q => q.page == 3 && q.label == l); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
            if (l == "Time trial") { ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "page_goto.png")); yield return new WaitForSecondsRealtime(0.4f); }
            string from = SceneManager.GetActiveScene().name; rows[selected].press(); bool asked = menuOpen; if (asked) { yield return new WaitForSecondsRealtime(0.2f); rows[selected].press(); }
            yield return new WaitForSecondsRealtime(4.5f); W("  TRAVEL " + from + " -> " + l + ": asked first=" + asked + ", now at " + at() + " speed=" + Time.timeScale);
        }
        SceneManager.LoadScene("LOADING SCREEN"); SceneController.LevelToLoad = null; yield return new WaitForSecondsRealtime(4f); W("  TRAVEL empty loading screen: now at " + at());
    }
}
