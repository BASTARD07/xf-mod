using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;

// Frame generation: extra pictures between the real ones, made by NVIDIA's DLSS on its own cards and by Intel's XeSS on all others. DirectX 12 only, and together with upscaling, which already prepares depth and movement for every picture.
public partial class XFPerfFix
{
    [DllImport("xfframes")] static extern int XF_FramesState(out int most, out int code, out int result, out uint shown, out uint real); [DllImport("xfframes")] static extern int XF_FramesSwitch(int on, int extra); [DllImport("xfframes")] static extern void XF_FramesSleep(uint id); [DllImport("xfframes")] static extern void XF_FramesSimEnd(uint id); [DllImport("xfframes")] static extern IntPtr XF_FramesBegin(); [DllImport("xfframes")] static extern IntPtr XF_FramesTag();

    [StructLayout(LayoutKind.Sequential)] struct FrameTag { public IntPtr depth, motion; public int w, h; public Matrix4x4 view, proj; public float jx, jy, mx, my, ms; public int reset; public uint id; public int pad; public float nearZ, farZ, fov, aspect; }
    [DllImport("xfframes")] static extern int XF_FramesDisplay(int on); [DllImport("xfup12")] static extern void XF_WantBare(int on); [DllImport("xfframes")] static extern int XF_FramesFits(int w, int h); [DllImport("xfframes")] static extern int XF_FramesMaker(); static int fgMaker; static string FgBy { get { return fgMaker == 1 ? "DLSS" : "XeSS"; } } static ConfigEntry<int> FgWho; static ConfigEntry<bool> FgDisplay; static int fgDisplayNow = -1, fgFaults, fgFault; static bool fgNoDisplay; static float fgNextLook; static ConfigEntry<int> FrameGen; static int fgState = -9, fgMost, fgCode, fgResult, fgWas; static uint fgShown, fgReal, fgId; static IntPtr fgBegin, fgTag, fgRing; static int fgAt; static bool fgOn; static int fgTagFrame = -9; static readonly string[] fgNames = { "OFF", "2X", "3X", "4X" };
    static bool FgReady { get { if (fgState == -9) { fgState = 0; if (Dx12 && GetModuleHandleW("xfframes") != IntPtr.Zero) { fgState = XF_FramesState(out fgMost, out fgCode, out fgResult, out fgShown, out fgReal); if (fgState == 1) { try { fgMaker = XF_FramesMaker(); } catch { fgMaker = 2; } fgBegin = XF_FramesBegin(); fgTag = XF_FramesTag(); fgRing = Marshal.AllocHGlobal(Marshal.SizeOf<FrameTag>() * 8); } I.W("FRAMES by " + (fgState == 1 ? FgBy : "nobody") + ", state " + fgState + " most=" + fgMost + " code=" + fgCode); } } return fgState == 1; } }

    static void SetupFrameGen(ConfigFile cfg)
    {
        FgWho = cfg.Bind("Upscaler", "FrameGenerationMaker", 0, new ConfigDescription("Who makes the extra pictures: 0 by the graphics card, 1 only NVIDIA, 2 only Intel. Needs a restart.", new AcceptableValueRange<int>(0, 2))); FgDisplay = cfg.Bind("Upscaler", "FrameGenerationKeepsDisplay", true, "Lays the game's display over the extra pictures unchanged, so numbers stay sharp."); FrameGen = cfg.Bind("Upscaler", "FrameGeneration", 0, new ConfigDescription("Extra pictures between the real ones: 0 off, 1 doubles, 2 triples, 3 quadruples. DirectX 12 only.", new AcceptableValueRange<int>(0, 3))); int at = rows.FindIndex(q => q.label == "Sharpness");
        rows.Insert(at < 0 ? rows.Count : at, new Row { page = 0, section = "SCREEN", label = "Frame generation", count = 4, wholeNote = true, tag = Trial, origin = "Added by this mod.", defaultName = () => "OFF", lowestName = "OFF", at = () => FrameGen.Value, help = "Adds extra frames for a smoother picture. The controls do not react any faster. Works best from 60 FPS.", value = () => fgNames[FrameGen.Value], note = FgNote, change = d => FrameGen.Value = Mathf.Clamp(FrameGen.Value + d, 0, 3), list = () => fgNames, now = () => FrameGen.Value, pick = k => FrameGen.Value = k, reset = () => FrameGen.Value = 0 });
    }
    static string FgNote() { if (FrameGen.Value == 0) return "Off, as in the original. Needs DirectX 12 and Upscaling."; if (!Dx12) return "Needs DirectX 12: change DirectX version above."; if (!FgReady) return fgState == 0 ? "Starts after the game is restarted." : "Not available: this graphics card or its driver cannot do it (" + fgCode + ")."; if (UpscalerKind.Value == 0) return "Turn Upscaling on first."; if (FrameGen.Value > fgMost) return "This graphics card can do " + fgNames[Mathf.Clamp(fgMost, 1, 3)] + ", so that is used."; if (fgFault < 0) return "Stopped: " + FgBy + " reports a fault (" + fgFault + "). Change this setting to try again."; return fgOn ? "Working, made by " + FgBy + "." : "Pauses in menus and while loading."; }

