using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;

// XF Mod for XF Extreme Formula: the start of the mod, its settings and the changes to the game's light, shadows and frame rate.
[BepInDependency("local.xf.gate")]
[BepInPlugin("local.xf.perffix", "XF Mod", XFPerfFix.Version)]
public partial class XFPerfFix : BaseUnityPlugin
{
    internal static XFPerfFix I;
    internal static ConfigEntry<bool> ReuseTexture, HonorFpsLimit, SkipUnusedGI, FastOverkill, FastReflections, FixAO, ShadowsOff, RealShadowSizes, RealResolutions, FastMenus, Record;
#if !RELEASE
    internal static ConfigEntry<bool> ProfileScripts, AutoCompare;
#endif
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> LightKey, JumpKey;
    internal static ConfigEntry<int> OverkillRays, OverkillSteps, OverkillSmoothing;
    internal static ConfigEntry<float> OverkillResponse, MenuDelay, MenuFirstStep, MenuFastStep;
    internal static ConfigEntry<float> OverkillDownsampling;
    internal static bool On = true;
    StreamWriter log;

    void Awake()
    {
        if (UnityEngine.Scripting.GarbageCollector.isIncremental && UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds > 1000000UL) UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = 1000000UL;   // cleaning the memory in steps of 3 ms was a visible hiccup every two seconds; with 1 ms there is none, with less it does not get done in time
        I = this; useGUILayout = false; if (XFGate.Why != null) { enabled = false; try { HealAll(); FinishSwitch(); FinishSaves(); } catch (Exception e) { Logger.LogError("Saves: " + e); }   /* what was cut off is put right even now: the game must never load files of two campaigns */ return; } if (XFGate.Left != null) sayLater = XFGate.Left;
        ReuseTexture = Config.Bind("Fixes", "ReuseSkyTexture", true, "Reuse the second camera's image instead of creating a new one every frame.");
        HonorFpsLimit = Config.Bind("Fixes", "HonorFpsLimit", true, "Turn off the forced V-Sync so the in-game FPS limit works.");
        SkipUnusedGI = Config.Bind("Fixes", "SkipUnusedGI", true, "When global illumination is off in the menu, stop all of its leftover work.");
        FastOverkill = Config.Bind("Fixes", "FastOverkillGI", true, "Makes Global Illumination OVERKILL much cheaper while looking nearly the same.");
        FastReflections = Config.Bind("Fixes", "LighterReflections", false, "Runs OVERKILL reflections at normal instead of doubled resolution. Slightly less clean, but faster.");
        FixAO = Config.Bind("Fixes", "FixAmbientOcclusion", true, "Ambient occlusion NORMAL does nothing in the original game. This makes it a finer version of LOW.");
        ShadowsOff = Config.Bind("Fixes", "AllowShadowsOff", true, "Lets the shadow option in the menu reach OFF.");
        RealShadowSizes = Config.Bind("Fixes", "RealShadowSharpness", true, "Gives every shadow sharpness level its own size. In the original game most levels are identical on high resolution screens.");
        AllShapes = Config.Bind("Fixes", "AllScreenShapes", false, "Lists every screen shape and size that fits on this monitor, not only its own shape.");
        RealResolutions = Config.Bind("Fixes", "RealResolutionList", true, "Fills the resolution menu with sizes this monitor can show. The original list is the same for everyone and includes sizes that silently do nothing.");
        FastMenus = Config.Bind("Menus", "HoldToScroll", true, "Holding the D-pad or left stick keeps moving through menus and speeds up.");
        MenuDelay = Config.Bind("Menus", "HoldDelay", 0.35f, "Seconds to hold before it starts repeating.");
        MenuFirstStep = Config.Bind("Menus", "SlowestStep", 0.16f, "Seconds between steps when repeating starts.");
        MenuFastStep = Config.Bind("Menus", "FastestStep", 0.07f, "Seconds between steps at full speed.");
        OverkillRays = Config.Bind("Fixes", "OverkillRays", 4, new ConfigDescription("Light rays per pixel for OVERKILL. The game uses 4.", new AcceptableValueRange<int>(1, 4)));
        OverkillDownsampling = Config.Bind("Fixes", "OverkillDownsampling", 2f, new ConfigDescription("1 = full resolution lighting (the game's value), 2 = half.", new AcceptableValueRange<float>(1f, 4f)));
        OverkillSteps = Config.Bind("Fixes", "RebuiltSteps", 1024, new ConfigDescription("Longest distance each light ray is followed, in steps. The game uses 1024.", new AcceptableValueRange<int>(32, 1024)));
        OverkillSmoothing = Config.Bind("Fixes", "RebuiltSmoothing", 2, new ConfigDescription("Noise smoothing. The game uses 0 for OVERKILL and 4 for the lower settings.", new AcceptableValueRange<int>(0, 4)));
        OverkillResponse = Config.Bind("Fixes", "OverkillResponse", 12f, new ConfigDescription("Lower = steadier light, but it lags more behind fast movement. The game uses 50.", new AcceptableValueRange<float>(1f, 100f)));
        LightKey = Config.Bind("Testing", "LightSwapKey", KeyCode.F7, "Swaps the lighting while playing: clean / original overkill / off. Needs Global Illumination on OVERKILL.");
        JumpKey = Config.Bind("Extras", "InfiniteJumpKey", KeyCode.F6, "Turns infinite jump on/off while walking around. Always starts off.");
        ToggleKey = Config.Bind("Testing", "ToggleKey", KeyCode.F8, "Turns every fix on/off while playing, for comparing.");
        Record = Config.Bind("Testing", "RecordPerformance", false, "For troubleshooting. Writes performance numbers to BepInEx/XFPerf.log.");
#if !RELEASE
        ProfileScripts = Config.Bind("Testing", "ProfileScripts", false, "Time every game script. Costs some speed; for diagnosis only.");
        AutoCompare = Config.Bind("Testing", "AutoCompare", false, "Swap the fixes on/off every 10 seconds, for testing.");
#endif

        var h = new Harmony("local.xf.perffix");
        Patch(h, typeof(SeeaviewTexture), "LateUpdate", nameof(SeeaviewPrefix), null);
        Patch(h, typeof(GraphicsEditor), "Start", nameof(BuildResolutions), null);
        Patch(h, typeof(GraphicsEditor), "Start", null, nameof(SettingsApplied));
        Patch(h, typeof(GraphicsEditor), "ApplyGraphics", null, nameof(SettingsApplied));
        Patch(h, typeof(RadiantGI.RadiantShadowMap), "LateUpdate", nameof(ShadowMapPrefix), null);

        Patch(h, typeof(CharacterCamera), "TimeController", nameof(KeepMenuSpeed), null);
        Patch(h, typeof(GraphicsMenu), "OnEnable", null, nameof(RefreshGameMenu));
        Patch(h, typeof(MenuExtensions), "MenuMovement", nameof(MenuHold), null);
        Patch(h, typeof(GraphicsMenu), "Update", nameof(MenuPre), nameof(MenuPost));
        Patch(h, typeof(CharacterBasicActions), "FixedUpdate", nameof(InfiniteJumpPrefix), null);
        Patch(h, typeof(GraphicsMenu), "SetUI_GraphicsText", nameof(KeepFpsLimit), null);
        Patch(h, typeof(GraphicsEditor), "LoadGraphicsSettings", null, nameof(LoadOverride));
        Patch(h, typeof(GraphicsEditor), "SaveGraphicsSettings", nameof(SavePrefix), null);

        Step("SetupUpscaler", () => SetupUpscaler(Config, h));
        Step("SetupBugFixes", () => SetupBugFixes(Config, h));
        SkipIntro = Config.Bind("Mod menu", "SkipIntro", false, "Goes straight to the main menu when you start the game.");
        Patch(h, typeof(IntroMenu), "Start", null, nameof(AfterIntroStart));
        Step("SetupMenu", () => SetupMenu(h));
        if (Record.Value)
        {
            try { log = new StreamWriter(Path.Combine(Paths.BepInExRootPath, "XFPerf.log"), false) { AutoFlush = true }; } catch (Exception e) { Logger.LogWarning("XFPerf.log: " + e.Message); }
            W("start " + DateTime.Now + "  RT=" + SystemInfo.supportsRayTracing + " inlineRT=" + SystemInfo.supportsInlineRayTracing + " RTshaders=" + SystemInfo.supportsRayTracingShaders + "  API=" + SystemInfo.graphicsDeviceType + "  threading=" + SystemInfo.renderingThreadingMode + "  unity=" + Application.unityVersion);
            StartRecorders();
#if !RELEASE
            StartCoroutine(Remote());
#endif
            Application.logMessageReceived += (text, trace, kind) => { if (kind == LogType.Exception && NewFault(text + trace)) W("  ERROR " + text + " | " + trace.Replace("\n", " < ").Substring(0, Mathf.Min(260, trace.Replace("\n", " < ").Length))); };
#if !RELEASE
            if (ProfileScripts.Value) InstallProfiler(h);
#endif
        }
        SceneManager.sceneLoaded += (s, m) => { if (s.name == "MENU - MAIN MENU") { StartedWell(); LeavePractice(); SayLater(); } else if (m == LoadSceneMode.Single && practice && visiting == null && !travelling && (s.name == "MENU - SINGLE RACE" || s.name == "MENU - CUP SELECT")) { W("practice left through the game's own menu"); LeavePractice(); } W("SCENE " + s.name + " (" + s.buildIndex + ") " + m); ApplyState(); if (testRun) StartCoroutine(DumpLater(s.name)); if (m == LoadSceneMode.Single) { scaled.RemoveWhere(q => q == null); foreach (var k in onTop.Keys.Where(q => q == null).ToList()) onTop.Remove(k); } };
        Application.quitting += StopStats; Application.quitting += MineBack;   // closed by the player, wherever that was: not a failed start
    }

    void Patch(Harmony h, Type t, string m, string pre, string post)
    {
        try
        {
            h.Patch(AccessTools.Method(t, m), pre == null ? null : new HarmonyMethod(typeof(XFPerfFix), pre), post == null ? null : new HarmonyMethod(typeof(XFPerfFix), post));
            Logger.LogInfo("Patched " + t.Name + "." + m);
        }
        catch (Exception e) { Logger.LogError("Could not patch " + t.Name + "." + m + ": " + e); }
    }

    internal void W(string s) { if (log == null) { Remember(s); return; } log.WriteLine(Time.realtimeSinceStartup.ToString("F1") + "  " + s); }

