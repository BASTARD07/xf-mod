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

// Upscaling: the 3D world is drawn smaller and slightly shifted every frame, and DLSS, XeSS or FSR rebuilds a full size picture from several frames.
public partial class XFPerfFix
{
    internal static ConfigEntry<int> UpscalerKind, UpscalerMode, DlssPreset, CustomScale; internal static ConfigEntry<bool> FullReflections; internal static ConfigEntry<int> UpscaleSharpness; static bool testRawPicture;
    static readonly float[] modeScale = { 1f, 2f / 3f, 0.58f, 0.5f, 1f / 3f };
    static float ModeScale() { return UpscalerMode.Value == 5 ? Exact(CustomScale.Value) : modeScale[UpscalerMode.Value]; }
    // The DLSS mode closest to a size, for the player's own percentage
    static int DlssMode() { if (UpscalerMode.Value < 5) return UpscalerMode.Value; float k = ModeScale(); return k > 0.99f ? 0 : k > 0.62f ? 1 : k > 0.54f ? 2 : k > 0.42f ? 3 : 4; }

    [StructLayout(LayoutKind.Sequential)]
    struct UpscaleFrame { public IntPtr color, depth, motion, output; public int renderW, renderH, outW, outH; public float jitterX, jitterY, motionX, motionY, frameMs; public int quality, preset, reset, finished; public float sharp; public int kind; public float nearZ, farZ, fov, spare; }
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibraryW(string path);
    [DllImport("xfupscale", CharSet = CharSet.Unicode, EntryPoint = "XF_Setup")] static extern void Setup11(string folder, string logs); [DllImport("xfupscale", EntryPoint = "XF_RunEvent")] static extern IntPtr RunEvent11(); [DllImport("xfupscale", EntryPoint = "XF_StopEvent")] static extern IntPtr StopEvent11(); [DllImport("xfupscale", EntryPoint = "XF_Again")] static extern void Again11(); [DllImport("xfupscale", CharSet = CharSet.Ansi, EntryPoint = "XF_Status")] static extern int Status11(StringBuilder text, int size);
    // The DirectX 12 helper has to lie in the game's own Plugins folder: only what Unity loads itself is given access to its queue.
    [DllImport("xfup12", CharSet = CharSet.Unicode, EntryPoint = "XF_Setup")] static extern int Setup12(string folder, string logs); [DllImport("xfup12", EntryPoint = "XF_RunEvent")] static extern IntPtr RunEvent12(); [DllImport("xfup12", EntryPoint = "XF_StopEvent")] static extern IntPtr StopEvent12(); [DllImport("xfup12", EntryPoint = "XF_Again")] static extern void Again12(); [DllImport("xfup12", CharSet = CharSet.Ansi, EntryPoint = "XF_Status")] static extern int Status12(StringBuilder text, int size);
    [DllImport("xfup12", CharSet = CharSet.Ansi, EntryPoint = "XF_Screen")] static extern void Screen12(StringBuilder text, int size); static string Screen12Text { get { if (!Dx12 || nativeState <= 0) return "-"; var b = new StringBuilder(400); Screen12(b, 400); return b.ToString(); } }
    static readonly bool Dx12 = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12; static int eventNo = 1; static string Up12File { get { return Path.Combine(Application.dataPath, "Plugins/x86_64/xfup12.dll"); } }
    static IntPtr XF_StopEvent() { return Dx12 ? StopEvent12() : StopEvent11(); } static void XF_Again() { if (Dx12) Again12(); else Again11(); } static int XF_Status(StringBuilder text, int size) { return Dx12 ? Status12(text, size) : Status11(text, size); }
    // 1 DLSS, 2 XeSS, 3 FSR. The one used last is remembered, so switching upscaling off and on, places and presets keep it.
    static ConfigEntry<int> UpFav; static bool XessNow { get { return UpscalerKind.Value == 2; } } static bool FsrNow { get { return UpscalerKind.Value == 3; } } static string UpName { get { return FsrNow ? "FSR" : XessNow ? "XeSS" : "DLSS"; } } static int kindUsed;
    static void UseKind(int k) { if (k > 0) UpFav.Value = k; UpscalerKind.Value = k; }

