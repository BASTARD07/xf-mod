using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Presses random buttons, in every menu and in the middle of a race, and watches whether anything breaks, freezes or gets stuck. Never touches campaigns, save points, the calendar, real rooms or the screen itself.
public partial class XFPerfFix
{
    static bool monkeyOn, monkeyTest /* the sections it marks are not kept */; static System.Random monkeyDice = new System.Random(1); static float monkeyNext; static int monkeySteps, monkeyPresses; static string monkeyLast = ""; static readonly Queue<string> monkeyTrail = new Queue<string>();
    static readonly string[] monkeyNever = { "Unlock all in this save", "Window mode", "Screen resolution", "Aspect ratio", "DirectX version", "Open a room", "Join a friend", "Join with a code", "Room code", "Invite a friend", "Open save folder", "My music folder", "My campaigns", "Save now", "Save points", "Story calendar", "Restore my story", "Quit to main menu", "Single race", "Time trial", "Cups", "Proving grounds", "Restart", "Pick a track", "Start practice", "Fixes and changes", "Leave the room", "LEAVE THE ROOM", "Remove a player", "Test graphics options", "Preset", "Delete my best laps", "Leave the track", "Change host" };
    static string MonkeyPlace { get { return (menuOpen ? "menu" : "game") + (menuOpen ? " page " + page : "") + (searching ? " search" : "") + (naming ? " naming" : "") + (popRow != null ? " list" : "") + (wheelOpen ? " wheel" : "") + (songGrid ? " songs" : "") + (pairGrid ? " pairs" : "") + (kesGrid ? " kestrel" : "") + (netGrid ? " room" : "") + (gridOpen ? carGrid ? " cars" : racerGrid ? " racers" : shelfGrid ? " ghosts" : " tracks" : "") + (upGrid ? " places" : "") + (watching ? " watching" : "") + (swapping ? " swapping" : "") + (rewinding ? " rewinding" : ""); } }
    static void MonkeyPress(ref float x, ref float y, ref bool ok, ref bool back, ref bool carKey, ref bool reset, ref bool sift, ref bool left2, ref int turn, ref bool toggle)
    {
        x = y = 0; ok = back = carKey = reset = sift = left2 = toggle = false; turn = 0; if (Time.unscaledTime < monkeyNext) return; monkeyNext = Time.unscaledTime + 0.03f + (float)monkeyDice.NextDouble() * 0.12f; monkeySteps++; int d = monkeyDice.Next(100); string did = "";
        if (!menuOpen) { if (d < 12) { toggle = true; did = "open"; } }
        else if (d < 34) { y = monkeyDice.Next(2) * 2 - 1; did = "up/down"; } else if (d < 52) { x = monkeyDice.Next(2) * 2 - 1; did = "left/right"; } else if (d < 74) { ok = true; did = "A"; } else if (d < 82) { back = true; did = "B"; } else if (d < 86) { carKey = true; did = "X"; } else if (d < 90) { reset = true; did = "Y"; } else if (d < 92) { sift = true; did = "R2"; } else if (d < 94) { left2 = true; did = "L2"; } else if (d < 98) { turn = monkeyDice.Next(2) * 2 - 1; did = "L1/R1"; } else { toggle = true; did = "close"; }
        if (menuOpen)
        {
            bool grid = gridOpen || songGrid || pairGrid || upGrid || kesGrid || netGrid || campGrid || dayGrid; if (campGrid || dayGrid || shelfGrid || gridOpen && !carGrid && !racerGrid && ok && gridFoot < 0) { ok = carKey = reset = sift = left2 = false; x = y = 0; back = true; did = "B (leaves)"; }
            string on = grid ? netGrid && !gridOpen ? LobbyRowNow : "" : rows[selected].label; if (monkeyNever.Contains(on) || page == 7) { ok = reset = false; x = 0; if (page == 7 && !grid) turn = 1; } if (songGrid && (reset || carKey)) { reset = carKey = false; }
            if (did != "") did += " on " + (on == "" ? "-" : on);
        }
        if (did == "") return; if (binding != null && back) binding = null; monkeyPresses++; monkeyLast = MonkeyPlace + ": " + did; monkeyTrail.Enqueue(monkeyLast); while (monkeyTrail.Count > 14) monkeyTrail.Dequeue();
    }
    static string LobbyRowNow { get { try { var l = LobbyShown(); return lobbyRow >= 0 && lobbyRow < l.Count ? l[lobbyRow].label : ""; } catch { return ""; } } }

