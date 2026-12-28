using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Uses every option of every page the way a player can: left, right, every entry of its list, press, back to the default. Whatever goes wrong meanwhile is noted together with the option it happened at.
public partial class XFPerfFix
{
    class FaultEar : ILogListener { public readonly List<string> heard = new List<string>(); public void LogEvent(object from, LogEventArgs e) { if ((e.Level & (LogLevel.Error | LogLevel.Fatal)) != 0) lock (heard) heard.Add(e.Data + ""); } public void Dispose() { } }
    // What would leave the game, open a window of Windows or Steam, or change the screen itself has its own tests or is only looked at.
    static readonly string[] allLook = { "Quit to main menu", "Restart", "Open save folder", "My music folder", "Invite a friend", "Join a friend", "Single race", "Time trial", "Cups", "Proving grounds", "Window mode", "Screen resolution", "Aspect ratio", "DirectX version", "Open a room", "Unlock all in this save", "Report a problem", "Leave the room", "Test graphics options", "Restore my story" };
    // The list on the left right after loading: no place yet, or a track whose records are not there. Once as the game does it, once with the fix.
    IEnumerator SideTest()
    {
        int racers = PracticeRacers.Value; bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; var fake = AccessTools.Method(typeof(SideBarInfoUI), "FakeUpdate"); Func<SideBarInfoUI, string> ask = b => { try { fake.Invoke(b, null); return "fine"; } catch (Exception e) { return (e.InnerException ?? e).GetType().Name; } };
        foreach (int n in new[] { 0, 5 })
        {
            PracticeRacers.Value = n; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(25, () => MyCar != null && RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started); yield return new WaitForSecondsRealtime(9f); var b = Resources.FindObjectsOfTypeAll<SideBarInfoUI>().FirstOrDefault(q => q.gameObject.scene.IsValid()); if (b == null) { W("  SIDELIST no list here"); continue; } bool laps = sideLaps(b); var m = RaceManager.CurrentRaceManager; b.CancelInvoke(); int stage = sideStage(b), place = m.PlayerCar1.GridPosition;
            foreach (bool guard in new[] { false, true }) { sideGuard = guard; string line = "ordinary " + ask(b); if (laps) { foreach (int k in new[] { 9999, -1 }) { sideStage(b) = k; line += ", track number " + k + ": " + ask(b) + " (then " + sideStage(b) + ")"; } sideStage(b) = stage; } else { b.Player = m.PlayerCar1; m.PlayerCar1.GridPosition = 0; line += ", place 0: " + ask(b); m.PlayerCar1.GridPosition = place; } W("  SIDELIST " + (laps ? "lap times" : "racers") + ", " + (guard ? "with the fix" : "as the game does it") + ": " + line); }
        }
        sideGuard = true; PracticeRacers.Value = racers; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    // Practice with few others, in last place and in first: the game itself never has fewer than four cars.
    IEnumerator FewTest()
    {
        int racers = PracticeRacers.Value, raised = 0; Application.LogCallback cb = (text, trace, kind) => { if (kind == LogType.Exception && raised++ < 2) W("  FEWCARS FAULT " + text + " | " + (trace ?? "").Replace("\n", " < ").Substring(0, Mathf.Min(200, (trace ?? "").Length))); }; Application.logMessageReceived += cb; bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false;
        foreach (int n in new[] { 0, 1, 2, 3, 4 }) { raised = 0; PracticeRacers.Value = n; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(25, () => MyCar != null && RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started); yield return new WaitForSecondsRealtime(4f); var m = RaceManager.CurrentRaceManager; string last = m.PlayerCar1.GridPosition + " of " + m.CurrentCars.Count + ", markers " + m.CarIconsList.Count(q => q.gameObject.activeSelf); if (n > 0) { var o = m.CurrentCars.First(q => q.CarInteraction != m.PlayerCar1); MyCar.Car.rigid.position = MyCar.Car.transform.position; autopilot = true; topSpeed = 300; yield return new WaitForSecondsRealtime(7f); topSpeed = 100; autopilot = false; } W("  FEWCARS with " + n + " others: standing still " + last + "; later " + m.PlayerCar1.GridPosition + " of " + m.CurrentCars.Count + ", errors " + raised); }
        Application.logMessageReceived -= cb; PracticeRacers.Value = racers; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator AllTest(string v)
    {
        var ear = new FaultEar(); BepInEx.Logging.Logger.Listeners.Add(ear); int raised = 0, used = 0, changed = 0, notBack = 0, over = 0; string at = "", last = ""; Application.LogCallback cb = (text, trace, kind) => { if (kind != LogType.Exception) return; raised++; string s = text + " | " + (trace ?? "").Split('\n')[0]; if (s != last) W("  ALL FAULT at " + at + ": " + s); last = s; }; Application.logMessageReceived += cb; bool save0 = Config.SaveOnConfigSet, run0 = testRun; testRun = true;
        bool track = v.Contains("track"), room = v.Contains("room"); LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0); if (track) { PracticeRacers.Value = 2; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(25, () => MyCar != null && RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started); } if (room) { NetBegin(1); yield return NetWait(6, () => netPlayers.Any(q => q.known)); }
        string where = track ? "on a track" : room ? "in a room" : "in the main menu", scene = SceneManager.GetActiveScene().name; OpenMenu(true); int[] all = rows.Select(q => q.page).Distinct().OrderBy(q => q).ToArray();
        foreach (int p in all) for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; if (r.page != p || r.hide != null && r.hide()) continue; at = "page " + p + ", " + r.label; int n0; lock (ear.heard) n0 = ear.heard.Count; string v0 = ""; used++; bool look = allLook.Contains(r.label);
            Action<string, Action> go = (what, f) => { at = "page " + p + ", " + r.label + ", " + what; try { f(); } catch (Exception e) { raised++; W("  ALL FAULT at " + at + ": " + e.GetType().Name + " " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0].Trim()); } };
            if (!menuOpen) OpenMenu(true); if (page != p) { page = p; PageChanged(); } selected = i; ShowSelected(); yield return null; go("shown", () => { v0 = r.value == null ? "" : r.value() ?? ""; if (r.note != null) r.note(); if (r.defaultName != null) r.defaultName(); if (r.can != null && r.list != null) for (int k = 0; k < r.list().Length; k++) r.can(k); });
            if (!look)
            {
                if (r.change != null) { go("right", () => r.change(1)); yield return null; yield return null; string v1 = ""; go("read", () => v1 = r.value() ?? ""); if (v1 != v0) changed++; go("right again", () => r.change(1)); yield return null; go("left", () => r.change(-1)); yield return null; go("left again", () => r.change(-1)); yield return null; for (int k = 0; k < 3; k++) { go("left to the end", () => r.change(-1)); yield return null; } }
                if (r.list != null && r.pick != null) { int c = 0; go("list", () => c = r.list().Length); for (int k = 0; k < c && k < 40; k++) { int z = k; go("choice " + k, () => { if (r.can == null || r.can(z)) r.pick(z); }); yield return null; } }
                if (r.press != null) { go("press", () => r.press()); yield return new WaitForSecondsRealtime(0.12f); if (AnyOverlay || popRow != null || typing != null || searching || wheelOpen) over++; float w0 = Time.unscaledTime; while ((travelling || costing || swapping) && Time.unscaledTime - w0 < 40f) yield return null; }
                if (typing != null || naming || popRow != null || wheelOpen || AnyOverlay || searching) { go("closed", () => { typing = null; popRow = null; naming = searching = false; if (menuOpen) OpenMenu(false); }); yield return null; } if (SceneManager.GetActiveScene().name != scene) { W("  ALL " + r.label + " leads to " + SceneManager.GetActiveScene().name); yield return TravelNow(scene, null); yield return new WaitForSecondsRealtime(1f); }
                if (r.reset != null && rows.Contains(r)) { if (!menuOpen) OpenMenu(true); page = p; PageChanged(); selected = rows.IndexOf(r); go("default", () => r.reset()); yield return null; if (r.defaultName != null && r.value != null) { string want = "", got = ""; go("default read", () => { want = r.defaultName(); got = r.value(); }); if (want != null && want != "" && got != want && !got.StartsWith(want)) { notBack++; W("  ALL default of " + r.label + ": says " + want + ", is " + got); } } }
            }
            yield return null; lock (ear.heard) for (int k = n0; k < ear.heard.Count; k++) W("  ALL LOGGED at " + at + ": " + ear.heard[k].Split('\n')[0]);
        }
        at = "after it"; if (menuOpen) OpenMenu(false); yield return new WaitForSecondsRealtime(1f); int logged; lock (ear.heard) logged = ear.heard.Count; W("  ALL " + where + ": options used " + used + " on " + all.Length + " pages, changed " + changed + ", windows opened " + over + ", exceptions " + raised + ", errors logged " + logged + ", wrong defaults " + notBack + ", time runs=" + (Time.timeScale == 1f) + ", saving on=" + LoadingScreen.SaveOnLoadingScreen);
        if (room) NetEnd(); if (track) { autopilot = noBounds = false; yield return TravelNow("MENU - MAIN MENU", null); } BepInEx.Logging.Logger.Listeners.Remove(ear); Application.logMessageReceived -= cb; Config.SaveOnConfigSet = save0; testRun = run0;
    }
}
