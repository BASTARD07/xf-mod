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

// The live graphics page of the mod menu: every change is applied at once, and the game stays visible beside it.
public partial class XFPerfFix
{
    internal static ConfigEntry<int> FilterLevel, LightStrength, CornerStrength, BloomStrength;
    internal static ConfigEntry<bool> EdgeDarkening, ColourFringes;
    const float LiveSpeed = 0.01f;               // the game crawls at 1% behind this page: fully stopped, bounced light would never update
    static bool livePage { get { return menuOpen && page == 0; } }

    class Level { public float v; public string name, note; public Level(float v, string name, string note = null) { this.v = v; this.name = name; this.note = note; } }
    delegate void Setter(ref GS s, float v);

    static void SetupGraphicsPage(ConfigFile cfg)
    {
        var pct = new AcceptableValueRange<int>(0, 200);
        FilterLevel = cfg.Bind("Look", "TextureFiltering", 16, new ConfigDescription("Anisotropic filtering level when it is on.", new AcceptableValueList<int>(2, 4, 8, 16)));
        LampShadows = cfg.Bind("Look", "IndoorShadows", 0, new ConfigDescription("How many nearby lamps cast real shadows. The original game has none.", new AcceptableValueRange<int>(0, 2)));
        LightStrength = cfg.Bind("Look", "BouncedLightStrength", 100, new ConfigDescription("Percent of the game's own strength.", pct));
        CornerStrength = cfg.Bind("Look", "CornerShadingStrength", 100, new ConfigDescription("Percent of the game's own strength.", pct));
        HazeFull = cfg.Bind("Look", "FullLightHaze", false, "Works out the light haze as finely as the original game. Off looks nearly the same and is much faster.");
        BloomStrength = cfg.Bind("Look", "BloomStrength", 100, new ConfigDescription("Percent of the game's own strength.", pct));
        EdgeDarkening = cfg.Bind("Look", "EdgeDarkening", true, "Darker screen edges.");
        ColourFringes = cfg.Bind("Look", "ColourFringes", true, "Slight color splitting near the screen edges.");

        rows.Add(new Row { page = 0, section = "SCREEN", label = "Aspect ratio", help = "The shape of the picture. Any shape other than your monitor's leaves black bars or looks stretched.", wholeNote = true,
            value = () => { string sh = ShapeOf(ShownSize()); return sh == ShapeOf(0) ? sh + " (MONITOR)" : sh; }, note = SizeNote,
            change = d => { var all = Shapes(); int k = Mathf.Clamp(all.IndexOf(ShapeOf(ShownSize())) + d, 0, all.Count - 1); if (all[k] != ShapeOf(ShownSize())) PickSize(SizesIn(all[k])[0]); }, reset = () => PickSize(0) });
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Screen resolution", help = "The size of the whole picture, menus and text included. Best left at your monitor's own size. For more speed, lower 3D resolution instead.", wholeNote = true,
            value = () => { var v = SizeOf(ShownSize()); if (OwnScale < 1f) return Mathf.FloorToInt(v.x * OwnScale) + " x " + Mathf.FloorToInt(v.y * OwnScale) + " (" + Mathf.RoundToInt(OwnScale * 100) + "%)"; return v.x + " x " + v.y + (v == SizeOf(0) ? " (MONITOR)" : ""); }, note = SizeNote,
            change = d => { if (d > 0 && OwnScale < 1f) { PickSize(ShownSize()); return; } var all = SizesIn(ShapeOf(ShownSize())); int k = Mathf.Clamp(all.FindIndex(i => SizeOf(i) == SizeOf(ShownSize())) - d, 0, all.Count - 1); if (SizeOf(all[k]) != SizeOf(ShownSize())) PickSize(all[k]); }, reset = () => PickSize(0) });
        Option("SCREEN", "Window mode", "Full screen, or a normal window you can move.", s => s.FullScreen == FullScreenMode.Windowed ? 0 : 1, (ref GS s, float v) => { s.FullScreen = v == 0 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow; },
            new Level(0, "WINDOW"), new Level(1, "FULL SCREEN"));
        rows[rows.Count - 1].lowest = null;
        SetupRenderScale(cfg); WorldRow(cfg); UpscalerRows();
        rows.Add(new Row { page = 0, section = "SCREEN", label = "FPS limit", help = "The highest FPS the game may reach. Going above your monitor's refresh rate helps very little.", value = () => GraphicsEditor.CurrentSettings.FPS_Target.ToString(), change = d => Change((ref GS s) => s.FPS_Target = Mathf.Clamp(Mathf.RoundToInt(s.FPS_Target / 10f) * 10 + d * 10, 30, 1000)), reset = () => Change((ref GS s) => s.FPS_Target = Defaults().FPS_Target) });
        SetupLatency(cfg);

        Option("LIGHT", "Bounced light", "Bright things light up what is near them, like engine glow on a car. Also called global illumination.", s => s.GI_Quality, (ref GS s, float v) => s.GI_Quality = (int)v,
            new Level(0, "OFF"), new Level(1, "GOOD", "Only light from close by."), new Level(2, "ULTRA", "Light from further away too."), new Level(3, "OVERKILL", "Reaches furthest. This mod makes it far faster."));
        Percent("Bounced light strength", LightStrength, "How strong the bounced light is. 100% is the game's own look.");
        Option("LIGHT", "Reflections", "Reflections on shiny surfaces such as metal and wet roads.", s => s.SSR_Quality, (ref GS s, float v) => s.SSR_Quality = (int)v,
            new Level(0, "OFF"), new Level(1, "NORMAL", "Half resolution."), new Level(2, "ULTRA", "Full resolution."), new Level(3, "OVERKILL", "Double resolution: slightly cleaner, costs the most."));
        Option("LIGHT", "Corner shading", "Soft shadows where things touch, such as under cars and in corners. Also called ambient occlusion.", s => s.AO_Quality, (ref GS s, float v) => s.AO_Quality = (int)v,
            new Level(0, "OFF"), new Level(1, "LOW", "Faster, a little rougher."), new Level(2, "HIGH", "Finer. This level did nothing in the original game."));
        Percent("Corner shading strength", CornerStrength, "How dark the corner shading is. 100% is the game's own look.");
        Option("LIGHT", "Light haze", "Light glowing in the air. Also called volumetrics.", s => HazeLevel(s), SetHaze, new Level(0, "OFF"), new Level(1, "FAST", "Looks nearly the same as FULL and costs far less."), new Level(2, "FULL", "As fine as in the original game."));
        rows[rows.Count - 1].defaultName = () => "FAST"; rows[rows.Count - 1].reset = () => { if (HazeLevel(GraphicsEditor.CurrentSettings) != 1) Change((ref GS s) => SetHaze(ref s, 1)); };

        Option("SHADOWS", "Shadows", "Shadows from the sun.", s => (int)s.Shadowquality, (ref GS s, float v) => s.Shadowquality = (ShadowQuality)(int)v,
            new Level(0, "OFF"), new Level(1, "HARD EDGES"), new Level(2, "SOFT EDGES"));
        Option("SHADOWS", "Shadow sharpness", "How detailed the shadows are.", s => (int)s.ShadowRes, (ref GS s, float v) => s.ShadowRes = (ShadowResolution)(int)v,
            new Level(0, "LOWEST"), new Level(1, "LOW"), new Level(2, "MEDIUM"), new Level(3, "HIGH"));

        Option("SHADOWS", "Indoor shadows", "The nearest lamps cast real shadows. Rooms may look a little different. Needs Shadows to be on.", s => LampShadows.Value, (ref GS s, float v) => { LampShadows.Value = (int)v; },
            new Level(0, "OFF"), new Level(1, "1 LAMP"), new Level(2, "2 LAMPS"));
        var lamps = rows[rows.Count - 1]; lamps.reset = () => { StartCost(); LampShadows.Value = 0; UpdateLamps(true); };
        lamps.lowest = () => { if (LampShadows.Value == 0) return null; comparingLamps = true; UpdateLamps(true); return () => { comparingLamps = false; UpdateLamps(true); }; };

        Option("DETAIL", "Textures", "How sharp all surfaces are. Higher uses more graphics memory.", s => -s.TextureQuality, (ref GS s, float v) => s.TextureQuality = -(int)v,
            new Level(-4, "LOWEST"), new Level(-3, "LOW"), new Level(-2, "MEDIUM"), new Level(-1, "HIGH"), new Level(0, "BEST"));
        // Changing textures makes the game load them all again, which stops the picture for a moment. Wait until the player settles on a level, so that happens once.
        var tex = rows[rows.Count - 1]; string[] texNames = { "LOWEST", "LOW", "MEDIUM", "HIGH", "BEST" }; Func<int> texNow = () => pickedTex >= 0 ? pickedTex : Mathf.Clamp(4 - GraphicsEditor.CurrentSettings.TextureQuality, 0, 4);
        tex.at = texNow; tex.value = () => texNames[texNow()]; tex.wholeNote = true; tex.note = () => pickedTex >= 0 ? "Loading in a moment..." : "The game stops for a moment while textures load again.";
        tex.change = d => { pickedTex = Mathf.Clamp(texNow() + d, 0, 4); pickedTexAt = Time.unscaledTime; }; tex.reset = () => { pickedTex = Mathf.Clamp(4 - Defaults().TextureQuality, 0, 4); pickedTexAt = Time.unscaledTime; };
        Option("DETAIL", "Texture filtering", "Keeps roads and floors sharp into the distance. Also called anisotropic filtering.", s => s.AnisoQuality == AnisotropicFiltering.Disable ? 0 : s.AnisoQuality == AnisotropicFiltering.Enable ? 1 : FilterLevel.Value,
            (ref GS s, float v) => { s.AnisoQuality = v == 0 ? AnisotropicFiltering.Disable : v == 1 ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable; if (v > 1) FilterLevel.Value = (int)v; },
            new Level(0, "OFF"), new Level(1, "PER SURFACE", "Each surface uses what the game's makers chose."), new Level(2, "2x"), new Level(4, "4x"), new Level(8, "8x"), new Level(16, "16x"));
        rows[rows.Count - 1].reset = () => Change((ref GS s) => { s.AnisoQuality = Defaults().AnisoQuality; FilterLevel.Value = 16; });
        Option("DETAIL", "Distant detail", "How far away things keep their full detail.", s => s.LOD_Bias, (ref GS s, float v) => s.LOD_Bias = v,
            new Level(1, "NORMAL"), new Level(1.5f, "FAR"), new Level(2.5f, "FURTHER"), new Level(5, "VERY FAR"), new Level(7, "MAXIMUM"));
        float vram = SystemInfo.graphicsMemorySize / 1024f; Func<float, string> num = g => g < 10 && Mathf.Abs(g - Mathf.Round(g)) > 0.09f ? g.ToString("F1") : Mathf.RoundToInt(g).ToString();
        Func<float, string> of = part => Mathf.RoundToInt(part * 100) + "% (" + num(vram * part) + " GB)";
        Option("DETAIL", "Texture memory limit", "How much graphics memory (VRAM) textures may use. If it runs out, some get blurry.", s => s.TextureStreaming, (ref GS s, float v) => s.TextureStreaming = (int)v,
            new Level(0, of(0.25f)), new Level(1, of(0.4f)), new Level(2, of(0.7f)), new Level(3, "NO LIMIT"));
        rows[rows.Count - 1].wholeNote = true;
        rows[rows.Count - 1].note = () => "Textures are using " + (Texture.currentTextureMemory / 1073741824f).ToString("F1") + " GB right now.";

        Option("PICTURE", "Edge smoothing", "Removes jagged edges. Also called anti-aliasing.", s => s.AntiAliasing, (ref GS s, float v) => s.AntiAliasing = (int)v,
            new Level(0, "OFF"), new Level(1, "FXAA", "Fast, a little blurry."), new Level(2, "SMAA", "Sharp, but edges can still flicker."), new Level(3, "TAA", "Blends frames. Least flicker."));
        var edges = rows[rows.Count - 1]; var edgeValue = edges.value; var edgeNote = edges.note;
        edges.value = () => UpscalerOn ? "DONE BY UPSCALING" : edgeValue(); edges.note = () => UpscalerOn ? "Upscaling does this now. Your setting (" + edgeValue() + ") returns when it is off." : edgeValue() + (edgeNote() == null ? "" : ": " + edgeNote()); edges.wholeNote = true;
        Option("PICTURE", "Bloom", "Glow around bright lights.", s => s.BloomQuality, (ref GS s, float v) => s.BloomQuality = (int)v, new Level(0, "OFF"), new Level(1, "SUBTLE"), new Level(2, "FULL"));
        Percent("Bloom strength", BloomStrength, "How strong the glow is. 100% is the game's own look.");
        Option("PICTURE", "Motion blur", "Blurs fast movement. You only see it while driving.", s => s.BlurQuality, (ref GS s, float v) => s.BlurQuality = (int)v, new Level(0, "OFF"), new Level(1, "ON"), new Level(2, "SMOOTHER"));
        LookSwitch("Dark screen edges", EdgeDarkening, "Darkens the edges of the picture. Also called vignette.");
        LookSwitch("Color fringes", ColourFringes, "Slight color edges near the sides of the screen, also called chromatic aberration.");

    }

    System.Collections.IEnumerator ShapeTest()
    {
        bool keep = AllShapes.Value; var was = GraphicsEditor.CurrentSettings; foreach (bool all in new[] { false, true }) { AllShapes.Value = all; ShapesChanged(); W("  SHAPES " + (all ? "every shape" : "tidy") + ": " + string.Join("; ", Shapes().Select(q => q + " = " + string.Join(", ", SizesIn(q).Select(i => SizeOf(i).x + "x" + SizeOf(i).y))))); }
        foreach (var shape in new[] { "16:10", "4:3", "32:9" })
        {
            int k = SizesIn(shape)[0]; Change((ref GS s) => { s.ResolutionIndex = k; s.CurrentResolution = GraphicsEditor.Resolutions[k]; }); yield return new WaitForSecondsRealtime(1.5f); var v = SizeOf(k); var c = Camera.main; W("  SHAPES " + shape + ": asked " + v.x + "x" + v.y + " got " + Screen.width + "x" + Screen.height + (c == null ? "" : ", camera shape=" + c.aspect.ToString("F2") + " view=" + c.fieldOfView.ToString("F0"))); page = 0; selected = 0; OpenMenu(true); yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "shape_" + shape.Replace(":", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        }
        AllShapes.Value = false; ShapesChanged(); W("  SHAPES tidy while 32:9 is in use still lists it=" + Shapes().Contains("32:9")); Change((ref GS s) => { s.ResolutionIndex = was.ResolutionIndex; s.CurrentResolution = was.CurrentResolution; }); yield return new WaitForSecondsRealtime(1.2f); AllShapes.Value = keep; ShapesChanged(); W("  SHAPES back to " + Screen.width + "x" + Screen.height);
    }

    // Changing the resolution makes the screen blink, so wait until the player stops on one.
    static int pickedSize = -1; static float pickedAt;
    static int SizeIndex() { var r = GraphicsEditor.CurrentSettings.CurrentResolution.resolution; int i = r.x < 20 ? 0 : Array.FindIndex(GraphicsEditor.Resolutions, q => q.resolution == r); return Mathf.Max(0, i); }
    static int ShownSize() { return pickedSize >= 0 ? Mathf.Min(pickedSize, GraphicsEditor.Resolutions.Length - 1) : SizeIndex(); }
    static Vector2 SizeOf(int i) { return i == 0 ? new Vector2(Display.main.systemWidth, Display.main.systemHeight) : GraphicsEditor.Resolutions[i].resolution; }   // entry 0 follows the monitor
    static string ShapeOf(int i) { return ShapeName(SizeOf(i)); }
    static List<string> Shapes() { return Enumerable.Range(0, GraphicsEditor.Resolutions.Length).Select(ShapeOf).Distinct().ToList(); }
    // sizes of one shape, largest first; the monitor's own size is entry 0, so its double further down the list is skipped
    static List<int> SizesIn(string shape) { return Enumerable.Range(0, GraphicsEditor.Resolutions.Length).Where(i => ShapeOf(i) == shape && (i == 0 || SizeOf(i) != SizeOf(0))).OrderByDescending(i => SizeOf(i).x * SizeOf(i).y).ToList(); }
    static void PickSize(int i) { pickedSize = i; pickedAt = Time.unscaledTime; }
    // The game's own resolution scale. It can stand below 100% on a new install without being shown anywhere here; picking a size puts it back to full.
    static float OwnScale { get { var g = GraphicsEditor.CurrentSettings; return pickedSize >= 0 || g.FullScreen == FullScreenMode.Windowed || g.ResolutionScale <= 0.01f || g.ResolutionScale > 0.995f ? 1f : g.ResolutionScale; } }
    static string SizeNote() { if (OwnScale < 1f) { var v = SizeOf(ShownSize()); return "The game is set to " + Mathf.RoundToInt(OwnScale * 100) + "% of " + v.x + " x " + v.y + ". Press right for full size."; } return pickedSize >= 0 ? "Applies in a moment..." : "Running at " + Screen.width + " x " + Screen.height + " now."; }
    static int pickedTex = -1; static float pickedTexAt;
    static void ApplyPickedTextures()
    {
        if (pickedTex < 0 || (menuOpen && Time.unscaledTime - pickedTexAt < 0.7f)) return;
        int q = 4 - pickedTex; pickedTex = -1; if (q != GraphicsEditor.CurrentSettings.TextureQuality) Change((ref GS s) => s.TextureQuality = q);
    }
    static void ApplyPickedSize()
    {
        ApplyPickedTextures();
        if (pickedSize < 0 || (menuOpen && Time.unscaledTime - pickedAt < 0.6f)) return;
        int i = Mathf.Min(pickedSize, GraphicsEditor.Resolutions.Length - 1); pickedSize = -1;
        float own = GraphicsEditor.CurrentSettings.ResolutionScale; if (i != SizeIndex() || own > 0.01f && own < 0.995f) Change((ref GS s) => { s.ResolutionIndex = i; s.CurrentResolution = GraphicsEditor.Resolutions[i]; s.ResolutionScale = 1f; });
    }

    // What a new player of the original game gets: its own starting preset. The FPS limit never worked there, because the game was locked
    // to the monitor's refresh rate, so that is the honest default for it.
    static GS? gameDefaults;
    static GS Defaults()
    {
        if (!gameDefaults.HasValue) { var m = FindObjectsByType<GraphicsMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => q.Profile != null && q.Profile.Length > 2); if (m != null) gameDefaults = m.Profile[2]; }
        GS d = gameDefaults ?? GraphicsEditor.CurrentSettings;
        d.FPS_Target = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 1000); d.FullScreen = FullScreenMode.FullScreenWindow; d.ResolutionScale = 1f;
        return d;
    }

    // Marks what this mod added or changed, so players can tell it from the original game. Anything unmarked is original.
    static void MarkOrigins()
    {
        Action<string, string, string> mark = (label, tag, text) => { var r = rows.First(q => q.label == label); r.tag = tag; r.origin = text; };
        mark("Aspect ratio", "NEW", "Added by this mod."); mark("Screen resolution", "CHANGED", "The original list had sizes, such as 8K, that did nothing.");
        mark("Render scale", "CHANGED", "The original blurred the menus and stopped at 100%."); mark("FPS limit", "CHANGED", "The original limit had no effect. Now it works.");
        mark("Bounced light", "CHANGED", "OVERKILL is worked out differently and about 3x faster. Others are original."); mark("Bounced light strength", "NEW", "Added by this mod. 100% is the original look.");
        mark("Reflections", "", ""); mark("Light haze", "CHANGED", "FAST is new. FULL is what the original calls ON."); mark("Corner shading", "CHANGED", "HIGH did nothing in the original. Now it works."); mark("Corner shading strength", "NEW", "Added by this mod. 100% is the original look.");
        mark("Shadows", "CHANGED", "The original menu could not switch shadows off."); mark("Shadow sharpness", "CHANGED", "Every level is now different, and close shadows are much sharper."); mark("Indoor shadows", "NEW", "Added by this mod. OFF is the original look.");
        mark("Texture filtering", "CHANGED", "The original only had off, per surface and on."); mark("Bloom strength", "NEW", "Added by this mod. 100% is the original look.");
        mark("Dark screen edges", "NEW", "New switch. ON is the original look."); mark("Color fringes", "NEW", "New switch. ON is the original look.");
        foreach (var r in rows.Where(q => q.page == 0 && q.defaultName == null))
            r.defaultName = r.label == "FPS limit" ? (Func<string>)(() => Defaults().FPS_Target.ToString()) : r.label == "Aspect ratio" || r.label == "Screen resolution" ? (Func<string>)(() => "your monitor's own") : r.label.Contains("strength") || r.label == "Render scale" ? (Func<string>)(() => "100%") : (Func<string>)(() => "ON");
        rows.First(q => q.label == "Indoor shadows").defaultName = () => "OFF";
    }

    static void Option(string section, string label, string help, Func<GS, float> get, Setter set, params Level[] levels)
    {
        Func<int> at = () => { float v = get(GraphicsEditor.CurrentSettings); int best = 0; for (int i = 1; i < levels.Length; i++) if (Mathf.Abs(levels[i].v - v) < Mathf.Abs(levels[best].v - v)) best = i; return best; };
        rows.Add(new Row
        {
            page = 0, section = section, label = label, help = help, count = levels.Length, at = at,
            value = () => levels[at()].name, note = () => levels[at()].note, list = () => levels.Select(q => q.name).ToArray(), now = at, pick = n => { if (n != at()) Change((ref GS s) => set(ref s, levels[n].v)); },
            change = d => { int n = Mathf.Clamp(at() + d, 0, levels.Length - 1); if (n != at()) Change((ref GS s) => set(ref s, levels[n].v)); },
            lowest = () => { float keep = get(GraphicsEditor.CurrentSettings); if (at() == 0) return null; Quiet((ref GS s) => set(ref s, levels[0].v)); return () => Quiet((ref GS s) => set(ref s, keep)); },
            lowestName = levels[0].name, defaultName = () => { float v = get(Defaults()); return levels.OrderBy(q => Mathf.Abs(q.v - v)).First().name; },
            reset = () => { float v = get(Defaults()); if (get(GraphicsEditor.CurrentSettings) != v) Change((ref GS s) => set(ref s, v)); }
        });
    }
    static void Percent(string label, ConfigEntry<int> e, string help)
    {
        rows.Add(new Row { page = 0, section = rows[rows.Count - 1].section, label = label, help = help, value = () => e.Value + "%", change = d => { StartCost(); e.Value = Mathf.Clamp(e.Value + d * 10, 0, 200); I.Reapply(); },
            lowest = () => { int k = e.Value; if (k == 0) return null; compareZero = e; I.Reapply(); return () => { compareZero = null; I.Reapply(); }; }, lowestName = "0%", reset = () => { StartCost(); e.Value = (int)e.DefaultValue; I.Reapply(); } });
    }
    static void LookSwitch(string label, ConfigEntry<bool> e, string help)
    {
        rows.Add(new Row { page = 0, section = rows[rows.Count - 1].section, label = label, help = help, count = 2, at = () => e.Value ? 1 : 0, value = () => e.Value ? "ON" : "OFF", change = d => { if (e.Value != d > 0) { StartCost(); e.Value = d > 0; I.Reapply(); } }, press = () => { StartCost(); e.Value = !e.Value; I.Reapply(); },
            lowest = () => { if (!e.Value) return null; compareZero = e; I.Reapply(); return () => { compareZero = null; I.Reapply(); }; }, lowestName = "OFF", reset = () => { StartCost(); e.Value = (bool)e.DefaultValue; I.Reapply(); } });
    }

    // ---------------------------------------------------------------- applying
    delegate void Edit(ref GS s);
    static bool comparing; static Action undoCompare; static object compareZero;
    static int Pct(ConfigEntry<int> e) { return !On ? 100 : compareZero == e ? 0 : e.Value; }
    static bool Shown(ConfigEntry<bool> e) { return !On || (compareZero != e && e.Value); }

    static void Change(Edit edit) { StartCost(); edit(ref GraphicsEditor.CurrentSettings); GraphicsEditor.CurrentSettings.Preset = -1; I.Reapply(); }
    static void Quiet(Edit edit) { edit(ref GraphicsEditor.CurrentSettings); I.Reapply(); }   // for comparing: never written to disk
    void Reapply() { foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ge.ApplyGraphicsLocal(); ApplyState(); }

    // The game's own graphics menu keeps a private copy of the settings; give it the current ones whenever it opens.
    static void RefreshGameMenu(GraphicsMenu __instance) { if (GraphicsEditor.CurrentSettings.FPS_Target >= 30) MenuSettings(__instance) = GraphicsEditor.CurrentSettings; }

    static void ApplyFiltering()
    {
        bool ours = On && QualitySettings.anisotropicFiltering == AnisotropicFiltering.ForceEnable;
        Texture.SetGlobalAnisotropicFilteringLimits(ours ? FilterLevel.Value : -1, ours ? FilterLevel.Value : -1);
    }

    // Objects fade between detailed and simple shapes over game time. Speed that up to match while the game crawls behind this page.
    static float gameFade = -1; static bool liveFade = true;
    static void ApplyDetailFade()
    {
        if (gameFade < 0) gameFade = LODGroup.crossFadeAnimationDuration;
        LODGroup.crossFadeAnimationDuration = livePage && liveFade ? Mathf.Max(0.001f, gameFade * LiveSpeed) : gameFade;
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

    class Look { public float ao, vignette; public bool fringes; }
    static readonly ConditionalWeakTable<PostProcessProfile, Look> looks = new ConditionalWeakTable<PostProcessProfile, Look>();
    static void ApplyLook(GraphicsEditor ge)
    {
        var p = ge.Volume.profile; AmbientOcclusion ao; Bloom bloom; Vignette vig; ChromaticAberration ca; Look n;
        bool hasAo = p.TryGetSettings(out ao), hasBloom = p.TryGetSettings(out bloom), hasVig = p.TryGetSettings(out vig), hasCa = p.TryGetSettings(out ca);
        if (!looks.TryGetValue(p, out n)) { n = new Look { ao = hasAo ? ao.intensity.value : 1, vignette = hasVig ? vig.intensity.value : 0, fringes = hasCa && ca.active }; looks.Add(p, n); }
        if (hasAo) ao.intensity.value = n.ao * Pct(CornerStrength) / 100f;
        if (hasBloom && GraphicsEditor.CurrentSettings.BloomQuality > 0) bloom.intensity.value = (GraphicsEditor.CurrentSettings.BloomQuality == 1 ? 0.2f : 1f) * Pct(BloomStrength) / 100f;
        if (hasVig) vig.intensity.value = Shown(EdgeDarkening) ? n.vignette : 0;
        if (hasCa) ca.active = n.fringes && Shown(ColourFringes);
    }

    static RadiantGI.RadiantProfile light, lightSource; static float testLightSpeed = 1f;
    static void ApplyLight(GraphicsEditor ge)
    {
        int q = GraphicsEditor.CurrentSettings.GI_Quality;
        if (ge.GI == null || ge.GI_Presets == null || ge.GI_Presets.Length < 4 || q < 1 || q > 3) return;
        var original = ge.GI_Presets[q == 1 ? 0 : q];
        if (light == null || lightSource != original) { if (light != null) Destroy(light); light = Instantiate(original); light.hideFlags = HideFlags.DontUnloadUnusedAsset; lightSource = original; }
        bool rebuilt = On && q == 3 && FastOverkill.Value && lightMode != 1;
        light.rayCount = rebuilt ? Mathf.Min(original.rayCount, OverkillRays.Value) : original.rayCount;
        light.downsampling = rebuilt ? Mathf.Max(original.downsampling, OverkillDownsampling.Value) : original.downsampling;
        light.rayMaxSamples = rebuilt ? Mathf.Min(original.rayMaxSamples, OverkillSteps.Value) : original.rayMaxSamples;
        light.smoothing = rebuilt ? OverkillSmoothing.Value : original.smoothing;
        light.rayJitter = rebuilt && OverkillSmoothing.Value > 0 ? 1f : original.rayJitter;
        light.indirectIntensity = original.indirectIntensity * Pct(LightStrength) / 100f;
        // the effect smooths over game time, so speed it up to match when the game is crawling behind this page
        light.temporalResponseSpeed = (rebuilt ? OverkillResponse.Value : original.temporalResponseSpeed) * (livePage ? 1f / LiveSpeed : testLightSpeed);
        ge.GI.profile = light; ge.GI.enabled = !On || lightMode != 2;
    }

    // ---------------------------------------------------------------- what did that change cost?
    // Every change causes a short hitch, so only settled frames count, and the middle value is used so single slow frames do not matter.
    static float cpuLast, msNow, settled = -1, changedAt = -10; static bool measuring; static string costText = "";
    static readonly List<float> samples = new List<float>();
    static float Middle(List<float> v) { var o = v.OrderBy(q => q).ToList(); return o[o.Count / 2]; }
    static void StartCost() { if (!measuring && samples.Count >= 15) settled = Middle(samples); measuring = settled > 0; changedAt = Time.unscaledTime; samples.Clear(); costText = measuring ? "Measuring..." : ""; }
    void TrackCost()
    {
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, ft) == 0) return;
        float ms = (float)ft[0].gpuFrameTime; if (ms <= 0 || ms > 500) return;
        cpuLast = (float)Math.Max(ft[0].cpuMainThreadFrameTime - ft[0].cpuMainThreadPresentWaitTime, ft[0].cpuRenderThreadFrameTime); msLast = ms; msSeen++; msNow = msNow <= 0 ? ms : Mathf.Lerp(msNow, ms, 0.06f);
        if (comparing) { samples.Clear(); changedAt = Time.unscaledTime; return; }
        float t = Time.unscaledTime - changedAt; if (t < 0.7f) return;
        samples.Add(ms); if (samples.Count > 90) samples.RemoveAt(0);
        if (!measuring || t < 1.6f || samples.Count < 20) return;
        float after = Middle(samples), d = after - settled; measuring = false;
        costText = Mathf.Abs(d) < 0.2f ? "Last change: no real difference in speed" : "Last change: " + (d > 0 ? "+" : "") + d.ToString("F1") + " ms per frame (about " + (1000 / settled).ToString("F0") + " FPS before, " + (1000 / after).ToString("F0") + " now)";
        AutoCost(settled, after); settled = after;
    }

    void UpdateLivePage(bool compareHeld)
    {
        TrackCost(); ApplyPickedSize();
        var r = rows[selected]; NoteCost(r);
        if (compareHeld && !comparing && r.lowest != null) { comparing = true; undoCompare = r.lowest(); if (undoCompare == null) comparing = false; }
        else if (!compareHeld && comparing) EndCompare();
    }
    static void EndCompare() { if (!comparing) return; var u = undoCompare; undoCompare = null; if (u != null) u(); comparing = false; }

    // Hide the game's own menus and dials while this page is open, so nothing covers the picture
    static readonly List<Canvas> hidden = new List<Canvas>();
    static void HideGameUi(bool hide)
    {
        if (hide && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MENU - MAIN MENU") return;   // there is nothing else to look at there
        if (hide) { foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (c.isRootCanvas && c.name != "XF numbers" && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; hidden.Add(c); } }
        else { foreach (var c in hidden) if (c != null) c.enabled = true; hidden.Clear(); }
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
    static bool forceCompare;
}
