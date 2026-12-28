using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Tests for FitCheck.cs. Not part of the download.
public partial class XFPerfFix
{
    // Every option of every page, opened out.
    IEnumerator FitTest()
    {
        string keep = OpenStore.Value; fitOn = true; OpenMenu(true); filter = 0; foreach (int p in tabs.Concat(new[] { FixPage, LookPage, ShortPage })) { page = p; selected = FirstOn(p); PageChanged(); SetAll(p, true); int first = selected; for (int i = 0; i < 200; i++) { yield return null; yield return null; MoveSelected(1); if (selected == first) break; } }
        foreach (int p in tabs) SetAll(p, false); foreach (var q in keep.Split('|')) if (q != "") openCats.Add(q); CatsChanged(); OpenMenu(false); yield return null;
    }
    static void FitReport() { fitOn = false; I.W("  FIT pictures looked at " + fitPictures + " at " + Screen.width + "x" + Screen.height + ", found " + fitFound.Count); foreach (var q in fitFound.Values.OrderByDescending(z => z)) I.W("  FIT " + q); fitFound.Clear(); fitTexts.Clear(); fitBoxes.Clear(); fitPictures = fitNo = 0; }
}
