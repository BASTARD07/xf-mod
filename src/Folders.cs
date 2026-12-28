using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Pages with many entries are grouped: what is used all the time stays on the page, the rest sits in categories. A category opens downward in the list when it is pressed, and only then: moving past one never opens it.
public partial class XFPerfFix
{
    static bool ByCost { get { return page == 0 && filter == 1; } }   // the list by cost is one list on purpose
    static BepInEx.Configuration.ConfigEntry<string> OpenStore; static readonly HashSet<string> openCats = new HashSet<string>(); const string AllFolders = "*";
    static string CatKey(Row r) { return r.page + "/" + (r.folder ?? r.section); }
    static bool IsOpen(Row r) { return openCats.Contains(CatKey(r)); }
    static bool InView(Row r) { return ByCost ? r.folder == null : r.folder != null || !r.inFolder || IsOpen(r); }
    static void SetOpen(Row f, bool open) { if (f.folder == AllFolders) { SetAll(f.page, open); return; } if (open ? !openCats.Add(CatKey(f)) : !openCats.Remove(CatKey(f))) return; CatsChanged(); }
    static void SetAll(int p, bool open) { foreach (var f in rows.Where(q => q.page == p && q.folder != null && q.folder != AllFolders)) if (open) openCats.Add(CatKey(f)); else openCats.Remove(CatKey(f)); CatsChanged(); }
    static bool AnyOpen(int p) { return openCats.Any(q => q.StartsWith(p + "/")); }
    static void CatsChanged() { if (OpenStore != null) OpenStore.Value = string.Join("|", openCats.OrderBy(q => q, StringComparer.Ordinal).ToArray()); foreach (var r in rows) if (r.folder == AllFolders) r.label = AnyOpen(r.page) ? "MINIMIZE ALL" : "EXPAND ALL"; followRow = true; }
    // Whatever jumps to an entry, such as the search or a shortcut, finds its category open.
    static void ShowSelected() { if (rows == null || selected < 0 || selected >= rows.Count) return; var r = rows[selected]; if (r.page == page && r.inFolder && !ByCost && !IsOpen(r)) { openCats.Add(CatKey(r)); CatsChanged(); } }
    static void MoveSelected(int d) { for (int k = 0; k < rows.Count; k++) { selected = (selected + d + rows.Count) % rows.Count; if (Shown(rows[selected])) break; } }
    void Chevron(Rect r, bool open, Color c, float size) { if (!open) { Draw(r, ">", c, TextAnchor.MiddleCenter, size, true); return; } var m = GUI.matrix; GUIUtility.RotateAroundPivot(90f, r.center); Draw(r, ">", c, TextAnchor.MiddleCenter, size, true); GUI.matrix = m; }

    // What a category says about itself on the page: the value of its most important entry.
    static readonly Dictionary<string, string> folderShows = new Dictionary<string, string> { { "SCREEN", "Screen resolution" }, { "UPSCALING", "Upscaling" }, { "FRAME RATE", "FPS limit" }, { "SHADOWS", "Shadows" }, { "SONGS", "Music source" }, { "GHOST", "Ghost car" }, { "PERFORMANCE DISPLAY", "On-screen numbers" }, { "INPUT DISPLAY", "Show my inputs" }, { "NOW PLAYING BAR", "Show the bar" } };
    static string KeysSet(List<Row> l) { int n = quicks.Count(q => q.row != null && l.Contains(q.row) && (q.key != KeyCode.None || q.pad != "")); return n == 0 ? "" : n + " SET"; }
    static void FoldShortcuts() { MakeFolders(rows, new HashSet<string>(new[] { "OPEN A LIST", "OPEN A PAGE", "DO AT ONCE" }.Select(q => (char)('0' + ShortPage) + q))); OpenStore = I.Config.Bind("Mod menu", "OpenCategories", "", "Written by the mod: which categories of the menu are open."); foreach (var q in OpenStore.Value.Split('|')) if (rows.Any(z => z.folder != null && CatKey(z) == q)) openCats.Add(q); CatsChanged(); }   // the player's own ones stay on the page
    static void MakeFolders(List<Row> sorted, HashSet<string> closed)
    {
        foreach (var key in closed)
        {
            int p = key[0] - '0'; string sec = key.Substring(1); var mine = sorted.Where(q => q.page == p && q.section == sec).ToList(); if (mine.Count == 0) continue; foreach (var r in mine) r.inFolder = true; string shows; var lead = folderShows.TryGetValue(sec, out shows) ? mine.FirstOrDefault(q => q.label == shows) : null;
            var f = new Row { page = p, section = " ", label = sec, folder = sec, defaultName = () => "" }; f.value = () => p == ShortPage ? KeysSet(mine) : lead != null ? lead.value() : sec == "IN THE CAR" ? CarTuned ? "CHANGED" : "" : sec == "ON FOOT" ? tune.Any(q => q != 100) ? "CHANGED" : "" : ""; f.hide = () => mine.All(q => q.hide != null && q.hide()); f.press = () => SetOpen(f, !IsOpen(f));
            f.help = string.Join(", ", mine.Take(7).Select(q => q.label.Trim()).ToArray()) + (mine.Count > 7 ? " and more." : "."); sorted.Insert(sorted.IndexOf(mine[0]), f);
        }
        foreach (int p in sorted.Where(q => q.folder != null && q.folder != AllFolders).GroupBy(q => q.page).Where(q => q.Count() > 1).Select(q => q.Key).ToList())
        {
            if (sorted.Any(q => q.page == p && q.folder == AllFolders)) continue; int at = p; var all = new Row { page = p, section = " ", label = "EXPAND ALL", folder = AllFolders, defaultName = () => "", value = () => "", help = "Opens or closes every category on this page. Left and right do it for just one." }; all.press = () => SetAll(at, !AnyOpen(at)); sorted.Insert(sorted.FindIndex(q => q.page == p && q.folder != null), all);
        }
    }
}
