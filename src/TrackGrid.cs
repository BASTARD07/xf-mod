using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every track on one screen: one column per planet. Opened from the "Go to" page.
public partial class XFPerfFix
{
    static BepInEx.Configuration.ConfigEntry<int> PracticeRacers; static readonly int[] racerSteps = { 0, 1, 3, 5, 10, 15, 20, 29 }; static bool practiceSolo; static BepInEx.Configuration.ConfigEntry<bool> PracticeSave;
    static bool gridOpen; static int gridX, gridY; static List<KeyValuePair<string, List<string>>> planets;
    static readonly string[] planetOrder = { "MERCURY", "VENUS", "EARTH", "MOON", "MARS", "JUPITER", "SATURN", "OUTER CUP" };

    static string TrackName(string scene)
    {
        if (TrackSecret(scene) && scene != RoamTraining) return "Hidden";
        string n = scene.Substring(scene.LastIndexOf(" - ") + 3).Replace("_", " "); n = Regex.Replace(n, @"^\d+\s*", ""); n = Regex.Replace(n, "([a-z])([A-Z0-9])", "$1 $2").Trim();
        if (n == "") n = scene.Substring(scene.IndexOf(" - ") + 3);
        string planet = scene.Substring(0, scene.IndexOf(" - ") + 3), end = scene.Substring(scene.LastIndexOf(" - ")); var same = tracks.Where(t => t.StartsWith(planet) && t.EndsWith(end)).ToList();   // two tracks can share a name
        return same.Count > 1 ? n + " " + (same.IndexOf(scene) + 1) : n;
    }
    static void OpenGrid()
    {
        FindReached(); EnsureDays(); LoadPlanets(true); if (planets.Count == 0) return;
        string now = SceneManager.GetActiveScene().name; int at = planets.FindIndex(p => p.Value.Contains(now)); if (at >= 0) { gridX = at; gridY = planets[at].Value.IndexOf(now); }
        gridOpen = true; AskTrackPics(); ReadShelves();
    }
    static string GridTrack { get { var l = planets[gridX].Value; return l[Mathf.Min(gridY, l.Count - 1)]; } }
    static void MoveGrid(int dx, int dy)
    {
        if (gridFoot >= 0) { if (dx != 0) gridFoot = (gridFoot + dx + 4) % 4; if (dy != 0) { gridFoot = -1; gridY = dy > 0 ? 0 : planets[gridX].Value.Count - 1; } return; }
        if (dx != 0) { gridY = Mathf.Min(gridY, planets[gridX].Value.Count - 1); gridX = (gridX + dx + planets.Count) % planets.Count; gridY = Mathf.Min(gridY, planets[gridX].Value.Count - 1); sure = null; }
        if (dy != 0) { int n = planets[gridX].Value.Count; int to = Mathf.Min(gridY, n - 1) + dy; if (to < 0 || to >= n) gridFoot = gridX * 4 / planets.Count; else gridY = to; sure = null; }   // past the last track are the four buttons
    }
    static void PressFoot() { if (gridFoot == 0) OpenCarGrid(); else if (gridFoot == 1) OpenRacers(); else if (gridFoot == 3) OpenShelf(); else ToggleRecords(); }
    static void ToggleRecords() { PracticeSave.Value = !PracticeSave.Value; if (PracticeSave.Value && practice && MyCar != null) { carCheated = true; Toast("INFO", "Counts from the next time you start at the line."); } }   // OVERDRIVE was allowed until now
    static void StartGridTrack() { string t = GridTrack; if (t == RoamTraining && TrackSecret(t)) { Bubble(Tell.No, "STILL LOCKED", RoamLock, 6f); return; } if (TrackSecret(t)) { Bubble(Tell.No, "NOT REACHED YET", "You haven't unlocked this planet yet. Turn off Hide spoilers on the GO TO page to drive here anyway.", 5f); return; } Sure(t, () => Travel(t, null)); }

