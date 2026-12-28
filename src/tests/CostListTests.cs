using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Tests for CostList.cs. Not part of the download.
public partial class XFPerfFix
{
    // Is the light haze really drawn? The same standing picture with and without it.
    IEnumerator HazeTest()
    {
        W("  HAZE this card: 2D lists " + SystemInfo.supports2DArrayTextures + ", 3D " + SystemInfo.supports3DTextures + ", 3D drawing " + SystemInfo.supports3DRenderTextures + ", raw shadows " + SystemInfo.supportsRawShadowDepthSampling + ", compatible=" + Aura2API.Aura.IsCompatible);
        int racers = PracticeRacers.Value, perf = PerfLevel.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; PerfLevel.Value = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; yield return new WaitForSecondsRealtime(2f); var keep = GraphicsEditor.CurrentSettings; Texture2D[] seen = new Texture2D[3];
        for (int k = 0; k < 3; k++)
        {
            testSettings = keep; var g = keep; g.VOLUME_Quality = k == 1 ? 0 : 1; testSettings = g; GraphicsEditor.CurrentSettings = g; foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ge.ApplyGraphicsLocal(); yield return new WaitForSecondsRealtime(2.5f); yield return new WaitForEndOfFrame(); seen[k] = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "haze_" + (k == 1 ? "off" : "on" + k) + ".png"), seen[k].EncodeToPNG());
            var ac = FindObjectsByType<Aura2API.AuraCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None); W("  HAZE " + (k == 1 ? "off" : "on") + " " + SystemInfo.graphicsDeviceType + ": parts " + ac.Length + ", working " + ac.Count(q => q.isActiveAndEnabled) + ", compute=" + SystemInfo.supportsComputeShaders);
        }
        Func<Texture2D, Texture2D, float> apart = (a, b) => { var x = a.GetPixels32(); var y = b.GetPixels32(); double sum = 0; int n = 0; for (int i = 0; i < Mathf.Min(x.Length, y.Length); i += 97, n++) sum += Mathf.Abs(x[i].r - y[i].r) + Mathf.Abs(x[i].g - y[i].g) + Mathf.Abs(x[i].b - y[i].b); return (float)(sum / n / 3); };
        W("  HAZE difference on/off " + apart(seen[0], seen[1]).ToString("F2") + ", on/on " + apart(seen[0], seen[2]).ToString("F2") + " (of 255)"); testSettings = null; GraphicsEditor.CurrentSettings = keep; foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ge.ApplyGraphicsLocal(); foreach (var q in seen) Destroy(q); PracticeRacers.Value = racers; PracticeCar.Value = car0; PerfLevel.Value = perf; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator CostTest()
    {
        int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 7; PracticeCar.Value = "0,0"; string before = string.Join(";", ReadLook(GraphicsEditor.CurrentSettings).Select(q => q.ToString()).ToArray()); page = 0; OpenMenu(true); PageChanged(); NextFilter(); selected = FirstOn(0); yield return new WaitForSecondsRealtime(0.4f); W("  COST before measuring: " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label).ToArray())); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "cost_usual.png")); yield return new WaitForSecondsRealtime(0.4f); StartMeasure(); W("  COST in the main menu it refuses=" + !costing); OpenMenu(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(5f); page = 0; OpenMenu(true); PageChanged(); NextFilter(); selected = FirstOn(0); yield return new WaitForSecondsRealtime(0.6f);
        foreach (int k in new[] { 0, 1 }) { int cap = Application.targetFrameRate; float s0 = Time.unscaledTime; StartMeasure(); while (costing) yield return null; yield return new WaitForSecondsRealtime(0.4f); W("  COST measured " + costs.Count + " in " + (Time.unscaledTime - s0).ToString("F0") + " s: " + string.Join(", ", rows.Where(q => Shown(q) && q.label != MeasureLabel).Select(q => q.label + " " + CostText(q)).ToArray()) + " | settings as before=" + (before == string.Join(";", ReadLook(GraphicsEditor.CurrentSettings).Select(q => q.ToString()).ToArray())) + ", limit " + cap + ">" + Application.targetFrameRate); }
        {   // one option by itself, and what a change does to its number
            var up = rows.First(q => q.label == "Upscaling"); var re = rows.First(q => q.label == "Reflections"); var gs = GraphicsEditor.CurrentSettings; selected = rows.IndexOf(up); W("  COST upscaling: " + CostText(up) + " | " + CostSentence(up)); selected = rows.IndexOf(re); string all = CostText(re); Cost whole; costs.TryGetValue(re.label, out whole); MeasureOne(re); while (costing) yield return null; W("  COST only reflections: " + all + " before, now " + CostText(re) + " | " + CostSentence(re)); yield return new WaitForSecondsRealtime(3f);
            re.change(re.at() > 1 ? -1 : 1); yield return null; string right = CostText(re); yield return new WaitForSecondsRealtime(3f); string guess = CostText(re), said = CostSentence(re); yield return new WaitForSecondsRealtime(4f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "cost_one.png")); yield return new WaitForSecondsRealtime(0.5f); MeasureOne(re); while (costing) yield return null; W("  COST after a change: at first " + right + ", by itself " + guess + " | " + said + ", measured " + CostText(re));
            testSettings = null; GraphicsEditor.CurrentSettings = gs; I.Reapply(); if (whole != null) costs[re.label] = whole; yield return new WaitForSecondsRealtime(1f);
        }
        yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "cost_measured.png")); yield return new WaitForSecondsRealtime(0.5f); StartMeasure(); yield return new WaitForSecondsRealtime(2.2f); costing = false; yield return new WaitForSecondsRealtime(1f); W("  COST stopped halfway: settings as before=" + (before == string.Join(";", ReadLook(GraphicsEditor.CurrentSettings).Select(q => q.ToString()).ToArray()))); NextFilter(); W("  COST back to topics: first " + rows[FirstOn(0)].label + ", order as before=" + rows.Where(q => q.page == 0).SequenceEqual(topicOrder)); OpenMenu(false); autopilot = false; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