    // The very start of a frame, before any button is read: Intel's part decides how long to wait, so pictures do not queue up.
    static void FgFrameStart() { if (!FgReady) return; fgId++; XF_FramesSleep(fgId); GL.IssuePluginEvent(fgBegin, (int)fgId); }
    static float fgAgain; static int fgTries;
    static void FgFrameEnd()
    {
        if (fgState != 1) return; XF_FramesSimEnd(fgId); FgWatch(); int want = FrameGen.Value > 0 && fgFault >= 0 && UpscalerOn && !menuOpen && Time.timeScale > 0 && Time.timeSinceLevelLoad > 1f && Time.frameCount - fgTagFrame < 3 ? Mathf.Min(FrameGen.Value, Mathf.Max(1, fgMost)) : 0; int lay = FrameGen.Value > 0 && FgDisplay.Value && !fgNoDisplay && XF_FramesFits(Screen.width, Screen.height) == 1 ? 1 : 0; if (fgDisplayNow != lay) { fgDisplayNow = lay; try { XF_WantBare(fgDisplayNow); } catch (Exception e) { I.Logger.LogWarning("Frames: " + e.Message); } XF_FramesDisplay(fgDisplayNow); } if (want == fgWas || Time.unscaledTime < fgAgain) return; int r = XF_FramesSwitch(want > 0 ? 1 : 0, Mathf.Max(1, want)); if (r < 0 && want == 0) { fgAgain = Time.unscaledTime + (fgTries < 20 ? 0.25f : 3f); if (fgTries++ < 20) I.W("FRAMES could not be paused, trying again: " + r); return; } if (r < 0 && want > 0) { fgAgain = Time.unscaledTime + 1f; if (++fgTries >= 5) { fgTries = 0; fgFault = r; } I.W("FRAMES could not be started: " + r); return; } fgTries = 0; fgWas = want; fgOn = want > 0 && r >= 0; I.W("FRAMES " + (want > 0 ? fgNames[want] : "paused") + " answer=" + r);
    }
    // Intel's part says after every picture whether it worked. If it keeps failing: first without the separate display, and if that does not help either, it stops and the menu says so.
    static int fgChosen = -1;
    static void FgWatch()
    {
        if (fgChosen != FrameGen.Value) { fgChosen = FrameGen.Value; fgFault = fgFaults = 0; fgNoDisplay = false; } if (!fgOn) { fgFaults = 0; return; } if (Time.unscaledTime < fgNextLook) return; fgNextLook = Time.unscaledTime + 0.5f; XF_FramesState(out fgMost, out fgCode, out fgResult, out fgShown, out fgReal); fgFaults = fgResult < 0 ? fgFaults + 1 : 0; if (fgFaults < 3) return; fgFaults = 0;
        I.W("FRAMES fault " + fgResult + ", display laid over=" + fgDisplayNow); if (fgDisplayNow == 1) fgNoDisplay = true; else fgFault = fgResult;
    }
    static void FgTagFrame(CommandBuffer b, UpscaleFrame f)
    {
        if (fgState != 1 || FrameGen.Value == 0 || upCam == null) return; fgTagFrame = Time.frameCount; var t = new FrameTag { depth = f.depth, motion = f.motion, w = f.renderW, h = f.renderH, view = upCam.worldToCameraMatrix, proj = GL.GetGPUProjectionMatrix(upCam.nonJitteredProjectionMatrix, false), jx = f.jitterX, jy = f.jitterY, mx = f.motionX * testMotion, my = f.motionY * testMotion, ms = f.frameMs, reset = f.reset, id = fgId, nearZ = upCam.nearClipPlane, farZ = upCam.farClipPlane, fov = upCam.fieldOfView * Mathf.Deg2Rad, aspect = upCam.aspect };
        fgAt = (fgAt + 1) % 8; var at = IntPtr.Add(fgRing, fgAt * Marshal.SizeOf<FrameTag>()); Marshal.StructureToPtr(t, at, false); b.IssuePluginEventAndData(fgTag, eventNo + 1, at);
    }

    [DllImport("xfframes")] static extern int XF_FramesOnly(int on); [DllImport("xfframes", CharSet = CharSet.Unicode)] static extern int XF_FramesSnap(string path); static float testMotion = 1;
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
