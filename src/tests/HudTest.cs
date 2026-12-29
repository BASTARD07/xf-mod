using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class XFPerfFix
{
    // How large the game's own pictures of the tracks are, and whether it has larger ones of the same places.
    IEnumerator PicSizes()
    {
        LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0); picsAsked = false; AskTrackPics(); yield return NetWait(20, () => trackPics.Count > 0);
        foreach (var t in tracks) { if (!HasPic(t)) { W("  PIC " + t + ": none"); continue; } var p = trackPics[t]; var c = trackCut[t]; W("  PIC " + t + ": " + Mathf.RoundToInt(p.width * c.width) + " x " + Mathf.RoundToInt(p.height * c.height) + " of " + p.name + " " + p.width + " x " + p.height); }
        foreach (var x in Resources.FindObjectsOfTypeAll<Texture2D>().Where(q => q.width >= 1280 && q.height >= 700 && q.width > q.height * 1.4f && q.width < q.height * 2.5f).OrderBy(q => q.name)) W("  BIG " + x.name + " " + x.width + " x " + x.height);
    }
    // One picture of every window that is shown outside the menu.
    IEnumerator HudTest()
    {
        int perf = PerfLevel.Value, show = InputShow.Value, limit = NetLimit.Value; bool wreck = NetWreck.Value, film = NetIntro.Value; Config.SaveOnConfigSet = false; PerfLevel.Value = 3; InputShow.Value = 1; Func<string, IEnumerator> shot = n => StyleShot("hud_" + n); LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0);
        PracticeRacers.Value = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(20, () => CanGoBack); autopilot = true; yield return new WaitForSecondsRealtime(3f); MarkSection(); yield return new WaitForSecondsRealtime(1.6f); savedAt = Time.unscaledTime; W("  HUD lettering: " + (ReferenceEquals(raceFace, null) ? "never found" : raceFace == null ? "gone" : raceFace.name + ", dynamic " + raceFace.dynamic + ", names " + string.Join("/", raceFace.fontNames)) + ", in use " + (rowStyle == null || rowStyle.font == null ? "none" : rowStyle.font.name) + ", chosen font " + LookFont.Value + " | here: " + string.Join(", ", Resources.FindObjectsOfTypeAll<Font>().Select(q => q.name).ToArray())); yield return shot("practice"); { int bar = BarShow.Value; bool played = jukeOn; BarShow.Value = 1; if (!played) JukeSwitch(true); yield return NetWait(12, () => barIn > 0.9f); yield return new WaitForSecondsRealtime(1.5f); W("  HUD music card " + barIn.ToString("F1")); Toast("NOT SAVED", "Practice: your story and lap records aren't changed. Ghosts are saved."); yield return shot("music"); toast = null; if (!played) JukeSwitch(false); BarShow.Value = bar; } testPad = true; testKind = 1; yield return shot("pad"); testPad = null; testRewind = true; yield return new WaitForSecondsRealtime(0.5f); yield return shot("rewind"); testRewind = false; ForgetSection(false); yield return new WaitForSecondsRealtime(0.5f);
        yield return TravelNow("MENU - MAIN MENU", null); NetBegin(1); friend.speed = 60; NetWreck.Value = true; NetIntro.Value = true; NetBots.Value = 3; NetLaps.Value = 2; NetLimit.Value = 30; cup = null; trainPick = false; yield return NetWait(8, () => netPlayers.Count > 0 && StartProblem == null); AskTrackPics(); yield return NetWait(15, () => trackPics.Count > 0); HostRace(); yield return NetWait(5, () => netState == NetState.Loading); yield return null; yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "style_hud_loading.png")); W("  HUD loading page, picture " + HasPic(raceTrack) + ", film " + netFilm); yield return NetWait(25, () => netFilm); if (netFilm) { yield return new WaitForSecondsRealtime(1f); yield return shot("film"); netIntro = false; }
        yield return NetWait(45, () => netState == NetState.Racing); autopilot = true; yield return new WaitForSecondsRealtime(4f); yield return shot("race"); var me = MyCar; if (me != null) me.Car.Hull = 0.01f; yield return NetWait(8, () => retireMenu != null || watching); yield return new WaitForSecondsRealtime(1f); yield return shot("out"); yield return NetWait(12, () => watching); limitEnd = NetNow + 24; yield return new WaitForSecondsRealtime(1f); yield return shot("watch"); W("  HUD done, watching=" + watching + ", look " + styleNames[LookStyle.Value]);
        NetEnd(); PerfLevel.Value = perf; InputShow.Value = show; NetLimit.Value = limit; NetWreck.Value = wreck; NetIntro.Value = film; autopilot = false; Config.SaveOnConfigSet = true; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
