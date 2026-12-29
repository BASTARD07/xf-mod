using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using UnityEngine;

// On-screen performance display, from a plain frame rate to everything the system can tell us.
public partial class XFPerfFix
{
    internal static ConfigEntry<int> PerfLevel, PerfCorner; internal static ConfigEntry<bool> PerfGraph; internal static ConfigEntry<int> GraphSeconds; static int linesLevel;
    [StructLayout(LayoutKind.Sequential)] struct SystemStats { public float cpu, cpuGame, gpu, gpuTemp, gpuPower, vramUsed, vramTotal, vramGame, ramUsed, ramTotal, ramGame, ready; }
    [DllImport("xfstats")] static extern int XF_StatsStart(IntPtr anyTexture); [DllImport("xfstats")] static extern int XF_StatsStart12(uint vendor, uint device);
    [DllImport("xfstats")] static extern void XF_StatsStop();
    [DllImport("xfstats")] static extern void XF_StatsRead(out SystemStats s);
    static int statsState; static SystemStats sys;

    const int Keep = 15000;   /* 30 seconds, also at 500 FPS */ static readonly float[] took = new float[Keep], when = new float[Keep]; static int tookAt, tookN;
    static float nextSum, avgFps, low1, low01, best, worstMs, cpuMs, gpuMs; static readonly List<string[]> lines = new List<string[]>(); static readonly List<float> sortBuf = new List<float>(Keep);

    static void SetupPerf(ConfigFile cfg)
    {
        PerfLevel = cfg.Bind("Performance display", "Level", 0, new ConfigDescription("0 off, 1 FPS, 2 adds lows and highs, 3 adds the system.", new AcceptableValueRange<int>(0, 4)));
        PerfGraph = cfg.Bind("Performance display", "FrameTimeGraph", false, "Adds a live graph with one bar per frame, at any level.");
        GraphSeconds = cfg.Bind("Performance display", "GraphSeconds", 5, new ConfigDescription("How many seconds the graph covers.", new AcceptableValueList<int>(2, 5, 10, 20)));
        if (PerfLevel.Value == 4) { PerfLevel.Value = 3; PerfGraph.Value = true; }
        PerfCorner = cfg.Bind("Performance display", "Corner", 1, new ConfigDescription("0 top left, 1 top right, 2 bottom left, 3 bottom right.", new AcceptableValueRange<int>(0, 3)));
        string[] names = { "OFF", "FPS", "FPS + LOWS", "FULL", "FULL" };
        rows.Add(new Row { page = 2, section = "PERFORMANCE DISPLAY", label = "On-screen numbers", help = "Shows your FPS, or real and shown FPS with frame generation. FPS + LOWS adds the lowest frame rates. FULL adds hardware information.", value = () => names[PerfLevel.Value], change = d => { PerfLevel.Value = Mathf.Clamp(PerfLevel.Value + d, 0, 3); nextSum = 0; }, reset = () => PerfLevel.Value = 0 });
        I.Toggle("PERFORMANCE DISPLAY", "Frame time graph", PerfGraph, "Shows how smoothly the game runs. Yellow and red bars are stutter. Requires On-screen numbers to be on.");
        int[] secs = { 2, 5, 10, 20 };
        rows.Add(new Row { page = 2, section = "PERFORMANCE DISPLAY", label = "Graph length", help = "How much time the graph shows.", value = () => GraphSeconds.Value + " SECONDS", change = d => GraphSeconds.Value = secs[Mathf.Clamp(Array.IndexOf(secs, GraphSeconds.Value) + d, 0, 3)], reset = () => GraphSeconds.Value = 5 });
        rows.Add(new Row { page = 2, section = "PERFORMANCE DISPLAY", label = "Position", help = "The corner of the screen where it's shown.", value = () => corners[PerfCorner.Value], change = d => PerfCorner.Value = (PerfCorner.Value + d + 4) % 4, reset = () => PerfCorner.Value = 1 });
        rows.Add(new Row { page = 2, section = "PERFORMANCE DISPLAY", label = "Reset the numbers", help = "Clears the highs and lows and starts over.", value = () => "", press = () => tookN = 0 });
    }