    static int nativeState;   // 0 not tried, 1 loaded, -1 missing
    static string upscaleFolder;
    static IntPtr runEvent, ring; static int ringAt, jitterAt, resetFrames; static Vector2 jitter;
    static RenderTexture upColor, upDepth, upMotion, upOut; static IntPtr pColor, pDepth, pMotion, pOut;
    static CommandBuffer grab; static Camera grabCam;
    static float signJX = -1, signJY = -1, signMX = -1, signMY = -1;   // direction conventions, settled by testing

    static bool LoadNative()
    {
        if (nativeState != 0) return nativeState > 0;
        nativeState = -1;
        try
        {
            upscaleFolder = Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location); string dll = Dx12 ? Up12File : Path.Combine(upscaleFolder, "xfupscale.dll");
            if (!File.Exists(dll)) { I.W("UPSCALER files missing"); return false; }
            if (!Dx12 && LoadLibraryW(dll) == IntPtr.Zero) { I.W("UPSCALER could not load, error " + Marshal.GetLastWin32Error()); return false; }
            string logs = Path.Combine(BepInEx.Paths.CachePath, "dlss"); Directory.CreateDirectory(logs);
            if (Dx12) { eventNo = Setup12(upscaleFolder, logs); if (eventNo < 0) { I.W("UPSCALER DirectX 12 not handed over: " + eventNo); return false; } runEvent = RunEvent12(); } else { Setup11(upscaleFolder, logs); runEvent = RunEvent11(); } ring = Marshal.AllocHGlobal(Marshal.SizeOf<UpscaleFrame>() * 8); nativeState = 1;
        }
        catch (Exception e) { I.Logger.LogError("Upscaler: " + e); }
        return nativeState > 0;
    }
    static string UpscalerStatus() { if (nativeState <= 0) return "not loaded"; var b = new StringBuilder(256); int s = XF_Status(b, 256); return s + " " + b; }
    static int askedFrame = -1, kindAt = -99; static bool failedNow, upAgain; static readonly StringBuilder askBuf = new StringBuilder(8);
    static int dlssState, dlssFailures; static float dlssRetry; static bool splitNow; static Camera upCam; static int grabFrame = -1;   // dlssState: 1 working, -1 this PC cannot, -2 went wrong
    // Which XeSS is at work, in Intel's own words. A driver version of 0.0.0 is the general one for every card, anything else the one that uses the special cores of an Arc chip.
    [DllImport("xfupscale", CharSet = CharSet.Ansi, EntryPoint = "XF_XessPath")] static extern void Path11(StringBuilder text, int size); [DllImport("xfup12", CharSet = CharSet.Ansi, EntryPoint = "XF_XessPath")] static extern void Path12(StringBuilder text, int size); static bool xessSaid; static string xessPath = "";
    static void TellXess() { xessSaid = true; try { var b = new StringBuilder(240); if (Dx12) Path12(b, 240); else Path11(b, 240); xessPath = b.ToString(); string from = "none of Intel's driver"; try { from = string.Join(", ", System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>().Where(q => q.ModuleName.StartsWith("igxess", StringComparison.OrdinalIgnoreCase) || q.ModuleName.StartsWith("XeFX", StringComparison.OrdinalIgnoreCase)).Select(q => q.ModuleName + " " + q.FileVersionInfo.FileVersion).DefaultIfEmpty(from).ToArray()); } catch (Exception e) { from = "not known, " + e.GetType().Name; } I.W("XESS runs " + from); I.W("XESS on " + SystemInfo.graphicsDeviceName + ", driver " + SystemInfo.graphicsDeviceVersion + ": " + xessPath); } catch (Exception e) { I.W("XESS path not known: " + e.GetType().Name); } }
    // AMD's file chooses by itself: FSR 4 on newer Radeon cards, FSR 3.1 on every other.
    [DllImport("xfup12", CharSet = CharSet.Ansi, EntryPoint = "XF_FsrPath")] static extern void Fsr12(StringBuilder text, int size); static bool fsrSaid; static string fsrVersion = "";
    static void TellFsr() { try { var b = new StringBuilder(400); Fsr12(b, 400); string s = b.ToString(); if (s == "") return; fsrSaid = true; var m = System.Text.RegularExpressions.Regex.Match(s, @"version \D*(\d+\.\d+)"); fsrVersion = m.Success ? m.Groups[1].Value : ""; I.W("FSR on " + SystemInfo.graphicsDeviceName + ": " + s); } catch (Exception e) { fsrSaid = true; I.W("FSR version not known: " + e.GetType().Name); } }
    static string FsrKind { get { return !FsrNow || fsrVersion == "" ? "" : " Your card runs FSR " + fsrVersion + (fsrVersion.StartsWith("4") ? "." : ", because FSR 4 needs a newer Radeon."); } }
    // The files of Intel, AMD and NVIDIA need a part of Windows that nearly every PC has, but not each one.
    static bool NoRuntime { get { try { return new[] { "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll" }.Any(q => !File.Exists(Path.Combine(Environment.SystemDirectory, q))); } catch { return false; } } }
    static bool UpscalerFailed()
    {
        if (UpscalerKind.Value == 0) failedNow = false; if (nativeState <= 0) return nativeState < 0;
        if (askedFrame != Time.frameCount)
        {
            askedFrame = Time.frameCount; if (UpscalerKind.Value > 0 && !HaveUpFile) { kindUsed = -1; failedNow = true; dlssState = -3; return true; } if (kindUsed != UpscalerKind.Value && UpscalerKind.Value > 0) { if (kindUsed != 0) XF_Again(); kindAt = Time.frameCount; kindUsed = UpscalerKind.Value; failedNow = false; dlssFailures = 0; dlssRetry = 0; dlssState = 0; return false; } dlssState = XF_Status(askBuf, 8); if (dlssState < 0 && Time.frameCount - kindAt < 8) dlssState = 0;   /* that may still be the word of the one before */ if (dlssState == -1) upCannot[Mathf.Clamp(UpscalerKind.Value, 1, 3)] = true; if (dlssState == 1) { if (worksSince <= 0) worksSince = Time.unscaledTime; else if (dlssFailures > 0 && Time.unscaledTime - worksSince > 60f) dlssFailures = 0; } else worksSince = 0; if (dlssState == 1 && XessNow && !xessSaid) TellXess(); if (dlssState == 1 && FsrNow && !fsrSaid) TellFsr(); if (dlssState == -1) failedNow = true; else if (failedNow) { if (dlssState != -2 && Time.unscaledTime > dlssRetry) failedNow = false; }
            else if (dlssState == -2) { failedNow = true; dlssFailures++; dlssRetry = dlssFailures > 3 ? float.MaxValue : Time.unscaledTime + 3f; I.W("UPSCALER problem " + dlssFailures + ": " + UpscalerStatus()); }   // tries again by itself a few times, then waits for the player
        }
        return failedNow;
    }
    static readonly bool[] upFile = new bool[4], upAsked = new bool[4]; static readonly bool[] upCannot = new bool[4]; static float worksSince; static bool UpPossible(int k) { return HaveFile(k) && !upCannot[k]; }   // cannot: the card or its driver said no
    static bool HaveUpFile { get { return HaveFile(Mathf.Clamp(UpscalerKind.Value, 1, 3)); } } static bool HaveFile(int k) { if (upscaleFolder == null) upscaleFolder = Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location); if (!upAsked[k]) { upAsked[k] = true; upFile[k] = k == 3 ? File.Exists(Path.Combine(upscaleFolder, "amd_fidelityfx_loader_dx12.dll")) && File.Exists(Path.Combine(upscaleFolder, "amd_fidelityfx_upscaler_dx12.dll")) : File.Exists(Path.Combine(upscaleFolder, k == 2 ? Dx12 ? "libxess.dll" : "libxess_dx11.dll" : "nvngx_dlss.dll")); } return upFile[k]; }
    static void UpscalerRetry() { dlssFailures = 0; if (dlssState != -1) dlssRetry = 0; }
    static string UpscalerProblem { get { return FsrNow && !Dx12 ? "FSR needs DirectX 12. You can change that at the top of this page." : dlssState == -1 && NoRuntime ? "A part of Windows is missing. Install \"Microsoft Visual C++ 2015-2022 Redistributable (x64)\" and restart the game." : FsrNow && dlssState == -1 ? "Not available: FSR didn't start on this graphics card or driver." : UpscalerKind.Value < 2 && SystemInfo.graphicsDeviceVendorID != 0x10DE ? "Not available: DLSS needs an NVIDIA RTX graphics card." : UpscalerKind.Value < 2 && dlssState == -3 ? "NVIDIA's file is missing. \"XF mod - ADD DLSS.txt\" in the game folder explains how to get it." : nativeState < 0 || dlssState == -3 ? "Not available: the " + UpName + " file is missing from the mod's folder." : dlssState == -1 ? XessNow && Dx12 ? "Not available: this graphics card or its driver is too old for XeSS." : XessNow ? "Not available: XeSS needs an Intel Arc graphics chip and a recent driver." : "Not available: DLSS needs an NVIDIA RTX graphics card and a recent driver." : dlssFailures > 3 ? UpName + " ran into a problem and is paused. Change an option here to try again." : UpName + " ran into a problem and is starting again."; } }
    static bool UpscalerOn { get { return On && UpscalerKind.Value > 0 && !comparingScale && (Dx12 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D11 && !FsrNow) && LoadNative() && !splitNow && !UpscalerFailed(); } }

    static void SetupUpscaler(ConfigFile cfg, Harmony h)
    {
        UpscalerKind = cfg.Bind("Upscaler", "Upscaler", 0, new ConfigDescription("0 off, 1 DLSS, 2 XeSS, 3 FSR (DirectX 12 only).", new AcceptableValueRange<int>(0, 3)));
        UpFav = cfg.Bind("Upscaler", "LastUsed", SystemInfo.graphicsDeviceVendorID == 0x10DE ? 1 : 2, new ConfigDescription("The upscaler used last: 1 DLSS, 2 XeSS, 3 FSR.", new AcceptableValueRange<int>(1, 3)));
        UpscalerMode = cfg.Bind("Upscaler", "Quality", 1, new ConfigDescription("0 DLAA (full size), 1 Quality, 2 Balanced, 3 Performance, 4 Ultra Performance, 5 custom.", new AcceptableValueRange<int>(0, 5)));
        CustomScale = cfg.Bind("Upscaler", "CustomPercent", 75, new ConfigDescription("Size of the picture before upscaling when Quality is 5 (custom).", new AcceptableValueRange<int>(34, 100)));
        UpscaleSharpness = cfg.Bind("Upscaler", "Sharpness", 40, new ConfigDescription("Sharpening after upscaling, in percent.", new AcceptableValueRange<int>(0, 100)));
        FullReflections = cfg.Bind("Upscaler", "FullSizeReflections", true, "Keeps reflections at the size they would have without upscaling.");
        DlssPreset = cfg.Bind("Upscaler", "DlssPreset", 0, new ConfigDescription("0 lets DLSS choose, 11 is K, 12 is L, 13 is M.", new AcceptableValueList<int>(0, 11, 12, 13)));
        I.Patch(h, typeof(PostProcessLayer), "OnPreCull", nameof(BeforePost), nameof(AfterPost));
        try { h.Patch(AccessTools.Method(typeof(PostProcessLayer).Assembly.GetType("UnityEngine.Rendering.PostProcessing.ScreenSpaceReflectionsRenderer"), "Render"), transpiler: new HarmonyMethod(typeof(XFPerfFix), nameof(ReflectionSize))); }
        catch (Exception e) { I.Logger.LogError("Reflections: " + e.Message); }
        Camera.onPreCull += ShowPreCull; SetupLookAround();
    }

    static void UpscalerRows()
    {
        Action change = () => { UpscalerRetry(); StartCost(); UpdateRenderScale(); };
        Application.focusChanged += on => { if (on) upAgain = true; };
        Func<string> problem = () => UpscalerKind.Value == 0 ? null : !Dx12 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ? "Needs DirectX 11 or 12." : FsrNow && !Dx12 ? UpscalerProblem : splitNow ? "Paused in split screen. Upscaling only works with a single view." : UpscalerFailed() ? UpscalerProblem : null;
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Upscaling", count = 4, at = () => UpscalerKind.Value, lowestName = "OFF", wholeNote = true, tag = "NEW", help = "Makes the game much faster. Renders at a lower resolution and scales it up to full size. Replaces Edge smoothing.",
            value = () => UpscalerKind.Value == 0 ? "OFF" : UpName.ToUpper() + (splitNow ? " (PAUSED)" : FsrNow && !Dx12 || UpscalerFailed() ? " (NOT AVAILABLE)" : ""), note = () => problem() ?? (UpscalerKind.Value > 0 ? "Drawn at " + WorldSize().x + " x " + WorldSize().y + ", shown at " + Screen.width + " x " + Screen.height + "." + FsrKind : Dx12 ? "DLSS is for NVIDIA RTX cards. XeSS and FSR (experimental) work on most recent cards." : "DLSS is for NVIDIA RTX cards, XeSS for Intel Arc. FSR needs DirectX 12."),
            change = d => { UseKind(Mathf.Clamp(UpscalerKind.Value + d, 0, 3)); change(); }, list = () => new[] { "OFF", "DLSS", "XESS", "FSR" }, now = () => UpscalerKind.Value, pick = k => { UseKind(k); change(); }, reset = () => { UpscalerKind.Value = 0; change(); },
            lowest = () => { if (UpscalerKind.Value == 0) return null; int was = UpscalerKind.Value; UpscalerKind.Value = 0; UpdateRenderScale(); return () => { UpscalerKind.Value = was; UpdateRenderScale(); }; } });
        string[] notes = { "Full resolution: the cleanest edges, but slower than off.", "Closest to full resolution.", "Between Quality and Performance.", "Faster, a little blurrier.", "Fastest. Best for 4K screens.", "Your own resolution, set below." };
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Upscaling quality", wholeNote = true, tag = "NEW", help = "The resolution before upscaling. Lower is faster, higher is sharper.", value = () => ModeName(UpscalerMode.Value).ToUpper() + (UpscalerMode.Value == 0 ? "" : " (" + Mathf.RoundToInt(ModeScale() * 100) + "%)"), note = () => UpscalerKind.Value == 0 ? "Turn Upscaling on first." : notes[UpscalerMode.Value],
            change = d => { UpscalerMode.Value = Mathf.Clamp(UpscalerMode.Value + d, 0, 5); change(); }, reset = () => { UpscalerMode.Value = 1; change(); } });
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Custom size", wholeNote = true, tag = "NEW", help = "Your own resolution before upscaling. Sets Upscaling quality to CUSTOM.", value = () => CustomScale.Value + "%",
            note = () => { int k = CustomScale.Value; return Mathf.RoundToInt(Screen.width * k / 200f) * 2 + " x " + Mathf.RoundToInt(Screen.height * k / 200f) * 2 + (UpscalerMode.Value == 5 ? "" : ". Not used right now."); },
            change = d => { if (UpscalerMode.Value != 5) { CustomScale.Value = Mathf.Clamp(Mathf.RoundToInt(ModeScale() * 100), 34, 100); UpscalerMode.Value = 5; } CustomScale.Value = Mathf.Clamp(CustomScale.Value + d, 34, 100); change(); }, reset = () => { CustomScale.Value = 75; change(); } });
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Full-size reflections", count = 2, at = () => FullReflections.Value ? 1 : 0, lowestName = "OFF", tag = "NEW", help = "Keeps reflections sharp while upscaling. Costs some speed.", value = () => FullReflections.Value ? "ON" : "OFF",
            change = d => { StartCost(); FullReflections.Value = d > 0; }, press = () => { StartCost(); FullReflections.Value = !FullReflections.Value; }, reset = () => { StartCost(); FullReflections.Value = true; },
            lowest = () => { if (!FullReflections.Value) return null; FullReflections.Value = false; return () => FullReflections.Value = true; } });
        rows.Add(new Row { page = 0, section = "SCREEN", label = "Sharpness", tag = "NEW", help = "Sharpens the picture after upscaling. Too much makes edges look harsh.", value = () => UpscaleSharpness.Value + "%", change = d => UpscaleSharpness.Value = Mathf.Clamp(UpscaleSharpness.Value + d * 5, 0, 100), reset = () => UpscaleSharpness.Value = 40, lowestName = "0%",
            lowest = () => { int k = UpscaleSharpness.Value; if (k == 0) return null; UpscaleSharpness.Value = 0; return () => UpscaleSharpness.Value = k; } });
        int[] models = { 0, 11, 12, 13 }; string[] mn = { "AUTOMATIC", "K (DLSS 4)", "L (DLSS 4.5)", "M (DLSS 4.5)" };
        rows.Add(new Row { page = 0, section = "SCREEN", label = "DLSS model", tag = "NEW", hide = () => UpscalerKind.Value > 1 || SystemInfo.graphicsDeviceVendorID != 0x10DE, help = "The NVIDIA model used for upscaling. AUTOMATIC picks the recommended one. L and M are slower on RTX 20 and 30 cards.", value = () => mn[Array.IndexOf(models, DlssPreset.Value)],
            change = d => { DlssPreset.Value = models[Mathf.Clamp(Array.IndexOf(models, DlssPreset.Value) + d, 0, 3)]; change(); }, reset = () => { DlssPreset.Value = 0; change(); } });
        foreach (var r in rows.Skip(rows.Count - 6)) r.origin = "Added by this mod.";
        rows[rows.Count - 6].defaultName = () => "OFF"; rows[rows.Count - 5].defaultName = () => "QUALITY"; rows[rows.Count - 4].defaultName = () => "75%"; rows[rows.Count - 3].defaultName = () => "ON"; rows[rows.Count - 2].defaultName = () => "40%"; rows[rows.Count - 1].defaultName = () => "AUTOMATIC";
    }

    // Reflections pick a power of two from the picture height, so a slightly smaller picture can halve them in both directions.
    // While upscaling, choose from the final size instead.
    static int ReflectionBase(int smaller) { int n = Mathf.ClosestPowerOfTwo(world != null && FullReflections.Value && UpscalerOn ? Mathf.Min(Screen.width, Screen.height) : smaller); return world == null ? n : Mathf.Min(n, 2048); }   // twice this on OVERKILL, which is enough for 4K: more would only fill the memory
    static System.Collections.Generic.IEnumerable<CodeInstruction> ReflectionSize(System.Collections.Generic.IEnumerable<CodeInstruction> code)
    {
        var from = AccessTools.Method(typeof(Mathf), "ClosestPowerOfTwo"); var to = AccessTools.Method(typeof(XFPerfFix), nameof(ReflectionBase)); int hits = 0;
        foreach (var i in code) { if (i.Calls(from)) { i.operand = to; hits++; } yield return i; }
        I.W("reflection size hook: " + hits);
    }

    static float Halton(int i, int b) { float f = 1, r = 0; while (i > 0) { f /= b; r += f * (i % b); i /= b; } return r; }

    // The game's own edge smoothing must be off while DLSS runs: DLSS replaces it.
    static void BeforePost(PostProcessLayer __instance, out PostProcessLayer.Antialiasing __state)
    {
        __state = __instance.antialiasingMode;
        if (world != null && UpscalerOn) __instance.antialiasingMode = PostProcessLayer.Antialiasing.None;
    }
    static void AfterPost(PostProcessLayer __instance, PostProcessLayer.Antialiasing __state)
    {
        __instance.antialiasingMode = __state;
        var c = __instance.GetComponent<Camera>();
        if (world == null || !UpscalerOn || c.targetTexture != world || c != upCam) return; grabFrame = Time.frameCount;
        int phases = Mathf.Clamp(Mathf.CeilToInt(8f * Mathf.Pow((float)Screen.width / world.width, 2)), 8, 72);
        jitterAt = (jitterAt + 1) % phases; jitter = new Vector2(Halton(jitterAt + 1, 2) - 0.5f, Halton(jitterAt + 1, 3) - 0.5f);
        c.ResetProjectionMatrix();   // the game only does this for its own TAA; without it the shifts add up and the picture drifts
        var p = c.projectionMatrix; c.nonJitteredProjectionMatrix = p;
        p.m02 += jitter.x * 2f / world.width; p.m12 += jitter.y * 2f / world.height;
        c.projectionMatrix = p; c.useJitteredProjectionMatrixForTransparentRendering = true;
        var depthNow = c.depthTextureMode; c.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        if (grabCam != c) { AttachGrab(c); depthWas = depthNow; }
    }
    static void AttachGrab(Camera c)
    {
        DetachGrab(); if (upDepth == null) return;
        grab = new CommandBuffer { name = "XF depth and motion" }; grab.Blit(BuiltinRenderTextureType.ResolvedDepth, upDepth); grab.Blit(BuiltinRenderTextureType.MotionVectors, upMotion);
        c.AddCommandBuffer(CameraEvent.AfterForwardAlpha, grab); grabCam = c; resetFrames = 2;
    }
    static DepthTextureMode depthWas = DepthTextureMode.MotionVectors;
    static void DetachGrab() { if (grab != null) { if (grabCam != null) { grabCam.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, grab); grabCam.ResetProjectionMatrix(); grabCam.useJitteredProjectionMatrixForTransparentRendering = false; if ((depthWas & DepthTextureMode.MotionVectors) == 0) grabCam.depthTextureMode &= ~DepthTextureMode.MotionVectors; } grab.Release(); grab = null; } grabCam = null; }

    static RenderTexture Make(string n, int w, int h, RenderTextureFormat f, bool write) { var t = new RenderTexture(w, h, 0, f, RenderTextureReadWrite.Linear) { name = n, enableRandomWrite = write, useMipMap = false, filterMode = write ? FilterMode.Bilinear : FilterMode.Point }; t.Create(); return t; }
    // The graphics card may still be using the old pictures when they are given up. A moment later it is done, and their memory comes back.
    static bool tidying; static IEnumerator TidyUp() { tidying = true; yield return new WaitForSecondsRealtime(1f); tidying = false; if (upOut == null && nativeState > 0) { var cb = new CommandBuffer(); cb.IssuePluginEventAndData(XF_StopEvent(), eventNo + 1, IntPtr.Zero); Graphics.ExecuteCommandBuffer(cb); cb.Release(); } }
    static void UpscalerTextures()
    {
        if (!UpscalerOn || world == null) { if (upOut != null) FreeUpscaler(); return; }
        if (upOut != null && upColor.width == world.width && upColor.height == world.height && upOut.width == Screen.width && upOut.height == Screen.height && upColor.IsCreated() && upDepth.IsCreated() && upMotion.IsCreated() && upOut.IsCreated())
        {   // after another window, sleep or a restarted graphics card the pictures may be new ones behind the same names. Asking costs time, so only then
            if (upAgain) { upAgain = false; pColor = upColor.GetNativeTexturePtr(); pDepth = upDepth.GetNativeTexturePtr(); pMotion = upMotion.GetNativeTexturePtr(); pOut = upOut.GetNativeTexturePtr(); resetFrames = 2; }
            return;
        }
        upAgain = false; FreeUpscaler(); if (Screen.width < 64 || Screen.height < 64) return;   // a minimised window
        upColor = Make("XF up color", world.width, world.height, RenderTextureFormat.ARGBHalf, false); upDepth = Make("XF up depth", world.width, world.height, RenderTextureFormat.RFloat, false);
        upMotion = Make("XF up motion", world.width, world.height, RenderTextureFormat.RGHalf, false); upOut = Make("XF up out", Screen.width, Screen.height, RenderTextureFormat.ARGBHalf, true);
        if (!upColor.IsCreated() || !upDepth.IsCreated() || !upMotion.IsCreated() || !upOut.IsCreated()) { FreeUpscaler(); UpscalerKind.Value = 0; W0("upscaling: its pictures could not be made"); Toast("CAREFUL", "Upscaling didn't work on your graphics card, so it's off."); return; }
        pColor = upColor.GetNativeTexturePtr(); pDepth = upDepth.GetNativeTexturePtr(); pMotion = upMotion.GetNativeTexturePtr(); pOut = upOut.GetNativeTexturePtr(); resetFrames = 2;
    }
    static void FreeUpscaler()
    {
        DetachGrab();
        if (nativeState > 0) { var cb = new CommandBuffer(); cb.IssuePluginEventAndData(XF_StopEvent(), Dx12 ? eventNo + 1 : 0, IntPtr.Zero); Graphics.ExecuteCommandBuffer(cb); cb.Release(); if (Dx12 && !tidying && I.isActiveAndEnabled) I.StartCoroutine(TidyUp()); }
        foreach (var t in new[] { upColor, upDepth, upMotion, upOut }) if (t != null) { t.Release(); Destroy(t); }
        upColor = upDepth = upMotion = upOut = null;
    }
    // The last camera of the frame puts the finished world on the screen: through DLSS, or with a plain stretch.
    static void ShowPreCull(Camera c)
    {
        if (c != showCam || show == null || world == null) return;
        show.Clear();
        if (upOut == null || !UpscalerOn || grabCam == null || grabFrame != Time.frameCount) { resetFrames = 2; show.Blit(world, BuiltinRenderTextureType.CameraTarget); return; }   // no depth and motion of this very frame: a plain stretch
        var f = new UpscaleFrame
        {
            color = pColor, depth = pDepth, motion = pMotion, output = pOut, renderW = world.width, renderH = world.height, outW = testBreak ? 8 : upOut.width, outH = upOut.height,
            jitterX = signJX * jitter.x, jitterY = signJY * jitter.y, motionX = testNoMotion ? 0f : signMX * world.width, motionY = testNoMotion ? 0f : signMY * world.height, frameMs = Time.unscaledDeltaTime * 1000f, quality = DlssMode(), preset = DlssPreset.Value, reset = resetFrames > 0 ? 1 : 0, finished = testRawPicture ? 0 : 1, sharp = UpscaleSharpness.Value / 100f, kind = FsrNow ? 2 : XessNow ? 1 : 0, nearZ = grabCam.nearClipPlane, farZ = grabCam.farClipPlane, fov = grabCam.fieldOfView * Mathf.Deg2Rad
        };
        if (resetFrames > 0) resetFrames--;
        ringAt = (ringAt + 1) % 8; var at = IntPtr.Add(ring, ringAt * Marshal.SizeOf<UpscaleFrame>()); Marshal.StructureToPtr(f, at, false);
        show.Blit(world, upColor); if (dlssState != 1) show.Blit(world, upOut);   // until DLSS is known to work, there is a normal picture underneath
        show.IssuePluginEventAndData(runEvent, eventNo, at); FgTagFrame(show, f); show.Blit(upOut, BuiltinRenderTextureType.CameraTarget);
    }

    // Smaller pictures would also pick blurrier textures. Ask for the sharpness of the final size instead; menus are left alone.
    static readonly System.Collections.Generic.Dictionary<Texture, float> biased = new System.Collections.Generic.Dictionary<Texture, float>(); static float biasNow, nextBias;
    static void UpdateTextureSharpness()
    {
        float want = UpscalerOn && upOut != null && world != null && !testNoBias ? Mathf.Log((float)world.width / Screen.width, 2f) - (DlssMode() == 0 ? 0f : 0.5f) : 0f;
        if (Mathf.Approximately(want, biasNow) && (want == 0f || Time.unscaledTime < nextBias)) return;
        nextBias = Time.unscaledTime + (Time.timeSinceLevelLoad < 20f ? 5f : 30f); bool changed = !Mathf.Approximately(want, biasNow); biasNow = want;
        foreach (var t in biased.Keys.ToList()) if (t == null) biased.Remove(t); else if (changed) t.mipMapBias = biased[t] + want;
        if (want == 0f) { biased.Clear(); return; }
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.mipmapCount > 1 && !biased.ContainsKey(t)) { biased[t] = t.mipMapBias; t.mipMapBias += want; }
    }

    // ---------------------------------------------------------------- skip the intro
    internal static ConfigEntry<bool> SkipIntro;
    static void AfterIntroStart(IntroMenu __instance) { if (SkipIntro.Value) I.StartCoroutine(I.LeaveIntro(__instance.NextScene)); }
    IEnumerator LeaveIntro(string next) { yield return null; yield return null; W("intro skipped, going to " + next); SceneController.LoadStageLoading(next); }

    // Two players, a DLSS that fails, sizes no card can make, and a fault in the menu code: the picture must survive all of them.
    static bool testBreak, testFault;
}
