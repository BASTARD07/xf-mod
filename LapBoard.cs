using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// The list of best laps on the left, in two groups: laps from a stop and laps that cross the line at full speed. The game's own list mixes both, so a lap from a stop never gets into it.
public partial class XFPerfFix
{
    class BoardLap { public bool fly; public string car, day; public float time; public float at = -99; } static readonly List<BoardLap> board = new List<BoardLap>(); static string boardTrack; static ConfigEntry<int> LapList; static readonly string[] lapLists = { "BY START TYPE", "GAME'S OWN", "OFF" };
    static string BoardFolder { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, testRun ? "LapTimes test" : "LapTimes"); } } static string BoardFile(string track) { return Path.Combine(BoardFolder, GhostName(track) + ".txt"); }
    static string BoardLine(BoardLap q) { return (q.fly ? "F" : "S") + "|" + q.car + "|" + q.time.ToString("R", CultureInfo.InvariantCulture) + "|" + q.day; }
    static BoardLap BoardRead(string line) { var p = line.Split('|'); float t; return p.Length == 4 && (p[0] == "F" || p[0] == "S") && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out t) && t > 0 && t < 36000 ? new BoardLap { fly = p[0] == "F", car = p[1], time = t, day = p[3] } : null; }
    static List<BoardLap> BoardOf(string track) { try { string f = BoardFile(track); return File.Exists(f) ? File.ReadAllLines(f).Select(BoardRead).Where(q => q != null).ToList() : new List<BoardLap>(); } catch (Exception e) { I.Logger.LogError("Lap times: " + e.Message); boardBroken.Add(track); return new List<BoardLap>(); } }
    static readonly HashSet<string> boardBroken = new HashSet<string>();   // could not be read: not written over either
    static bool BoardSave(string track, List<BoardLap> l) { if (boardBroken.Contains(track)) return false; try { string f = BoardFile(track); if (l.Count == 0) { if (File.Exists(f)) File.Delete(f); return true; } Directory.CreateDirectory(BoardFolder); File.WriteAllLines(f + ".new", l.Select(BoardLine).ToArray()); if (File.Exists(f)) File.Replace(f + ".new", f, null); else File.Move(f + ".new", f); return true; } catch (Exception e) { I.Logger.LogError("Lap times: " + e.Message); return false; } }
    static void BoardSort(List<BoardLap> l) { var s = l.OrderBy(q => q.time).ToList(); l.Clear(); foreach (bool fly in new[] { false, true }) l.AddRange(s.Where(q => q.fly == fly).Take(20)); }
    // The best laps kept as ghosts belong in the list too: they may be older than it.
    static void LoadBoard(string track)
    {
        boardTrack = track; board.Clear(); board.AddRange(BoardOf(track)); bool more = false; foreach (var d in bests.all.Values) if (!board.Any(q => q.fly == Flying(d) && q.car == d.car && Mathf.Abs(q.time - d.lap) < 0.002f)) { board.Add(new BoardLap { fly = Flying(d), car = d.car, time = d.lap, day = "" }); more = true; } BoardSort(board); if (more) BoardSave(track, board);
    }
    static void BoardAdd(string track, Drive d) { if (boardTrack != track) LoadBoard(track); if (board.Any(q => q.fly == Flying(d) && q.car == d.car && Mathf.Abs(q.time - d.lap) < 0.0005f)) return; board.Add(new BoardLap { fly = Flying(d), car = d.car, time = d.lap, day = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), at = Time.unscaledTime }); BoardSort(board); BoardSave(track, board); }
    // Deleting best laps takes their times out of the list as well, and bringing them back returns them.
    static void BoardTake(IEnumerable<ShelfLap> gone, string to)
    {
        var kept = new List<string>(); foreach (var g in gone.GroupBy(q => q.track)) { var cars = new HashSet<string>(g.Select(q => q.car)); var l = BoardOf(g.Key); var out_ = l.Where(q => cars.Contains(q.car)).ToList(); if (out_.Count == 0) continue; kept.AddRange(out_.Select(q => g.Key + "\t" + BoardLine(q))); BoardSave(g.Key, l.Except(out_).ToList()); } if (kept.Count > 0) File.WriteAllLines(Path.Combine(to, "times.txt"), kept.ToArray());
    }
    static void BoardReturn(string from, Func<ShelfLap, bool> which)
    {
        string f = Path.Combine(from, "times.txt"); if (!File.Exists(f)) return; var rest = new List<string>(); foreach (var g in File.ReadAllLines(f).Select(q => q.Split('\t')).Where(q => q.Length == 2).GroupBy(q => q[0])) { var l = BoardOf(g.Key); foreach (var q in g) { var b = BoardRead(q[1]); if (b == null) continue; if (!which(new ShelfLap { track = g.Key, car = b.car, fly = b.fly, lap = b.time })) { rest.Add(q[0] + "\t" + q[1]); continue; } if (!l.Any(z => z.fly == b.fly && z.car == b.car && Mathf.Abs(z.time - b.time) < 0.0005f)) l.Add(b); } BoardSort(l); if (!BoardSave(g.Key, l)) foreach (var q in g) if (!rest.Contains(q[0] + "\t" + q[1])) rest.Add(q[0] + "\t" + q[1]); } if (rest.Count == 0) File.Delete(f); else File.WriteAllLines(f, rest.ToArray());
    }

    // ------------------------------------------------------------ on the screen, exactly where the game's list was
    static SideBarInfoUI sideBar; static float sideNext, boardEnd, netEnd;   // the windows on the left stand under each other: best laps, players, ghost
     static bool sideHidden; static Vector2 sideAt; static readonly HarmonyLib.AccessTools.FieldRef<SideBarInfoUI, bool> sideRecords = Soft.Ref<SideBarInfoUI, bool>("RecordsMode");
    static bool BoardOn { get { return sideBar != null && sideRecords(sideBar) && LapList.Value == 0 && !RealRace && TrialRun && ghostTrack != null; } }
    static void WatchBoard()
    {
        if (Time.unscaledTime < sideNext) return; sideNext = Time.unscaledTime + 0.25f; if (sideBar == null) { sideHidden = false; if (TrialRun) sideBar = FindAnyObjectByType<SideBarInfoUI>(); } if (sideBar == null || !sideRecords(sideBar) || sideBar.LapItens == null || sideBar.LapItens.Count == 0) return;
        if (!sideHidden && sideBar.LapItens[0] != null) { var rt = sideBar.LapItens[0].GetComponent<RectTransform>(); var canvas = sideBar.GetComponentInParent<Canvas>(); if (rt != null && canvas != null) { var c = new Vector3[4]; rt.GetWorldCorners(c); var cam = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera; var p = RectTransformUtility.WorldToScreenPoint(cam, c[1]); sideAt = new Vector2(p.x, Screen.height - p.y); } }
        bool hide = netRace && !netTrain /* the fastest laps of the track say nothing in a race against friends */ || LapList.Value == 2 || LapList.Value == 0 && ghostTrack != null && !RealRace; if (hide == sideHidden) return; sideHidden = hide; foreach (var q in sideBar.LapItens) if (q != null) q.gameObject.SetActive(!hide);
    }
    void DrawBoard()
    {
        boardEnd = 0; if (menuOpen || !BoardOn || !sideHidden) return; var m = RaceManager.CurrentRaceManager; if (m == null || !m.Started || m.PlayerCar1 == null || m.PlayerCar1.RaceComplete) return; float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), w = 330 * u, line = 26 * u, x = 24 * u, y = sideAt.y > 40 && sideAt.y < Screen.height * 0.6f ? sideAt.y : 226 * u, h = line * 8 + 16 * u; bool wrap = rowStyle.wordWrap; var font = rowStyle.font; rowStyle.wordWrap = false; float k = RaceFont();
        Fill(new Rect(x, y, w, h), new Color(0.04f, 0.05f, 0.08f, 0.8f)); Fill(new Rect(x, y, 3 * u, h), Accent); float ly = y + 5 * u; var dim = new Color(0.76f, 0.79f, 0.85f); foreach (bool fly in new[] { false, true })
        {
            bool now = fly == flyNow; if (now) Fill(new Rect(x + 3 * u, ly, w - 3 * u, line * 4), new Color(1, 1, 1, 0.07f)); Draw(new Rect(x + 14 * u, ly, w - 28 * u, line), fly ? "ROLLING START" : "STARTING LINE", now ? Accent : dim, TextAnchor.MiddleLeft, 15 * u * k, true); ly += line; var l = board.Where(q => q.fly == fly).ToList(); int mine = l.FindIndex(q => q.car == carNow);
            for (int i = 0; i < 3; i++) { int at = i == 2 && mine > 2 ? mine : i; var r = new Rect(x + 14 * u, ly, w - 28 * u, line); ly += line; if (at >= l.Count) { Draw(r, (i + 1) + "   -", new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, 16 * u * k); continue; } var q = l[at]; bool fresh = Time.unscaledTime - q.at < 8f; var c = fresh ? AsWords(BestTint) : now ? Color.white : dim; Draw(r, (at + 1) + "   " + CarWords(q.car), c, TextAnchor.MiddleLeft, 16 * u * k, fresh); Draw(r, Clock(q.time), c, TextAnchor.MiddleRight, 16 * u * k, fresh || at == 0); }
            ly += 6 * u;
        }
        rowStyle.wordWrap = wrap; rowStyle.font = font; boardEnd = y + h;
    }
    // A normal race with other cars: the game's list of racers has to be there exactly as always, whatever is chosen for the lap list. Then a time trial, where the new list belongs.
    IEnumerator BoardTest()
    {
        int racers = PracticeRacers.Value, list0 = LapList.Value; var type0 = SingleRaceMenu.MenuType; string scene = tracks.First(q => q.EndsWith("Beach")); foreach (bool trial in new[] { false, true }) foreach (int choice in trial ? new[] { 0, 1 } : new[] { 0, 2 })
        {
            LapList.Value = choice; PracticeRacers.Value = trial ? 0 : 7; yield return TravelNow(scene, trial ? SingleRaceMenu.Type.TimeTrial : SingleRaceMenu.Type.SingleRace); SingleRaceMenu.MenuType = trial ? SingleRaceMenu.Type.TimeTrial : SingleRaceMenu.Type.SingleRace; practice = false; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 16f) yield return null; var s = FindAnyObjectByType<SideBarInfoUI>();
            W("  BOARD " + (trial ? "time trial" : "normal race") + ", lap list " + lapLists[choice] + ": racers shown " + (s == null ? -1 : s.Itens.Count(q => q != null && q.gameObject.activeInHierarchy)) + ", first \"" + (s == null ? "" : s.Itens[0].Ui_text[0].text) + "\", game's lap list shown " + (s == null ? -1 : s.LapItens.Count(q => q != null && q.gameObject.activeInHierarchy)) + ", new list shown=" + (BoardOn && sideHidden && boardEnd > 0)); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "board_" + (trial ? "trial" : "race") + choice + ".png")); yield return new WaitForSecondsRealtime(0.4f); practice = true;
        }
        LapList.Value = list0; PracticeRacers.Value = racers; SingleRaceMenu.MenuType = type0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    static void SetupBoard(ConfigFile cfg)
    {
        LapList = cfg.Bind("Practice", "LapList", 0, new ConfigDescription("The list of best laps on the left: 0 laps from a stop and at full speed apart, 1 the game's own list, 2 none.", new AcceptableValueRange<int>(0, 2)));
        rows.Insert(rows.FindIndex(q => q.label == "Lap time difference") + 1, new Row { section = "GHOST", label = "Lap list", help = "The list on the left. STARTING LINE: from standing still. ROLLING START: already moving at the line. GAME'S OWN: your five fastest laps.", value = () => lapLists[LapList.Value], change = d => LapList.Value = (LapList.Value + d + 3) % 3, list = () => lapLists, now = () => LapList.Value, pick = q => LapList.Value = q, reset = () => LapList.Value = 0 });
    }
}
