using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// Tests for RenderScale.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator CarMenuTest()
    {
        int kind = UpscalerKind.Value; yield return TravelNow("MENU - SINGLE RACE", SingleRaceMenu.Type.SingleRace); yield return new WaitForSecondsRealtime(2f);
        SceneController.LoadStageLoading("MENU - CAR SELECT"); yield return new WaitForSecondsRealtime(5f);
        foreach (var t in new[] { "dlss_off", "dlss_old", "dlss_fixed" })
        {
            UpscalerKind.Value = t == "dlss_off" ? 0 : 1; testOldOnTop = t == "dlss_old"; UpdateRenderScale(); yield return new WaitForSecondsRealtime(1.2f);
            W("  CARMENU " + t + ": at " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " on top=" + onTop.Count + " world=" + (world == null ? "off" : world.width + "x" + world.height));
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "cars_" + t + ".png")); yield return new WaitForSecondsRealtime(0.5f);
        }
        testOldOnTop = false; UpscalerKind.Value = kind; UpdateRenderScale();
    }
    // Every size of the list, without and with upscaling: what is asked for is what is drawn, the percentages still work, and the menu stays at the size of the screen.
    IEnumerator SizeTest()
    {
        int kind = UpscalerKind.Value, mode = UpscalerMode.Value, own = CustomScale.Value, scale = RenderScale.Value, high = WorldHeight.Value; bool place = PlaceOn.Value; Config.SaveOnConfigSet = false; PlaceOn.Value = false; var row = rows.First(q => q.label == "3D resolution"); int wrong = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(20, () => CanGoBack); autopilot = true; yield return new WaitForSecondsRealtime(2f);
        foreach (int up in new[] { 0, SystemInfo.graphicsDeviceVendorID == 0x10DE ? 1 : 2 })
        {
            UpscalerKind.Value = up; UpdateRenderScale(); yield return new WaitForSecondsRealtime(0.6f); row.pick(0); yield return new WaitForSecondsRealtime(0.8f); /* a new installation starts at 75% of the screen, and the first pick ends that */ var l = WorldHeights(); string said = "";
            for (int k = 0; k < l.Count; k++) { row.pick(k); yield return new WaitForSecondsRealtime(0.35f); int h = world == null ? Screen.height : world.height, w = world == null ? Screen.width : world.width; bool ok = h == l[k] && Mathf.Abs(w - Screen.width * (float)l[k] / Screen.height) <= 2 && row.now() == k; if (!ok) wrong++; said += (ok ? "" : "WRONG ") + w + "x" + h + " = " + row.value() + (up > 0 ? " " + modeNames[UpscalerMode.Value] : " " + RenderScale.Value + "%") + "; "; }
            W("  SIZES upscaling " + up + " on=" + UpscalerOn + ": " + said); row.pick(l.IndexOf(1080) >= 0 ? l.IndexOf(1080) : l.Count - 1); for (int k = 0; k < 3; k++) row.change(1); string a = row.value(); row.change(-1); W("  SIZES up three steps: " + a + ", one down: " + row.value() + " | " + row.note());
            if (up == 0) { RenderScale.Value = 70; UpdateRenderScale(); W("  SIZES by percent 70: " + row.value() + ", world " + (world == null ? "off" : world.width + "x" + world.height)); } else { CustomScale.Value = 60; UpscalerMode.Value = 5; UpdateRenderScale(); { var fine = rows.First(q => q.label == "Render scale"); fine.change(1); W("  SIZES fine-tuned with upscaling: " + fine.value() + " = " + row.value() + " | " + fine.note()); fine.change(-1); } W("  SIZES custom 60: " + row.value() + ", world " + (world == null ? "off" : world.width + "x" + world.height)); }
        }
        row.pick(WorldHeights().IndexOf(1080)); page = 0; SetOpen(rows.First(q => q.folder == "SCREEN"), true); selected = rows.IndexOf(row); OpenMenu(true); yield return StyleShot("size_upscaled"); UpscalerKind.Value = 0; row.pick(WorldHeights().Count - 1); yield return new WaitForSecondsRealtime(0.5f); yield return StyleShot("size_low"); OpenChoices(row); yield return StyleShot("size_list"); popRow = null; OpenMenu(false);
        W("  SIZES wrong " + wrong + ", menu drawn at " + Screen.width + "x" + Screen.height); autopilot = false; UpscalerKind.Value = kind; UpscalerMode.Value = mode; CustomScale.Value = own; RenderScale.Value = scale; WorldHeight.Value = high; PlaceOn.Value = place; Config.SaveOnConfigSet = true; UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator ScaleTest(string tag)
    {
        int keep = RenderScale.Value; string dir = BepInEx.Paths.BepInExRootPath;
        W("  SCALE " + tag + " canvases: " + string.Join("; ", FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.isRootCanvas).GroupBy(c => c.renderMode + (c.worldCamera == null ? "" : " cam=" + c.worldCamera.name)).Select(g => g.Count() + "x " + g.Key)));
        foreach (int v in new[] { 100, 50, 67, 80, 150, 200, 100 })
        {
            RenderScale.Value = v; UpdateRenderScale(); yield return new WaitForSecondsRealtime(1f); ResetWindow(); yield return new WaitForSecondsRealtime(1f);
            W("  SCALE " + tag + " " + v + "%: world=" + (world == null ? "off" : world.width + "x" + world.height) + " screen=" + Screen.width + "x" + Screen.height + " cameras=" + scaled.Count(c => c != null)); Flush();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "scale_" + tag + "_" + v + ".png")); yield return new WaitForSecondsRealtime(0.5f);
        }
        RenderScale.Value = keep; UpdateRenderScale();
    }
}
