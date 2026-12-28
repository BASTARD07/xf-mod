using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using GS = GraphicsEditor.GraphicsSettings;

// One choice that sets the options that matter for speed and looks. The player's own setup is kept as MY SETTINGS.
public partial class XFPerfFix
{
    static ConfigEntry<string> MyGraphics; const float Leave = float.NaN;
    static readonly string[] presetNames = { "MY SETTINGS", "ORIGINAL GAME", "FAST", "BALANCED", "BEST LOOKING" };
    static readonly string[] presetNotes = { "Your own mix.", "How the game looked before this mod.", "For handhelds and older graphics cards.", "Looks good and still runs fast.", "Everything turned up. For strong graphics cards." };
    static int PresetUp { get { string n = SystemInfo.graphicsDeviceName; if (n.Contains("RTX") && UpPossible(1)) return 1; return (SystemInfo.graphicsDeviceVendorID == 0x8086 && n.Contains("Arc") || Dx12) && UpPossible(2) ? 2 : 0; } }   // DLSS, XeSS or none
    static float TexturesForCard { get { int mb = SystemInfo.graphicsMemorySize; return mb >= 7500 ? 0 : mb >= 5500 ? 1 : 2; } }

    // bounced light, reflections, corner shading, haze, shadows, shadow sharpness, distance, textures, filtering mode, filtering level, edges, upscaler, its quality, full reflections, lamps | bloom, blur, three strengths, dark edges, fringes
    static float[] ReadLook(GS s)
    {
        return new float[] { s.GI_Quality, s.SSR_Quality, s.AO_Quality, HazeLevel(s), (int)s.Shadowquality, (int)s.ShadowRes, s.LOD_Bias, s.TextureQuality, (int)s.AnisoQuality, FilterLevel.Value, s.AntiAliasing, UpscalerKind.Value, UpscalerMode.Value, FullReflections.Value ? 1 : 0, LampShadows.Value,
            s.BloomQuality, s.BlurQuality, LightStrength.Value, CornerStrength.Value, BloomStrength.Value, EdgeDarkening.Value ? 1 : 0, ColourFringes.Value ? 1 : 0 };
    }
    static float[] PresetLook(int p)
    {
        float up = PresetUp, L = Leave, force = (int)AnisotropicFiltering.ForceEnable;
        if (p == 0) { var t = MyGraphics.Value.Split(';'); float x; return t.Length == 22 && t.All(q => float.TryParse(q, NumberStyles.Float, CultureInfo.InvariantCulture, out x)) ? t.Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray() : null; }
        if (p == 1) { var v = ReadLook(Defaults()); v[3] = 2; v[9] = 16; v[11] = 0; v[12] = 1; v[13] = 1; v[14] = 0; v[17] = v[18] = v[19] = 100; v[20] = v[21] = 1; return v; }
        if (p == 2) return new[] { 1, 1, 1, 0, 2, 1, 1, TexturesForCard, force, 4, 2, up, 3, 0, 0, L, L, L, L, L, L, L };
        if (p == 3) return new[] { 2, 2, 2, 1, 2, 3, 2.5f, TexturesForCard, force, 16, 3, up, 1, 1, 0, L, L, L, L, L, L, L };
        return new[] { 3, 3, 2, 2, 2, 3, 7, TexturesForCard, force, 16, 3, up, 0, 1, 0, L, L, L, L, L, L, L };
    }
    static bool SameLook(float[] now, float[] want) { if (want == null) return false; for (int i = 0; i < want.Length; i++) if (!float.IsNaN(want[i]) && Mathf.Abs(now[i] - want[i]) > 0.01f && !(want[11] == 0 && (i == 12 || i == 13))) return false; return true; }   // the upscaler's own options mean nothing while it is off
    static int PresetNow { get { var now = ReadLook(GraphicsEditor.CurrentSettings); for (int p = 1; p < presetNames.Length; p++) if (SameLook(now, PresetLook(p))) return p; return 0; } }

