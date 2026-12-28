using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for StoryDays.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator DayTest()
    {
        string f = Path.Combine(Application.dataPath, "Save.gs"), t = File.ReadAllText(f); W("  DAY in the save: " + DayOf(t)); dayKept = null; KeepDay(f, t); yield return null;
        var kept = Directory.Exists(DayFolder) ? Directory.GetFiles(DayFolder).Select(Path.GetFileName).ToArray() : new string[0]; W("  DAY kept: " + string.Join(", ", kept) + " same as the save=" + (File.Exists(Path.Combine(DayFolder, DayOf(t) + ".gs")) && File.ReadAllText(Path.Combine(DayFolder, DayOf(t) + ".gs")) == t));
    }
}