    // ---------------------------------------------------------------- fixes
    internal static int Reused, Created;
    static readonly AccessTools.FieldRef<SeeaviewTexture, SkyboxBlendingFogPPSSettings> PostFog = Soft.Ref<SeeaviewTexture, SkyboxBlendingFogPPSSettings>("PostFog");

    static bool SeeaviewPrefix(SeeaviewTexture __instance)
    {
        if (!On || !ReuseTexture.Value) { Created++; return true; }
        var cam = __instance.ThisCam;
        var rt = cam.targetTexture;
        int w = __instance.UseCustomScale ? (int)__instance.CustomScale.x : Screen.width;
        int h = __instance.UseCustomScale ? (int)__instance.CustomScale.y : Screen.height;
        if (rt == null || rt == __instance.Tex || rt.width != w || rt.height != h || !rt.IsCreated())
        {
            Created++;
            // Let the game build a correct one, then free the old one (the game only half-frees it).
            if (rt != null && rt != __instance.Tex) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
            return true;
        }
        Reused++;
        // A brand new image starts empty; keep that behaviour for cameras that do not clear themselves.
        if (cam.clearFlags == CameraClearFlags.Nothing || cam.clearFlags == CameraClearFlags.Depth)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = prev;
        }
        var fog = PostFog(__instance);
        if (__instance.IsRenderingSkybox && fog != null) fog._SkyboxTexture.value = rt;
        return false;
    }

    // Test-only settings override. While active nothing is written to the player's settings file.
    static GraphicsEditor.GraphicsSettings? testSettings;
    static void LoadOverride(ref GraphicsEditor.GraphicsSettings __result) { if (testSettings.HasValue) __result = testSettings.Value; CheckSavedResolution(ref __result); }
    static bool SavePrefix() { return !testSettings.HasValue && !comparing && !costing; }

    // F7: 0 = this mod's clean lighting, 1 = the game's original overkill, 2 = off
    static int lightMode; float labelUntil; string label = "";
    void SwapLight()
    {
        if (GraphicsEditor.CurrentSettings.GI_Quality != 3) label = "Set Bounced light to OVERKILL to compare it";
        else { lightMode = (lightMode + 1) % 3; ApplyState(); label = "Bounced light: " + new[] { "MODIFIED", "ORIGINAL", "OFF" }[lightMode]; W("LIGHT " + label); ResetWindow(); }
        labelUntil = Time.realtimeSinceStartup + 2.5f;
    }
    GUIStyle style;
    static int drawFaults;
    void OnGUI()
    {
        long md = Mem; if (drawFaults < 60) try { DrawMenu(); DrawCount(); if (Event.current.type == EventType.Repaint) drawFaults = 0; } catch (Exception e) { if (drawFaults++ < 2) { Logger.LogError("Drawing: " + e); W("  ERROR drawing: " + e.Message + " " + (e.StackTrace ?? "").Split('\n')[0]); } if (drawFaults == 30 && menuOpen) OpenMenu(false); }   // a page that cannot be drawn is closed instead of failing with every picture
        if (memWatch) memBy[Event.current.type == EventType.Repaint ? 21 : Event.current.type == EventType.Layout ? 20 : 22] += Math.Max(0, Mem - md);
        if (Time.realtimeSinceStartup > labelUntil) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        style.fontSize = Screen.height / 36;
        var r = new Rect(0, Screen.height * 0.2f, Screen.width, Screen.height * 0.06f);
        style.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), label, style);
        style.normal.textColor = Color.white; GUI.Label(r, label, style);
    }

    static bool GIOff { get { return GraphicsEditor.CurrentSettings.GI_Quality == 0; } }
    static bool ShadowMapPrefix() { return !(On && SkipUnusedGI.Value && GIOff); }
    static GraphicsEditor.Resolution[] originalResolutions;
    static void BuildResolutions()
    {
        if (!RealResolutions.Value) { if (originalResolutions != null) GraphicsEditor.Resolutions = originalResolutions; return; }
        if (originalResolutions == null) originalResolutions = GraphicsEditor.Resolutions;
        int mw = Display.main.systemWidth, mh = Display.main.systemHeight;
        if (mw < 640 || mh < 480) return;
        float shape = mw / (float)mh;
        // Normally only sizes in the monitor's own shape. With every shape allowed: the original game's sizes, and for each common shape the largest that fits on this monitor plus smaller steps.
        var own = Screen.resolutions.Select(r => new Vector2(r.width, r.height)).Concat(originalResolutions.Skip(1).Select(r => r.resolution)).Concat(new[] { new Vector2(mw, mh), new Vector2(2560, 1600), new Vector2(1920, 1200), new Vector2(1680, 1050), new Vector2(1280, 800) });
        if (AllShapes.Value) own = own.Concat(shapeList.SelectMany(k => new[] { 1f, 0.75f, 2 / 3f, 0.5f }.Select(part => { float hh = Mathf.Min(mh, mw / k.Value) * part; return new Vector2(Mathf.RoundToInt(hh * k.Value / 2f) * 2, Mathf.RoundToInt(hh / 2f) * 2); })));
        var chosen = GraphicsEditor.CurrentSettings.CurrentResolution.resolution;   // a size in use never disappears from the list
        var sizes = own.Concat(new[] { chosen, savedSize }).Where(v => v.x <= mw && v.y <= mh && v.y >= Mathf.Min(720, mh) && (AllShapes.Value || Mathf.Abs(v.x / v.y - shape) < 0.02f || v == chosen || v == savedSize)).Distinct()
            .OrderByDescending(v => Mathf.Abs(v.x / v.y - shape) < 0.02f).ThenByDescending(v => v.x * v.y);
        var list = new List<GraphicsEditor.Resolution> { originalResolutions[0] };
        foreach (var v in sizes) list.Add(new GraphicsEditor.Resolution(v, ShapeName(v), v.x == mw && v.y == mh ? "YOUR MONITOR" : v.y + "p"));
        GraphicsEditor.Resolutions = list.ToArray();
    }
    internal static ConfigEntry<bool> AllShapes; static Vector2 savedSize;
    static readonly KeyValuePair<string, float>[] shapeList = { new KeyValuePair<string, float>("5:4", 1.25f), new KeyValuePair<string, float>("4:3", 4 / 3f), new KeyValuePair<string, float>("3:2", 1.5f), new KeyValuePair<string, float>("16:10", 1.6f), new KeyValuePair<string, float>("16:9", 16 / 9f), new KeyValuePair<string, float>("21:9", 2.37f), new KeyValuePair<string, float>("32:9", 32 / 9f) };
    static string ShapeName(Vector2 v) { float r = v.x / v.y; foreach (var k in shapeList) if (Mathf.Abs(r - k.Value) < 0.045f) return k.Key; return r.ToString("F2") + ":1"; }
    static void ShapesChanged() { BuildResolutions(); GraphicsEditor.CurrentSettings.ResolutionIndex = SizeIndex(); pickedSize = -1; }
    // A size saved earlier that this monitor cannot show goes back to the monitor's own size.
    static void CheckSavedResolution(ref GraphicsEditor.GraphicsSettings s)
    {
        if (!RealResolutions.Value || originalResolutions == null) return;
        var want = s.CurrentResolution.resolution;
        int at = want.x < 20 ? 0 : Array.FindIndex(GraphicsEditor.Resolutions, r => r.resolution == want);
        if (at < 0 && (want.x > Display.main.systemWidth || want.y > Display.main.systemHeight)) at = 0;
        if (at < 0) { savedSize = want; BuildResolutions(); at = Array.FindIndex(GraphicsEditor.Resolutions, r => r.resolution == want); }   // chosen earlier while every shape was allowed: keep it
        if (at < 0) return;
        s.ResolutionIndex = at; s.CurrentResolution = GraphicsEditor.Resolutions[at];
    }

    // Hold-to-scroll for every menu that uses the game's shared movement code.
    class Hold { public int dir; public float started, next, last = -1; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MenuExtensions, Hold> holds = new System.Runtime.CompilerServices.ConditionalWeakTable<MenuExtensions, Hold>();
    static readonly AccessTools.FieldRef<GraphicsMenu, MenuExtensions> SideInput = Soft.Ref<GraphicsMenu, MenuExtensions>("MenuEx"), UpDownInput = Soft.Ref<GraphicsMenu, MenuExtensions>("MenuEy");
    static MenuExtensions steadyInput, testInput;   // steadyInput: left/right on a graphics option that is applied on every step
    const float RampTime = 1.2f, SteadyStep = 0.4f;
    static int testMove; static bool MenuHold(MenuExtensions __instance, float __0, ref int __result)
    { if (testMove != 0) { __result = testMove; testMove = 0; return false; }
        if (!FastMenus.Value) return true;
        __result = HoldStep(__instance, __0);
        return false;
    }
    static int HoldStep(MenuExtensions __instance, float raw)
    {
        float input = __instance == testInput ? 1f : raw, now = Time.unscaledTime;
        int dir = input > 0.7f ? 1 : input < -0.7f ? -1 : 0;
        var h = holds.GetOrCreateValue(__instance);
        if (now - h.last > 0.25f) h.dir = 0;   // this menu was closed in between
        h.last = now;
        if (dir == 0) { h.dir = 0; return 0; }
        if (dir != h.dir) { h.dir = dir; h.started = now; h.next = now + MenuDelay.Value; return dir; }
        if (now < h.next) return 0;
        float t = Mathf.Clamp01((now - h.started - MenuDelay.Value) / RampTime);
        h.next = now + (__instance == steadyInput ? SteadyStep : Mathf.Lerp(MenuFirstStep.Value, MenuFastStep.Value, t));
        return dir;
    }

    static readonly int[] shadowSizes = { 1024, 2048, 4096, 8192 };
    static int gameCascades = -1; static Vector3 gameSplit; static readonly Dictionary<Light, float> gameGap = new Dictionary<Light, float>();
    static float nearShadow = 8f, shadowGap = 0.05f;   // game units (a person is about half a unit tall) around the camera that get a whole shadow image to themselves
    static void ApplyShadows()
    {
        if (gameCascades < 0) { gameCascades = QualitySettings.shadowCascades; gameSplit = QualitySettings.shadowCascade4Split; }
        bool fix = On && RealShadowSizes.Value; int level = Mathf.Clamp((int)GraphicsEditor.CurrentSettings.ShadowRes, 0, 3);
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.shadowCustomResolution = fix ? shadowSizes[level] : -1;
                float b; if (!gameGap.TryGetValue(l, out b)) gameGap[l] = b = l.shadowBias;
                l.shadowBias = fix ? Mathf.Min(b, shadowGap) : b;   // the game's gap is as tall as a person, so shadows came loose from the feet
            }
        // The game spreads its shadows evenly over 3 km, which leaves a person with a few blurry dots.
        // Same range, but in four zones that start small: close shadows get the detail, far ones stay.
        QualitySettings.shadowCascades = fix ? 4 : gameCascades;
        float range = Mathf.Max(1f, QualitySettings.shadowDistance), near = Mathf.Clamp(nearShadow / range, 0.001f, 0.1f);
        QualitySettings.shadowCascade4Split = fix ? new Vector3(near, Mathf.Clamp(near * 6f, near + 0.01f, 0.4f), Mathf.Clamp(near * 36f, 0.2f, 0.6f)) : gameSplit;
    }

    static AmbientOcclusionQuality aoQuality = AmbientOcclusionQuality.High;

    // The menu can only pick GOOD or BAD shadows although OFF exists. Pressing left on BAD now gives OFF, right on OFF gives BAD.
    static readonly AccessTools.FieldRef<GraphicsMenu, int> MenuInputX = Soft.Ref<GraphicsMenu, int>("inpx");
    static void MenuPre(GraphicsMenu __instance, out int __state) { steadyInput = __instance.Iten == 4 ? null : SideInput(__instance); __state = (int)MenuSettings(__instance).Shadowquality; }
    static void MenuPost(GraphicsMenu __instance, int __state) { if (ShadowsOff.Value && __instance.Iten == 8) StepShadows(__instance, __state, MenuInputX(__instance)); }
    static void StepShadows(GraphicsMenu m, int before, int dir)
    {
        int want = dir == -1 && before <= 1 ? 0 : dir == 1 && before == 0 ? 1 : -1;
        if (want < 0) return;
        MenuSettings(m).Shadowquality = (ShadowQuality)want;
        AccessTools.Method(typeof(GraphicsMenu), "SetUI_GraphicsText").Invoke(m, null);
        if (m.editor != null) m.editor.ApplyGraphicsLocal();
    }

    // Infinite jump: treat being in the air as if we had only just left the ground, which the game already allows jumping from.
    static bool infiniteJump, testJump, testHold;
    static readonly AccessTools.FieldRef<CharacterBasicActions, bool> WallHit = Soft.Ref<CharacterBasicActions, bool>("WallHit");
    static void InfiniteJumpPrefix(CharacterBasicActions __instance)
    {
        Tune(__instance);
        if (!infiniteJump && !testHold) return;
        var a = __instance; var inp = a.Inp; var body = a.Char;
        if (inp == null || body == null || !inp.Player) return;
        if (testHold) inp.JumpHold = true;
        if (!infiniteJump) return;
        if (testJump) { inp.Jump = true; testJump = false; }
        if (!inp.Jump || body.Grounded || WallHit(a) || (a.SubAction != 0 && a.SubAction != 1 && a.SubAction != 4)) return;
        a.rigid.linearVelocity = Vector3.ProjectOnPlane(a.rigid.linearVelocity, a.transform.up);
        a.CoyoteActive = true;
        a.CheckJump();
    }

    // The presets quietly set the FPS limit (OVERKILL sets 60). Keep the player's own limit instead.
    static readonly AccessTools.FieldRef<GraphicsMenu, GraphicsEditor.GraphicsSettings> MenuSettings = Soft.Ref<GraphicsMenu, GraphicsEditor.GraphicsSettings>("g");
    static void KeepFpsLimit(GraphicsMenu __instance)
    {
        int fps = MenuSettings(__instance).FPS_Target;
        if (!HonorFpsLimit.Value || fps < 30 || __instance.Profile == null) return;
        for (int i = 0; i < __instance.Profile.Length; i++) __instance.Profile[i].FPS_Target = fps;
    }
    static void SettingsApplied() { ApplyState(); }

    internal static void ApplyState()
    {
        QualitySettings.vSyncCount = On && HonorFpsLimit.Value ? 0 : 1;
        var cs = GraphicsEditor.CurrentSettings;
        foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (ge.Volume == null) continue;
            AmbientOcclusion ao; ScreenSpaceReflections ssr;
            if (cs.AO_Quality == 2 && ge.Volume.profile.TryGetSettings(out ao))
            {
                bool fix = On && FixAO.Value;
                ao.mode.value = fix ? AmbientOcclusionMode.ScalableAmbientObscurance : AmbientOcclusionMode.MultiScaleVolumetricObscurance;
                if (fix) ao.quality.value = aoQuality;
            }
            if (cs.SSR_Quality == 3 && ge.Volume.profile.TryGetSettings(out ssr))
                ssr.resolution.value = On && FastReflections.Value ? ScreenSpaceReflectionResolution.FullSize : ScreenSpaceReflectionResolution.Supersampled;
        }
        foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { ApplyLight(ge); if (ge.Volume != null) ApplyLook(ge); }
        ApplyShadows(); ApplyFiltering(); ApplyDetailFade(); ApplyCloth(); ApplyHaze();
        bool off = On && SkipUnusedGI.Value && GIOff;
        foreach (var gi in FindObjectsByType<RadiantGI.RadiantGlobalIllumination>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (off && gi.enabled) { gi.enabled = false; disabledByUs.Add(gi); }
            else if (!off && disabledByUs.Remove(gi)) gi.enabled = true;
        }
    }
    static readonly HashSet<RadiantGI.RadiantGlobalIllumination> disabledByUs = new HashSet<RadiantGI.RadiantGlobalIllumination>();

    // ---------------------------------------------------------------- measuring
    readonly List<float> frames = new List<float>(4096);
    float windowStart, lastSwap; int fixedSteps, gc0; float Window = 10f; bool manual;
    readonly List<KeyValuePair<string, ProfilerRecorder>> recs = new List<KeyValuePair<string, ProfilerRecorder>>();
    readonly Dictionary<string, double> sums = new Dictionary<string, double>();
    readonly FrameTiming[] ft = new FrameTiming[1];
    double gpu, cpuMain, cpuRender; int ftN;

    void StartRecorders()
    {
        foreach (var n in new[] { "Draw Calls Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count", "Render Textures Count", "Render Textures Bytes", "CPU Main Thread Frame Time", "CPU Render Thread Frame Time", "GPU Frame Time" })
            Rec(ProfilerCategory.Render, n);
        foreach (var n in new[] { "GC Allocated In Frame", "System Used Memory", "Gfx Used Memory" }) Rec(ProfilerCategory.Memory, n);
        W("counters: " + string.Join(", ", recs.Select(r => r.Key + "=" + r.Value.Valid)));
    }
    void Rec(ProfilerCategory c, string n) { try { recs.Add(new KeyValuePair<string, ProfilerRecorder>(n, ProfilerRecorder.StartNew(c, n))); } catch { } }

    void FixedUpdate() { fixedSteps++; if (netRace) KeepUp(MyCar); }

    static bool testRun; static readonly Action UpdateRenderScale0 = UpdateRenderScale, UpdateMenu0 = () => I.UpdateMenu(), UpdateTextureSharpness0 = UpdateTextureSharpness, UpdateLamps0 = () => UpdateLamps(), Perf0 = UpdatePerf, Fall0 = WatchFalling, Juke0 = UpdateJukebox, Bar0 = UpdateBar, Watch0 = WatchGame;
    static readonly int[] faults = new int[13]; internal const string Version = "0.90.1"; static readonly Action Net0 = WatchNet, Invite0 = WatchInvite;
    public static bool memWatch; public static readonly long[] memBy = new long[40]; public static long Mem { get { return memWatch ? GC.GetTotalMemory(false) : 0; } }
    // Kept once, instead of made anew in every frame: small things thrown away at 200 frames a second make the memory be cleaned every two seconds, and that is a hiccup.
    static readonly Action gScale = UpdateRenderScale0, gMenu = UpdateMenu0, gSharp = UpdateTextureSharpness0, gLamps = UpdateLamps0, gNet = Net0, gInvite = Invite0, gRoam = Roam0, gTalk = WatchTalk;
    static void Guard(int part, Action what) { long m0 = Mem; try { what(); } catch (Exception e) { if (faults[part]++ < 3 && !testFault) { I.Logger.LogError("Part " + part + ": " + e); if (I.log != null) I.W("  ERROR part " + part + ": " + e.Message + " " + (e.StackTrace ?? "").Split('\n')[0]); } }  if (memWatch) memBy[part] += Math.Max(0, Mem - m0); }
    void Update()
    {
        long mu = Mem; Guard(0, gScale); Guard(1, gMenu); Guard(2, gSharp); Guard(3, gLamps); Guard(9, gNet); Guard(10, gInvite); Guard(11, gRoam); Guard(12, gTalk); if (memWatch) memBy[24] += Math.Max(0, Mem - mu);
#if !RELEASE
        if (friend != null) friend.Run(); for (int i = 0; i < crowd.Count; i++) crowd[i].Run();
#endif
        // the picture first: a fault anywhere else must never leave the screen frozen
        if (Input.GetKeyDown(ToggleKey.Value)) { Swap("key"); label = "Fixes and changes " + (On ? "ON" : "OFF"); labelUntil = Time.realtimeSinceStartup + 2.5f; }
        if (Input.GetKeyDown(LightKey.Value)) SwapLight();
        if (Input.GetKeyDown(JumpKey.Value)) { infiniteJump = !infiniteJump; label = "Infinite jump " + (infiniteJump ? "ON" : "OFF"); labelUntil = Time.realtimeSinceStartup + 2.5f; }
        bool comparing = false;
#if !RELEASE
        comparing = AutoCompare.Value;
        if (comparing && Time.realtimeSinceStartup - lastSwap > Window + 0.5f) { Flush(); Swap("auto"); }
#endif
        if (log == null) return;
        frames.Add(Time.unscaledDeltaTime * 1000f);
        foreach (var r in recs) if (r.Value.Valid) { double d; sums.TryGetValue(r.Key, out d); sums[r.Key] = d + r.Value.LastValue; }
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { gpu += ft[0].gpuFrameTime; cpuMain += ft[0].cpuMainThreadFrameTime; cpuRender += ft[0].cpuRenderThreadFrameTime; ftN++; }
        if (!manual && !comparing && Time.realtimeSinceStartup - windowStart > Window) Flush();
    }

    void Swap(string why)
    {
        On = !On; lastSwap = Time.realtimeSinceStartup; ApplyState(); ResetWindow();
        W("FIXES " + (On ? "ON" : "OFF") + " (" + why + ")");
    }

    void ResetWindow() { frames.Clear(); sums.Clear(); gpu = cpuMain = cpuRender = 0; ftN = 0; fixedSteps = 0; Reused = Created = 0; gc0 = GC.CollectionCount(0); windowStart = Time.realtimeSinceStartup; prof.Values.ToList().ForEach(p => { p.ticks = 0; p.calls = 0; }); }

    void Flush()
    {
        if (frames.Count < 5) { ResetWindow(); return; }
        int n = frames.Count; float avg = frames.Average(); var s = frames.OrderByDescending(x => x).ToList();
        float low1 = s.Take(Math.Max(1, n / 100)).Average();
        var sb = new StringBuilder();
        sb.AppendFormat("PERF fixes={0} fps={1:F1} avg={2:F2}ms 1%low={3:F1}fps worst={4:F1}ms n={5} physSteps/frame={6:F2} GCs={7} newRT={8} reusedRT={9} res={10}x{11} vsync={12} cap={13} timescale={14}", On ? "ON" : "OFF", 1000 / avg, avg, 1000 / low1, s[0], n, fixedSteps / (float)n, GC.CollectionCount(0) - gc0, Created, Reused, Screen.width, Screen.height, QualitySettings.vSyncCount, Application.targetFrameRate, Time.timeScale);
        if (ftN > 0) sb.AppendFormat(" | gpu={0:F2} main={1:F2} render={2:F2}", gpu / ftN, cpuMain / ftN, cpuRender / ftN);
        foreach (var k in sums) sb.AppendFormat(" | {0}={1:N0}", k.Key, k.Value / n);
        W(sb.ToString());
        if (prof.Count > 0)
            foreach (var p in prof.OrderByDescending(p => p.Value.ticks).Take(25).Where(p => p.Value.calls > 0))
                W(string.Format("   {0,8:F3} ms/frame {1,7:F1} calls/frame  {2}", p.Value.ticks * 1000.0 / Stopwatch.Frequency / n, p.Value.calls / (double)n, p.Key));
        ResetWindow();
    }

    // Test remote: runs the lines of BepInEx/xf_cmd.txt one after another, then deletes the file. Only active while recording.
    static readonly Dictionary<string, int> seenFaults = new Dictionary<string, int>(); static bool NewFault(string s) { int n; lock (seenFaults) { seenFaults.TryGetValue(s, out n); if (seenFaults.Count > 200) return false; seenFaults[s] = n + 1; } return n < 3; }   // the same fault again and again must not hide the others
