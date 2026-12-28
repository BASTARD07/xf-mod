using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for ColourWheel.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator WheelTest()
    {
        int keep = LookColour.Value; string hex = OwnColour.Value; page = LookPage; OpenMenu(true); PageChanged(); selected = rows.FindIndex(q => q.label == "Color"); LookColour.Value = 5; OwnColour.Value = (string)OwnColour.DefaultValue; yield return new WaitForSecondsRealtime(0.3f);
        OpenChoices(rows[selected]); popAt = OwnIndex; TakeChoice(); yield return new WaitForSecondsRealtime(0.3f); W("  WHEEL opened from the list=" + wheelOpen + ", starts from blue=#" + OwnHex + " (blue is #" + ColorUtility.ToHtmlStringRGB(colours[5]) + ")"); var at0 = wheelAt; for (int i = 0; i < 40; i++) { UpdateWheel(1, 0, false, false, 0, false); yield return null; } W("  WHEEL stick right moved the dot by " + (wheelAt - at0).magnitude.ToString("F2") + " to #" + OwnHex);
        wheelAt = new Vector2(-0.3f, 0.75f); TakeWheel(); UpdateWheel(0, 0, false, false, -1, false); W("  WHEEL darker=#" + OwnHex + " in use=" + (Accent == OwnNow)); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "wheel.png")); yield return new WaitForSecondsRealtime(0.4f);
        UpdateWheel(0, 0, true, false, 0, false); string kept = OwnHex; OpenWheel(); wheelAt = Vector2.zero; TakeWheel(); UpdateWheel(0, 0, false, true, 0, false); W("  WHEEL kept=#" + kept + ", after changing it and cancelling=#" + OwnHex + ", open=" + wheelOpen); LookColour.Value = keep; OwnColour.Value = hex; OpenMenu(false);
    }
}
