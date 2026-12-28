using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for Bubble.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator BubbleTest()
    {
        Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "tell_" + n + ".png")); string keep = ShortStore.Value; var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } Action<string> at = l => { var r = rows.First(q => q.label == l && q.page != ShortPage); page = r.page; selected = rows.IndexOf(r); PageChanged(); };
        OpenMenu(true); at("Infinite hull"); yield return null; tryPad = "Select+X"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); W("  TELL first: " + tellKind + " | " + tellTitle + " | " + tellText); shot("done"); yield return new WaitForSecondsRealtime(0.3f); at("Rewind"); yield return null; bool gone = !Telling; tryPad = "Select+X"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); W("  TELL taken already: " + tellKind + " | " + tellTitle + " | " + tellText + " | old message gone after moving=" + gone); shot("ask"); yield return new WaitForSecondsRealtime(0.3f);
        at("Infinite fuel"); yield return null; tryPad = "Select+X"; yield return null; yield return null; W("  TELL on a third entry it asks again=" + (tellKind == Tell.Ask) + ", nothing moved yet=" + (QuickOf(rows.First(q => q.label == "Infinite hull"), false).pad == "Select+X")); tryPad = "Select+X"; yield return null; yield return null; W("  TELL after the second press: " + tellKind + " | " + tellText); yield return TapKey(KeyCode.W); yield return new WaitForSecondsRealtime(0.3f); W("  TELL the game's own key: " + tellKind + " | " + tellTitle + " | " + tellText); shot("no"); yield return new WaitForSecondsRealtime(0.3f);
        page = 3; PageChanged(); OpenGrid(); OpenCarGrid(); carX = 0; carY = 5; yield return null; tryPad = "Select+Y"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); shot("car"); yield return new WaitForSecondsRealtime(0.3f); carGrid = false; gridX = 1; gridY = 0; Bubble(Tell.Ask, "ARE YOU SURE?", "Press again to leave this place.", 4f); yield return new WaitForSecondsRealtime(0.3f); shot("track"); yield return new WaitForSecondsRealtime(0.3f); gridOpen = false; OpenMenu(false); foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = keep;
    }
}