#if !RELEASE
    IEnumerator Remote()
    {
        string f = Path.Combine(Paths.BepInExRootPath, "xf_cmd.txt");
        while (true)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (!File.Exists(f)) continue;
            string[] lines = null;
            try { lines = File.ReadAllLines(f); File.Delete(f); testRun = true; } catch { }
            if (lines == null) continue;
            manual = true;
            int linesLeft = lines.Count(q => q.Trim() != "" && !q.Trim().StartsWith("wait"));
            foreach (var line in lines)
            {
                var a = line.Trim().Split(new[] { ' ' }, 2); string v = a.Length > 1 ? a[1] : "";
                if (a[0] == "") continue;
                W("CMD " + line); if (a[0] != "wait") linesLeft--; XFTestTitle.Now(line, linesLeft);
                if (a[0] == "wait") { yield return new WaitForSecondsRealtime(float.Parse(v)); continue; }
                if (a[0] == "memshot")
                {
                    page = 0; selected = rows.FindIndex(q => q.label == "Texture memory limit"); OpenMenu(true); yield return new WaitForSecondsRealtime(1f);
                    W("  DETAIL memory row: " + rows[selected].value() + " | " + rows[selected].note()); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "page_memory.png")); yield return new WaitForSecondsRealtime(0.5f);
                    OpenMenu(false); continue;
                }
                if (a[0] == "scaletest") { yield return ScaleTest(v); continue; }
                if (a[0] == "perftest")
                {
                    int pk = PerfLevel.Value, uk = UpscalerKind.Value; UpscalerKind.Value = 1; PerfLevel.Value = 3; PerfGraph.Value = true; yield return new WaitForSecondsRealtime(5f); W("  PERFSHOW " + string.Join(" | ", XFPerfFix.lines.Where(q => q[0] != "").Select(q => q[0].Trim() + "=" + q[1])) + " state=" + statsState);
                    ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "page_perf.png")); yield return new WaitForSecondsRealtime(0.4f); PerfLevel.Value = pk; UpscalerKind.Value = uk; continue;
                }
                if (a[0] == "energytest")
                {
                    var ci = FindObjectsByType<CharacterInteractions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.EnMax > 0 && q.Ref != null && q.Ref.En_Text != null);
                    foreach (bool on in new[] { false, true })
                    {
                        infiniteEnergy = on; yield return new WaitForSecondsRealtime(0.3f); float low = 999; string text = "";
                        for (int k = 0; k < 40; k++) { yield return new WaitForEndOfFrame(); low = Mathf.Min(low, ci.En); if (ci.Ref.En_Text.text != text) text = ci.Ref.En_Text.text + (text == "" ? "" : " <- ") + text; ci.En = Mathf.Max(0, ci.En - 30); yield return null; if (text.Length > 60) break; }
                        W("  ENERGY " + (on ? "infinite" : "normal") + ", spending 30 every frame: lowest at the end of a frame=" + low + ", bar text: " + text); ci.En = ci.EnMax;
                    }
                    infiniteEnergy = false; continue;
                }
                if (a[0] == "pageshot") { page = 0; selected = rows.FindIndex(q => q.label == v); OpenMenu(true); yield return new WaitForSecondsRealtime(1f); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "page_" + v.Replace(" ", "") + ".png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false); continue; }
                if (a[0] == "latencytest") { yield return LatencyTest(); continue; }
                if (a[0] == "reftest") { yield return ReflectionTest(); continue; }
                if (a[0] == "savetest") { W("  SAVES " + SaveTest()); continue; }
                if (a[0] == "traveltest") { yield return TravelTest(); continue; }
                if (a[0] == "looktest") { yield return LookTest(); continue; }
                if (a[0] == "splittest") { yield return SplitTest(); continue; }
                if (a[0] == "carmenutest") { yield return CarMenuTest(); continue; }
                if (a[0] == "signtest") { yield return SignTest(); continue; }
                if (a[0] == "filtertest") { yield return FilterTest(); continue; }
                if (a[0] == "gridtest") { yield return GridTest(); continue; }
                if (a[0] == "outlinetest") { yield return OutlineTest(); continue; }
                if (a[0] == "fixpagetest") { yield return FixPageTest(); continue; }
                if (a[0] == "soundtest") { yield return SoundTest(); continue; }
                if (a[0] == "reflexcheck") { yield return ReflexCheck(); continue; }
                if (a[0] == "carprobe") { yield return CarProbe(); continue; }
                if (a[0] == "placetest") { yield return PlaceTest(); continue; }
                if (a[0] == "practicetest") { yield return PracticeTest(); continue; }
                if (a[0] == "cartunetest") { yield return CarTuneTest(); continue; }
                if (a[0] == "noticetest") { yield return NoticeTest(); continue; }
                if (a[0] == "daytest") { yield return DayTest(); continue; }
                if (a[0] == "presettest") { yield return PresetTest(); continue; }
                if (a[0] == "texturetest") { yield return TextureTest(); continue; }
                if (a[0] == "cartest") { yield return CarTest(); continue; }
                if (a[0] == "musictest") { yield return MusicTest(); continue; }
                if (a[0] == "calendartest") { yield return CalendarTest(); continue; }
                if (a[0] == "lookpagetest") { yield return LookPageTest(); continue; }
                if (a[0] == "swaptest") { yield return SwapTest(); continue; }
                if (a[0] == "songspoil") { yield return SongSpoilerTest(); continue; }
                if (a[0] == "songscan") { yield return SongScan(); continue; }
                if (a[0] == "hudscan") { yield return HudScan(); continue; }
                if (a[0] == "overdrivetest") { yield return OverdriveTest(); continue; }
                if (a[0] == "recordtest") { yield return RecordTest(); continue; }
                if (a[0] == "boundstest") { yield return BoundsTest(); continue; }
                if (a[0] == "mousetest") { yield return MouseTest(); continue; }
                if (a[0] == "choicetest") { yield return ChoiceTest(); continue; }
                if (a[0] == "juketest") { yield return JukeTest(); continue; }
                if (a[0] == "shapetest") { yield return ShapeTest(); continue; }
                if (a[0] == "perfmenutest") { yield return PerfMenuTest(); continue; }
                if (a[0] == "icontest") { yield return IconTest(); continue; }
                if (a[0] == "carsoundtest") { yield return CarSoundTest(); continue; }
                if (a[0] == "songloud") { yield return SongLoudness(); continue; }
                if (a[0] == "wheeltest") { yield return WheelTest(); continue; }
                if (a[0] == "lapbartest") { yield return LapBarTest(); continue; }
                if (a[0] == "eventest") { yield return EvenTest(); continue; }
                if (a[0] == "fonttest") { FindFonts(); var os = Font.GetOSInstalledFontNames(); W("  FONT windows lists it=" + os.Contains("OpenDyslexic")); page = LookPage; selected = rows.FindIndex(q => q.page == LookPage); OpenMenu(true); string kf = LookFont.Value; LookFont.Value = fontsHere.First(q => q.StartsWith("OpenDys")); yield return new WaitForSecondsRealtime(0.6f); W("  FONT dynamic=" + (fontNow != null && fontNow.dynamic) + " names=" + (fontNow == null ? "-" : string.Join(",", fontNow.fontNames))); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "dys.png")); yield return new WaitForSecondsRealtime(0.4f); page = 0; PageChanged(); selected = rows.FindIndex(q => q.label == "Corner shading strength"); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "dys2.png")); yield return new WaitForSecondsRealtime(0.4f); LookFont.Value = kf; OpenMenu(false); continue; }
                if (a[0] == "shootcars") { yield return ShootCars(); continue; }
                if (a[0] == "footrace") { yield return FootRaceTest(); continue; }
                if (a[0] == "shortcuttest") { yield return ShortcutTest(); continue; }
                if (a[0] == "quiettest") { yield return QuietTest(); continue; }
                if (a[0] == "blendtest") { yield return BlendTest(); continue; }
                if (a[0] == "pairtest") { yield return PairTest(); continue; }
                if (a[0] == "walltest") { yield return WallTest(); continue; }
                if (a[0] == "nowtest") { yield return NowTest(); continue; }
                if (a[0] == "racertest") { yield return RacerTest(); continue; }
                if (a[0] == "owntest") { yield return OwnTest(); continue; }
                if (a[0] == "safetest") { yield return SafeTest(); continue; }
                if (a[0] == "bandtest") { yield return BandTest(); continue; }
                if (a[0] == "talktest") { yield return TalkTest(); continue; }
                if (a[0] == "faulttest") { yield return FaultTest(); continue; }
                if (a[0] == "alivetest") { yield return AliveTest(); continue; }
                if (a[0] == "pointtest") { yield return PointTest(); continue; }
                if (a[0] == "cardtest") { yield return CardTest(); continue; }
                if (a[0] == "listtest") { yield return ListTest(); continue; }
                if (a[0] == "raceonlytest") { yield return RaceOnlyTest(); continue; }
                if (a[0] == "playlisttest") { yield return PlaylistTest(); continue; }
                if (a[0] == "pilottest") { yield return PilotTest(); continue; }
                if (a[0] == "sectiontest") { yield return SectionTest(); continue; }
                if (a[0] == "movetest") { yield return MoveTest(); continue; }
                if (a[0] == "xesstest") { yield return XessTest(); continue; }
                if (a[0] == "finishtest") { yield return FinishTest(); continue; }
                if (a[0] == "ghostlook") { yield return GhostLook(); continue; }
                if (a[0] == "dx12look") { yield return Dx12Look(); continue; }
                if (a[0] == "flicklook") { yield return FlickLook(); continue; }
                if (a[0] == "boosttest") { yield return BoostTest(); continue; }
                if (a[0] == "polishtest") { yield return PolishTest(); continue; }
                if (a[0] == "lefttest") { yield return LeftoverTest(); continue; }
                if (a[0] == "statlook") { int l0 = PerfLevel.Value; PerfLevel.Value = 3; yield return new WaitForSecondsRealtime(4f); W("  STATS " + SystemInfo.graphicsDeviceType + ": " + string.Join(", ", XFPerfFix.lines.Where(q => q[0] != "").Select(q => q[0].Trim() + " " + q[1]).ToArray())); PerfLevel.Value = l0; continue; }
                if (a[0] == "boardtest") { yield return BoardTest(); continue; }
                if (a[0] == "secboost") { yield return SectionBoostTest(); continue; }
                if (a[0] == "hazetest") { yield return HazeTest(); continue; }
                if (a[0] == "cputest") { yield return CpuTest(v); continue; }
                if (a[0] == "enginetest") { yield return EngineTest(v); continue; }
                if (a[0] == "gputest") { yield return GpuTest(v); continue; }
                if (a[0] == "latetest") { yield return LateTest(v); continue; }
                if (a[0] == "hazelook") { yield return HazeLook(v); continue; }
                if (a[0] == "drive") { yield return SteadyDrive(v); continue; }
                if (a[0] == "usepreset") { UsePreset(int.Parse(v)); yield return new WaitForSecondsRealtime(1f); W("  PRESET now " + presetNames[PresetNow] + " | " + string.Join(" ", ReadLook(GraphicsEditor.CurrentSettings)) + " | " + UpscalerStatus()); continue; }
                if (a[0] == "costtest") { yield return CostTest(); continue; }
                if (a[0] == "notestest") { yield return NotesTest(); continue; }
                if (a[0] == "inputtest") { yield return InputTest(); continue; }
                if (a[0] == "camptest") { yield return CampaignTest(a.Length > 1); continue; }
                if (a[0] == "shelftest") { yield return ShelfTest(); continue; }
                if (a[0] == "menudump") { for (int i = 0; i < rows.Count; i++) { string now = ""; try { now = rows[i].value == null ? "" : rows[i].value(); } catch { } W("  ROW " + rows[i].page + " | " + rows[i].section + " | " + rows[i].label + " | " + now + " | " + (rows[i].hide != null && rows[i].hide() ? "hidden" : "") + " | " + rows[i].help); } continue; }
                if (a[0] == "cardlook") { yield return CardLook(); continue; }
                if (a[0] == "ghostcars") { yield return GhostCars(); continue; }
                if (a[0] == "dxswitch") { W("  DXS now " + DxNow + ", menu says " + rows.First(q => q.label == "DirectX version").value() + ", shown=" + DxNow); PickDirectX(!Dx12); W("  DXS picked: " + rows.First(q => q.label == "DirectX version").value()); yield return RestartGame(); yield break; }
                if (a[0] == "dxlook") { yield return new WaitForSecondsRealtime(2.5f); page = 0; OpenMenu(true); selected = rows.FindIndex(q => q.label == "DirectX version"); PickDirectX(!Dx12); yield return new WaitForSecondsRealtime(0.8f); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "dx.png")); yield return new WaitForSecondsRealtime(0.4f); W("  DXS " + DxNow + " | " + rows[selected].value() + " | " + rows[selected].note() + " | display: " + DxLines + " | toast " + toast + " | marker " + File.Exists(DxTrying)); PickDirectX(Dx12); OpenMenu(false); continue; }
                if (a[0] == "trialtest") { yield return TrialTest(); continue; }
                if (a[0] == "findtest") { yield return SearchTest(); continue; }
                if (a[0] == "keystest") { yield return SearchKeys(v); continue; }
                if (a[0] == "secstest") { yield return SecsTest(); continue; }
                if (a[0] == "telltest") { yield return BubbleTest(); continue; }
                if (a[0] == "ghostlaps") { yield return GhostLaps(); continue; }
                if (a[0] == "ghostback") { yield return GhostBackTest(); continue; }
                if (a[0] == "aroundtest") { yield return AroundTest(); continue; }
                if (a[0] == "upspeed") { yield return UpSpeed(); continue; }
                if (a[0] == "smalltest") { yield return SmallTest(); continue; }
                if (a[0] == "fglook") { yield return FgLook(); continue; }
                if (a[0] == "searchsizes") { yield return SearchSizes(); continue; } if (a[0] == "window") { var s = v.Split(' '); Screen.SetResolution(int.Parse(s[0]), int.Parse(s[1]), FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1f); W("  WINDOW " + Screen.width + "x" + Screen.height); continue; } if (a[0] == "fglive") { yield return FgLive(); continue; } if (a[0] == "fgtest") { yield return FgTest(a.Length > 1); continue; }
                if (a[0] == "up12test") { yield return Up12Test(); continue; }
                if (a[0] == "netlook") { yield return NetLook(); continue; }
                if (a[0] == "nethost") { yield return NetHostTest(); continue; }
                if (a[0] == "netbots") { yield return NetBotsTest(); continue; }
                if (a[0] == "netlimit") { yield return NetLimitTest(); continue; }
                if (a[0] == "netsink") { yield return NetSink(); continue; }
                if (a[0] == "netwall") { yield return NetWall(); continue; }
                if (a[0] == "roamdrive") { roamWhite = v == "white"; yield return RoamDrive(); continue; }
                if (a[0] == "leaveload") { yield return LeaveLoadTest(); continue; }
                if (a[0] == "trackmem") { yield return TrackMemory(int.Parse(v)); continue; }
                if (a[0] == "holdtest") { yield return HoldTest(); continue; }
                if (a[0] == "fonts") { W("  FONTS in " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + ": " + string.Join(", ", Resources.FindObjectsOfTypeAll<Font>().Select(q => q.name + (q.dynamic ? "" : " (fixed)")).ToArray())); continue; }
                if (a[0] == "styletest") { yield return StyleTest(); continue; }
                if (a[0] == "navtest") { yield return NavTest(); continue; }
                if (a[0] == "picsizes") { yield return PicSizes(); continue; }
                if (a[0] == "storyread") { LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0); { var z = v.Split(new[] { ' ' }, 3); yield return StoryRead(z[2], int.Parse(z[0]), int.Parse(z[1])); } continue; }
                if (a[0] == "daystest") { yield return DaysTest(); continue; }
                if (a[0] == "sizetest") { yield return SizeTest(); continue; }
                if (a[0] == "keyicons") { yield return KeyIconTest(); continue; }
                if (a[0] == "kesstats") { yield return KesStatsTest(); continue; }
                if (a[0] == "counttest") { yield return CountTest(); continue; }
                if (a[0] == "fighttest") { yield return FightTest(); continue; }
                if (a[0] == "cupstest") { yield return CupsTest(); continue; }
                if (a[0] == "sidetest") { yield return SideTest(); continue; }
                if (a[0] == "fewtest") { yield return FewTest(); continue; }
                if (a[0] == "alltest") { yield return AllTest(v); continue; }
                if (a[0] == "unlocktest") { yield return UnlockTest(); continue; }
                if (a[0] == "backuptest") { XFGate.BackupTest(q => W("  BACKUP " + q)); continue; }
                if (a[0] == "netfix") { yield return NetFixTest(); continue; }
                if (a[0] == "hostleft") { yield return LeftTest(); continue; }
                if (a[0] == "cardstest") { yield return CardsTest(); continue; }
                if (a[0] == "findhost" || a[0] == "findjoin") { yield return FindTest(a[0] == "findhost", a.Length > 1 ? a[1] : null); continue; }
                if (a[0] == "duelhost") { yield return DuelTest(true, 0); continue; }
                if (a[0] == "dueljoin") { yield return DuelTest(false, a.Length > 1 ? ulong.Parse(a[1]) : 0); continue; }
                if (a[0] == "striketest") { yield return StrikeTest(); continue; }
                if (a[0] == "busytest") { yield return BusyTest(); continue; }
                if (a[0] == "codetest") { yield return CodeTest(); continue; }
                if (a[0] == "fit") { fitOn = true; continue; }
                if (a[0] == "fittest") { yield return FitTest(); continue; }
                if (a[0] == "fitreport") { FitReport(); continue; }
                if (a[0] == "carshottest") { yield return CarShotTest(); continue; }
                if (a[0] == "pausetest") { var pz = gameObject.AddComponent<XFPaused>(); pz.why = "The game has been updated, and this version of the mod does not know the new one yet."; yield return new WaitForSecondsRealtime(0.6f); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "style_paused.png")); yield return new WaitForSecondsRealtime(0.6f); Destroy(pz); continue; }
                if (a[0] == "reporttest") { yield return ReportTest(); continue; }
                if (a[0] == "hudtest") { yield return HudTest(); continue; }
                if (a[0] == "repairs") { yield return GameFaultsTest(); continue; }
                if (a[0] == "monkey2") { var w = v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); yield return MonkeyRound2(int.Parse(w[0]), float.Parse(w[1])); continue; }
                if (a[0] == "monkey") { var w = v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); yield return MonkeyTest(w.Length > 0 ? int.Parse(w[0]) : 1, w.Length > 1 ? float.Parse(w[1]) : 20f); continue; }
                if (a[0] == "roammem") { yield return RoamMemory(); continue; }
                if (a[0] == "roamprobe") { roamShort = v == "short"; yield return RoamProbe(); continue; }
                if (a[0] == "stutter") { var w = v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); yield return StutterMeasure(w[0], w[1], float.Parse(w[2])); continue; }
                if (a[0] == "rivalsheet") { yield return RivalSheet(a.Length > 1 ? a[1] : "Beach"); continue; }
                if (a[0] == "rivals") { var w = string.Join(" ", a.Skip(1).ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); yield return RivalMeasure(w[0].Split(','), w.Length > 1 ? w[1] : "01", w.Length > 2 ? int.Parse(w[2]) : 0, w.Length > 3 ? float.Parse(w[3]) : 75f); continue; }
                if (a[0] == "netroam") { yield return NetRoam(); continue; }
                if (a[0] == "netsilence") { yield return NetSilence(); continue; }
                if (a[0] == "netline") { yield return NetLineTest(); continue; }
                if (a[0] == "nettrain") { yield return NetTrainTest(); continue; }
                if (a[0] == "netparts") { yield return PartsTest(); continue; }
                if (a[0] == "mapprobe") { yield return MapProbe(); continue; }
                if (a[0] == "saveexit") { yield return SaveExitTest(); continue; }
                if (a[0] == "netintro") { yield return NetIntroTest(); continue; }
                if (a[0] == "netroad") { testNoKick = a.Length > 1 && a[1] == "off"; kicks = 0; yield return NetRoadTest(); continue; }
                if (a[0] == "netwatch") { yield return NetWatchTest(); continue; }
                if (a[0] == "netmusic") { yield return NetMusicTest(); continue; }
                if (a[0] == "netcup") { yield return NetCupTest(); continue; }
                if (a[0] == "netspoil") { yield return NetSpoilTest(); continue; }
                if (a[0] == "netcrowd") { yield return NetCrowd(); continue; }
                if (a[0] == "netguest") { yield return NetGuestTest(); continue; }
                if (a[0] == "pairhost") { yield return PairTest(true, a.Length > 1 ? int.Parse(a[1]) : 2); continue; }
                if (a[0] == "pairjoin") { yield return PairTest(false, 0, a.Length > 1 ? ulong.Parse(a[1]) : 0); continue; }
                if (a[0] == "steamroom") { yield return SteamRoomTest(); continue; }
                if (a[0] == "ghosttest") { yield return GhostTest(); continue; }
                if (a[0] == "nettest") { yield return NetTest(); continue; }
                if (a[0] == "jointest") { yield return JoinTest(); continue; }
                if (a[0] == "clothtest") { yield return ClothTest(); continue; }
                if (a[0] == "dlsstest") { yield return DlssTest(v); continue; }
                if (a[0] == "origintest")
                {
                    page = 0; OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
                    foreach (var r in rows.Where(q => q.page == 0)) W("  ORIGIN " + r.label + " = " + r.value() + " | default " + r.defaultName() + " | " + (string.IsNullOrEmpty(r.tag) ? "original" : r.tag + ": " + r.origin));
                    selected = rows.FindIndex(q => q.label == "Corner shading"); yield return new WaitForSecondsRealtime(0.8f); ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "page_origin.png")); yield return new WaitForSecondsRealtime(0.5f); OpenMenu(false);
                    var all = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.enabled && q.type == LightType.Point).ToList(); int kept = LampShadows.Value;
                    var me = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.Inp != null && q.Inp.Player); var home = me.rigid.position;
                    for (int k = 0; k < all.Count && k < 2; k++)
                    {
                        var hits = Physics.OverlapSphere(all[k].transform.position, 0.5f); W("  LAMP " + k + " models: " + string.Join("; ", all[k].transform.parent.GetComponentsInChildren<Renderer>().Select(q => q.name + " " + q.bounds.size.ToString("F1") + " " + q.shadowCastingMode)) + " | near it: " + string.Join("; ", FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => !(q is ParticleSystemRenderer) && q.bounds.SqrDistance(all[k].transform.position) < 0.04f).Take(8).Select(q => q.name + " " + q.bounds.size.ToString("F0"))));
                        W("  LAMP " + k + " " + PathOf(all[k].transform) + " range=" + all[k].range + " power=" + all[k].intensity + " mask=" + all[k].cullingMask.ToString("X"));
                        me.rigid.position = all[k].transform.position + new Vector3(0.9f, -0.8f, 0.6f); me.rigid.linearVelocity = Vector3.zero; yield return new WaitForSecondsRealtime(2.2f);
                        Time.timeScale = 0.01f;
                        foreach (int n in new[] { 0, 2, 3 })
                        {
                            LampShadows.Value = 0; UpdateLamps(true); lampNear = n == 3 ? 0.8f : 0.3f; LampShadows.Value = Mathf.Min(n, 2); UpdateLamps(true); yield return new WaitForSecondsRealtime(1f); ResetWindow(); yield return new WaitForSecondsRealtime(0.6f);
                            W("  LAMP " + k + " setting " + n + ": casting " + lit.Count + " distance=" + Vector3.Distance(Camera.main.transform.position, all[k].transform.position).ToString("F1")); Flush();
                            ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "lamp" + k + "_" + n + ".png")); yield return new WaitForSecondsRealtime(0.4f);
                        }
                        Time.timeScale = 1f;
                    }
                    lampNear = 0.3f; me.rigid.position = home; LampShadows.Value = kept; UpdateLamps(true); continue;
                }
                if (a[0] == "resettest")
                {
                    var before = GraphicsEditor.CurrentSettings; var mine = Config.Keys.ToDictionary(k => k, k => Config[k].BoxedValue); page = 0; selected = rows.FindIndex(q => q.page == 0); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f);
                    W("  RESET rows without one: " + string.Join(", ", rows.Where(q => q.reset == null).Select(q => q.label)));
                    foreach (var r in rows.Where(q => q.page == 0 && q.reset != null)) { string v0 = r.value(); r.change(1); r.change(1); r.change(1); string v1 = r.value(); r.reset(); W("  RESET " + r.label + ": " + v0 + " | moved to " + v1 + " | default " + r.value()); }
                    pickedSize = -1; foreach (var k in mine) Config[k.Key].BoxedValue = k.Value; GraphicsEditor.CurrentSettings = before; Reapply(); OpenMenu(false); W("  RESET player's own choices put back: " + mine.All(k => Equals(Config[k.Key].BoxedValue, k.Value)));
                    var cx = FindObjectsByType<CharacterInteractions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.EnMax > 0).ToList(); foreach (var q in cx) q.En = 5;
                    yield return new WaitForSecondsRealtime(0.4f); string e0 = string.Join(",", cx.Select(q => q.name + "=" + q.En + "/" + q.EnMax)); infiniteEnergy = true; yield return new WaitForSecondsRealtime(0.4f);
                    W("  ENERGY off: " + e0 + "  on: " + string.Join(",", cx.Select(q => q.name + "=" + q.En + "/" + q.EnMax))); infiniteEnergy = false; continue;
                }
                if (a[0] == "sizetest")
                {
                    var keepSize = GraphicsEditor.CurrentSettings; page = 0; int ra = rows.FindIndex(q => q.label == "Aspect ratio"), rs = rows.FindIndex(q => q.label == "Screen resolution"); selected = ra; OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
                    foreach (var sh in Shapes()) W("  SIZES " + sh + ": " + string.Join(", ", SizesIn(sh).Select(i => SizeOf(i).x + "x" + SizeOf(i).y)));
                    foreach (var st in new[] { new[] { rs, -1 }, new[] { ra, 1 }, new[] { rs, -1 }, new[] { ra, 1 }, new[] { ra, -1 }, new[] { ra, -1 }, new[] { rs, 1 } })
                    {
                        selected = st[0]; rows[st[0]].change(st[1]); string shown = rows[ra].value() + " / " + rows[rs].value(); yield return new WaitForSecondsRealtime(1.1f);
                        W("  SIZES " + rows[st[0]].label + (st[1] > 0 ? " right" : " left") + ": shows " + shown + " -> really " + Screen.width + "x" + Screen.height);
                    }
                    ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "page_size.png")); yield return new WaitForSecondsRealtime(0.4f);
                    GraphicsEditor.CurrentSettings = keepSize; Reapply(); OpenMenu(false); continue;
                }
                if (a[0] == "detailtest") { yield return DetailTest(); continue; }
                if (a[0] == "pagespeed")
                {
                    foreach (int pg in new[] { 0, 1 })
                    {
                        page = pg; selected = rows.FindIndex(q => q.page == pg); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f);
                        float g0 = Time.time, u0 = Time.unscaledTime; yield return new WaitForSecondsRealtime(1f);
                        W("  SPEED page " + pages[pg] + ": game speed=" + ((Time.time - g0) / (Time.unscaledTime - u0)).ToString("F3") + " light response=" + (light == null ? 0 : light.temporalResponseSpeed));
                        OpenMenu(false); yield return new WaitForSecondsRealtime(0.5f);
                    }
                    float g1 = Time.time, u1 = Time.unscaledTime; yield return new WaitForSecondsRealtime(1f);
                    W("  SPEED closed: game speed=" + ((Time.time - g1) / (Time.unscaledTime - u1)).ToString("F3") + " light response=" + (light == null ? 0 : light.temporalResponseSpeed)); continue;
                }
                if (a[0] == "pagetest") { yield return PageTest(); continue; }
                if (a[0] == "menutest") { yield return MenuTest(); continue; }
                if (a[0] == "resall")
                {
                    var ge = FindAnyObjectByType<GraphicsEditor>(); var keep = GraphicsEditor.CurrentSettings;
                    var bad = keep; bad.CurrentResolution = originalResolutions[9]; bad.ResolutionIndex = 9; CheckSavedResolution(ref bad);
                    W("  RES saved " + originalResolutions[9].resolution + " becomes index " + bad.ResolutionIndex + " " + bad.CurrentResolution.Description);
                    for (int k = 0; k < GraphicsEditor.Resolutions.Length; k++)
                    {
                        var t = keep; t.CurrentResolution = GraphicsEditor.Resolutions[k]; t.ResolutionIndex = k;
                        ge.ApplyGraphics(t, ge.Volume, ge.GI); yield return new WaitForSecondsRealtime(0.6f);
                        var rr = t.CurrentResolution; W("  RES menu: " + rr.resolution.x + "x" + rr.resolution.y + ", " + rr.AspectRatio + ", " + rr.Description + "  -> got " + Screen.width + "x" + Screen.height + (k == 0 || (rr.resolution.x == Screen.width && rr.resolution.y == Screen.height) ? "  OK" : "  WRONG"));
                    }
                    ge.ApplyGraphics(keep, ge.Volume, ge.GI); yield return new WaitForSecondsRealtime(0.5f);
                    var gm = FindObjectsByType<GraphicsMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
                    if (gm == null) { W("  RES MENU no graphics menu here"); continue; }
                    bool was = gm.gameObject.activeSelf; for (var tr = gm.transform; tr != null; tr = tr.parent) tr.gameObject.SetActive(true);
                    yield return new WaitForSecondsRealtime(0.5f);
                    var e0 = UpDownInput(gm); W("  RES MENU game's own values: delay=" + e0.HoldingThreshold + " step=" + e0.HoldingIntervalThreshold + " items=" + gm.MenuItens.Length + " active=" + gm.isActiveAndEnabled);
                    var plain = new MenuExtensions { HoldingThreshold = e0.HoldingThreshold, HoldingIntervalThreshold = e0.HoldingIntervalThreshold }; // separate copy: the open menu keeps resetting its own
                    foreach (bool ours in new[] { false, true })
                    {
                        FastMenus.Value = ours; int prevItem = gm.Iten, steps = 0; string log2 = ""; float s0 = Time.unscaledTime;
                        if (ours) testInput = e0;
                        while (Time.unscaledTime - s0 < 2.5f)
                        {
                            if (!ours && plain.MenuMovement(1f) != 0) { steps++; log2 += (Time.unscaledTime - s0).ToString("F2") + " "; }
                            yield return null;
                            if (ours && gm.Iten != prevItem) { prevItem = gm.Iten; steps++; log2 += (Time.unscaledTime - s0).ToString("F2") + " "; }
                        }
                        testInput = null; W("  RES MENU holding down 2.5s, " + (ours ? "NEW (real menu)" : "ORIGINAL code") + ": " + steps + " steps at " + log2);
                    }
                    FastMenus.Value = true; gm.gameObject.SetActive(was); continue;
                }
                if (a[0] == "jumptest")
                {
                    foreach (var c in FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.Inp != null && c.Inp.Player))
                    {
                        infiniteJump = v == "on"; testHold = true; float y0 = c.transform.position.y; string hs = "";
                        W("  jump settings: detach=" + c.JumpDetachDistance + " start=" + c.JumpInitialForce + " grounded=" + c.Char.Grounded + " action=" + c.SubAction);
                        c.CoyoteActive = true; c.Inp.Jump = true; c.CheckJump(); c.Inp.Jump = false;
                        for (int k = 0; k < 6; k++) { yield return new WaitForSecondsRealtime(0.45f); hs += (c.transform.position.y - y0).ToString("F1") + " "; testJump = infiniteJump; }
                        testJump = testHold = false; W("  JUMP " + v + " height after each press: " + hs);
                        infiniteJump = false; yield return new WaitForSecondsRealtime(3f);
                        W("  landed: grounded=" + c.Char.Grounded + " height=" + (c.transform.position.y - y0).ToString("F1"));
                    }
                    continue;
                }
                if (a[0] == "pan")
                {   // turn the view for one second, photograph the exact frame it stops (mv_), then again after it has settled (st_)
                    float t0 = Time.realtimeSinceStartup;
                    while ((panYaw = Mathf.Min(0f, -panRate + panRate * (Time.realtimeSinceStartup - t0))) < 0f) yield return null;
                    ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "mv_" + v + ".png"));
                    yield return new WaitForSecondsRealtime(1.2f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "st_" + v + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "s2_" + v + ".png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                    continue;
                }
                if (a[0] == "measure") { ResetWindow(); yield return new WaitForSecondsRealtime(float.Parse(v)); Flush(); continue; }
                try { Command(a[0], v); } catch (Exception e) { W("failed " + e.Message); }
            }
            manual = false; W("CMD done"); XFTestTitle.Done();
        }
    }
