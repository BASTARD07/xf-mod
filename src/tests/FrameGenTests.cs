using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;

// Tests for FrameGen.cs. Not part of the download.
public partial class XFPerfFix
{
    // Only the pictures in between, as the screen shows them: with the right movement, and with it turned round to see the difference.
    IEnumerator FgLook()
    {
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, g0 = FrameGen.Value, racers = PracticeRacers.Value, perf = PerfLevel.Value; bool place = PlaceOn.Value; string car0 = PracticeCar.Value; PlaceOn.Value = false; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; PerfLevel.Value = 0; if (!FgReady) { W("  FRAMES not ready"); yield break; } UseKind(SystemInfo.graphicsDeviceVendorID == 0x10DE ? 1 : 2); UpscalerMode.Value = 1; FrameGen.Value = 1; UpscalerRetry(); UpdateRenderScale();
        yield return TravelNow(tracks.Find(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(6f); int o = XF_FramesOnly(1); W("  FRAMES only the ones in between: " + o);
        bool keepDisplay = FgDisplay.Value; foreach (float m in new[] { 1f, -1f }) { FgDisplay.Value = m > 0; yield return new WaitForSecondsRealtime(1.2f); for (int i = 0; i < 2; i++) { int s = XF_FramesSnap(Path.Combine(BepInEx.Paths.BepInExRootPath, "fg_" + (m > 0 ? "display" : "without") + i + ".bmp")); XF_FramesState(out fgMost, out fgCode, out fgResult, out fgShown, out fgReal); W("  FRAMES kept " + (m > 0 ? "display" : "without") + i + "=" + s + " on=" + fgOn + " result=" + fgResult + " speed=" + MyCar.Car.rigid.linearVelocity.magnitude.ToString("F0")); yield return new WaitForSecondsRealtime(0.6f); } }
        FgDisplay.Value = keepDisplay; testMotion = 1; XF_FramesOnly(0); autopilot = false; UpscalerKind.Value = k0; UpscalerMode.Value = m0; FrameGen.Value = g0; PlaceOn.Value = place; PracticeRacers.Value = racers; PracticeCar.Value = car0; PerfLevel.Value = perf; UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator FgTest(bool small)
    {
        int sw = Screen.width, sh = Screen.height; var mode = Screen.fullScreenMode; if (small) { Screen.SetResolution(sw * 3 / 4, sh * 3 / 4, FullScreenMode.FullScreenWindow); yield return new WaitForSecondsRealtime(1.5f); }   // the way the game runs on a handheld
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, g0 = FrameGen.Value, racers = PracticeRacers.Value; bool place = PlaceOn.Value; string car0 = PracticeCar.Value; PlaceOn.Value = false; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; W("  FRAMES ready=" + FgReady + " state=" + fgState + " most=" + fgMost + " code=" + fgCode + " " + Screen12Text + " | game " + Screen.width + "x" + Screen.height + ", same size as the buffers=" + (fgState == 1 && XF_FramesFits(Screen.width, Screen.height) == 1)); if (!FgReady) yield break; UseKind(SystemInfo.graphicsDeviceVendorID == 0x10DE ? 1 : 2); UpscalerMode.Value = 1; UpscalerRetry(); UpdateRenderScale();
        yield return TravelNow(tracks.Find(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(4f);
        foreach (int c in small ? new[] { 0 } : new[] { 0, 48, 36 }) foreach (int k in fgMost >= 3 ? new[] { 0, 1, 2, 3 } : new[] { 0, 1 })
        {
            if (c > 0) Application.targetFrameRate = c; FrameGen.Value = k; yield return new WaitForSecondsRealtime(1f); uint s0, r0, s1, r1; XF_FramesState(out fgMost, out fgCode, out fgResult, out s0, out r0); float a = Time.unscaledTime; int n = 0; while (Time.unscaledTime - a < 1.5f) { yield return null; n++; } XF_FramesState(out fgMost, out fgCode, out fgResult, out s1, out r1); float z = Time.unscaledTime - a;
            W("  FRAMES " + (c == 0 ? "" : "limit " + c + " ") + fgNames[k] + ": game " + (n / z).ToString("F0") + " a second, real " + ((r1 - r0) / z).ToString("F0") + ", shown " + ((s1 - s0) / z).ToString("F0") + ", on=" + fgOn + " result=" + fgResult + " display=" + fgDisplayNow + " | " + UpscalerStatus() + " | " + FgNote());
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "fg.png")); yield return new WaitForSecondsRealtime(0.5f); OpenMenu(true); yield return new WaitForSecondsRealtime(0.6f); bool paused = !fgOn; OpenMenu(false); yield return new WaitForSecondsRealtime(0.6f); W("  FRAMES paused in the menu=" + paused + ", back afterwards=" + fgOn); autopilot = false; UpscalerKind.Value = k0; UpscalerMode.Value = m0; FrameGen.Value = g0; PlaceOn.Value = place; PracticeRacers.Value = racers; PracticeCar.Value = car0; UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null); W("  FRAMES after the race: on=" + fgOn); if (small) { Screen.SetResolution(sw, sh, mode); yield return new WaitForSecondsRealtime(1f); W("  FRAMES back to " + Screen.width + "x" + Screen.height); }
    }
}
