using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Every best lap with its ghost on one screen, opened from "Pick a track": race against one, delete one, those of a track, or all. Deleted laps are only moved aside and can be brought back.
public partial class XFPerfFix
{
    class ShelfLap { public string file, track, car; public bool fly; public float lap; public DateTime when; }
    class ShelfRow { public string track, car; public ShelfLap stand, fly; public DateTime when; }
    static bool shelfGrid; static List<ShelfRow> shelf = new List<ShelfRow>(); static int shelfAt, shelfTop, shelfGone; static string shelfAsk; static float shelfAskAt = -9; static string GoneFolder { get { return Path.Combine(GhostFolder, "Removed"); } }

    static ShelfLap ReadShelf(string f) { try { var d = Drive.From(File.ReadAllBytes(f)); return d == null || d.way.Count < 2 ? null : new ShelfLap { file = f, track = d.track, car = d.car, fly = Flying(d), lap = d.lap, when = File.GetLastWriteTime(f) }; } catch { return null; } }
    static IEnumerable<ShelfLap> LapsIn(string folder) { return !Directory.Exists(folder) ? new ShelfLap[0] : Directory.GetFiles(folder, "*.xfg").Select(ReadShelf).Where(q => q != null); }
    // Each delete has a folder of its own, named after its time, so the last one can be taken back as a whole.
    static string[] GoneFolders { get { return Directory.Exists(GoneFolder) ? Directory.GetDirectories(GoneFolder).Where(q => Directory.GetFiles(q, "*.xfg").Length > 0 || File.Exists(Path.Combine(q, "times.txt"))).OrderByDescending(q => q, StringComparer.Ordinal).ToArray() : new string[0]; } }
    static void ReadShelves()
    {
        try
        {
            var laps = LapsIn(GhostFolder).Where(q => !TrackSecret(q.track)).ToList(); Func<IEnumerable<ShelfLap>, ShelfLap> best = l => l.OrderBy(q => q.lap).FirstOrDefault();
            shelf = laps.GroupBy(q => q.track + "|" + q.car).Select(g => new ShelfRow { track = g.First().track, car = g.First().car, stand = best(g.Where(q => !q.fly)), fly = best(g.Where(q => q.fly)), when = g.Max(q => q.when) }).OrderBy(q => { int i = tracks.IndexOf(q.track); return i < 0 ? 9999 : i; }).ThenBy(q => q.car, StringComparer.Ordinal).ToList(); var last = GoneFolders.FirstOrDefault(); shelfGone = last == null ? 0 : Directory.GetFiles(last, "*.xfg").Length;
        }
        catch (Exception e) { I.Logger.LogError("Ghosts: " + e.Message); }
    }
    static string PlanetOf(string track) { int i = track.IndexOf(" - "); return i > 0 ? track.Substring(0, i) : ""; }
    static string ShelfBest(string track) { var l = shelf.Where(q => q.track == track).SelectMany(q => new[] { q.stand, q.fly }).Where(q => q != null).ToList(); return l.Count == 0 ? "" : " Your best lap: " + Clock(l.Min(q => q.lap)) + "."; }

