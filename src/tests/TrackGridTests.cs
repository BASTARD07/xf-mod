using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for TrackGrid.cs. Not part of the download.
public partial class XFPerfFix
{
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