    IEnumerator MonkeyRun(string where, float seconds)
    {
        int s0 = monkeySteps, p0 = monkeyPresses; float t0 = Time.unscaledTime, still = 0, dark = 0; var seen = new HashSet<string>(); int stuck = 0; monkeyOn = true; string scene = SceneManager.GetActiveScene().name;
        while (Time.unscaledTime - t0 < seconds)
        {
            yield return null; seen.Add(MonkeyPlace); if (!menuOpen && Time.timeScale == 0 && !travelling && !rewinding && partWait <= 0) still += Time.unscaledDeltaTime; else still = 0; if (still > 2f) { stuck++; still = 0; W("  MONKEY STUCK: time stands still outside the menu | " + string.Join(" > ", monkeyTrail.ToArray())); Time.timeScale = 1; }
            if (swapping) dark += Time.unscaledDeltaTime; else dark = 0; if (dark > 12f) { stuck++; dark = 0; W("  MONKEY STUCK: a car change does not end | " + string.Join(" > ", monkeyTrail.ToArray())); swapping = false; }
            if (SceneManager.GetActiveScene().name != scene && !travelling) { W("  MONKEY left " + scene + " for " + SceneManager.GetActiveScene().name + " | " + string.Join(" > ", monkeyTrail.ToArray())); scene = SceneManager.GetActiveScene().name; }
            if (Time.frameCount % 40 == 0 && !menuOpen && MyCar != null) { testThrottle = monkeyDice.Next(3) > 0; testBoost = monkeyDice.Next(5) == 0; autopilot = monkeyDice.Next(4) == 0; testRewind = !netRace && monkeyDice.Next(12) == 0; if (monkeyDice.Next(3) == 0) { var k = quicks.Where(q => q.key != KeyCode.None && !monkeyNever.Contains(q.label)).ToList(); if (k.Count > 0) StartCoroutine(TapKey(k[monkeyDice.Next(k.Count)].key)); } if (monkeyDice.Next(4) == 0 && !netRace) { int z = monkeyDice.Next(4); if (z == 0) MarkSection(); else if (z == 1) BackToStart(); else if (z == 2) ToStartLine(); else if (secs.Count > 0) NextSection(1); } }
        }
        monkeyOn = testThrottle = testBoost = testRewind = false; autopilot = false; yield return null; if (menuOpen) OpenMenu(false); yield return new WaitForSecondsRealtime(1.5f); W("  MONKEY " + where + ": " + (monkeyPresses - p0) + " presses in " + seconds.ToString("F0") + " s, stuck " + stuck + ", places seen " + seen.Count + ", after it: time runs=" + (Time.timeScale == 1f) + ", menu shut=" + !menuOpen + ", car change over=" + !swapping + ", cursor locked=" + (Cursor.lockState != CursorLockMode.None) + ", listening " + AudioListener.volume.ToString("F1") + ", places: " + string.Join("; ", seen.OrderBy(q => q).ToArray()));
    }
    // The second round: out after a wreck and watching, a race with drivers as a guest's view would see it, practice together, and the room between two races.
    IEnumerator MonkeyRound2(int seed, float seconds)
    {
        bool save0 = Config.SaveOnConfigSet, wreck0 = NetWreck.Value; Config.SaveOnConfigSet = false; monkeyDice = new System.Random(seed); monkeyTest = true; W("  MONKEY second round, seed " + seed); LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0);
        NetBegin(1); NetWreck.Value = true; NetBots.Value = 4; NetLaps.Value = 3; friend.speed = 100; cup = null; trainPick = false; NetTrack.Value = tracks.First(q => q.EndsWith("Beach")); yield return NetWait(8, () => netPlayers.Count > 0 && StartProblem == null); HostRace(); yield return NetWait(45, () => netState == NetState.Racing); yield return new WaitForSecondsRealtime(4f); var me = MyCar; if (me != null) { me.Car.rigid.position = me.Car.transform.position = me.Car.transform.position + Vector3.up * 30f; me.OnPitAction(); } yield return new WaitForSecondsRealtime(1f); W("  MONKEY out of the race: " + IsOut(myFinish)); yield return MonkeyRun("out and watching", seconds * 1.4f);
        if (netRace) { friend.GiveUp(); yield return new WaitForSecondsRealtime(2f); yield return MonkeyRun("after the race", seconds * 0.8f); } if (net != null) NetEnd(); yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(1f);
        NetBegin(1); friend.speed = 140; NetTrack.Value = tracks[monkeyDice.Next(tracks.Count)]; trainPick = true; cup = null; yield return NetWait(8, () => netPlayers.Count > 0 && StartProblem == null); HostRace(); yield return NetWait(45, () => netState == NetState.Racing); yield return MonkeyRun("practicing together", seconds * 1.6f); trainPick = false; if (net != null) NetEnd();
        NetWreck.Value = wreck0; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null); monkeyTest = false; W("  MONKEY over");
    }
    IEnumerator MonkeyTest(int seed, float seconds)
    {
        bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; monkeyDice = new System.Random(seed); monkeyTest = true; W("  MONKEY seed " + seed); LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0); yield return MonkeyRun("in the main menu", seconds);
        PracticeRacers.Value = 4; PracticeCar.Value = "0,0"; yield return TravelNow(tracks[monkeyDice.Next(tracks.Count)], null); yield return NetWait(25, () => MyCar != null && RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started); yield return MonkeyRun("in practice on " + TrackName(SceneManager.GetActiveScene().name), seconds * 1.5f);
        yield return TravelNow(RoamTraining, null); yield return NetWait(25, () => RoamHere && MyCar != null && RaceManager.CurrentRaceManager.Started); yield return MonkeyRun("in free roam", seconds); yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(1f);
        NetBegin(1); friend.speed = 120; NetBots.Value = 3; NetLaps.Value = 3; yield return NetWait(8, () => netPlayers.Count > 0 && StartProblem == null); OpenLobby(); yield return MonkeyRun("in a room", seconds * 0.7f); if (net != null) { cup = null; trainPick = false; NetTrack.Value = tracks.First(q => q.EndsWith("Beach")); friend.race = -1; if (!netRace) { yield return NetWait(8, () => StartProblem == null); HostRace(); } yield return NetWait(45, () => netState == NetState.Racing); yield return MonkeyRun("in an online race", seconds * 1.5f); }
        if (net != null) NetEnd(); Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null); monkeyTest = false; W("  MONKEY over");
    }
}
