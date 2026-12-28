using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// Tests for ButtonIcons.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator IconTest()
    {
        page = 0; selected = rows.FindIndex(q => q.label == "Shadow sharpness"); OpenMenu(true); foreach (var k in new[] { "xbox", "ps", "keys" }) { testPad = k != "keys"; testKind = k == "ps" ? 1 : 0; page = 0; PageChanged(); selected = rows.FindIndex(q => q.label == "Shadow sharpness"); yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "icons_" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); page = 3; PageChanged(); selected = rows.FindIndex(q => q.label == "Pick a track"); OpenGrid(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "iconsgrid_" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); gridOpen = false; }
        testPad = null; var c = Rewired.ReInput.controllers.GetLastActiveController(); W("  ICONS last used here: " + (c == null ? "nothing yet" : c.type + " " + c.hardwareName) + " | controllers: " + string.Join(", ", Rewired.ReInput.controllers.Joysticks.Select(q => q.hardwareName))); OpenMenu(false);
    }
}
