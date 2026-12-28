using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for MenuLook.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator LookPageTest()
    {
        var keep = new[] { LookSize.Value, LookColour.Value, LookOpacity.Value, LookSide.Value, PerfSize.Value, PerfOpacity.Value }; string font = LookFont.Value; int level = PerfLevel.Value; PerfLevel.Value = 3; W("  LOOKPAGE fonts here: " + string.Join(", ", fontsHere.Select(q => q + (q == "Default" ? "" : FontOf(q) == null ? " MISSING" : FontOf(q).dynamic ? "" : " (fixed size)")))); W("  LOOKPAGE fonts in memory: " + string.Join(", ", Resources.FindObjectsOfTypeAll<Font>().Select(q => q.name)));
        ResetLook(); page = LookPage; selected = rows.FindIndex(q => q.page == LookPage); OpenMenu(true); yield return new WaitForSecondsRealtime(0.7f);
        Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "ui_" + n + ".png")); shot("normal"); yield return new WaitForSecondsRealtime(0.4f); OpenChoices(rows.First(q => q.label == "Font")); yield return new WaitForSecondsRealtime(0.3f); shot("fonts"); yield return new WaitForSecondsRealtime(0.4f); popRow = null; foreach (var g in new[] { "Teko (game)", "Orbitron (game)", "OpenDyslexic" }) { LookFont.Value = g; yield return new WaitForSecondsRealtime(1.6f);   /* a font needs a moment the first time */ shot(g.Split(' ')[0]); yield return new WaitForSecondsRealtime(0.4f); }
        LookFont.Value = fontsHere.Last(q => q != "Comic Sans MS"); LookSize.Value = 140; LookColour.Value = 6; LookOpacity.Value = 40; LookSide.Value = 2; PerfSize.Value = 140; PerfOpacity.Value = 20; yield return new WaitForSecondsRealtime(1.4f); shot("big"); yield return new WaitForSecondsRealtime(0.4f);
        LookFont.Value = fontsHere[1]; LookSize.Value = 75; LookColour.Value = 3; LookSide.Value = 1; LookOpacity.Value = 140; page = 0; selected = 0; PageChanged(); yield return new WaitForSecondsRealtime(0.5f); shot("small"); yield return new WaitForSecondsRealtime(0.4f);
        LookSize.Value = 140; page = 3; selected = rows.FindIndex(q => q.label == "Story calendar"); PageChanged(); OpenCalendar(); yield return new WaitForSecondsRealtime(0.3f); shot("calendar"); yield return new WaitForSecondsRealtime(0.4f);
        page = LookPage; dayGrid = false; ResetLook(); W("  LOOKPAGE after reset normal=" + LookIsNormal); LeaveSubPage(); W("  LOOKPAGE back on: " + rows[selected].label); OpenMenu(false);
        LookFont.Value = font; LookSize.Value = keep[0]; LookColour.Value = keep[1]; LookOpacity.Value = keep[2]; LookSide.Value = keep[3]; PerfSize.Value = keep[4]; PerfOpacity.Value = keep[5]; PerfLevel.Value = level;
    }
}
