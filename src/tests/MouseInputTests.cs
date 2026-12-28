using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using GS = GraphicsEditor.GraphicsSettings;

// Tests for MouseInput.cs. Not part of the download.
public partial class XFPerfFix
{
    static string DigitsOf(Row r) { var m = Regex.Match(r.value().Replace(",", ""), @"\d+"); return m.Success ? m.Value : ""; }
    IEnumerator MouseTest()
    {
        var bad = rows.Where(q => q.change != null && q.type == null && Regex.IsMatch(q.value(), @"^\d+(%|$| km/h)")).Select(q => q.label); W("  MOUSE options to type in=" + rows.Count(q => q.type != null) + " | numbers without typing: " + string.Join(", ", bad));
        page = 1; selected = 0; OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); int keep = topSpeed;
        Func<string, Rect> find = l => { var r = rows.First(q => q.label == l && q.page == page); return r.valueAt; }; Action<Vector2> press = p => { testMouse = p; testClick = true; };
        selected = rows.FindIndex(q => q.label == "Top speed"); yield return new WaitForSecondsRealtime(0.2f); var z = find("Top speed"); press(z.center); yield return null; yield return null; W("  MOUSE clicked the number: typing=" + (typing == null ? "nothing" : typing.label)); testMouse = null; typed = "137"; yield return new WaitForSecondsRealtime(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "typing.png")); yield return new WaitForSecondsRealtime(0.3f);
        FinishTyping(); W("  MOUSE typed 137: top speed=" + topSpeed); StartTyping(rows[selected]); typed = "99999"; FinishTyping(); W("  MOUSE typed too much: top speed=" + topSpeed); topSpeed = 130; yield return new WaitForSecondsRealtime(0.2f); z = find("Top speed"); press(new Vector2(z.xMax - 4, z.center.y)); yield return null; yield return null; W("  MOUSE right arrow from 130: " + topSpeed); topSpeed = keep;
        page = 1; PageChanged(); selected = rows.FindIndex(q => q.page == 1); yield return new WaitForSecondsRealtime(0.3f); float top0 = scrollAt; testMouse = new Vector2(listArea.x + 60, listArea.yMax - 8); for (int k = 0; k < 30; k++) yield return null; string low = rows[selected].label; float top1 = scrollAt; testMouse = new Vector2(listArea.x + 60, listArea.y + scrollLine * 1.6f); for (int k = 0; k < 30; k++) yield return null;
        W("  MOUSE pointing at the bottom and top for 30 frames each: list moved=" + (top1 != top0 || scrollAt != top0) + " (" + low + ", then " + rows[selected].label + "), can scroll=" + scrollMax.ToString("F0")); ScrollBy(3); yield return null; float s1 = scrollAt; dragScroll = scrollAt; dragFrom = 500; DragTo(500 - 60); float s2 = scrollAt; dragging = false; W("  MOUSE wheel moved the list " + (s1 - top0).ToString("F0") + " (3 rows=" + (3 * scrollLine).ToString("F0") + "), pulling it up 60 moved " + (s2 - s1).ToString("F0"));
        testMouse = null; yield return new WaitForSecondsRealtime(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "scroll.png")); yield return new WaitForSecondsRealtime(0.4f); followRow = true; yield return null; yield return null; W("  MOUSE keys take over again: list follows=" + (scrollAt != s2 || scrollMax == 0));
        page = 0; PageChanged(); var pre = rows.First(q => q.label == "Preset"); string my = MyGraphics.Value; selected = rows.IndexOf(pre); yield return new WaitForSecondsRealtime(0.3f); var before1 = pre.valueAt; string seen1 = pre.value(); bool still = true, listed = false; for (int k = 0; k < 5; k++) { press(new Vector2(before1.xMax - 5, before1.center.y)); yield return null; yield return null; listed |= popRow != null; seen1 += " > " + pre.value(); still &= pre.valueAt == before1; if (k == 1) { yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "arrows.png")); yield return new WaitForSecondsRealtime(0.3f); } }
        W("  MOUSE five clicks on one spot: " + seen1 + " | arrows stayed put=" + still + " list opened by accident=" + listed); press(before1.center); yield return null; yield return null; W("  MOUSE clicked the text: list open=" + (popRow != null)); popRow = null; testMouse = null; UsePreset(0); MyGraphics.Value = my;
        page = 0; press(spots.First(q => q.click != null && q.r.y < 100 * MenuUnit).r.center); yield return null; yield return null; testMouse = null; W("  MOUSE first tab: page=" + page); page = 3; selected = rows.FindIndex(q => q.label == "Pick a track"); PageChanged(); OpenGrid(); yield return new WaitForSecondsRealtime(0.3f); int before = PracticeRacers.Value;
        var cell = spots[13]; testMouse = cell.r.center; yield return null; yield return null; W("  MOUSE over a track: " + GridTrack + ", spots=" + spots.Count); press(spots[spots.Count - 2].r.center); yield return null; yield return null; W("  MOUSE racers button: " + before + " -> " + PracticeRacers.Value); PracticeRacers.Value = before; testMouse = null; OpenMenu(false);
    }
}
