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
    static void ToggleRecords() { PracticeSave.Value = !PracticeSave.Value; if (PracticeSave.Value && practice && MyCar != null) { carCheated = true; Toast("INFO", "Counts from the next start at the line."); } }   // OVERDRIVE was allowed until now
    static void StartGridTrack() { string t = GridTrack; if (t == RoamTraining && TrackSecret(t)) { Bubble(Tell.No, "STILL LOCKED", RoamLock, 6f); return; } if (TrackSecret(t)) { Bubble(Tell.No, "NOT REACHED YET", "You have not unlocked this planet yet. Turn off Hide spoilers on the GO TO page to drive here anyway.", 5f); return; } Sure(t, () => Travel(t, null)); }

    static void SetupPractice(BepInEx.Configuration.ConfigFile cfg, HarmonyLib.Harmony h)
    {
        PracticeRacers = cfg.Bind("Practice", "OtherRacers", 0, new BepInEx.Configuration.ConfigDescription("How many other racers join you in practice.", new BepInEx.Configuration.AcceptableValueRange<int>(0, 29)));
        LapBars = cfg.Bind("Bug fixes", "LapTimeBars", true, "Shows your last and best lap in time trials and practice. The original left both bars empty there.");
        PracticeSave = cfg.Bind("Practice", "SaveLapRecords", false, "Saves lap records set in practice, when alone and without any car cheats.");
        SetupRacers(cfg);
        PracticeCar = cfg.Bind("Practice", "Car", "0,0", "The car for practice: its place in the game's car menu.");
        I.Patch(h, typeof(LapRecords), "AddRecord", nameof(NoPracticeRecord), null); I.Patch(h, typeof(LapRecords), "GetCurrentStageRecordsList", null, nameof(EveryTrackHasRecords));
    }
    // The game's own practice is its time trial: alone, with lap times, for 99 laps. Normally a menu sets this up.
    static void PracticeMode() { if (LapRecords.CurrentRecords == null) LapRecords.LoadRecords();   // normally a menu loads these, and finishing a lap needs them
        practiceSolo = true; SingleRaceMenu.MenuType = SingleRaceMenu.Type.TimeTrial; FinishUI.ToGoWhenOver = FinishUI.EndType.TimeAttack; RaceManager.BypassCoursePreview = !showPreview; }
    static bool showPreview;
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
    static string PracticeText { get { return !PracticeSave.Value ? "Practice never changes your progress or lap records." : PracticeRacers.Value > 0 ? "Nothing is saved: lap records only count when you are alone." : "Lap records are saved, so overdrive is off, as in a time trial. Story and unlocks never change."; } }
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
        Draw(new Rect(left + 24 * u, fy + 22 * u, w - 72 * u - picW, 26 * u), asking ? "Press again to leave and go to " + TrackName(picked) + "." : TrackSecret(picked) ? picked == RoamTraining ? TrackName(picked) + ", locked. " + RoamLock : planets[gridX].Key + ": you have not opened this planet yet." : IsRoam(picked) ? TrackName(picked) + ": drive wherever you like. No laps, no rivals, always enough fuel." : planets[gridX].Key + ": " + TrackName(picked) + ". Practice for as long as you like." + ShelfBest(picked), asking ? accent : Color.white, TextAnchor.MiddleLeft, 17 * u, asking);
        var keys = new[] { "X / C", "Y / R", "R2 / F", "L2 / G" }; var names = new[] { "CAR", "RACERS", "SAVE LAP RECORDS", "MY GHOSTS" }; var now = new[] { PickedCarText, RacersText, PracticeSave.Value ? PracticeRacers.Value > 0 ? "ONLY ALONE" : "YES" : "NO", shelf.Count.ToString() }; var wide = new[] { 1.05f, 1.1f, 1.08f, 0.77f }; float bx = left + 24 * u;
        for (int k = 0; k < 4; k++)
        {
            float bw = (w - 96 * u - picW) / 4f * wide[k]; var r = new Rect(bx, fy + 68 * u, bw, 42 * u); bx += bw + 8 * u; bool on = k == 2 && PracticeSave.Value && PracticeRacers.Value == 0; Fill(r, on ? NoticeColor("SAVED") : new Color(1, 1, 1, 0.12f)); if (gridFoot == k) { Fill(r, Chosen(0.4f)); Fill(new Rect(r.x, r.y, r.width, 2 * u), accent); Fill(new Rect(r.x, r.yMax - 2 * u, r.width, 2 * u), accent); } Fill(new Rect(r.x, r.y, 4 * u, r.height), on ? Color.white : accent);
            int act = k; Hot(r, () => { gridFoot = act; sure = null; }, () => { gridFoot = act; PressFoot(); });
            Keys(new Rect(r.x + EdgeRoom * u, r.y, bw, r.height), keys[k], accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(r.x + 84 * u, r.y, bw, r.height), names[k], on || gridFoot == k ? Color.white : dim, TextAnchor.MiddleLeft, 15 * u); { rowStyle.fontStyle = FontStyle.Normal; rowStyle.fontSize = FontPx(15 * u); bool wrap0 = rowStyle.wordWrap; rowStyle.wordWrap = false; float used = 84 * u + rowStyle.CalcSize(new GUIContent(names[k])).x + 12 * u, fits = 18 * u; rowStyle.fontStyle = FontStyle.Bold; do { rowStyle.fontSize = FontPx(fits); if (rowStyle.CalcSize(new GUIContent(now[k])).x <= bw - 16 * u - used) break; fits -= 0.5f * u; } while (fits > 10 * u); Draw(new Rect(r.x, r.y, bw - 16 * u, r.height), now[k], Color.white, TextAnchor.MiddleRight, fits, true); rowStyle.wordWrap = wrap0; }   // the letters shrink before the two words run into each other
        }
        Keys(new Rect(left + 24 * u, fy + 130 * u, w - 48 * u, 24 * u), gridFoot < 0 ? "A / Enter: start    B / Esc: back" : gridFoot == 1 ? "A / Enter: choose racers and difficulty    Y / R: how many    B / Esc: back" : gridFoot == 3 ? "A / Enter: see, race against or delete your best laps    B / Esc: back" : "A / Enter: change    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    IEnumerator RecordTest()
    {
        string file = Path.Combine(Application.dataPath, "Records.gs"), before = File.ReadAllText(file); bool keep = PracticeSave.Value; int racers = PracticeRacers.Value; var t = tracks.First(q => q.EndsWith("Beach"));
        foreach (var c in new[] { new { save = false, others = 0, cheat = false, want = false }, new { save = true, others = 0, cheat = false, want = true }, new { save = true, others = 0, cheat = true, want = false }, new { save = true, others = 3, cheat = false, want = false } })
        {
            PracticeSave.Value = c.save; PracticeRacers.Value = c.others; yield return TravelNow(t, null); float w0 = Time.unscaledTime; while (Time.unscaledTime - w0 < 8f && (RaceManager.CurrentRaceManager == null || !RaceManager.CurrentRaceManager.CurrentCars.Any(q => q.CarInput != null && !q.CarInput.IsAi))) yield return null; yield return new WaitForSecondsRealtime(0.5f); if (c.cheat) carCheated = true; string was = File.ReadAllText(file);
            var r = new LapRecords.RecordList.Record { StageName = t, Time = 1.234f, PilotAndCarName = "test" }; LapRecords.AddRecord(r, LapRecords.CurrentRecords.GetCurrentStageRecordsList(t)); yield return null; bool saved = File.ReadAllText(file) != was; var me = RaceManager.CurrentRaceManager.CurrentCars.First(q => !q.CarInput.IsAi).CarInput; yield return new WaitForFixedUpdate();
            W("  RECORD save=" + c.save + " others=" + c.others + " car cheats=" + c.cheat + ": saved=" + saved + (saved == c.want ? " ok" : " WRONG") + ", overdrive=" + me.OverdriveEnabled + " | " + PracticeKind + ": " + PracticeText); File.WriteAllText(file, before); LapRecords.LoadRecords();
        }
        PracticeSave.Value = keep; PracticeRacers.Value = racers; File.WriteAllText(file, before); LapRecords.LoadRecords(); W("  RECORD file back as it was=" + (File.ReadAllText(file) == before));
    }
    IEnumerator LapBarTest()
    {
        bool keep = LapBars.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 0; string file = Path.Combine(Application.dataPath, "Records.gs"), before = File.ReadAllText(file); var hit = HarmonyLib.AccessTools.Method(typeof(CarObjectInteraction), "OnTriggerEnter");
        foreach (bool fix in new[] { false, true })
        {
            LapBars.Value = fix; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 5f)) yield return null; testThrottle = false; var me = MyCar; var ui = FindAnyObjectByType<CarUI>(); var line = FindObjectsByType<RaceTriggerData>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.CheckpointID == 0); string s = "";
            foreach (float lap in new[] { 61.234f, 58.5f, 65.75f }) { me.Race_CurrentCheckpoint = me.Race_MaxCheckpoints; RaceManager.CurrentRaceManager.RaceTime = lap; hit.Invoke(me, new object[] { line.GetComponent<Collider>() }); yield return null; yield return null; s += " | lap of " + lap + " s: yellow=" + ui.LapTime.text + " red=" + ui.BestLap.text; }
            W("  LAPBARS " + (fix ? "fixed" : "as in the game") + s + " | lap counter=" + me.Race_Lap); if (fix) { yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lapbars.png")); yield return new WaitForSecondsRealtime(0.4f); }
        }
        LapBars.Value = keep; PracticeRacers.Value = racers; W("  LAPBARS records untouched=" + (File.ReadAllText(file) == before)); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator PracticeTest()
    {
        int keep = PracticeRacers.Value; var t = tracks.First(q => q.EndsWith("Beach"));
        foreach (int n in new[] { 0, 5 })
        {
            PracticeRacers.Value = n; yield return TravelNow(t, null); yield return new WaitForSecondsRealtime(4f); var m = RaceManager.CurrentRaceManager; int before = LapRecords.CurrentRecords == null ? -1 : JsonUtility.ToJson(LapRecords.CurrentRecords).Length;
            W("  PRACTICE others=" + n + ": cars=" + m.CurrentCars.Count + " people=" + m.CurrentCars.Count(q => q.CarInput != null && !q.CarInput.IsAi) + " laps=" + m.Racecontainer.Race.Laps + " mode=" + SingleRaceMenu.MenuType + "/" + FinishUI.ToGoWhenOver + " split=" + SplitScreenManager.SplitScreenOn + " records size=" + before);
            ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "practice" + n + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        PracticeRacers.Value = keep; yield return TravelNow("MENU - MAIN MENU", null); W("  PRACTICE left: practice=" + practice + " mode=" + FinishUI.ToGoWhenOver);
    }
    IEnumerator GridTest()
    {
        page = 3; selected = rows.FindIndex(q => q.page == 3 && q.label == "Pick a track"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); rows[selected].press(); yield return new WaitForSecondsRealtime(0.4f);
        foreach (var p in planets) W("  GRID " + p.Key + " (" + p.Value.Count + "): " + string.Join(", ", p.Value.Select(TrackName)));
        W("  GRID tracks=" + tracks.Count + " shown=" + planets.Sum(p => p.Value.Count)); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "grid.png")); yield return new WaitForSecondsRealtime(0.4f);
        gridX = 0; gridY = 99; var seen = new HashSet<string>(); for (int k = 0; k < planets.Count; k++) { for (int j = 0; j < planets[gridX].Value.Count; j++) { seen.Add(GridTrack); MoveGrid(0, 1); } MoveGrid(1, 0); } W("  GRID reachable=" + seen.Count);
        MoveGrid(1, 0); MoveGrid(0, 1); string want = GridTrack; StartGridTrack(); if (menuOpen) { yield return new WaitForSecondsRealtime(0.2f); StartGridTrack(); } yield return new WaitForSecondsRealtime(6f);
        W("  GRID chose " + want + ", now at " + SceneManager.GetActiveScene().name + " menu open=" + menuOpen + " grid open=" + gridOpen);
    }

    // Which way DLSS must be told the picture is shifted. The wrong way doubles edges in that direction.
    IEnumerator SignTest()
    {
        W("  SIGN same names: " + string.Join("; ", tracks.Where(t => t.EndsWith("Station")).Select(t => t + " = " + TrackName(t))));
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, s0 = UpscaleSharpness.Value; var jx = signJX; var jy = signJY; UpscalerKind.Value = 1; UpscaleSharpness.Value = 0;
        foreach (int mode in new[] { 1, 4 }) foreach (var c in new[] { new[] { 1, -1 }, new[] { -1, -1 }, new[] { 1, 1 }, new[] { -1, 1 } })
        {
            UpscalerMode.Value = mode; signJX = c[0]; signJY = c[1]; resetFrames = 2; yield return new WaitForSecondsRealtime(1.3f);
            string n = (mode == 1 ? "q" : "u") + (c[0] > 0 ? "P" : "M") + (c[1] > 0 ? "P" : "M"); W("  SIGN " + n + " " + UpscalerStatus()); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "sign_" + n + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        UpscalerKind.Value = 0; yield return new WaitForSecondsRealtime(1f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "sign_off.png")); yield return new WaitForSecondsRealtime(0.4f);
        signJX = jx; signJY = jy; UpscalerKind.Value = k0; UpscalerMode.Value = m0; UpscaleSharpness.Value = s0;
    }

    // What makes character outlines step at lower resolutions? One change at a time.
    static bool testNoBias, testNoMotion;
    IEnumerator OutlineTest()
    {
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, p0 = DlssPreset.Value; UpscalerKind.Value = 1; UpscalerMode.Value = 1;
        foreach (var t in new[] { "base", "nobias", "nomotion", "modelL", "modelM", "modelK" })
        {
            testNoBias = t == "nobias"; testNoMotion = t == "nomotion"; DlssPreset.Value = t == "modelL" ? 12 : t == "modelM" ? 13 : t == "modelK" ? 11 : 0; resetFrames = 2; nextBias = 0; yield return new WaitForSecondsRealtime(1.5f);
            W("  OUTLINE " + t + " " + UpscalerStatus() + " bias=" + biasNow.ToString("F2")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "line_" + t + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        var keep = RenderTexture.active; var raw = new Texture2D(world.width, world.height, TextureFormat.RGBAHalf, false, true); RenderTexture.active = world; raw.ReadPixels(new Rect(0, 0, world.width, world.height), 0, 0); RenderTexture.active = keep;
        var px = raw.GetPixels(); for (int i = 0; i < px.Length; i++) { px[i] = px[i].gamma; px[i].a = 1; } var png = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, false); png.SetPixels(px); File.WriteAllBytes(Path.Combine(BepInEx.Paths.BepInExRootPath, "line_input.png"), png.EncodeToPNG()); Destroy(raw); Destroy(png);
        testNoBias = testNoMotion = false; UpscalerKind.Value = k0; UpscalerMode.Value = m0; DlssPreset.Value = p0;
    }
}
