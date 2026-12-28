using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// Draws the 3D world at its own size and stretches it to the screen, so menus and text stay sharp.
// This is also the base for the upscalers: they replace the plain stretch in Show.
public partial class XFPerfFix
{
    internal static ConfigEntry<int> RenderScale;
    static RenderTexture world; static Camera showCam; static CommandBuffer show; static bool comparingScale;
    static readonly HashSet<Camera> scaled = new HashSet<Camera>();
    // Cameras that draw on top of the finished world, such as the characters in the car menu. They must use the same plain screen format as showCam:
    // otherwise Unity gives them a separate, empty picture and copies that over the world, which turns everything behind them black.
    // Every camera of this moment, in one kept list: asking Unity the usual way makes a new one three times in every frame.
    static Camera[] camKeep = new Camera[8]; static int camFrame = -1; static readonly List<Camera> camList = new List<Camera>();
    static List<Camera> AllCams { get { int f = Time.frameCount, n = Camera.allCamerasCount; if (f == camFrame && n == camList.Count) return camList; camFrame = f; if (n > camKeep.Length) camKeep = new Camera[n + 4]; n = Camera.GetAllCameras(camKeep); camList.Clear(); for (int i = 0; i < n; i++) if (camKeep[i] != null) camList.Add(camKeep[i]); return camList; } }
    static readonly Dictionary<Camera, bool[]> onTop = new Dictionary<Camera, bool[]>(); static bool testOldOnTop;
    static void MatchOnTop(float worldDepth)
    {
        if (testOldOnTop) { FreeOnTop(); return; }
        foreach (var c in AllCams)
        {
            if (c == showCam || c.targetTexture != null || c.targetDisplay != 0 || c.depth <= worldDepth || onTop.ContainsKey(c) || c.clearFlags != CameraClearFlags.Nothing && c.clearFlags != CameraClearFlags.Depth) continue;
            onTop[c] = new[] { c.allowHDR, c.allowMSAA }; c.allowHDR = false; c.allowMSAA = false; I.W("drawn on top of the world: " + c.name + " depth=" + c.depth + " world=" + worldDepth);
        }
    }
    static void FreeOnTop() { foreach (var k in onTop) if (k.Key != null) { k.Key.allowHDR = k.Value[0]; k.Key.allowMSAA = k.Value[1]; } onTop.Clear(); }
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

