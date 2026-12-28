using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Tests for MenuOrder.cs. Not part of the download.
public partial class XFPerfFix
{
    // Every page once as the player sees it, and every entry measured: does its name run into its value, does its help fit?
    IEnumerator PolishTest()
    {
        int w0 = Screen.width, h0 = Screen.height; var m0 = Screen.fullScreenMode; Action<string> shot = n => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "page_" + n + ".png"));
        foreach (bool small in new[] { false, true })
        {
            if (small) { Screen.SetResolution(1440, 900, m0); yield return new WaitForSecondsRealtime(1f); } OpenMenu(true); string kind = small ? "small_" : ""; int wide = 0, tall = 0; float need = 0;
            foreach (int p in tabs) { page = p; PageChanged(); selected = FirstOn(p); yield return new WaitForSecondsRealtime(0.35f); shot(kind + pages[p].Replace(" ", "").ToLower()); yield return new WaitForSecondsRealtime(0.35f); if (rows.Count(q => q.page == p) > 18 && !small) { selected = rows.FindLastIndex(q => q.page == p && (q.hide == null || !q.hide())); yield return new WaitForSecondsRealtime(0.2f); shot(pages[p].Replace(" ", "").ToLower() + "2"); yield return new WaitForSecondsRealtime(0.35f); } }
            if (!small) { foreach (var name in new[] { "Upscaling", "Ghost car", "Song list" }) { selected = rows.FindIndex(q => q.label == name); page = rows[selected].page; PageChanged(); yield return new WaitForSecondsRealtime(0.35f); shot("in_" + name.Replace(" ", "").ToLower()); yield return new WaitForSecondsRealtime(0.35f); } int st = LookStyle.Value; LookStyle.Value = 1; yield return new WaitForSecondsRealtime(0.35f); shot("basic"); yield return new WaitForSecondsRealtime(0.35f); LookStyle.Value = st; }
            float u = MenuUnit; foreach (var r in rows.Where(q => q.page != ShortPage))
            {
                bool live = r.page == 0; float w = MenuWide * u; string v = ""; try { v = r.value == null ? "" : r.value(); } catch { } rowStyle.wordWrap = false; float a = TextWidth(r.label, 19 * u, true), b = TextWidth(v, 19 * u, true), room = w - (r.at != null ? 98 : 24) * u - 24 * u - (r.change != null ? 2 : 1) * (ArrowWidth + 7) * u - 12 * u; if (a + b > room) { wide++; W("  PAGES too wide" + (small ? " (small)" : "") + ": " + r.label + " = " + v); }
                rowStyle.wordWrap = true; Face(false); rowStyle.fontSize = FontPx(17 * u); rowStyle.fontStyle = FontStyle.Normal; float h = rowStyle.CalcHeight(new GUIContent(r.help ?? ""), w - 48 * u) / u; Face(true); need = Mathf.Max(need, h); if (h > (live ? 47 : r.notice != null ? 79 : 131)) { tall++; W("  PAGES help is long" + (small ? " (small)" : "") + ": " + r.label + " " + h.ToString("F0")); }
                string note = null; try { note = r.note == null ? null : r.note(); } catch { } if (live && note != null) { rowStyle.wordWrap = false; string all = r.wholeNote ? note : v + ": " + note; if (TextWidth(all, 16 * u, false) > w - 48 * u) W("  PAGES note is long" + (small ? " (small)" : "") + ": " + r.label + ": " + all); rowStyle.wordWrap = true; }
            }
            W("  PAGES " + (small ? "1440x900" : "normal") + ": too wide " + wide + ", long help " + tall + ", tallest " + need.ToString("F0") + " | tabs " + string.Join(", ", tabs.Select(q => pages[q] + " " + rows.Count(z => z.page == q)).ToArray())); OpenMenu(false);
        }
        Screen.SetResolution(w0, h0, m0); yield return new WaitForSecondsRealtime(0.8f);
        W("  PAGES order: " + (orderFaults.Count == 0 ? "every entry has its place" : string.Join("; ", orderFaults.ToArray())));
        // an old saved key finds its entry again, and a message shows beside the entry while the menu is open
        foreach (var id in new[] { "row:1/GOING BACK (PRACTICE)/Back to the start line", "row:1/GHOST/Marker over the ghost", "row:1/IN THE CAR/Acceleration", "row:1/ON FOOT/Acceleration", "row:2/SOUND/Cars" }) { var r = RowOfOldId(id); W("  PAGES old key " + id + " -> " + (r == null ? "LOST" : pages[r.page] + " / " + r.section + " / " + r.label)); }
        OpenMenu(true); page = 5; PageChanged(); selected = FirstOn(5); Toast("NOT POSSIBLE", "Only a test: Steam is not running."); yield return new WaitForSecondsRealtime(0.3f); W("  PAGES message beside the entry=" + Telling); shot("message"); yield return new WaitForSecondsRealtime(0.4f); toast = null; OpenMenu(false); W("  PAGES presets use " + (PresetUp == 1 ? "DLSS" : PresetUp == 2 ? "XeSS" : "no upscaling") + " on " + SystemInfo.graphicsDeviceName);
    }
}