    // Frame generation: how many pictures reached the screen for each one the game really drew, over the last second. Below 0: it is not running.
    static uint genShown, genReal; static float genAt = -9, genTimes = -1;
    static float Generated()
    {
        if (!Dx12 || FrameGen == null || fgState != 1 || !fgOn) { genAt = -9; return genTimes = -1; } uint s, r; int a, b, c; XF_FramesState(out a, out b, out c, out s, out r); float t = Time.unscaledTime;
        if (genAt < 0 || s < genShown || r < genReal) { genShown = s; genReal = r; genAt = t; return genTimes; } if (t - genAt < 0.9f || r == genReal) return genTimes; genTimes = Mathf.Max(1f, (float)(s - genShown) / (r - genReal)); genShown = s; genReal = r; genAt = t; return genTimes;
    }
    static void StopStats() { if (statsState == 1) { try { XF_StatsStop(); } catch { } statsState = 0; } }
    static bool menuFrames; static void AddFrame() { took[tookAt] = Time.unscaledDeltaTime * 1000f; when[tookAt] = Time.unscaledTime; tookAt = (tookAt + 1) % Keep; if (tookN < Keep) tookN++; }
    static void UpdatePerf()
    {
        WatchPanel();         int level = PerfLevel.Value;
        if (level == 0) { if (statsState == 1) { XF_StatsStop(); statsState = 0; } tookN = 0; return; }
        // Behind the menu the numbers from play are kept. When there are none yet, because it was only just switched on, measure the menu itself so there is something to look at, and drop that afterwards.
        if (menuOpen && tookN == 0) menuFrames = true; else if (!menuOpen && menuFrames) { menuFrames = false; tookN = 0; }
        if (menuOpen) { nextSum = Mathf.Min(nextSum, Time.unscaledTime + 0.5f); if (menuFrames) AddFrame(); }
        else if (Time.timeSinceLevelLoad < 2f) tookN = 0;   // loading a place is not part of the frame rate
        else if (Application.isFocused) AddFrame();
        if (level < 3 && statsState == 1) { XF_StatsStop(); statsState = 0; }
        if (level >= 3 && statsState == 0)
        {
            statsState = -1;
            try { string dll = Path.Combine(Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location), "xfstats.dll"); if (File.Exists(dll) && LoadLibraryW(dll) != IntPtr.Zero) { if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11) XF_StatsStart(Texture2D.whiteTexture.GetNativeTexturePtr()); else XF_StatsStart12((uint)SystemInfo.graphicsDeviceVendorID, (uint)SystemInfo.graphicsDeviceID); statsState = 1; } }
            catch (Exception e) { I.Logger.LogError("System readings: " + e.Message); }
        }
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, I.ft) > 0) { if (I.ft[0].gpuFrameTime < 2000) gpuMs = Mathf.Lerp(gpuMs, (float)I.ft[0].gpuFrameTime, 0.05f);   /* now and then a driver reports nonsense */ cpuMs = Mathf.Lerp(cpuMs, (float)Math.Max(I.ft[0].cpuMainThreadFrameTime - I.ft[0].cpuMainThreadPresentWaitTime, I.ft[0].cpuRenderThreadFrameTime), 0.05f); }
        if (Time.unscaledTime < nextSum) return; nextSum = Time.unscaledTime + 0.5f;
        // the frame rate covers the last second; lows and highs the last 30 seconds
        sortBuf.Clear(); float sec = 0; int secN = 0, n = 0;
        for (int k = 1; k <= tookN; k++) { int i = (tookAt - k + Keep) % Keep; float age = Time.unscaledTime - when[i]; if (age > 30f && !menuOpen) break; sortBuf.Add(took[i]); n++; if (sec < 1000f) { sec += took[i]; secN++; } }
        if (n == 0) return; sortBuf.Sort(); avgFps = secN * 1000f / Mathf.Max(1f, sec);
        Func<float, float> slowest = part => { int c = Mathf.Max(1, Mathf.RoundToInt(n * part)); float t = 0; for (int k = 0; k < c; k++) t += sortBuf[n - 1 - k]; return 1000f * c / t; };
        low1 = slowest(0.01f); low01 = slowest(0.001f); best = 1000f / Mathf.Max(0.01f, sortBuf[Mathf.Min(n - 1, n / 100)]); worstMs = sortBuf[n - 1];
        linesLevel = level; linesVersion++; linesTall = -1; lines.Clear(); float times = Generated(); if (times < 0) lines.Add(new[] { "FPS", avgFps.ToString("F0") }); else { lines.Add(new[] { "Real FPS", avgFps.ToString("F0") }); lines.Add(new[] { "Shown FPS", (avgFps * times).ToString("F0") }); }   /* all other numbers here are about the real ones */
        if (level >= 2) { lines.Add(new[] { "Frame time", (1000f / Mathf.Max(1f, avgFps)).ToString("F1") + " ms" }); lines.Add(new[] { "1% low", low1.ToString("F0") }); lines.Add(new[] { "0.1% low", low01.ToString("F0") }); lines.Add(new[] { "Highest", best.ToString("F0") }); lines.Add(new[] { "Slowest frame", worstMs.ToString("F1") + " ms" }); }
        if (level >= 2 && latencyMs > 0) lines.Add(new[] { "Input delay (PC)", latencyMs.ToString("F1") + " ms" });
        if (level >= 2) UpscalerLines();
        if (level >= 2) lines.Add(new[] { "Low latency", LatencyNow == 0 ? "off" : LatencyNow == 1 ? "on" : LatencyNow == 2 ? "Reflex" : "Reflex + Boost" });
        if (level < 3) return;
        if (statsState == 1) XF_StatsRead(out sys);
        Action<string, float, Func<float, string>> add = (name, v, f) => { if (v >= 0) lines.Add(new[] { name, f(v) }); };
        lines.Add(new[] { "", "" }); int cap = Application.targetFrameRate; bool gpuFull = sys.ready > 0 && sys.gpu >= 93f, capped = cap > 0 && avgFps > cap * 0.97f; if (sys.ready > 0) lines.Add(new[] { "Limited by", capped ? "FPS limit" : gpuFull ? "graphics card" : sys.gpu < 0 ? "unknown" : "processor" });
        if (sys.ready < 1) { lines.Add(new[] { "System", statsState == 1 ? "reading..." : "not available" }); return; }
        add("Graphics card", sys.gpu, v => v.ToString("F0") + "%"); add("   temperature", sys.gpuTemp, v => v.ToString("F0") + " \u00b0C"); add("   power", sys.gpuPower, v => v.ToString("F0") + "% of limit"); add("   frame time", gpuMs, v => v.ToString("F1") + " ms");
        if (sys.vramTotal > 0) lines.Add(new[] { "VRAM", (sys.vramUsed >= 0 ? sys.vramUsed : sys.vramGame).ToString("F1") + " / " + sys.vramTotal.ToString("F0") + " GB" }); add("   this game", sys.vramGame, v => v.ToString("F1") + " GB");
        add("Processor", sys.cpu, v => v.ToString("F0") + "%"); add("   this game", sys.cpuGame, v => v.ToString("F0") + "%"); if (!gpuFull && !capped) add("   frame time", cpuMs, v => v.ToString("F1") + " ms");   // otherwise it only shows time spent waiting
        lines.Add(new[] { "RAM", sys.ramUsed.ToString("F1") + " / " + sys.ramTotal.ToString("F0") + " GB" }); add("   this game", sys.ramGame, v => v.ToString("F1") + " GB");
    }

    static readonly string[] modeNames = { "DLAA", "Quality", "Balanced", "Performance", "Ultra Performance", "Custom" }; static string ModeName(int k) { return k == 0 && UpscalerKind.Value > 1 ? "Native AA" : modeNames[k]; }   // DLAA is NVIDIA's own name
    static string DxLines { get { return string.Join(", ", lines.Where(q => q[0] == "Graphics" || q[0] == "Upscaling").Select(q => q[0] + " " + q[1]).ToArray()); } }
    static void UpscalerLines()
    {
        lines.Add(new[] { "", "" }); lines.Add(new[] { "Graphics", DxNow });
        bool dlss = upOut != null && UpscalerOn, failed = UpscalerKind.Value > 0 && UpscalerFailed();
        lines.Add(new[] { "Upscaling", failed ? UpName + " failed" : dlss ? UpName + " " + (UpscalerMode.Value == 4 ? "Ultra Perf." : ModeName(UpscalerMode.Value)) : world != null ? "plain stretch" : "off" });
        if (dlss && FsrNow && fsrVersion != "") lines.Add(new[] { "   version", fsrVersion }); if (dlss && UpscalerKind.Value == 1) { string auto = DlssMode() <= 2 ? "K" : DlssMode() == 3 ? "M" : "L"; lines.Add(new[] { "   model", DlssPreset.Value == 0 ? auto + " (automatic)" : ((char)('A' + DlssPreset.Value - 1)).ToString() }); }
        int w = world != null ? world.width : Screen.width, h = world != null ? world.height : Screen.height;
        lines.Add(new[] { "   drawn at", w + " x " + h }); if (w != Screen.width) lines.Add(new[] { "   shown at", Screen.width + " x " + Screen.height });
    }

    static readonly string[] corners = { "TOP LEFT", "TOP RIGHT", "BOTTOM LEFT", "BOTTOM RIGHT" };
    static float linesTall = -1; static readonly float[] barMs = new float[120];
    static Font plainFont; static Font PlainFont { get { if (plainFont == null) plainFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return plainFont; } }
    static void FillBars()
    {
        const int bars = 120; float slice = GraphSeconds.Value / (float)bars; Array.Clear(barMs, 0, barMs.Length); int newest = tookN == 0 ? 0 : Mathf.FloorToInt(when[(tookAt - 1 + Keep) % Keep] / slice);
        for (int k = 1; k <= tookN; k++) { int i = (tookAt - k + Keep) % Keep, b = newest - Mathf.FloorToInt(when[i] / slice); if (b >= bars) break; if (b >= 0 && took[i] > barMs[b]) barMs[b] = took[i]; } for (int k = 0; k < bars - 1; k++) if (barMs[k] <= 0 && barMs[k + 1] > 0) barMs[k] = barMs[k + 1];   // slower frame rates than bars: no gaps
    }
    void DrawPerf(float u)
    {
        int level = linesLevel; bool withGraph = PerfGraph.Value; if (PerfLevel.Value == 0 || lines.Count == 0 || menuOpen && AnyOverlay) return;   // not half hidden behind a full page
        float line = 21 * u, w = (level == 1 ? withGraph ? 210 : lines.Count > 1 ? 150 : 104 : level == 2 ? 250 : 268) * u, graph = withGraph ? 74 * u : 0, h = (linesTall >= 0 ? linesTall : linesTall = lines.Sum(q => q[0] == "" ? 0.4f : 1f)) * line + 14 * u + graph, m = 12 * u; int c = PerfCorner.Value;
        float x = c % 2 == 0 ? m : Screen.width - w - m, y = c < 2 ? m : Screen.height - h - m; if (c == 1 && !menuOpen && CarUI.Player1_UI != null && CarUI.Player1_UI.isActiveAndEnabled && CarUI.Player1_UI.Car != null) y = Mathf.Min(232 * Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), Mathf.Max(m, Screen.height - h - m));   // below the speedometer, not over it
        if (menuOpen && c % 2 == 0 && LookSide.Value == 0) x += 676 * MenuUnit; if (menuOpen && c % 2 == 1 && LookSide.Value == 2) x -= 676 * MenuUnit;   // beside the menu, not under it
        if (menuOpen && searchField.width > 0 && new Rect(x, y, w, h).Overlaps(searchField)) { if (searching) return; y = searchField.yMax + 8 * u; }   // and below the search field
        if (!oldNumbers && (rowStyle.font == null || rowStyle.font.dynamic))   // the quick way of drawing only knows fonts that come in every size; OpenDyslexic is drawn like the menu
        {
            if (panel == null) panel = new PerfPanel(); panel.Show(new Rect(x, y, w, h), u, lines, rowStyle.font != null ? rowStyle.font : GUI.skin.font != null ? GUI.skin.font : PlainFont, withGraph, FontPx); if (!withGraph || Time.unscaledTime < graphNext) return; graphNext = Time.unscaledTime + Mathf.Max(0.05f, GraphSeconds.Value / 120f); FillBars(); panel.Graph(barMs, 1000f / Mathf.Max(1f, avgFps)); return;
        }
        Fill(new Rect(x, y, w, h), new Color(0, 0, 0, PerfOpacity.Value / 100f)); float ly = y + 7 * u;
        for (int k = 0; k < lines.Count; k++)
        {
            var l = lines[k]; if (l[0] == "") { ly += line * 0.4f; continue; }
            Draw(new Rect(x + 10 * u, ly, w, line), l[0], new Color(0.72f, 0.76f, 0.82f), TextAnchor.MiddleLeft, 15 * u); Draw(new Rect(x, ly, w - 10 * u, line), l[1], k == 0 ? Accent : Color.white, TextAnchor.MiddleRight, (k == 0 ? 18 : 15) * u, true); ly += line;
        }
        if (!withGraph) return;
        // Each bar covers a fixed slice of time and shows its slowest frame. Slices are pinned to the clock, so bars keep their height while they scroll.
        const int bars = 120; float bw = (w - 20 * u) / bars, bottom = y + h - 8 * u, full = 58 * u, avg = 1000f / Mathf.Max(1f, avgFps); FillBars();
        for (int k = 0; k < bars; k++)
        {
            float ms = barMs[k]; if (ms <= 0) continue;
            float f = Mathf.Clamp01(ms / (avg * 4f)); Flat(new Rect(x + w - 10 * u - (k + 1) * bw, bottom - full * f, bw + 0.5f, full * f), ms > avg * 2f ? new Color(1f, 0.35f, 0.3f) : ms > avg * 1.4f ? new Color(1f, 0.78f, 0.2f) : new Color(0.35f, 0.85f, 0.5f));
        }
        Fill(new Rect(x + 10 * u, bottom - full * 0.5f, w - 20 * u, 1), new Color(1, 1, 1, 0.35f));
    }
}