    static void SetupRenderScale(ConfigFile cfg)
    {
        RenderScale = cfg.Bind("Look", "RenderScale", 100, new ConfigDescription("Size of the 3D picture in percent of the screen. Menus are not affected.", new AcceptableValueRange<int>(50, 200)));
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Render scale", wholeNote = true, lowestName = "50%",
            help = "Fine-tunes 3D resolution in percent of the screen. Lower is faster but blurrier. Above 100% is sharper but much slower.",
            value = () => ShownScale + "%", note = () => { if (UpscalerOn) { var z = WorldSize(); return "3D world: " + z.x + " x " + z.y + ", rebuilt to " + Screen.width + " x " + Screen.height + "."; } var s = WorldSize(); return "3D world: " + s.x + " x " + s.y + ", shown at " + Screen.width + " x " + Screen.height + "."; },
            change = d => { if (UpscalerOn) { FineTune(ShownScale + d * 5); return; } int v = Mathf.Clamp(RenderScale.Value + d * 10, 50, 200); if (v == RenderScale.Value) return; StartCost(); RenderScale.Value = v; if (GraphicsEditor.CurrentSettings.ResolutionScale != 1f) Change((ref GraphicsEditor.GraphicsSettings s) => s.ResolutionScale = 1f); UpdateRenderScale(); },
            lowest = () => { if (UpscalerOn || RenderScale.Value <= 50) return null; comparingScale = true; UpdateRenderScale(); return () => { comparingScale = false; UpdateRenderScale(); }; },
            reset = () => { StartCost(); if (UpscalerOn) UpscalerMode.Value = 1; else RenderScale.Value = 100; UpdateRenderScale(); } });
    }
    // One percentage for both: with upscaling on it is the size before the picture is rebuilt.
    static int ShownScale { get { return UpscalerOn ? Mathf.RoundToInt(ModeScale() * 100) : RenderScale.Value; } }
    static void FineTune(int percent) { percent = Mathf.Clamp(percent, 34, 100); if (percent == ShownScale) return; StartCost(); CustomScale.Value = percent; UpscalerMode.Value = 5; UpdateRenderScale(); }
    // ------------------------------------------------------------ 3D resolution: the same thing in real sizes, for people who do not think in percent
    // The percentage stays what counts and is saved. The picked height only makes it exact: 67% of 2160 is 1447, but whoever picked 1440 gets 1440.
    static ConfigEntry<int> WorldHeight; static readonly int[] worldHeights = { 4320, 2880, 2160, 1800, 1440, 1200, 1080, 900, 720, 600, 540 }; static int seenHeight;
    static float Exact(int percent) { int h = WorldHeight == null ? 0 : WorldHeight.Value; return h > 0 && Screen.height > 0 && Mathf.RoundToInt(100f * h / Screen.height) == percent ? (float)h / Screen.height : percent / 100f; }
    static string SizeText(int h) { return Mathf.RoundToInt(Screen.width * (float)h / Screen.height / 2f) * 2 + " x " + h; }
    static List<int> WorldHeights() { int full = Screen.height; float least = UpscalerOn ? 1f / 3f : 0.5f, most = UpscalerOn ? 1f : 2f; return worldHeights.Concat(new[] { full }).Distinct().Where(q => (float)q / full >= least - 0.001f && (float)q / full <= most + 0.001f).OrderByDescending(q => q).ToList(); }
    static int WorldPick() { int h = WorldSize().y; var l = WorldHeights(); int i = l.FindIndex(q => Mathf.Abs(q - h) <= 2); return i; }
    static void PickWorld(int h)
    {
        StartCost(); float k = (float)h / Screen.height; WorldHeight.Value = h; if (GraphicsEditor.CurrentSettings.ResolutionScale != 1f) Change((ref GraphicsEditor.GraphicsSettings s) => s.ResolutionScale = 1f);
        if (UpscalerOn) { int m = Array.FindIndex(modeScale, q => Mathf.Abs(q * Screen.height - h) <= 2f); if (m >= 0) UpscalerMode.Value = m; else { CustomScale.Value = Mathf.Clamp(Mathf.RoundToInt(k * 100), 34, 100); UpscalerMode.Value = 5; } } else RenderScale.Value = Mathf.Clamp(Mathf.RoundToInt(k * 100), 50, 200); UpdateRenderScale();
    }
    // Another screen resolution leaves the picked 3D resolution as it is, only never above the screen when it was not above it before.
    static void WatchHeight()
    {
        int now = Screen.height, was = seenHeight; if (now == was || now < 100) return; seenHeight = now; int h = WorldHeight.Value; if (was == 0 || h == 0 || UpscalerOn && UpscalerMode.Value != 5) return; int had = UpscalerOn ? CustomScale.Value : RenderScale.Value; if (had == 100 || Mathf.RoundToInt(100f * h / was) != had) return;
        float k = (float)h / now; if (had <= 100) k = Mathf.Min(k, 1f); int p = Mathf.RoundToInt(k * 100); if (UpscalerOn) CustomScale.Value = Mathf.Clamp(p, 34, 100); else RenderScale.Value = Mathf.Clamp(p, 50, 200); I.W("3D resolution kept at " + WorldSize() + " after the screen changed from " + was + " to " + now);
    }
    static void WorldRow(ConfigFile cfg)
    {
        WorldHeight = cfg.Bind("Look", "WorldHeight", 0, new ConfigDescription("The height in lines picked for the 3D world. Only makes the percentage exact. 0: none picked.", new AcceptableValueRange<int>(0, 8640)));
        rows.Add(new Row { page = 0, section = "SCREEN", label = "3D resolution", wholeNote = true, tag = "NEW", origin = "Added by this mod.", defaultName = () => "same as the screen", help = "The size of the 3D world only. Lower is faster. Menus and text stay as sharp as the screen. Fine-tune it with Render scale.",
            value = () => { var s = WorldSize(); int i = WorldPick(); return (i < 0 ? s.x + " x " + s.y : SizeText(WorldHeights()[i])) + (Mathf.Abs(s.y - Screen.height) <= 2 ? " (SCREEN)" : ""); },
            note = () => Mathf.Abs(WorldSize().y - Screen.height) <= 2 ? UpscalerOn ? "Full size, with the upscaler for clean edges." : "The same size as the screen." : UpscalerOn ? UpName + " rebuilds it to " + Screen.width + " x " + Screen.height + "." : "Stretched to " + Screen.width + " x " + Screen.height + ". Upscaling would look better.",
            change = d => { var l = WorldHeights(); int h = WorldSize().y, i = WorldPick(); if (i >= 0) i = Mathf.Clamp(i - d, 0, l.Count - 1); else { i = d > 0 ? l.FindLastIndex(q => q > h) : l.FindIndex(q => q < h); if (i < 0) i = d > 0 ? 0 : l.Count - 1; } if (Mathf.Abs(l[i] - h) > 2) PickWorld(l[i]); },
            list = () => WorldHeights().Select(q => SizeText(q) + (q == Screen.height ? " (SCREEN)" : "")).ToArray(), now = () => WorldPick(), pick = k => { var l = WorldHeights(); if (k >= 0 && k < l.Count) PickWorld(l[k]); }, reset = () => PickWorld(Screen.height) });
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
    static int ScaleNow { get { return !On ? 100 : comparingScale ? 50 : RenderScale.Value; } }
    static Vector2Int WorldSize() { float k = UpscalerOn ? ModeScale() : Exact(ScaleNow); 
        // Never larger than the graphics card can make, or than its memory can reasonably hold.
        if (k > 1f) { float most = Mathf.Max(1f, Mathf.Sqrt(SystemInfo.graphicsMemorySize * 5000f / ((float)Screen.width * Screen.height))), side = (float)SystemInfo.maxTextureSize / Mathf.Max(Screen.width, Screen.height); k = Mathf.Min(k, Mathf.Min(most, Mathf.Max(1f, side))); }
        return new Vector2Int(Mathf.Max(64, Mathf.RoundToInt(Screen.width * k / 2f) * 2), Mathf.Max(64, Mathf.RoundToInt(Screen.height * k / 2f) * 2)); }
    static bool DrawsWorld(Camera c) { return c != showCam && c.targetDisplay == 0 && (c.targetTexture == null || c.targetTexture == world) && c.GetComponent<PostProcessLayer>() != null; }
    // DLSS rebuilds one picture from one camera. In split screen it is paused; with cameras on top of each other it follows the last one.
    static void WatchCameras()
    {
        int n = 0; bool part = false; upCam = null; foreach (var c in AllCams) if (DrawsWorld(c)) { n++; part |= c.rect.width < 0.99f || c.rect.height < 0.99f; if (upCam == null || c.depth >= upCam.depth) upCam = c; }
        bool split = n > 1 && part; if (split != splitNow) { splitNow = split; I.W("split screen: " + (split ? "DLSS paused" : "over")); }
    }

    // Called every frame: cameras appear, disappear and change with scenes and split screen.
    static void UpdateRenderScale()
    {
        WatchHeight(); if (UpscalerKind.Value > 0) WatchCameras(); else splitNow = false; bool want = ScaleNow != 100 || UpscalerOn;
        if (!want && world == null) return;
        if (!want) { StopRenderScale(); return; }
        var size = WorldSize();
        if (world == null || world.width != size.x || world.height != size.y)
        {
            var old = world;
            world = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)   // HDR, or bright things stop lighting their surroundings
                { name = "XF world", filterMode = FilterMode.Bilinear, useMipMap = false };
            if (!world.Create())
            {
                W0("could not make a picture of " + size); Destroy(world); world = old; StopRenderScale(); RenderScale.Value = 100; if (UpscalerOn) UpscalerKind.Value = 0; Toast("CAREFUL", "Your graphics card could not draw at that size, so Render scale is back at 100%."); return;
            }
            foreach (var c in scaled) if (c != null && c.targetTexture == old) c.targetTexture = world;
            if (old != null) { old.Release(); Destroy(old); }
            
        }
        if (!world.IsCreated()) world.Create(); float last = -100;
        foreach (var c in AllCams)
        {
            if (c == showCam) continue;
            if (c.targetTexture == null && c.targetDisplay == 0 && c.GetComponent<PostProcessLayer>() != null) { c.targetTexture = world; scaled.Add(c); }
            if (c.targetTexture == world) last = Mathf.Max(last, c.depth);
        }
        if (showCam == null)
        {
            var go = new GameObject("XF screen") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go);
            showCam = go.AddComponent<Camera>(); showCam.cullingMask = 0; showCam.clearFlags = CameraClearFlags.SolidColor; showCam.backgroundColor = Color.black;
            showCam.allowHDR = false; showCam.allowMSAA = false; showCam.useOcclusionCulling = false; showCam.renderingPath = RenderingPath.Forward;
            show = new CommandBuffer { name = "XF show world" }; showCam.AddCommandBuffer(CameraEvent.AfterEverything, show);
        }
        showCam.depth = last + 0.5f; showCam.enabled = last > -100; if (last > -100) MatchOnTop(last);
        UpscalerTextures();
    }
    static void W0(string s) { I.W("RENDERSCALE " + s); }
    static void StopRenderScale()
    {
        FreeOnTop(); if (upOut != null) FreeUpscaler();
        foreach (var c in scaled) if (c != null && c.targetTexture == world) c.targetTexture = null;
        scaled.Clear();
        if (showCam != null) { Destroy(showCam.gameObject); showCam = null; } if (show != null) { show.Release(); show = null; }
        if (world != null) { world.Release(); Destroy(world); world = null; }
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
