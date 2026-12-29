using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Says plainly what touches a player's progress and what does not.
public partial class XFPerfFix
{
    // NOT SAVED: play freely. SAVED: progress goes on as normal. CAREFUL: something can be lost. SAFE: has nothing to do with progress.
    static BepInEx.Configuration.ConfigEntry<bool> MenuKnown;   // until the menu has been opened once, the main menu says how
    static void SetupNotices()
    {
        MenuKnown = I.Config.Bind("Menu", "OpenedBefore", false, "Written by the mod. Until the menu has been opened once, the main menu shows how to open it.");
        Action<Row, string, string> say = (r, kind, text) => { r.notice = kind; r.noticeText = text; };
        foreach (var r in rows.Where(q => q.page == FixPage || q.label == "Fixes and changes" || q.label == "See every change")) say(r, "SAFE", "Never changes your progress, on or off.");
        foreach (var r in rows.Where(q => q.section == "ON FOOT" && !q.label.StartsWith("Reset"))) say(r, "SAVED", "Story and challenge progress is still saved while you use this.");
        foreach (var r in rows.Where(q => q.section == "IN THE CAR" && !q.label.StartsWith("Reset"))) say(r, "SAVED", "Story and cups are saved, lap records are not.");
        Action<string, string, string> named = (label, kind, text) => { var r = rows.FirstOrDefault(q => q.label == label); if (r != null) say(r, kind, text); else I.Logger.LogError("Notice without an option: " + label); };
        named("Safe saves", "CAREFUL", "Best left on. Without it, a crash while saving can lose your save."); named("Fixes and changes", "SAFE", "Save protection stays on, whatever you choose here."); named("Protect my progress", "CAREFUL", "Best left on. Without it, some faults can cost you story progress."); named("Missing rewards", "CAREFUL", "Best left on. Without it, some rewards aren't given out."); named("Keep time trial records", "CAREFUL", "Best left on. Without it, you can lose a new record when you restart.");
        named("Single race", "SAVED", "A normal race. Anything you earn is saved."); named("Time trial", "SAVED", "A normal time trial. Your lap records are saved."); named("Cups", "SAVED", "A normal cup. Anything you win or unlock is saved.");
        named("Proving grounds", "NOT SAVED", "Nothing here is saved. Your story and challenges aren't changed."); named("Pick a track", "NOT SAVED", "Practice never changes your story or unlocks. You can choose whether to save lap records.");
        named("Unlock all for now", "NOT SAVED", "Your save isn't changed. This turns off when you close the game."); named("Unlock all in this save", "CAREFUL", "This changes your save permanently. You can only undo it with a save point.");
        named("Restart", "CAREFUL", "Starts this race or area over. Progress already saved is kept."); named("Quit to main menu", "CAREFUL", "Ends this race or area. Progress already saved is kept.");
        SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) I.StartCoroutine(I.EntryNotice()); };
    }
    static string toast; static float toastUntil; static string toastKind;
    static void Toast(string kind, string text)
    {
        string before = toast; toastKind = kind; toast = text; toastUntil = Time.unscaledTime + 6f; if (menuOpen && (!Telling || tellText == before)) Bubble(kind == "NOT POSSIBLE" || kind == "CAREFUL" ? Tell.No : Tell.Done, kind, text, 6f);   // the bar at the top is hidden behind the menu
    }
    IEnumerator EntryNotice() { yield return null; yield return null; PlaceNotice(false); }
    IEnumerator HintLater() { while (Time.unscaledTime < toastUntil) yield return null; if (SceneManager.GetActiveScene().name == "MENU - MAIN MENU" && !menuOpen && !travelling) PlaceNotice(false); }
    static bool tunedBefore;
    static void PlaceNotice(bool onlyNew)
    {
        string scene = SceneManager.GetActiveScene().name; if (Place(scene) == null)
        {
            if (scene == "MENU - MAIN MENU" && !MenuKnown.Value && !onlyNew) { if (toast != null && Time.unscaledTime < toastUntil && (toastKind == "CAREFUL" || toastKind == "SAVE COPIED")) { I.StartCoroutine(I.HintLater()); return; }   /* a word about the save comes first */ Toast("INFO", "Press " + MenuKey.Value + (MenuPad.Value ? " or press both sticks in" : "") + " to open the mod menu."); toastUntil = Time.unscaledTime + 20f; return; }
            if (visiting != null && scene == "MENU - STORY DAY CHANGE") Toast("NOT SAVED", "Visiting " + visiting + ": nothing here is saved."); else if (toast != null && (toast.StartsWith("Practice") || toast.StartsWith("Car cheats"))) toast = null;
            return;
        }
        if (netRace) { if (!onlyNew) Toast("NOT SAVED", "Online race: your story, cups and lap records aren't changed."); return; }
        if (practice) { if (!onlyNew) Toast("NOT SAVED", visiting != null ? "You are visiting a story day: nothing here is saved." : roamOn ? "Free roam: drive wherever you like. Your story isn't changed." : "Practice: your story and lap records aren't changed. Ghosts are saved."); if (!onlyNew && visiting == null && !roamOn && practiceSolo && PracticeKind == "SAVED") Toast("SAVED", "Practice: lap records are saved. Your story and unlocks aren't changed."); }
        else if (CarTuned && tracks.Contains(scene) && (!onlyNew || !tunedBefore)) Toast("SAVED", "Car cheats are on: lap records aren't saved. Cup and story progress is still saved.");
    }
    static void NoticeMenu(bool open) { if (open) tunedBefore = CarTuned; else PlaceNotice(true); }

    static Color NoticeColor(string k) { return k == "INFO" || k == "ONLINE" ? new Color(0.36f, 0.4f, 0.48f, 0.95f) : k == "NOT POSSIBLE" ? new Color(0.72f, 0.24f, 0.2f, 0.95f) : k == "SAFE" || k == "NOT SAVED" ? new Color(0.2f, 0.62f, 0.36f, 0.95f) : k == "CAREFUL" ? new Color(0.8f, 0.42f, 0.1f, 0.95f) : new Color(0.26f, 0.46f, 0.82f, 0.95f); }
    void DrawNotice(float x, float y, float w, string kind, string text, float u)
    {
        float pw = (kind.Length * 10 + 14) * u; Fill(new Rect(x, y + 2 * u, pw, 19 * u), NoticeColor(kind)); Draw(new Rect(x, y + 1.5f * u, pw, 20 * u), kind, Color.white, TextAnchor.MiddleCenter, 13 * u, true);
        Keys(new Rect(x + pw + 10 * u, y, w - pw - 10 * u, 23 * u), text, Color.white, TextAnchor.MiddleLeft, 15 * u);
    }
    // The same as a wide coloured bar, for where it must not be missed.
    void DrawBanner(float x, float y, float w, float h, string kind, string text, float u)
    {
        var c = NoticeColor(kind); Fill(new Rect(x, y, w, h), new Color(c.r, c.g, c.b, 0.42f)); float kw = (kind.Length * 13 + 26) * u; Fill(new Rect(x, y, kw, h), c); Face(true); Draw(new Rect(x, y, kw, h), kind, Color.white, TextAnchor.MiddleCenter, 18 * u, true);
        Face(false); Draw(new Rect(x + kw + 14 * u, y, w - kw - 22 * u, h), text, Color.white, TextAnchor.MiddleLeft, 16 * u, true); Face(true);   // whole sentences in the plain lettering
    }
    void DrawToast(float u)
    {
        if (toast == null || Time.unscaledTime > toastUntil) return; Face(false); rowStyle.fontSize = FontPx(16 * u); rowStyle.fontStyle = FontStyle.Bold;
        float w = Mathf.Min(Screen.width - 80 * u, rowStyle.CalcSize(new GUIContent(toast)).x + (toastKind.Length * 13 + 66) * u), x = (Screen.width - w) / 2f, y = (LapDiff.Value > 0 && Time.unscaledTime - cardAt < CardEnd || part != Part.None && secSeen ? 190 : 92) * u; { float side = styling ? 6 * u * (1.06f + Lean) : 6 * u; Fill(new Rect(x - side, y - 6 * u, w + 2 * side, 58 * u), Back(0.86f)); } DrawBanner(x, y, w, 46 * u, toastKind, toast, u);
    }
}