    // ------------------------------------------------------------ deleting and bringing back
    static int DeleteLaps(Func<ShelfLap, bool> which)
    {
        int n = 0; try
        {
            var l = LapsIn(GhostFolder).Where(which).ToList(); if (l.Count == 0) return 0; string to = Path.Combine(GoneFolder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture)); Directory.CreateDirectory(to); foreach (var q in l) { File.Move(q.file, Path.Combine(to, Path.GetFileName(q.file))); n++; } BoardTake(l, to);
        }
        catch (Exception e) { I.Logger.LogError("Ghosts: " + e.Message); }
        AfterShelf(); return n;
    }
    // Takes back the newest delete that holds such a lap. A better lap driven since then stays.
    static int BringBack(Func<ShelfLap, bool> which)
    {
        int n = 0; try
        {
            foreach (var dir in GoneFolders)
            {
                var l = LapsIn(dir).Where(which).ToList(); if (l.Count == 0 && !File.Exists(Path.Combine(dir, "times.txt"))) continue; foreach (var q in l) { string to = Path.Combine(GhostFolder, Path.GetFileName(q.file)); var now = File.Exists(to) ? ReadShelf(to) : null; if (now != null && now.lap <= q.lap) File.Delete(q.file); else { if (File.Exists(to)) File.Delete(to); File.Move(q.file, to); n++; } } BoardReturn(dir, which);
                if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir); break;
            }
        }
        catch (Exception e) { I.Logger.LogError("Ghosts: " + e.Message); }
        AfterShelf(); return n;
    }
    // The race in the background has to know as well: the laps of its track are read again, and the lap being driven goes on.
    static void AfterShelf() { goneFor = null; if (ghostTrack != null) { ReadLaps(ghostTrack); LoadBoard(ghostTrack); ghostOf = null; liveOn = false; } ReadShelves(); shelfAt = Mathf.Clamp(shelfAt, 0, Mathf.Max(0, ShelfLines - 1)); }

    // ------------------------------------------------------------ using it
    static int ShelfLines { get { return shelf.Count + (shelfGone > 0 ? 1 : 0); } } static ShelfRow ShelfNow { get { return shelfAt < shelf.Count ? shelf[shelfAt] : null; } }
    static void OpenShelf() { ReadShelves(); shelfGrid = true; shelfAsk = null; shelfTop = 0; string t = GridTrack; shelfAt = Mathf.Max(0, shelf.FindIndex(q => q.track == t)); }
    static bool ShelfAsked(string what) { return shelfAsk == what && Time.unscaledTime - shelfAskAt < 4f; }
    static void AskTwice(string what, string words, Action go) { if (ShelfAsked(what)) { shelfAsk = null; go(); } else { shelfAsk = what; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, "DELETE?", words, 4f); } }
    static void SaidGone(int n) { if (n == 0) Bubble(Tell.No, "NOT DELETED", "The laps could not be deleted. Try again.", 4f); else Bubble(Tell.Done, n == 1 ? "1 LAP DELETED" : n + " LAPS DELETED", "You can restore them at the end of the list.", 4f); }
    static void ShelfDelete(int what)
    {
        var r = ShelfNow; if (what < 2 && r == null || shelf.Count == 0) return; string t = r == null ? "" : r.track, c = r == null ? "" : r.car;
        if (what == 0) AskTwice("one" + t + c, "Your best laps on " + TrackName(t) + " with this car. Press again to delete.", () => SaidGone(DeleteLaps(q => q.track == t && q.car == c)));
        else if (what == 1) AskTwice("track" + t, "Your best laps on " + TrackName(t) + " with every car. Press again to delete.", () => SaidGone(DeleteLaps(q => q.track == t)));
        else AskTwice("all", "Your best laps on ALL tracks. Press again to delete.", () => SaidGone(DeleteLaps(q => !TrackSecret(q.track))));
    }
    static void ShelfPress()
    {
        var r = ShelfNow; if (r == null) { if (shelfGone > 0) { int n = BringBack(q => true); Bubble(Tell.Done, n > 0 ? "LAPS RESTORED" : "NOTHING CHANGED", n > 0 ? n + (n == 1 ? " lap is" : " laps are") + " in the list again." : "Your newer laps are faster, so they stay.", 4f); } return; }
        if (!tracks.Contains(r.track)) return; Sure("race" + r.track + r.car, () => { var v = r.car.Split(','); int x, y; if (v.Length == 2 && int.TryParse(v[0], out x) && int.TryParse(v[1], out y) && CarOpen(x)) PracticeCar.Value = r.car; GhostAnyCar.Value = false; GhostShow.Value = 1; Travel(r.track, null); });
    }
    static void UpdateShelf(float x, float y, bool ok, bool back, bool one, bool track, bool all)
    {
        if (back) { shelfGrid = false; shelfAsk = null; return; } int n = ShelfLines; if (n == 0) return; int dy = HoldStep(navY, y); float wheel = Input.mouseScrollDelta.y; if (wheel != 0) dy = wheel > 0 ? -1 : 1; if (dy != 0) { shelfAt = dy > 0 && shelfAt == n - 1 && wheel == 0 ? 0 : dy < 0 && shelfAt == 0 && wheel == 0 ? n - 1 : Mathf.Clamp(shelfAt + dy, 0, n - 1); shelfAsk = null; }
        if (ok) ShelfPress(); else if (one || Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Delete)) ShelfDelete(0); else if (track || Input.GetKeyDown(KeyCode.R)) ShelfDelete(1); else if (all || Input.GetKeyDown(KeyCode.F)) ShelfDelete(2);
    }
    void DrawShelf(float u, Color accent, Color dim)
    {
        int n = ShelfLines, fit = Mathf.Clamp(n, 4, Mathf.Clamp((int)((Screen.height / u - 270) / 41), 6, 16)); shelfTop = Mathf.Clamp(shelfTop, Mathf.Max(0, shelfAt - fit + 1), Mathf.Max(0, Mathf.Min(shelfAt, n - fit)));
        float w = Mathf.Min(Screen.width - 48 * u, 1240 * u), left = (Screen.width - w) / 2f, line = 41 * u, h = 232 * u + fit * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f), x0 = left + 16 * u, full = w - 32 * u; float[] at = { 12 * u, full * 0.36f, full * 0.62f, full * 0.75f, full * 0.88f };
        Fill(new Rect(left, top, w, h), Back(0.95f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 34 * u), "MY GHOSTS", Color.white, TextAnchor.MiddleLeft, 22 * u, true); if (n > fit) Draw(new Rect(left, top + 12 * u, w - 24 * u, 34 * u), (shelfTop + 1) + " to " + (shelfTop + fit) + " of " + n, dim, TextAnchor.MiddleRight, 15 * u);
        var heads = new[] { "TRACK", "CAR", "STARTING LINE", "ROLLING START", "DATE" }; for (int i = 0; i < 5; i++) Draw(new Rect(x0 + at[i], top + 50 * u, full * 0.3f, 24 * u), heads[i], accent, TextAnchor.MiddleLeft, 13 * u, true); bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false;
        if (n == 0) Draw(new Rect(x0 + 12 * u, top + 90 * u, full, 40 * u), "No best laps yet. Drive a lap in practice, and it appears here.", dim, TextAnchor.MiddleLeft, 17 * u);
        for (int k = 0; k < fit && shelfTop + k < n; k++)
        {
            int i = shelfTop + k; bool me = i == shelfAt; var row = new Rect(x0, top + 76 * u + k * line, full, line - 5 * u); if (me) tellBy = row; Fill(row, me ? Chosen(0.34f) : new Color(1, 1, 1, i >= shelf.Count ? 0.1f : 0.05f)); Hot(row, () => { if (shelfAt != i) { shelfAt = i; shelfAsk = null; } }, ShelfPress);
            if (i >= shelf.Count) { Draw(new Rect(x0 + 12 * u, row.y, full, row.height), "RESTORE THE LAST DELETED (" + shelfGone + (shelfGone == 1 ? " LAP)" : " LAPS)"), me ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true); continue; }
            var r = shelf[i]; var c = me ? Color.white : new Color(0.84f, 0.86f, 0.9f); Draw(new Rect(x0 + at[0], row.y, at[1] - at[0] - 8 * u, row.height), PlanetOf(r.track) + ": " + (tracks.Contains(r.track) ? TrackName(r.track) : r.track), c, TextAnchor.MiddleLeft, 16 * u, me); Draw(new Rect(x0 + at[1], row.y, at[2] - at[1] - 8 * u, row.height), CarWords(r.car), c, TextAnchor.MiddleLeft, 16 * u); Draw(new Rect(x0 + at[2], row.y, full * 0.13f, row.height), r.stand == null ? "-" : Clock(r.stand.lap), c, TextAnchor.MiddleLeft, 16 * u); Draw(new Rect(x0 + at[3], row.y, full * 0.13f, row.height), r.fly == null ? "-" : Clock(r.fly.lap), c, TextAnchor.MiddleLeft, 16 * u); Draw(new Rect(x0 + at[4], row.y, full * 0.12f, row.height), r.when.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture), me ? Color.white : dim, TextAnchor.MiddleLeft, 14 * u);
        }
        float fy = top + h - 148 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); var one = ShelfNow; bool any = shelf.Count > 0; Draw(new Rect(left + 24 * u, fy + 8 * u, w - 48 * u, 24 * u), one == null ? any ? "Restores the laps you deleted last. Newer laps that are faster stay." : "" : "The game's own list of lap records is separate and stays as it is.", Color.white, TextAnchor.MiddleLeft, 15 * u);
        var keys = new[] { "X / C", "Y / R", "R2 / F" }; var names = new[] { "DELETE SELECTED", "DELETE TRACK LAPS", "DELETE ALL LAPS" }; var asked = new[] { one != null && ShelfAsked("one" + one.track + one.car), one != null && ShelfAsked("track" + one.track), ShelfAsked("all") }; float bw = (w - 72 * u) / 4f; { var r = new Rect(left + 24 * u, fy + 42 * u, bw, 42 * u); Fill(r, new Color(accent.r, accent.g, accent.b, n > 0 ? 0.35f : 0.06f)); Keys(new Rect(r.x + EdgeRoom * u, r.y, bw, r.height), "A / Enter", accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(r.x + 84 * u, r.y, bw - 90 * u, r.height), one == null && n > 0 ? "RESTORE" : "RACE AGAINST IT", n > 0 ? Color.white : dim, TextAnchor.MiddleLeft, 16 * u, true); if (n > 0) Hot(r, null, ShelfPress); }
        for (int k = 0; k < 3; k++) { int act = k; bool can = any && (k == 2 || one != null); var r = new Rect(left + 24 * u + (k + 1) * (bw + 8 * u), fy + 42 * u, bw, 42 * u); Fill(r, asked[k] ? new Color(0.75f, 0.2f, 0.18f, 0.9f) : can ? DeleteBack : new Color(1, 1, 1, 0.04f)); Fill(new Rect(r.x, r.y, 4 * u, r.height), DeleteEdge); Keys(new Rect(r.x + EdgeRoom * u, r.y, bw, r.height), keys[k], accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(r.x + 84 * u, r.y, bw - 90 * u, r.height), asked[k] ? "PRESS AGAIN" : names[k], can ? Color.white : dim, TextAnchor.MiddleLeft, 16 * u, true); if (can) Hot(r, null, () => ShelfDelete(act)); }
        rowStyle.wordWrap = wrap; Keys(new Rect(left + 24 * u, fy + 98 * u, w - 48 * u, 24 * u), "B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    // With made-up laps in a folder of its own, so none of the player's are touched.
    IEnumerator ShelfTest()
    {
        string mine = GhostFolder, aside = mine + " mine"; bool had = Directory.Exists(mine); if (had) Directory.Move(mine, aside); Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "shelf_" + n + ".png")); Directory.CreateDirectory(mine);
        Action<string, string, bool, float> make = (t, c, fly, lap) => { var d = new Drive { track = t, car = c, lap = lap }; for (int i = 0; i < 40; i++) d.way.Add(new Trace { t = i * 0.05f, rot = Quaternion.identity, speed = fly ? Vector3.forward * 90 : Vector3.zero }); File.WriteAllBytes(GhostFile(t, fly, c), d.ToBytes()); };
        string a = tracks[0], b = tracks[3]; for (int i = 0; i < 18; i++) { make(tracks[i % 9], (i % 3) + "," + (i % 4), false, 40 + i); if (i % 2 == 0) make(tracks[i % 9], (i % 3) + "," + (i % 4), true, 33 + i); }
        page = 3; PageChanged(); OpenMenu(true); OpenGrid(); yield return new WaitForSecondsRealtime(0.8f); shot("grid"); yield return new WaitForSecondsRealtime(0.4f); gridFoot = 3; PressFoot(); int rows0 = shelf.Count, files0 = LapsIn(mine).Count(); yield return new WaitForSecondsRealtime(0.3f); shot("list"); yield return new WaitForSecondsRealtime(0.4f);
        shelfAt = 0; var first = ShelfNow; ShelfDelete(0); int still = LapsIn(mine).Count(); yield return null; shot("ask"); yield return new WaitForSecondsRealtime(0.4f); ShelfDelete(0); W("  SHELF rows " + rows0 + " laps " + files0 + " | first press deletes nothing=" + (still == files0) + " | one: laps " + LapsIn(mine).Count() + ", can come back " + shelfGone);
        string tr = ShelfNow.track; ShelfDelete(1); ShelfDelete(1); W("  SHELF track " + TrackName(tr) + ": left there " + shelf.Count(q => q.track == tr) + ", laps " + LapsIn(mine).Count()); int before = LapsIn(mine).Count(); ShelfDelete(2); ShelfDelete(2); W("  SHELF all: laps " + LapsIn(mine).Count() + ", can come back " + shelfGone); yield return new WaitForSecondsRealtime(0.3f); shot("empty"); yield return new WaitForSecondsRealtime(0.4f);
        make(b, "0,0", false, 1f); shelfAt = 0; ReadShelves(); shelfAt = ShelfLines - 1; ShelfPress(); var kept = LapsIn(mine).FirstOrDefault(q => q.track == b && q.car == "0,0" && !q.fly); W("  SHELF brought back: laps " + LapsIn(mine).Count() + " of " + before + ", a faster new one stays=" + (kept != null && kept.lap == 1f) + ", next to come back " + shelfGone); ShelfDelete(0); shelfAt = 0; ShelfDelete(0); shelfAt = 1; yield return new WaitForSecondsRealtime(4.2f); int n0 = LapsIn(mine).Count(); ShelfDelete(0); W("  SHELF asks again after moving or 4 seconds=" + (LapsIn(mine).Count() == n0));
        { var g = shelf.First(q => q.stand != null); BoardSave(g.track, new List<BoardLap> { new BoardLap { car = g.car, time = 41.5f, day = "x" }, new BoardLap { car = g.car, fly = true, time = 33.25f, day = "x" }, new BoardLap { car = "9,9", time = 40f, day = "x" } }); int t0 = BoardOf(g.track).Count; DeleteLaps(q => q.track == g.track && q.car == g.car); int t1 = BoardOf(g.track).Count; BringBack(q => q.track == g.track && q.car == g.car); var l = BoardOf(g.track); W("  SHELF times in the lap list: " + t0 + ", after deleting this car's " + t1 + ", brought back " + l.Count + ": " + string.Join(" ", l.Select(BoardLine).ToArray())); BoardSave(g.track, new List<BoardLap>()); }
        OpenMenu(false); Directory.Delete(mine, true); if (had) Directory.Move(aside, mine); W("  SHELF own laps back: " + LapsIn(mine).Count() + " files"); ReadShelves();
    }
}