    static void SetupPractice(BepInEx.Configuration.ConfigFile cfg, HarmonyLib.Harmony h)
    {
        PracticeRacers = cfg.Bind("Practice", "OtherRacers", 0, new BepInEx.Configuration.ConfigDescription("The number of opponents in practice.", new BepInEx.Configuration.AcceptableValueRange<int>(0, 29)));
        LapBars = cfg.Bind("Bug fixes", "LapTimeBars", true, "Shows your last and best lap in time trials and practice. The original left both bars empty there.");
        PracticeSave = cfg.Bind("Practice", "SaveLapRecords", false, "Saves lap records set in practice, when alone and without any car cheats.");
        SetupRacers(cfg);
        PracticeCar = cfg.Bind("Practice", "Car", "0,0", "The car for practice: its place in the game's car menu.");
        I.Patch(h, typeof(LapRecords), "AddRecord", nameof(NoPracticeRecord), null); I.Patch(h, typeof(LapRecords), "GetCurrentStageRecordsList", null, nameof(EveryTrackHasRecords));
    }
    // The game's own practice is its time trial: alone, with lap times, for 99 laps. Normally a menu sets this up.
    static void PracticeMode() { if (LapRecords.CurrentRecords == null) LapRecords.LoadRecords();   // normally a menu loads these, and finishing a lap needs them
        if (!typeBefore.HasValue) typeBefore = SingleRaceMenu.MenuType; practiceSolo = true; SingleRaceMenu.MenuType = SingleRaceMenu.Type.TimeTrial; FinishUI.ToGoWhenOver = FinishUI.EndType.TimeAttack; RaceManager.BypassCoursePreview = !showPreview; }
    static SingleRaceMenu.Type? typeBefore; static bool showPreview;
    // The game gives a track its list of lap times only once the time trial menu has been opened. Before that, a new player's practice ends in errors: here a missing list is added, and joined with the menu's own later.
    static void EveryTrackHasRecords(LapRecords __instance, string __0, ref int __result)
    {
        var l = __instance.RecordLists; if (l == null || string.IsNullOrEmpty(__0)) return; if (__result < 0) { l.Add(new LapRecords.RecordList { StageName = __0 }); __result = l.Count - 1; return; }
        for (int i = l.Count - 1; i > __result; i--) if (l[i] != null && l[i].StageName == __0) { var to = l[__result]; if (l[i].records != null && to.records != null) { to.records.AddRange(l[i].records); to.records.Sort(); if (to.records.Count > 5) to.records.RemoveRange(5, to.records.Count - 5); } l.RemoveAt(i); }
    }
    // A practice lap is worth a record only under the same rules as a real time trial: alone, no car cheats, no overdrive, one car for the whole run.
    static int othersNow; static bool PracticeCounts { get { return PracticeSave.Value && practiceSolo && othersNow == 0 && !netRace; } }   // counted when the run is set up: the cars themselves appear one by one
    internal static BepInEx.Configuration.ConfigEntry<bool> LapBars;
    // In time trials the original stores a lap only as a record and never in the list that the two lap time bars read, so they stay at --:--. This runs at that very moment, before the game works out the fastest lap.
    static void LapForBars(LapRecords.RecordList.Record lap) { var me = MyCar; if (LapBars.Value && lap != null && me != null && me.LapTimes != null) me.LapTimes.Add(lap.Time); }
    static bool NoPracticeRecord(LapRecords.RecordList.Record __0) { LapForBars(__0); return RecordAllowed; }
    static bool RecordAllowed { get { return !carCheated && !wentBack && !lapSynced && (!practice || PracticeCounts); } }
    static string PracticeKind { get { return PracticeSave.Value && PracticeRacers.Value == 0 ? "SAVED" : "NOT SAVED"; } }
    static string PracticeText { get { return !PracticeSave.Value ? "Practice never changes your progress or lap records." : PracticeRacers.Value > 0 ? "Nothing is saved: lap records only count when you're alone." : "Lap records are saved, so Overdrive is disabled, as in time trials. Your story and unlocks never change."; } }
    static void TrimLineup(List<RaceDataContainer.Racer> all)
    {
        var me = all.FirstOrDefault(q => !q.Is_AI); if (me == null) return; var others = all.Where(q => q.Is_AI).Take(DriversHere).ToList(); DressRacers(others); othersNow = others.Count; all.Clear(); all.AddRange(others); all.Add(me);
    }
    static void NextRacers() { PracticeRacers.Value = racerSteps.FirstOrDefault(q => q > PracticeRacers.Value); }
    static string RacersText { get { int n = PracticeRacers.Value; return n == 0 ? "ALONE" : (n == 1 ? "1 OTHER RACER" : n + " OTHER RACERS") + (slots.Take(n).Any(q => q.x >= 0 || q.level > 0) ? ", YOUR PICK" : ""); } }