    static void UsePreset(int p)
    {
        pickedTex = -1;
        int was = PresetNow; if (p == was) return; var seen = ReadLook(GraphicsEditor.CurrentSettings); if (was == 0 && (PresetLook(0) == null || !Enumerable.Range(2, 3).Any(k => { var w = PresetLook(k); w[11] = w[12] = w[13] = Leave; return SameLook(seen, w); }))) MyGraphics.Value = string.Join(";", ReadLook(GraphicsEditor.CurrentSettings).Select(q => q.ToString(CultureInfo.InvariantCulture)));
        var v = PresetLook(p); if (v == null) return; StartCost(); Func<int, float, float> get = (i, old) => float.IsNaN(v[i]) ? old : v[i];
        FilterLevel.Value = (int)get(9, FilterLevel.Value); UseKind((int)get(11, 0)); UpscalerMode.Value = (int)get(12, 1); FullReflections.Value = get(13, 1) > 0; LampShadows.Value = (int)get(14, 0);
        LightStrength.Value = (int)get(17, LightStrength.Value); CornerStrength.Value = (int)get(18, CornerStrength.Value); BloomStrength.Value = (int)get(19, BloomStrength.Value); EdgeDarkening.Value = get(20, EdgeDarkening.Value ? 1 : 0) > 0; ColourFringes.Value = get(21, ColourFringes.Value ? 1 : 0) > 0;
        Change((ref GS s) =>
        {
            s.GI_Quality = (int)v[0]; s.SSR_Quality = (int)v[1]; s.AO_Quality = (int)v[2]; SetHaze(ref s, v[3]); s.Shadowquality = (ShadowQuality)(int)v[4]; s.ShadowRes = (ShadowResolution)(int)v[5]; s.LOD_Bias = v[6]; s.TextureQuality = (int)v[7]; s.AnisoQuality = (AnisotropicFiltering)(int)v[8]; s.AntiAliasing = (int)v[10];
            if (!float.IsNaN(v[15])) s.BloomQuality = (int)v[15]; if (!float.IsNaN(v[16])) s.BlurQuality = (int)v[16];
        });
        UpdateRenderScale(); UpdateLamps(true); ApplyState();
    }
    static void SetupPresets(ConfigFile cfg)
    {
        MyGraphics = cfg.Bind("Look", "MySettings", "", "Written by the mod: your own graphics setup, kept while you try a preset.");
        rows.Insert(0, new Row { page = 0, section = "PRESET", label = "Preset", wholeNote = true, tag = "CHANGED", origin = "Uses the changed options of this mod.", defaultName = () => presetNames[1],
            help = "Changes most graphics options at once. Your own choices are kept as MY SETTINGS.", value = () => presetNames[PresetNow],
            note = () => { int p = PresetNow; return presetNotes[p] + (p >= 2 ? PresetUp == 1 ? " Uses DLSS." : PresetUp == 2 ? " Uses XeSS." : " Without upscaling: this card has neither DLSS nor XeSS here." : ""); },
            change = d => { int p = PresetNow, to = p + d; if (to == 0 && PresetLook(0) == null) return; if (to >= 0 && to < presetNames.Length) UsePreset(to); }, reset = () => UsePreset(1) });
    }

    // How long does the picture stop when texture quality changes, and does loading them differently help?
    IEnumerator TextureTest()
    {
        var all = Resources.FindObjectsOfTypeAll<Texture2D>().Where(q => q.mipmapCount > 1).ToList(); W("  TEXTURES with sizes=" + all.Count + " able to stream=" + all.Count(q => q.streamingMipmaps) + " streaming on=" + QualitySettings.streamingMipmapsActive + " upload slice=" + QualitySettings.asyncUploadTimeSlice + " ms buffer=" + QualitySettings.asyncUploadBufferSize + " MB");
        int keep = QualitySettings.globalTextureMipmapLimit, slice = QualitySettings.asyncUploadTimeSlice, buffer = QualitySettings.asyncUploadBufferSize;
        foreach (bool big in new[] { false, true })
        {
            if (big) { QualitySettings.asyncUploadTimeSlice = 8; QualitySettings.asyncUploadBufferSize = 256; }
            foreach (int q in new[] { 1, 2, 0 })
            {
                yield return new WaitForSecondsRealtime(0.5f); QualitySettings.globalTextureMipmapLimit = q; float worst = 0, t0 = Time.unscaledTime; int slow = 0;
                while (Time.unscaledTime - t0 < 1.2f) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.03f) slow++; }
                W("  TEXTURES to limit " + q + (big ? " bigger upload" : " as it is") + ": longest stop=" + (worst * 1000).ToString("F0") + " ms, slow frames=" + slow);
            }
        }
        QualitySettings.globalTextureMipmapLimit = keep; QualitySettings.asyncUploadTimeSlice = slice; QualitySettings.asyncUploadBufferSize = buffer; yield return new WaitForSecondsRealtime(0.5f);
        // the menu row: four quick steps must load once
        page = 0; selected = rows.FindIndex(r => r.label == "Textures"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); int stops = 0; for (int k = 0; k < 4; k++) { rows[selected].change(-1); yield return null; if (Time.unscaledDeltaTime > 0.05f) stops++; } string shown = rows[selected].value(); int at1 = QualitySettings.globalTextureMipmapLimit;
        yield return new WaitForSecondsRealtime(1.5f); W("  TEXTURES menu: shows " + shown + ", stops while stepping=" + stops + ", limit during=" + at1 + " after=" + QualitySettings.globalTextureMipmapLimit); rows[selected].change(4); yield return new WaitForSecondsRealtime(1.2f); OpenMenu(false);
    }
    IEnumerator PresetTest()
    {
        string my = MyGraphics.Value; var before = ReadLook(GraphicsEditor.CurrentSettings); var row = rows.First(q => q.label == "Preset"); page = 0; selected = rows.IndexOf(row); OpenMenu(true); yield return new WaitForSecondsRealtime(0.5f); W("  PRESET start: " + row.value() + " | " + string.Join(" ", before));
        foreach (int p in new[] { 1, 2, 3, 4, 0 })
        {
            UsePreset(p); yield return new WaitForSecondsRealtime(1.6f); var now = ReadLook(GraphicsEditor.CurrentSettings); W("  PRESET " + presetNames[p] + ": shows " + row.value() + ", fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime * (livePage ? 1f / LiveSpeed : 1f))).ToString("F0") + " gpu=" + msNow.ToString("F1") + " ms | " + string.Join(" ", now) + (p == 0 ? " | same as at the start=" + SameLook(now, before) : ""));
            ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "preset" + p + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        OpenMenu(false); MyGraphics.Value = my;
    }
}
