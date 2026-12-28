using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for Choices.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator ChoiceTest()
    {
        W("  CHOICES lists: " + string.Join("; ", rows.Where(q => q.list != null).Select(q => q.label + "=" + q.list().Length + (q.now() >= 0 && q.now() < q.list().Length ? "" : " BAD")))); W("  CHOICES several values but no list: " + string.Join(", ", rows.Where(q => q.change != null && q.list == null && q.type == null && q.value() != "ON" && q.value() != "OFF").Select(q => q.label)));
        string my = MyGraphics.Value; var before = ReadLook(GraphicsEditor.CurrentSettings); var p = rows.First(q => q.label == "Preset"); page = 0; selected = rows.IndexOf(p); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); string start = p.value();
        p.press(); popAt = 4; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "choices.png")); yield return new WaitForSecondsRealtime(0.4f); W("  CHOICES open on BEST LOOKING, nothing changed yet=" + SameLook(ReadLook(GraphicsEditor.CurrentSettings), before)); TakeChoice(); yield return new WaitForSecondsRealtime(0.3f); W("  CHOICES picked: " + p.value());
        Step(p, 1, true); W("  CHOICES one more to the right goes round to: " + p.value() + " (started at " + start + ") same settings=" + SameLook(ReadLook(GraphicsEditor.CurrentSettings), before)); Step(p, -1, false); W("  CHOICES holding left at the start stays: " + p.value()); Step(p, -1, true); W("  CHOICES a new press left goes to: " + p.value()); UsePreset(0); yield return new WaitForSecondsRealtime(0.3f); OpenMenu(false); MyGraphics.Value = my;
    }
}
