using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// Tests for Upscaler.cs. Not part of the download.
public partial class XFPerfFix
{
    // What each setting costs: the same frozen moment, without a limit, three rounds in changing order.
    IEnumerator UpSpeed()
    {
        int k0 = UpscalerKind.Value, f0 = UpFav.Value, m0 = UpscalerMode.Value, racers = PracticeRacers.Value, cap = Application.targetFrameRate, perf = PerfLevel.Value; bool place = PlaceOn.Value; string car0 = PracticeCar.Value; PlaceOn.Value = false; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; PerfLevel.Value = 0; int own = SystemInfo.graphicsDeviceVendorID == 0x10DE ? 1 : 2;
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(5f); Time.timeScale = 0; Application.targetFrameRate = -1; var all = new[] { new { n = "off", k = 0, m = 1 }, new { n = "full size", k = own, m = 0 }, new { n = "quality", k = own, m = 1 }, new { n = "performance", k = own, m = 3 }, new { n = "ultra performance", k = own, m = 4 } }; var got = all.Select(q => new List<float>()).ToArray();
        for (int round = 0; round < 3; round++) for (int j = 0; j < all.Length; j++) { int i = round == 1 ? all.Length - 1 - j : (j + round) % all.Length; UseKind(all[i].k); UpscalerMode.Value = all[i].m; UpscalerRetry(); UpdateRenderScale(); yield return new WaitForSecondsRealtime(0.8f); int n = 0; float a = Time.unscaledTime; while (Time.unscaledTime - a < 1f) { yield return null; n++; } got[i].Add((Time.unscaledTime - a) * 1000f / n); if (all[i].k > 0 && dlssState != 1) W("  SPEED " + all[i].n + " did not run: " + UpscalerStatus()); }
        for (int i = 0; i < all.Length; i++) W("  SPEED " + SystemInfo.graphicsDeviceType + " " + (all[i].k == 0 ? "" : own == 1 ? "DLSS " : "XeSS ") + all[i].n + ": ms per picture " + string.Join(" / ", got[i].Select(q => q.ToString("F2")).ToArray()) + ", middle " + got[i].OrderBy(q => q).ElementAt(1).ToString("F2") + " (" + (1000f / got[i].OrderBy(q => q).ElementAt(1)).ToString("F0") + " fps) at " + Screen.width + "x" + Screen.height + (Mathf.Abs(got[i].Min() * (float)Screen.currentResolution.refreshRateRatio.value / 1000f - 1f) < 0.03f ? " HELD BACK BY THE SCREEN, says nothing" : ""));
        Time.timeScale = 1; Application.targetFrameRate = cap; autopilot = false; UpFav.Value = f0; UpscalerKind.Value = k0; UpscalerMode.Value = m0; PlaceOn.Value = place; PracticeRacers.Value = racers; PracticeCar.Value = car0; PerfLevel.Value = perf; UpscalerRetry(); UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    // The same frozen moment of a race: without upscaling, with DLSS, with XeSS, and while it moves.
    IEnumerator Up12Test()
    {
        int k0 = UpscalerKind.Value, f0 = UpFav.Value, m0 = UpscalerMode.Value, racers = PracticeRacers.Value; bool place = PlaceOn.Value; string car0 = PracticeCar.Value; PlaceOn.Value = false; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; Action<string> shot = q => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "up_" + q + ".png")); W("  UP12 " + SystemInfo.graphicsDeviceType + " " + SystemInfo.graphicsDeviceName + ", helper there=" + File.Exists(Up12File)); UseKind(0); UpdateRenderScale();
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(4f);
        LoadNative(); W("  UP12 screen: " + Screen12Text + ", focus=" + Application.isFocused + " cap=" + Application.targetFrameRate + " vsync=" + QualitySettings.vSyncCount + " mode=" + Screen.fullScreenMode); foreach (bool still in new[] { true, false }) foreach (int k in new[] { 0, 1, 2, 3 })
        {
            Time.timeScale = still ? 0 : 1; UseKind(k); UpscalerMode.Value = 1; UpscalerRetry(); UpdateRenderScale(); yield return new WaitForSecondsRealtime(1.2f); int n = 0; float a = Time.unscaledTime, worst = 0; while (Time.unscaledTime - a < 1.2f) { yield return null; n++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            W("  UP12 " + (still ? "still " : "driving ") + (k == 0 ? "off" : UpName) + ": " + (n / (Time.unscaledTime - a)).ToString("F0") + " fps, worst " + (worst * 1000).ToString("F0") + " ms, on=" + UpscalerOn + " (" + UpscalerStatus() + ") world=" + (world == null ? "full" : world.width + "x" + world.height) + (k > 0 && UpscalerFailed() ? " says: " + UpscalerProblem : "")); shot((still ? "still" : "drive") + k); yield return new WaitForSecondsRealtime(0.35f);
        }
        foreach (int m in new[] { 4, 0, 2 }) foreach (int k in new[] { 1, 2, 3 }) { UseKind(k); UpscalerMode.Value = m; UpscalerRetry(); UpdateRenderScale(); float w0 = Time.unscaledTime; yield return null; yield return null; while (Time.unscaledTime - w0 < 5f && dlssState == 0) yield return null; yield return new WaitForSecondsRealtime(0.4f); W("  UP12 " + UpName + " size " + m + ": " + UpscalerStatus() + ", known after " + (Time.unscaledTime - w0 - 0.4f).ToString("F1") + " s"); }
        autopilot = false; Time.timeScale = 1; UpFav.Value = f0; UpscalerKind.Value = k0; UpscalerMode.Value = m0; PlaceOn.Value = place; PracticeRacers.Value = racers; PracticeCar.Value = car0; UpscalerRetry(); UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    // Is the movement told to the upscaler right? For points on the own car and on the road: where they really went on the screen since the last picture, against what the movement picture says there.
    IEnumerator MoveTest()
    {
        int k0 = UpscalerKind.Value, f0 = UpFav.Value, m0 = UpscalerMode.Value, racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; UseKind(SystemInfo.graphicsDeviceVendorID == 0x10DE && !Dx12 ? 1 : 2); UpscalerMode.Value = 1; UpscalerRetry(); UpdateRenderScale();
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(14, () => CanGoBack); autopilot = true; yield return new WaitForSecondsRealtime(5f); var car = MyCar.Car; var parts = car.GetComponentsInChildren<Renderer>().Where(q => q.enabled && q.gameObject.activeInHierarchy && (q is MeshRenderer || q is SkinnedMeshRenderer) && q.bounds.size.magnitude > 0.4f && q.bounds.size.magnitude < 20f).ToArray();
        W("  MOVE renderers on the car " + parts.Length + ", kinds: " + string.Join(", ", parts.GroupBy(q => q.GetType().Name + " " + q.motionVectorGenerationMode).Select(q => q.Key + " x" + q.Count()).ToArray()) + "; upscaler on=" + UpscalerOn + " " + UpName); var end = new WaitForEndOfFrame(); var small = new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true);
        var carOff = new List<float>(); var roadOff = new List<float>(); var carMove = new List<float>(); var roadMove = new List<float>(); Matrix4x4 was = Matrix4x4.identity; bool have = false; var pts = new List<KeyValuePair<Transform, Vector3>>(); Vector3 roadWas = Vector3.zero; var before = new Dictionary<int, Vector3>();
        foreach (var q in parts.OrderByDescending(z => z.bounds.size.magnitude).Take(6)) pts.Add(new KeyValuePair<Transform, Vector3>(q.transform, q.transform.InverseTransformPoint(q.bounds.center)));
        for (int n = 0; n < 60 && upMotion != null && grabCam != null; n++)
        {
            yield return end; var c = grabCam; if (c == null || upMotion == null) break; var vp = c.nonJitteredProjectionMatrix * c.worldToCameraMatrix; Func<Matrix4x4, Vector3, Vector2> on = (m, w) => { var h = m * new Vector4(w.x, w.y, w.z, 1); return h.w <= 0 ? new Vector2(-9, -9) : new Vector2(h.x / h.w * 0.5f + 0.5f, h.y / h.w * 0.5f + 0.5f); };
            Func<Vector2, Vector2> told = uv => { int x = Mathf.Clamp((int)(uv.x * upMotion.width), 0, upMotion.width - 1), y = Mathf.Clamp((int)(uv.y * upMotion.height), 0, upMotion.height - 1); var old = RenderTexture.active; RenderTexture.active = upMotion; small.ReadPixels(new Rect(x, y, 1, 1), 0, 0); RenderTexture.active = old; var k = small.GetPixel(0, 0); return new Vector2(k.r, k.g); };
            if (have) { for (int i = 0; i < pts.Count; i++) { var w = pts[i].Key.TransformPoint(pts[i].Value); Vector3 w0; if (!before.TryGetValue(i, out w0)) continue; Vector2 a = on(was, w0), b = on(vp, w); if (b.x < 0.05f || b.x > 0.95f || b.y < 0.05f || b.y > 0.95f || a.x < -5) continue; var real = b - a; var said = told(b); var px = new Vector2(upMotion.width, upMotion.height); carOff.Add(Vector2.Scale(said - real, px).magnitude); carMove.Add(Vector2.Scale(real, px).magnitude); }
                RaycastHit hit; var ray = c.ViewportPointToRay(new Vector3(0.15f, 0.2f, 0)); if (Physics.Raycast(ray, out hit, 300f)) { Vector2 a = on(was, hit.point), b = on(vp, hit.point); if (a.x > -5) { var px = new Vector2(upMotion.width, upMotion.height); roadOff.Add(Vector2.Scale(told(b) - (b - a), px).magnitude); roadMove.Add(Vector2.Scale(b - a, px).magnitude); } } }
            was = vp; have = true; for (int i = 0; i < pts.Count; i++) before[i] = pts[i].Key.TransformPoint(pts[i].Value);
        }
        Func<List<float>, string> sum = l => { if (l.Count == 0) return "nothing"; l.Sort(); return l[l.Count / 2].ToString("F2") + " in the middle, " + l[(int)(l.Count * 0.9f)].ToString("F2") + " at 90%"; }; W("  MOVE car: really moved " + sum(carMove) + " pixels, told wrong by " + sum(carOff) + " (" + carOff.Count + ")"); W("  MOVE road: really moved " + sum(roadMove) + " pixels, told wrong by " + sum(roadOff) + " (" + roadOff.Count + ")");
        // the same moment of the drive: without upscaling and with it, each with the game's motion blur off, on and smoother, and once without sharpening
        float s0 = UpscaleSharpness.Value; int own = UpscalerKind.Value; var blur = rows.First(q => q.label == "Motion blur"); int b0 = blur.at(); Action<int> setBlur = b => { for (int z = 0; z < 4 && blur.at() != b; z++) blur.change(b > blur.at() ? 1 : -1); };
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return NetWait(14, () => CanGoBack); autopilot = true; var m = RaceManager.CurrentRaceManager; yield return NetWait(14, () => m.RaceTime > 8f);
        foreach (int way in new[] { 0, 1, 10, 11, 12, 21 }) { UseKind(way < 10 ? 0 : own); UpscaleSharpness.Value = way == 21 ? 0 : (int)s0; setBlur(way % 10); UpscalerRetry(); UpdateRenderScale(); yield return new WaitForSecondsRealtime(1.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "move_" + (way < 10 ? "off" : "up") + "_blur" + way % 10 + (way == 21 ? "_unsharp" : "") + ".png")); W("  MOVE picture: upscaler " + (UpscalerOn ? UpName : "off") + ", blur " + blur.value() + ", sharpness " + UpscaleSharpness.Value + ", speed " + MyCar.Car.SpeedMagnitude.ToString("F0")); yield return new WaitForSecondsRealtime(0.4f); }
        setBlur(b0);
        UpscaleSharpness.Value = (int)s0; autopilot = false; UpFav.Value = f0; UpscalerKind.Value = k0; UpscalerMode.Value = m0; PracticeRacers.Value = racers; PracticeCar.Value = car0; UpscalerRetry(); UpdateRenderScale(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator XessTest()
    {
        int k0 = UpscalerKind.Value, f0 = UpFav.Value, m0 = UpscalerMode.Value; bool place = PlaceOn.Value; PlaceOn.Value = false; Action<string> shot = q => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "xess_" + q + ".png")); UpscalerMode.Value = 1; W("  XESS card=" + SystemInfo.graphicsDeviceName + " maker=" + SystemInfo.graphicsDeviceVendorID.ToString("X") + " remembered=" + f0);
        foreach (int k in new[] { 1, 2, 1, 0, 2 }) { UseKind(k); UpscalerRetry(); UpdateRenderScale(); yield return new WaitForSecondsRealtime(2f); W("  XESS " + (k == 0 ? "off" : UpName) + ": on=" + UpscalerOn + " state=" + dlssState + " (" + UpscalerStatus() + ") world=" + (world == null ? "off" : world.width + "x" + world.height) + (k > 0 && UpscalerFailed() ? " says: " + UpscalerProblem : "")); if (k == 2) { shot("now"); yield return new WaitForSecondsRealtime(0.4f); } }
        UpFav.Value = f0; UpscalerKind.Value = k0; UpscalerMode.Value = m0; PlaceOn.Value = place; UpscalerRetry(); UpdateRenderScale();
    }
    IEnumerator SafeTest()
    {
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, r0 = RenderScale.Value, c0 = CustomScale.Value; Action<string> shot = q => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "safe_" + q + ".png")); Func<string> now = () => "on=" + UpscalerOn + " working=" + (dlssState == 1) + " world=" + (world == null ? "off" : world.width + "x" + world.height) + " resets left=" + resetFrames; UpscalerKind.Value = 1; UpscalerMode.Value = 1;
        testSplit = true; yield return TravelNow(tracks.First(q => q.Contains("Course_02 - Mountain")), null); yield return new WaitForSecondsRealtime(5f); W("  SAFE two players: game split=" + SplitScreenManager.SplitScreenOn + " noticed=" + splitNow + " " + now()); shot("split"); yield return new WaitForSecondsRealtime(0.4f); testSplit = false;
        int racers = PracticeRacers.Value; PracticeRacers.Value = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(3f); W("  SAFE one player again: noticed=" + splitNow + " " + now());
        testBreak = true; float worst = 0; for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } W("  SAFE DLSS broken on purpose: failures=" + dlssFailures + " " + now() + " says: " + UpscalerProblem + " " + UpscalerStatus()); shot("broken"); yield return new WaitForSecondsRealtime(0.4f); testBreak = false; yield return new WaitForSecondsRealtime(4f); W("  SAFE after that: failures=" + dlssFailures + " " + now()); shot("back"); yield return new WaitForSecondsRealtime(0.4f);
        UpscalerMode.Value = 5; CustomScale.Value = 34; UpscalerRetry(); yield return new WaitForSecondsRealtime(1.5f); W("  SAFE smallest size 34%: " + now() + " " + UpscalerStatus()); UpscalerMode.Value = m0; CustomScale.Value = c0; UpscalerKind.Value = 0; RenderScale.Value = 200; yield return new WaitForSecondsRealtime(1.5f); W("  SAFE 200%: " + now() + " card memory=" + SystemInfo.graphicsMemorySize + " largest side=" + SystemInfo.maxTextureSize); RenderScale.Value = r0; UpscalerKind.Value = 1; yield return new WaitForSecondsRealtime(1f);
        testFault = true; yield return new WaitForSecondsRealtime(0.5f); int f0 = Time.frameCount; yield return new WaitForSecondsRealtime(0.5f); shot("fault"); yield return new WaitForSecondsRealtime(0.4f); W("  SAFE menu code failing every frame: picture " + now() + " frames went on=" + (Time.frameCount - f0) + " caught=" + faults[1]); testFault = false; faults[1] = 0; UpscalerKind.Value = k0; UpscalerMode.Value = m0; PracticeRacers.Value = racers; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator LookTest()
    {
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, sh = UpscaleSharpness.Value;
        foreach (var t in new[] { "off:-1:0:0", "dlaa:0:0:0", "q_raw:1:1:0", "q_fin:1:0:0", "q_sharp:1:0:40", "q_sharp80:1:0:80", "p_sharp:3:0:40", "u_raw:4:1:0", "u_sharp:4:0:40" })
        {
            var v = t.Split(':'); int m = int.Parse(v[1]); UpscalerKind.Value = m < 0 ? 0 : 1; UpscalerMode.Value = Mathf.Max(0, m); testRawPicture = v[2] == "1"; UpscaleSharpness.Value = int.Parse(v[3]); resetFrames = 2; yield return new WaitForSecondsRealtime(1.6f);
            W("  LOOK " + v[0] + " " + UpscalerStatus() + " sharper textures=" + biased.Count + " by " + biasNow.ToString("F2")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "look_" + v[0] + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        testRawPicture = false; UpscalerKind.Value = k0; UpscalerMode.Value = m0; UpscaleSharpness.Value = sh;
    }
    IEnumerator ReflectionTest()
    {
        int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, c0 = CustomScale.Value; bool f0 = FullReflections.Value; UpscalerKind.Value = 1; testLightSpeed = 100f; ApplyState();
        foreach (var t in new[] { new[] { 0, 1, 75 }, new[] { 1, 0, 75 }, new[] { 1, 1, 75 }, new[] { 3, 0, 75 }, new[] { 3, 1, 75 }, new[] { 5, 1, 80 } })
        {
            UpscalerMode.Value = t[0]; FullReflections.Value = t[1] == 1; CustomScale.Value = t[2]; yield return new WaitForSecondsRealtime(1.3f); ResetWindow(); yield return new WaitForSecondsRealtime(0.7f);
            W("  REFLECT " + modeNames[t[0]] + " full=" + t[1] + " drawn=" + world.width + "x" + world.height + " fps=" + (1000f / frames.Average()).ToString("F0") + " status=" + UpscalerStatus());
            ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "ref_" + t[0] + "_" + t[1] + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        UpscalerKind.Value = k0; UpscalerMode.Value = m0; CustomScale.Value = c0; FullReflections.Value = f0; testLightSpeed = 1f; ApplyState();
    }
    IEnumerator DlssTest(string what)
    {
        string dir = BepInEx.Paths.BepInExRootPath; int k0 = UpscalerKind.Value, m0 = UpscalerMode.Value, s0 = RenderScale.Value; RenderScale.Value = 100;
        Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(dir, "dlss_" + n + ".png"));
        if (what == "modes")
            foreach (int m in new[] { -1, 0, 1, 2, 3, 4 })
            {
                UpscalerKind.Value = m < 0 ? 0 : 1; UpscalerMode.Value = Mathf.Max(0, m); yield return new WaitForSecondsRealtime(1.3f); ResetWindow(); yield return new WaitForSecondsRealtime(0.8f);
                W("  DLSS mode " + m + ": world=" + (world == null ? "off" : world.width + "x" + world.height) + " status=" + UpscalerStatus()); Flush(); shot("mode" + m); yield return new WaitForSecondsRealtime(0.4f);
            }
        else
        {
            UpscalerKind.Value = 1; UpscalerMode.Value = 3;
            foreach (var g in new[] { new[] { -1f, -1f }, new[] { 1f, 1f }, new[] { -1f, 1f }, new[] { 1f, -1f } })
            {
                signJX = g[0]; signJY = g[1]; resetFrames = 2; string n = (g[0] < 0 ? "m" : "p") + (g[1] < 0 ? "m" : "p"); yield return new WaitForSecondsRealtime(1.2f); shot("j_" + n + "_a"); yield return new WaitForSecondsRealtime(0.35f); shot("j_" + n + "_b"); yield return new WaitForSecondsRealtime(0.4f);
            }
            W("  DLSS signs done, status=" + UpscalerStatus()); signJX = -1; signJY = -1;
        }
        UpscalerKind.Value = k0; UpscalerMode.Value = m0; RenderScale.Value = s0;
    }
}
