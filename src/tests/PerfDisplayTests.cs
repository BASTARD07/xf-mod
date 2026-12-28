using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;

// Tests for PerfDisplay.cs. Not part of the download.
public partial class XFPerfFix
{
    System.Collections.IEnumerator PerfMenuTest()
    {
        int keep = PerfLevel.Value; bool graph = PerfGraph.Value; PerfLevel.Value = 0; yield return new WaitForSecondsRealtime(0.4f); lines.Clear(); page = 2; selected = rows.FindIndex(q => q.label == "On-screen numbers"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); string s = "";
        foreach (int l in new[] { 1, 2, 3 }) { PerfLevel.Value = l; nextSum = 0; yield return new WaitForSecondsRealtime(0.7f); s += " level " + l + "=" + lines.Count + " lines, " + (lines.Count > 0 ? lines[0][1] + " fps" : "nothing") + ";"; if (l == 2) { PerfGraph.Value = true; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "perfmenu.png")); yield return new WaitForSecondsRealtime(0.3f); } }
        OpenMenu(false); yield return new WaitForSecondsRealtime(1.2f); W("  PERFMENU turned on from the menu:" + s + " after closing=" + lines.Count + " lines, frames kept=" + tookN); PerfLevel.Value = keep; PerfGraph.Value = graph;
    }
}
