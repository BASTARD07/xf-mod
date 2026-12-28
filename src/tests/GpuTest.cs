using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// Where the graphics chip spends its time. The race is stopped at one spot, so every picture is the same, and one part after another is switched off. Test only.
// gputest <other cars> <spots>
public partial class XFPerfFix
{
    class GpuTry { public string name; public Action on, off; }
    static float gpuMid, workMid; static readonly FrameTiming[] gpuFt = new FrameTiming[1];
    static float gpuWait = 0.35f, gpuTake = 0.8f;
    IEnumerator GpuOne()
    {
        for (float w = Time.unscaledTime; Time.unscaledTime - w < gpuWait;) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; }
        var l = new List<float>(); double b0 = Busy(); int n = 0;
        for (float s = Time.unscaledTime; Time.unscaledTime - s < gpuTake;) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; n++; if (FrameTimingManager.GetLatestTimings(1, gpuFt) > 0 && gpuFt[0].gpuFrameTime > 0) l.Add((float)gpuFt[0].gpuFrameTime); }
        gpuMid = MiddleOf(l); workMid = (float)((Busy() - b0) / Math.Max(1, n));
    }
    static string N2(double v) { return v.ToString("F2", CultureInfo.InvariantCulture); }
    IEnumerator GpuRun(string tag, List<GpuTry> tries)
    {
        yield return GpuOne(); float g0 = gpuMid, c0 = workMid; var said = new List<KeyValuePair<float, string>>();
        foreach (var t in tries)
        {
            bool ok = true; try { t.on(); } catch (Exception e) { W("  GPU " + t.name + " not possible: " + e.Message); ok = false; } if (ok) yield return GpuOne(); float g = gpuMid, c = workMid;
            try { t.off(); } catch (Exception e) { W("  GPU " + t.name + " not put back: " + e.Message); } if (!ok) continue; yield return GpuOne();
            float g1 = (g0 + gpuMid) / 2, c1 = (c0 + workMid) / 2; said.Add(new KeyValuePair<float, string>(g1 - g, "  GPU " + tag + " " + t.name + ": " + N2(g) + " ms instead of " + N2(g1) + ", saves " + N2(g1 - g) + ", processor saves " + N2(c1 - c))); g0 = gpuMid; c0 = workMid;
        }
        foreach (var s in said.OrderByDescending(q => q.Key)) W(s.Value);
    }
    // The haze keeps its settings in a file shared by all tracks. Only this copy in memory is changed.
    static Aura2API.AuraQualitySettings HazeSet(Aura2API.AuraCamera a) { return a.frustumSettings.QualitySettings; }
    static GpuTry HazeTry(Aura2API.AuraCamera a, string name, Action<Aura2API.AuraQualitySettings> change)
    {
        var was = HazeSet(a); var copy = Instantiate(was); return new GpuTry { name = "haze " + name, on = () => { change(copy); a.frustumSettings.QualitySettings = copy; }, off = () => a.frustumSettings.QualitySettings = was };
    }
    IEnumerator GpuTest(string v)
    {
        var a = v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); int cars = a.Length > 0 ? int.Parse(a[0]) : 29, spots = a.Length > 1 ? int.Parse(a[1]) : 2;
        int racers = PracticeRacers.Value, cap0 = Application.targetFrameRate, perf = PerfLevel.Value, lat = LatencyMode.Value, up = UpscalerKind.Value, mode = UpscalerMode.Value, custom = CustomScale.Value, scale = RenderScale.Value, sharp = UpscaleSharpness.Value; string car0 = PracticeCar.Value; bool saves = Config.SaveOnConfigSet, keep = PracticeSave.Value;
        Config.SaveOnConfigSet = false; PracticeSave.Value = false; PerfLevel.Value = 0; LatencyMode.Value = 0; W("  GPU " + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsDeviceType + " " + Screen.width + "x" + Screen.height + " | " + string.Join(" ", ReadLook(GraphicsEditor.CurrentSettings)));
        yield return CpuTrack(cars);
        for (int k = 0; k < spots; k++)
        {
            if (k > 0) yield return new WaitForSecondsRealtime(10f); Time.timeScale = 0; yield return null; yield return null; string tag = "spot" + (k + 1);
            var cam = upCam != null ? upCam : Camera.main; if (cam == null) { W("  GPU no camera"); break; }
            if (k == 0)
            {
                foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) W("  GPU camera " + c.name + " on=" + c.enabled + " " + c.actualRenderingPath + " hdr=" + c.allowHDR + " msaa=" + c.allowMSAA + " depth=" + c.depthTextureMode + " clear=" + c.clearFlags + " to " + (c.targetTexture == null ? "screen" : c.targetTexture.width + "x" + c.targetTexture.height) + " parts: " + string.Join(", ", c.GetComponents<Behaviour>().Where(q => q.enabled).Select(q => q.GetType().Name).ToArray()) + " | orders: " + string.Join(", ", Enum.GetValues(typeof(CameraEvent)).Cast<CameraEvent>().SelectMany(q => c.GetCommandBuffers(q).Select(z => q + "/" + z.name)).ToArray()));
                W("  GPU engine: smooth edges " + QualitySettings.antiAliasing + ", soft particles " + QualitySettings.softParticles + ", pixel lights " + QualitySettings.pixelLightCount + ", live probes " + QualitySettings.realtimeReflectionProbes + ", shadow " + QualitySettings.shadowResolution + ", lights " + FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(q => q.enabled) + ", probes " + string.Join(",", FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).GroupBy(q => q.mode + "/" + q.refreshMode + "/" + q.resolution).Select(q => q.Count() + "x" + q.Key).ToArray()));
            }
            var tries = new List<GpuTry>(); Action<string, Action, Action> add = (n, on, off) => tries.Add(new GpuTry { name = n, on = on, off = off });
            // 1. the light haze, part by part
            var aura = cam.GetComponent<Aura2API.AuraCamera>(); if (aura != null && aura.enabled)
            {
                var q0 = HazeSet(aura); var g0 = q0.frustumGridResolution; if (k == 0) W("  GPU haze set: " + JsonUtility.ToJson(q0) + " | " + JsonUtility.ToJson(aura.frustumSettings.BaseSettings));
                add("haze off", () => aura.enabled = false, () => aura.enabled = true);
                foreach (var g in new[] { new Vector3Int(g0.x / 2, g0.y / 2, g0.z), new Vector3Int(g0.x, g0.y, g0.z / 2), new Vector3Int(g0.x / 2, g0.y / 2, g0.z / 2), new Vector3Int(96, 54, 64), new Vector3Int(80, 45, 64) }) { var gg = g; tries.Add(HazeTry(aura, "grid " + g.x + "x" + g.y + "x" + g.z, q => q.frustumGridResolution = gg)); }
                tries.Add(HazeTry(aura, "simple smoothing", q => q.texture3DFiltering = Aura2API.Texture3DFiltering.Linear)); tries.Add(HazeTry(aura, "no culling", q => q.enableOcclusionCulling = false)); tries.Add(HazeTry(aura, "no sun shadows in it", q => q.enableDirectionalLightsShadows = false)); tries.Add(HazeTry(aura, "no volumes", q => q.enableVolumes = false)); tries.Add(HazeTry(aura, "no noise", q => q.enableVolumesNoiseMask = false)); tries.Add(HazeTry(aura, "no memory of the last picture", q => q.enableTemporalReprojection = false));
                tries.Add(HazeTry(aura, "small grid and simple smoothing", q => { q.frustumGridResolution = new Vector3Int(g0.x / 2, g0.y / 2, g0.z / 2); q.texture3DFiltering = Aura2API.Texture3DFiltering.Linear; }));
            }
            // 2. everything else hanging on the camera
            foreach (var b in cam.GetComponents<Behaviour>().Where(q => q.enabled && !(q is Camera) && !(q is AudioListener) && !(q is Aura2API.AuraCamera))) { var bb = b; add("camera part " + b.GetType().Name + " off", () => bb.enabled = false, () => bb.enabled = true); }
            // 3. single picture effects
            var fx = FindObjectsByType<PostProcessVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled).SelectMany(q => (q.HasInstantiatedProfile() ? q.profile : q.sharedProfile) == null ? new List<PostProcessEffectSettings>() : (q.HasInstantiatedProfile() ? q.profile : q.sharedProfile).settings).Where(q => q != null && q.active && q.enabled.value).Distinct().GroupBy(q => q.GetType().Name).ToList();
            foreach (var f in fx) { var list = f.ToList(); add("effect " + f.Key + " off", () => { foreach (var q in list) q.active = false; }, () => { foreach (var q in list) q.active = true; }); }
            // 4. size of the picture, the upscaler, shadows
            if (up > 0) { add("upscaler off, same size", () => { UpscalerKind.Value = 0; RenderScale.Value = Mathf.Max(50, Mathf.RoundToInt(ModeScale() * 100)); UpdateRenderScale(); }, () => { UpscalerKind.Value = up; RenderScale.Value = scale; UpdateRenderScale(); }); add("drawn at a third", () => { UpscalerMode.Value = 4; UpdateRenderScale(); }, () => { UpscalerMode.Value = mode; UpdateRenderScale(); }); add("no sharpening", () => UpscaleSharpness.Value = 0, () => UpscaleSharpness.Value = sharp); }
            var shad = QualitySettings.shadows; int casc = QualitySettings.shadowCascades; float dist = QualitySettings.shadowDistance, lod = QualitySettings.lodBias; var ani = QualitySettings.anisotropicFiltering; var suns = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled && q.type == LightType.Directional).ToList(); var sunSize = suns.Select(q => q.shadowCustomResolution).ToList();
            add("no shadows", () => QualitySettings.shadows = ShadowQuality.Disable, () => QualitySettings.shadows = shad); add("hard shadows", () => QualitySettings.shadows = ShadowQuality.HardOnly, () => QualitySettings.shadows = shad); add("shadows in 2 parts", () => QualitySettings.shadowCascades = 2, () => QualitySettings.shadowCascades = casc); add("shadow picture 1024", () => { foreach (var s in suns) s.shadowCustomResolution = 1024; }, () => { for (int i = 0; i < suns.Count; i++) suns[i].shadowCustomResolution = sunSize[i]; });
            add("less distant detail", () => QualitySettings.lodBias = 1f, () => QualitySettings.lodBias = lod); add("no texture filtering", () => QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable, () => { QualitySettings.anisotropicFiltering = ani; ApplyFiltering(); });
            var lamps = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled && q.type != LightType.Directional).ToList(); if (lamps.Count > 0) add("no lamps (" + lamps.Count + ")", () => { foreach (var q in lamps) q.enabled = false; }, () => { foreach (var q in lamps) q.enabled = true; });
            var canv = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled && q.isRootCanvas).ToList(); add("game's own displays off", () => { foreach (var q in canv) q.enabled = false; }, () => { foreach (var q in canv) q.enabled = true; });
            int mask = cam.cullingMask; add("nothing drawn at all", () => cam.cullingMask = 0, () => cam.cullingMask = mask); var clear = cam.clearFlags; add("no sky", () => cam.clearFlags = CameraClearFlags.SolidColor, () => cam.clearFlags = clear);
            // 5. what is in the picture, by the kind of surface
            var seen = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled && q.isVisible && q.sharedMaterial != null).ToList(); foreach (var g in seen.GroupBy(q => q.sharedMaterial.shader.name).OrderByDescending(q => q.Count()).Take(18)) { var list = g.ToList(); add("without " + g.Key + " (" + list.Count + ", order " + list[0].sharedMaterial.renderQueue + ")", () => { foreach (var q in list) if (q != null) q.enabled = false; }, () => { foreach (var q in list) if (q != null) q.enabled = true; }); }
            var glass = seen.Where(q => q.sharedMaterial.renderQueue >= 2500).ToList(); add("without anything see-through (" + glass.Count + ")", () => { foreach (var q in glass) if (q != null) q.enabled = false; }, () => { foreach (var q in glass) if (q != null) q.enabled = true; });
            yield return GpuRun(tag, tries); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "gpu_" + tag + ".png")); yield return null; yield return null;
            // what the cheaper haze looks like, on the same picture
            if (aura != null && aura.enabled)
            {
                var g0 = HazeSet(aura).frustumGridResolution; var looks = new List<GpuTry> { new GpuTry { name = "as it is", on = () => { }, off = () => { } }, new GpuTry { name = "off", on = () => aura.enabled = false, off = () => aura.enabled = true }, new GpuTry { name = "as it is again", on = () => { }, off = () => { } }, HazeTry(aura, "half", q => { q.frustumGridResolution = new Vector3Int(g0.x / 2, g0.y / 2, g0.z / 2); }), HazeTry(aura, "half simple", q => { q.frustumGridResolution = new Vector3Int(g0.x / 2, g0.y / 2, g0.z / 2); q.texture3DFiltering = Aura2API.Texture3DFiltering.Linear; }), HazeTry(aura, "96", q => q.frustumGridResolution = new Vector3Int(96, 54, 64)), HazeTry(aura, "simple", q => q.texture3DFiltering = Aura2API.Texture3DFiltering.Linear) };
                Color32[] first = null; foreach (var t in looks)
                {
                    t.on(); yield return new WaitForSecondsRealtime(1.2f); yield return new WaitForEndOfFrame(); var pic = ScreenCapture.CaptureScreenshotAsTexture(); var px = pic.GetPixels32(); if (first == null) first = px; double sum = 0; int n = 0, most = 0; for (int i = 0; i < Math.Min(px.Length, first.Length); i += 31, n++) { int d = Math.Abs(px[i].r - first[i].r) + Math.Abs(px[i].g - first[i].g) + Math.Abs(px[i].b - first[i].b); sum += d; most = Math.Max(most, d); }
                    W("  GPU " + tag + " look " + t.name + ": apart from the first " + N2(sum / Math.Max(1, n) / 3) + " of 255, at most " + most / 3); System.IO.File.WriteAllBytes(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "gpu_" + tag + "_" + t.name.Replace(' ', '_') + ".png"), pic.EncodeToPNG()); Destroy(pic); t.off(); yield return null;
                }
            }
            Time.timeScale = 1;
        }
        Time.timeScale = 1; autopilot = false; Application.targetFrameRate = cap0; PracticeRacers.Value = racers; PracticeCar.Value = car0; PracticeSave.Value = keep; PerfLevel.Value = perf; LatencyMode.Value = lat; UpscalerKind.Value = up; UpscalerMode.Value = mode; CustomScale.Value = custom; RenderScale.Value = scale; UpscaleSharpness.Value = sharp; Config.SaveOnConfigSet = saves; UpdateRenderScale(); ApplyState(); yield return TravelNow("MENU - MAIN MENU", null);
    }
}
