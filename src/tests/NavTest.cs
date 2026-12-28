using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class XFPerfFix
{
    // Walks through every page entry by entry, down and up, the way the stick does: every line exactly once, in order, and no category opens by itself.
    IEnumerator NavTest()
    {
        string keep = OpenStore.Value; int bad = 0; var all = tabs.Concat(new[] { FixPage, LookPage, ShortPage }).ToArray(); OpenMenu(true); filter = 0;
        foreach (bool open in new[] { false, true }) foreach (int p in all)
        {
            page = p; selected = FirstOn(p); PageChanged(); SetAll(p, open); string cats = OpenStore.Value; int shown = rows.Count(q => Shown(q)), first = selected; var seen = new List<int> { selected }; for (int i = 0; i < 200; i++) { MoveSelected(1); if (selected == first) break; seen.Add(selected); } bool down = seen.Count == shown && seen.Distinct().Count() == shown && seen.SequenceEqual(seen.OrderBy(q => q)); int back = 0; for (int i = 0; i < 200; i++) { MoveSelected(-1); back++; if (selected == first) break; } bool ok = down && back == shown && OpenStore.Value == cats && rows[selected].page == p; if (!ok) bad++;
            W("  NAV page " + p + (open ? " expanded" : " minimized") + ": lines " + shown + ", walked down " + seen.Count + ", up " + back + ", categories untouched=" + (OpenStore.Value == cats) + (ok ? "" : " WRONG"));
        }
        foreach (int p in all) SetAll(p, false);
        foreach (var f in rows.Where(q => q.folder != null && q.folder != AllFolders && (q.hide == null || !q.hide())).ToList()) { page = f.page; selected = rows.IndexOf(f); PageChanged(); int before = rows.Count(q => Shown(q)); f.press(); int more = rows.Count(q => Shown(q)); bool stays = rows[selected] == f; MoveSelected(1); bool into = rows[selected].inFolder && rows[selected].section == f.folder; MoveSelected(-1); f.press(); bool shut = rows.Count(q => Shown(q)) == before; if (!(more > before && stays && into && shut)) { bad++; W("  NAV category " + f.label + " WRONG: " + before + " > " + more + ", stays " + stays + ", next inside " + into + ", closes " + shut); } }
        page = 0; selected = rows.FindIndex(q => q.label == "Ghost color"); page = rows[selected].page; PageChanged(); bool jump = Shown(rows[selected]); if (!jump) bad++; W("  NAV jump from the search opens the category=" + jump); foreach (int p in all) SetAll(p, false);
        // the same through the real way in: the stick held down
        page = 0; selected = FirstOn(0); PageChanged(); yield return null; string at = ""; for (int i = 0; i < 6; i++) { testDown = true; yield return null; yield return null; testDown = false; yield return new WaitForSecondsRealtime(0.12f); at += rows[selected].label + ", "; } W("  NAV pressing down six times: " + at + "open: " + (OpenStore.Value == "" ? "none" : OpenStore.Value)); if (OpenStore.Value != "") bad++;
        ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "nav_closed.png")); yield return new WaitForSecondsRealtime(0.5f); var up = rows.First(q => q.page == 0 && q.folder == "UPSCALING"); selected = rows.IndexOf(up); SetOpen(up, true); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "nav_open.png")); yield return new WaitForSecondsRealtime(0.5f); page = MusicPage; selected = FirstOn(page); PageChanged(); SetAll(page, true); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "nav_all.png")); yield return new WaitForSecondsRealtime(0.5f);
        // a button that seems to be held for good must not make the menu deaf
        var rp = Rewired.ReInput.players.GetPlayer(0); Func<string> held = () => { string h; ownRead = true; try { h = HeldNow(rp); } finally { ownRead = false; } return h ?? "nothing"; }; string idle = held(); testHeld = "Select"; string first1 = held(); testAway = true; held(); testAway = false; string away = held(); yield return new WaitForSecondsRealtime(0.2f); string still = held(); testHeld = null; held(); testHeld = "Select"; string again = held(); yield return new WaitForSecondsRealtime(5.3f); string late = held(); testHeld = null; bool good = idle == "nothing" && first1 == "Select" && away == "nothing" && still == "nothing" && again == "Select" && late == "nothing"; if (!good) bad++; W("  NAV held button: idle " + idle + ", held " + first1 + ", after coming back " + away + "/" + still + ", let go and held again " + again + ", after 5 s " + late + (good ? "" : " WRONG"));
        try { W("  NAV keys that count as Select: " + string.Join(", ", rp.controllers.maps.GetAllMaps(Rewired.ControllerType.Keyboard).SelectMany(m => m.AllMaps).Where(e => Rewired.ReInput.mapping.GetAction(e.actionId).name == "Select").Select(e => e.keyCode.ToString()).Distinct().ToArray()) + "; as L2: " + string.Join(", ", rp.controllers.maps.GetAllMaps(Rewired.ControllerType.Keyboard).SelectMany(m => m.AllMaps).Where(e => Rewired.ReInput.mapping.GetAction(e.actionId).name == "L2").Select(e => e.keyCode.ToString()).Distinct().ToArray())); } catch (Exception e) { W("  NAV keys: " + e.Message); }
        foreach (int p in all) SetAll(p, false); foreach (var q in keep.Split('|')) if (q != "") openCats.Add(q); CatsChanged(); OpenMenu(false); W("  NAV " + (bad == 0 ? "everything ok" : bad + " WRONG"));
    }
    static bool testDown;
}