#endif
    static float panYaw, panRate = 25f; static Vector3 lockPos, savedPos; static Quaternion lockRot, savedRot;
    static void PanPre(Camera c) { if (c != Camera.main) return; savedPos = c.transform.position; savedRot = c.transform.rotation; c.transform.SetPositionAndRotation(lockPos, Quaternion.Euler(0, panYaw, 0) * lockRot); }
    static void PanPost(Camera c) { if (c == Camera.main) c.transform.SetPositionAndRotation(savedPos, savedRot); }
#if !RELEASE
    void Command(string c, string v)
    {
        switch (c)
        {
            case "scenes": for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++) W("  scene " + i + " " + SceneUtility.GetScenePathByBuildIndex(i)); break;
            case "load": practice = true; Time.timeScale = 1; SceneManager.LoadScene(int.Parse(v)); break;
            case "fixes": if (On != (v == "on")) Swap("remote"); break;
            case "cap": Application.targetFrameRate = int.Parse(v); break;
            case "vsync": QualitySettings.vSyncCount = int.Parse(v); break;
            case "shadowdist": QualitySettings.shadowDistance = float.Parse(v); break;
            case "shadows": QualitySettings.shadows = (ShadowQuality)int.Parse(v); break;
            case "res": Screen.SetResolution(int.Parse(v.Split('x')[0]), int.Parse(v.Split('x')[1]), FullScreenMode.FullScreenWindow); break;
            case "shot": ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, v)); break;
            case "set": // e.g. set GI_Quality=3,SSR_Quality=3
                object o = testSettings ?? GraphicsEditor.CurrentSettings;
                foreach (var kv in v.Split(','))
                {
                    var q = kv.Split('='); var fi = typeof(GraphicsEditor.GraphicsSettings).GetField(q[0]);
                    fi.SetValue(o, fi.FieldType.IsEnum ? Enum.ToObject(fi.FieldType, int.Parse(q[1])) : Convert.ChangeType(q[1], fi.FieldType, System.Globalization.CultureInfo.InvariantCulture));
                }
                testSettings = (GraphicsEditor.GraphicsSettings)o; GraphicsEditor.CurrentSettings = testSettings.Value;
                foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ge.ApplyGraphicsLocal();
                break;
            case "gi": // gi <preset> [field=value,...] : show a changed copy of a GI preset
                var w = v.Split(' ');
                foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (ge.GI == null) { W("no GI volume"); continue; }
                    var pr = Instantiate(ge.GI_Presets[int.Parse(w[0])]);
                    if (w.Length > 1) foreach (var kv in w[1].Split(',')) { var q = kv.Split('='); var fi = typeof(RadiantGI.RadiantProfile).GetField(q[0]); fi.SetValue(pr, Convert.ChangeType(q[1], fi.FieldType, System.Globalization.CultureInfo.InvariantCulture)); }
                    ge.GI.profile = pr;
                }
                break;
            case "resp": OverkillResponse.Value = float.Parse(v); ApplyState(); break;
            case "filter": FilterLevel.Value = int.Parse(v); ApplyState(); break;
            case "gap": shadowGap = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); ApplyState(); break;
            case "nearshadow": nearShadow = float.Parse(v); ApplyState(); break;
            case "charinfo":
                foreach (var ch in FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.Inp != null && q.Inp.Player))
                {
                    W("  CHAR " + ch.name + " cascades=" + QualitySettings.shadowCascades + " gameSplit=" + gameSplit.ToString("F3") + " split2=" + QualitySettings.shadowCascade2Split + " projection=" + QualitySettings.shadowProjection + " nearOffset=" + QualitySettings.shadowNearPlaneOffset);
                    foreach (var r in ch.transform.root.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer)) W("  CHAR   " + (r.gameObject.activeInHierarchy && r.enabled ? "on " : "off") + " " + r.GetType().Name + " " + r.name + " casts=" + r.shadowCastingMode + " size=" + r.bounds.size.ToString("F1") + " shader=" + (r.sharedMaterial == null ? "-" : r.sharedMaterial.shader.name));
                    foreach (var r in FindObjectsByType<Projector>(FindObjectsInactive.Include, FindObjectsSortMode.None)) W("  CHAR   projector " + PathOf(r.transform) + " on=" + r.isActiveAndEnabled + " mat=" + (r.material == null ? "-" : r.material.name));
                    foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (r.name.ToLowerInvariant().Contains("shadow") || (r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("shadow"))) W("  CHAR   named shadow: " + PathOf(r.transform) + " mat=" + (r.sharedMaterial == null ? "-" : r.sharedMaterial.name) + " dist=" + Vector3.Distance(r.bounds.center, ch.transform.position).ToString("F1"));
                }
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.type == LightType.Directional)) W("  CHAR sun " + l.name + " shadows=" + l.shadows + " strength=" + l.shadowStrength + " bias=" + l.shadowBias + " normalBias=" + l.shadowNormalBias + " near=" + l.shadowNearPlane + " mask=" + l.cullingMask.ToString("X"));
                break;
            case "shadowfix": RealShadowSizes.Value = v == "on"; ApplyState(); break;
            case "unlockcam": Camera.onPreCull -= PanPre; Camera.onPostRender -= PanPost; break;
            case "lockcam": lockPos = Camera.main.transform.position; lockRot = Camera.main.transform.rotation; Camera.onPreCull += PanPre; Camera.onPostRender += PanPost; break;
            case "presets": foreach (var gm in FindObjectsByType<GraphicsMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).Take(1)) W("  top preset: " + JsonUtility.ToJson(gm.Profile[4])); break;
            case "testpreset":
                foreach (var gm in FindObjectsByType<GraphicsMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).Take(1))
                {
                    MenuSettings(gm) = GraphicsEditor.CurrentSettings; MenuSettings(gm).Preset = 4;
                    AccessTools.Method(typeof(GraphicsMenu), "SetUI_GraphicsText").Invoke(gm, null);
                    W("  after OVERKILL preset: FPS limit=" + MenuSettings(gm).FPS_Target + " GI=" + MenuSettings(gm).GI_Quality + " LOD=" + MenuSettings(gm).LOD_Bias);
                }
                break;
            case "state":
                W("  STATE shadows=" + QualitySettings.shadows + " shadowRes=" + QualitySettings.shadowResolution + " lod=" + QualitySettings.lodBias + " mip=" + QualitySettings.globalTextureMipmapLimit + " aniso=" + QualitySettings.anisotropicFiltering + " stream=" + QualitySettings.streamingMipmapsActive + "/" + QualitySettings.streamingMipmapsMemoryBudget.ToString("F0") + "MB texMem=" + (Texture.currentTextureMemory / 1048576) + "MB wanted=" + (Texture.desiredTextureMemory / 1048576) + "MB streamingTex=" + Texture.streamingTextureCount + " fixedTex=" + Texture.nonStreamingTextureCount + " res=" + Screen.width + "x" + Screen.height + " | " + string.Join("; ", FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.shadows != LightShadows.None).Select(l => l.name + " type=" + l.shadows + " res=" + l.shadowResolution + " custom=" + l.shadowCustomResolution)) + " | " + string.Join("; ", FindObjectsByType<PostProcessLayer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(l => "AA=" + l.antialiasingMode + " volumeLayer=" + l.volumeLayer.value.ToString("X"))));
                break;
            case "panrate": panRate = float.Parse(v); break;
            case "aoq": aoQuality = (AmbientOcclusionQuality)int.Parse(v); ApplyState(); break;
            case "testshadow":
                foreach (var gm in FindObjectsByType<GraphicsMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).Take(1))
                {
                    MenuSettings(gm) = GraphicsEditor.CurrentSettings; string r = "";
                    foreach (var dir in new[] { -1, 1 }) { int b = dir == -1 ? 1 : 0; MenuSettings(gm).Shadowquality = (ShadowQuality)b; StepShadows(gm, b, dir); r += (dir == -1 ? "left from BAD -> " : "right from OFF -> ") + MenuSettings(gm).Shadowquality + " (engine " + QualitySettings.shadows + "); "; }
                    W("  SHADOWMENU " + r);
                }
                break;
            case "ssr": // ssr <0 half,1 full,2 double> <steps>   (test only, until the next settings change)
                foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                { ScreenSpaceReflections q; if (ge.Volume.profile.TryGetSettings(out q)) { q.resolution.value = (ScreenSpaceReflectionResolution)int.Parse(v.Split(' ')[0]); q.maximumIterationCount.value = int.Parse(v.Split(' ')[1]); } }
                break;
            case "part": // part gi|ssr|ao on|off   (test only)
                (v.StartsWith("gi") ? FastOverkill : v.StartsWith("ssr") ? FastReflections : FixAO).Value = v.EndsWith("on"); ApplyState(); break;
            case "inside": { var me = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.Inp != null && q.Inp.Player); var lamp = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.enabled && q.type == LightType.Point && q.transform.parent != null && q.transform.parent.name.StartsWith("Ceeling_Lamp")); me.rigid.position = lamp.transform.position + new Vector3(0.9f, -0.8f, 0.6f); me.rigid.linearVelocity = Vector3.zero; break; }
            case "upscale": UpscalerKind.Value = int.Parse(v.Split(' ')[0]); UpscalerMode.Value = int.Parse(v.Split(' ')[1]); break;
            case "lightspeed": testLightSpeed = float.Parse(v); ApplyState(); break;
            case "motionsign": signMX = float.Parse(v.Split(' ')[0]); signMY = float.Parse(v.Split(' ')[1]); resetFrames = 2; break;
            case "light": for (int k = 0; k < 3 && lightMode != int.Parse(v); k++) SwapLight(); break;
            case "timescale": Time.timeScale = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); break;
            case "fx":
                foreach (var pv in FindObjectsByType<PostProcessVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    foreach (var x in pv.profile.settings)
                        W("  FX " + pv.name + " " + x.GetType().Name + " on=" + (x.active && x.enabled.value) + " " + string.Join(" ", x.GetType().GetFields().Where(q => typeof(ParameterOverride).IsAssignableFrom(q.FieldType)).Select(q => q.Name + "=" + q.FieldType.GetField("value").GetValue(q.GetValue(x)))));
                foreach (var ge in FindObjectsByType<GraphicsEditor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    for (int i = 0; i < ge.GI_Presets.Length; i++) W("  GI preset " + i + " " + JsonUtility.ToJson(ge.GI_Presets[i]));
                foreach (var ac in FindObjectsByType<Aura2API.AuraCamera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) W("  AURA " + JsonUtility.ToJson(ac.frustumSettings) + " " + (ac.frustumSettings.QualitySettings == null ? "" : JsonUtility.ToJson(ac.frustumSettings.QualitySettings)));
                break;
            case "dump": Dump(SceneManager.GetActiveScene().name); break;
            case "quit": Application.Quit(); break;
        }
    }