    void DrawGrid(float u, Color accent, Color dim)
    {
        LoadPlanets(false); float w = Mathf.Min(Screen.width - 48 * u, 1840 * u), left = (Screen.width - w) / 2f, line = 40 * u; int most = planets.Max(p => p.Value.Count); float h = 276 * u + most * line + 74 * u, top = Mathf.Max(24 * u, (Screen.height - h) / 2f), col = Mathf.Min((w - 32 * u) / planets.Count, 330 * u);
        Fill(new Rect(left, top, w, h), Back(0.94f)); Fill(new Rect(left, top, w, 4 * u), accent);
        Draw(new Rect(left + 24 * u, top + 14 * u, w, 34 * u), "PICK A TRACK", Color.white, TextAnchor.MiddleLeft, 22 * u, true);
        DrawBanner(left + 24 * u, top + 54 * u, w - 48 * u, 42 * u, PracticeKind, PracticeText, u);
        string picked = GridTrack; bool asking = sure == picked && Time.unscaledTime - sureAt < 4f;
        for (int x = 0; x < planets.Count; x++)
        {
            float cx = left + 16 * u + x * col, cy = top + 112 * u;
            Draw(new Rect(cx + 8 * u, cy, col, 30 * u), planets[x].Key, x == gridX ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true);
            for (int y = 0; y < planets[x].Value.Count; y++)
            {
                string t = planets[x].Value[y]; bool me = t == picked && gridFoot < 0; var r = new Rect(cx, cy + 34 * u + y * line, col - 8 * u, line - 6 * u); if (me) tellBy = r;
                Fill(r, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.06f)); Draw(new Rect(r.x + 8 * u, r.y, r.width - 12 * u, r.height), TrackName(t), IsRoam(t) && TrackSecret(t) ? me ? new Color(0.8f, 0.8f, 0.8f) : new Color(0.5f, 0.52f, 0.57f) : me ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 16 * u, me);
                int hx = x, hy = y; Hot(r, () => { if (gridX != hx || gridY != hy || gridFoot >= 0) { gridFoot = -1; gridX = hx; gridY = hy; sure = null; } }, StartGridTrack);
            }
        }
        float fy = top + h - 196 * u, picW = 330 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); { var pr = new Rect(left + w - 24 * u - picW, fy + 10 * u, picW, 174 * u); if (TrackSecret(picked)) { Fill(pr, new Color(1, 1, 1, 0.05f)); Draw(pr, "?", dim, TextAnchor.MiddleCenter, 60 * u, true); } else DrawTrackPic(pr, picked); }
        Draw(new Rect(left + 24 * u, fy + 22 * u, w - 72 * u - picW, 26 * u), asking ? "Press again to leave and go to " + TrackName(picked) + "." : TrackSecret(picked) ? picked == RoamTraining ? TrackName(picked) + ", locked. " + RoamLock : planets[gridX].Key + ": you haven't unlocked this planet yet." : IsRoam(picked) ? TrackName(picked) + ": drive wherever you like. No laps, no opponents, unlimited fuel." : planets[gridX].Key + ": " + TrackName(picked) + ". Practice for as long as you like." + ShelfBest(picked), asking ? accent : Color.white, TextAnchor.MiddleLeft, 17 * u, asking);
        var keys = new[] { "X / C", "Y / R", "R2 / F", "L2 / G" }; var names = new[] { "CAR", "RACERS", "SAVE LAP RECORDS", "MY GHOSTS" }; var now = new[] { PickedCarText, RacersText, PracticeSave.Value ? PracticeRacers.Value > 0 ? "ONLY ALONE" : "YES" : "NO", shelf.Count.ToString() }; var wide = new[] { 1.05f, 1.1f, 1.08f, 0.77f }; float bx = left + 24 * u;
        for (int k = 0; k < 4; k++)
        {
            float bw = (w - 96 * u - picW) / 4f * wide[k]; var r = new Rect(bx, fy + 68 * u, bw, 42 * u); bx += bw + 8 * u; bool on = k == 2 && PracticeSave.Value && PracticeRacers.Value == 0; Fill(r, on ? NoticeColor("SAVED") : new Color(1, 1, 1, 0.12f)); if (gridFoot == k) { Fill(r, Chosen(0.4f)); Fill(new Rect(r.x, r.y, r.width, 2 * u), accent); Fill(new Rect(r.x, r.yMax - 2 * u, r.width, 2 * u), accent); } Fill(new Rect(r.x, r.y, 4 * u, r.height), on ? Color.white : accent);
            int act = k; Hot(r, () => { gridFoot = act; sure = null; }, () => { gridFoot = act; PressFoot(); });
            Keys(new Rect(r.x + EdgeRoom * u, r.y, bw, r.height), keys[k], accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(r.x + 84 * u, r.y, bw, r.height), names[k], on || gridFoot == k ? Color.white : dim, TextAnchor.MiddleLeft, 15 * u); { rowStyle.fontStyle = FontStyle.Normal; rowStyle.fontSize = FontPx(15 * u); bool wrap0 = rowStyle.wordWrap; rowStyle.wordWrap = false; float used = 84 * u + rowStyle.CalcSize(new GUIContent(names[k])).x + 12 * u, fits = 18 * u; rowStyle.fontStyle = FontStyle.Bold; do { rowStyle.fontSize = FontPx(fits); if (rowStyle.CalcSize(new GUIContent(now[k])).x <= bw - 16 * u - used) break; fits -= 0.5f * u; } while (fits > 10 * u); Draw(new Rect(r.x, r.y, bw - 16 * u, r.height), now[k], Color.white, TextAnchor.MiddleRight, fits, true); rowStyle.wordWrap = wrap0; }   // the letters shrink before the two words run into each other
        }
        Keys(new Rect(left + 24 * u, fy + 130 * u, w - 48 * u, 24 * u), gridFoot < 0 ? "A / Enter: start    B / Esc: back" : gridFoot == 1 ? "A / Enter: choose racers and difficulty    Y / R: how many    B / Esc: back" : gridFoot == 3 ? "A / Enter: see, race against or delete your best laps    B / Esc: back" : "A / Enter: change    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    static bool testNoBias, testNoMotion;   // switches for the private tests
}
