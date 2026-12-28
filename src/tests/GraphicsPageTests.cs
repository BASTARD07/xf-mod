using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using GS = GraphicsEditor.GraphicsSettings;

// Tests for GraphicsPage.cs. Not part of the download.
public partial class XFPerfFix
{
    System.Collections.IEnumerator ShapeTest()
    {
        bool keep = AllShapes.Value; var was = GraphicsEditor.CurrentSettings; foreach (bool all in new[] { false, true }) { AllShapes.Value = all; ShapesChanged(); W("  SHAPES " + (all ? "every shape" : "tidy") + ": " + string.Join("; ", Shapes().Select(q => q + " = " + string.Join(", ", SizesIn(q).Select(i => SizeOf(i).x + "x" + SizeOf(i).y))))); }
        foreach (var shape in new[] { "16:10", "4:3", "32:9" })
        {
            int k = SizesIn(shape)[0]; Change((ref GS s) => { s.ResolutionIndex = k; s.CurrentResolution = GraphicsEditor.Resolutions[k]; }); yield return new WaitForSecondsRealtime(1.5f); var v = SizeOf(k); var c = Camera.main; W("  SHAPES " + shape + ": asked " + v.x + "x" + v.y + " got " + Screen.width + "x" + Screen.height + (c == null ? "" : ", camera shape=" + c.aspect.ToString("F2") + " view=" + c.fieldOfView.ToString("F0"))); page = 0; selected = 0; OpenMenu(true); yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "shape_" + shape.Replace(":", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        }
        AllShapes.Value = false; ShapesChanged(); W("  SHAPES tidy while 32:9 is in use still lists it=" + Shapes().Contains("32:9")); Change((ref GS s) => { s.ResolutionIndex = was.ResolutionIndex; s.CurrentResolution = was.CurrentResolution; }); yield return new WaitForSecondsRealtime(1.2f); AllShapes.Value = keep; ShapesChanged(); W("  SHAPES back to " + Screen.width + "x" + Screen.height);
    }
    IEnumerator DetailTest()
    {
        var tri = recs.First(q => q.Key == "Triangles Count").Value; Setter set = (ref GS s, float v) => s.LOD_Bias = v; float keep = GraphicsEditor.CurrentSettings.LOD_Bias;
        foreach (bool fix in new[] { false, true })
        {
            liveFade = fix; page = 0; selected = rows.FindIndex(q => q.label == "Distant detail"); Change((ref GS s) => set(ref s, 7)); yield return new WaitForSecondsRealtime(2f);
            OpenMenu(true); yield return new WaitForSecondsRealtime(0.8f); long high = tri.LastValue;
            Change((ref GS s) => set(ref s, 1)); yield return new WaitForSecondsRealtime(1.5f); long live = tri.LastValue;
            OpenMenu(false); yield return new WaitForSecondsRealtime(2f); long done = tri.LastValue;
            W("  DETAIL fix=" + fix + " fade=" + gameFade + "s triangles: farthest=" + high + " -> normal, in menu=" + live + ", after closing=" + done);
        }
        liveFade = true; Change((ref GS s) => set(ref s, keep));
    }
    IEnumerator PageTest()
    {
        var keep = GraphicsEditor.CurrentSettings; string dir = BepInEx.Paths.BepInExRootPath;
        page = 0; selected = rows.FindIndex(q => q.page == 0); OpenMenu(true); yield return new WaitForSecondsRealtime(1.5f);
        float g0 = Time.time, u0 = Time.unscaledTime; yield return new WaitForSecondsRealtime(1f); W("  PAGE open: real game speed=" + ((Time.time - g0) / (Time.unscaledTime - u0)).ToString("F3") + " hiddenCanvases=" + hidden.Count + " rows=" + rows.Count(q => q.page == 0) + " gpu=" + msNow.ToString("F2"));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "page_open.png")); yield return new WaitForSecondsRealtime(0.4f);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; if (r.page != 0 || r.at == null || r.lowest == null) continue;
            selected = i; int start = r.at(); if (start == 0) { r.change(1); yield return new WaitForSecondsRealtime(1.8f); }
            int was = r.at(); r.change(-1); yield return new WaitForSecondsRealtime(1.8f); int down = r.at(); string cost = costText; r.change(1); yield return new WaitForSecondsRealtime(1.8f);
            W("  PAGE " + r.label + ": " + was + " -> " + down + " -> " + r.at() + "/" + (r.count - 1) + " [" + r.value() + "] step down: " + cost + "  || back up: " + costText);
            if (start == 0) r.change(-1);
        }
        selected = rows.FindIndex(q => q.label == "Bounced light"); forceCompare = true; yield return new WaitForSecondsRealtime(1f);
        W("  PAGE comparing: GI=" + GraphicsEditor.CurrentSettings.GI_Quality + " (0 expected)"); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "page_compare.png")); yield return new WaitForSecondsRealtime(0.4f);
        forceCompare = false; yield return new WaitForSecondsRealtime(1.2f); W("  PAGE released: GI=" + GraphicsEditor.CurrentSettings.GI_Quality);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "page_back.png")); yield return new WaitForSecondsRealtime(0.4f);
        bool same = JsonUtility.ToJson(keep) == JsonUtility.ToJson(GraphicsEditor.CurrentSettings); GraphicsEditor.CurrentSettings = keep; Reapply();
        OpenMenu(false); yield return null; W("  PAGE closed: timescale=" + Time.timeScale + " hidden=" + hidden.Count + " settingsBackToStart=" + same);
    }
}