#endif

    // Times every Update-type method in the game's own code.
    class P { public long ticks; public int calls; }
    static readonly Dictionary<string, P> prof = new Dictionary<string, P>();
    static readonly Dictionary<MethodBase, P> profBy = new Dictionary<MethodBase, P>();
    void InstallProfiler(Harmony h)
    {
        var names = new HashSet<string> { "Update", "LateUpdate", "FixedUpdate", "OnGUI", "OnPreCull", "OnPreRender", "OnPostRender", "OnRenderImage", "OnWillRenderObject" };
        int ok = 0;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Where(a => new[] { "Assembly-CSharp", "Assembly-CSharp-firstpass", "RadiantGI", "Aura2_Core", "LeTai.TranslucentImage", "Unity.Postprocessing.Runtime", "Boxophobic.AtmosphericHeightFog.Runtime" }.Contains(a.GetName().Name)))
        {
            Type[] ts; try { ts = a.GetTypes(); } catch (ReflectionTypeLoadException e) { ts = e.Types.Where(t => t != null).ToArray(); }
            foreach (var t in ts.Where(t => typeof(MonoBehaviour).IsAssignableFrom(t) && !t.IsGenericTypeDefinition))
                foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(m => names.Contains(m.Name) && !m.IsAbstract))
                    try { var p = new P(); prof[t.FullName + "." + m.Name] = p; profBy[m] = p; h.Patch(m, new HarmonyMethod(typeof(Clock1), nameof(Clock1.ProfPre)) { priority = 10000 }, new HarmonyMethod(typeof(Clock1), nameof(Clock1.ProfPost)) { priority = -10000 }); ok++; } catch { }
        }
        W("profiling " + ok + " methods");
    }
    // In a class of its own: Harmony shares what a prefix hands on between all patches of one class, and would mix it up with the mod's own.
    static class Clock1
    {
        internal static void ProfPre(out long __state) { __state = Stopwatch.GetTimestamp(); }
        internal static void ProfPost(long __state, MethodBase __originalMethod) { P p; if (profBy.TryGetValue(__originalMethod, out p)) { p.ticks += Stopwatch.GetTimestamp() - __state; p.calls++; } }
    }

    // ---------------------------------------------------------------- one-off look at what is in a scene
    IEnumerator DumpLater(string scene)
    {
        yield return new WaitForSecondsRealtime(4f);
        try { Dump(scene); } catch (Exception e) { W("dump failed " + e); }
    }
    static string PathOf(Transform t) { return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name; }
    void Dump(string scene)
    {
        W("==== DUMP " + scene + " settings=" + JsonUtility.ToJson(GraphicsEditor.CurrentSettings));
        W("quality level=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " shadowDist=" + QualitySettings.shadowDistance + " cascades=" + QualitySettings.shadowCascades + " pixelLights=" + QualitySettings.pixelLightCount + " lod=" + QualitySettings.lodBias + " msaa=" + QualitySettings.antiAliasing + " softParticles=" + QualitySettings.softParticles + " rtProbes=" + QualitySettings.realtimeReflectionProbes + " fixedDt=" + Time.fixedDeltaTime + " maxDt=" + Time.maximumDeltaTime);
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            W(" CAM " + (c.isActiveAndEnabled ? "on " : "off") + " " + PathOf(c.transform) + " path=" + c.actualRenderingPath + " depthTex=" + c.depthTextureMode + " far=" + c.farClipPlane + " clear=" + c.clearFlags + " mask=" + c.cullingMask.ToString("X") + " hdr=" + c.allowHDR + " msaa=" + c.allowMSAA + " occl=" + c.useOcclusionCulling + " target=" + (c.targetTexture == null ? "screen" : c.targetTexture.width + "x" + c.targetTexture.height) + " comps=" + string.Join(",", c.GetComponents<MonoBehaviour>().Where(b => b != null).Select(b => b.GetType().Name + (b.enabled ? "" : "(off)"))));
        foreach (var v in FindObjectsByType<PostProcessVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            W(" PPVOL " + PathOf(v.transform) + " global=" + v.isGlobal + " w=" + v.weight + " prio=" + v.priority + " fx=" + string.Join(",", v.profile.settings.Where(x => x.active && x.enabled.value).Select(x => x.GetType().Name)));
        var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        W(" LIGHTS " + string.Join("; ", lights.GroupBy(l => l.type + " shadows=" + l.shadows + " mode=" + l.renderMode + " bake=" + l.bakingOutput.lightmapBakeType).Select(g => g.Count() + "x " + g.Key)));
        foreach (var p in FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(p => p.mode == UnityEngine.Rendering.ReflectionProbeMode.Realtime))
            W(" RTPROBE " + PathOf(p.transform) + " refresh=" + p.refreshMode + " slicing=" + p.timeSlicingMode + " res=" + p.resolution);
        var r = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        W(" RENDERERS total=" + r.Length + " visible=" + r.Count(x => x.isVisible) + " static=" + r.Count(x => x.isPartOfStaticBatch) + " castShadow=" + r.Count(x => x.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) + " skinned=" + r.Count(x => x is SkinnedMeshRenderer) + " particles=" + r.Count(x => x is ParticleSystemRenderer) + " LODGroups=" + FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length);
        W(" INSTANCING mats=" + r.SelectMany(x => x.sharedMaterials).Where(m => m != null).Distinct().Count() + " withInstancing=" + r.SelectMany(x => x.sharedMaterials).Where(m => m != null).Distinct().Count(m => m.enableInstancing));
        W(" SCRIPTS " + string.Join(", ", FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled).GroupBy(b => b.GetType().Name).OrderByDescending(g => g.Count()).Take(45).Select(g => g.Key + "x" + g.Count())));
    }
}
