using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// How the mod's own menu and performance display look. The game's screens are not touched.
public partial class XFPerfFix
{
    const int LookPage = 11; static ConfigEntry<string> LookFont; static ConfigEntry<int> LookSize, LookColour, LookOpacity, LookSide, PerfSize, PerfOpacity;
    static readonly string[] fontNames = { "Default", "Segoe UI", "Bahnschrift", "Verdana", "Trebuchet MS", "Georgia", "Consolas", "Comic Sans MS" }; static string[] fontsHere;
    static readonly string[] colourNames = { "YELLOW", "ORANGE", "RED", "PINK", "PURPLE", "BLUE", "CYAN", "GREEN", "WHITE", "YOUR OWN" };
    static readonly Color[] colours = { new Color(1f, 0.78f, 0.2f), new Color(1f, 0.55f, 0.2f), new Color(1f, 0.38f, 0.36f), new Color(1f, 0.5f, 0.76f), new Color(0.74f, 0.58f, 1f), new Color(0.42f, 0.68f, 1f), new Color(0.3f, 0.88f, 0.94f), new Color(0.45f, 0.9f, 0.5f), new Color(0.94f, 0.95f, 0.97f) };
    static readonly string[] sideNames = { "LEFT", "MIDDLE", "RIGHT" };
    static Font fontNow; static string fontLoaded = "Default";

    static Color Accent { get { return LookColour.Value >= colours.Length ? OwnNow : colours[LookColour.Value]; } }
    static Color Chosen(float a) { var c = Accent; c.a = a; return c; }
    static Color Back(float a) { return new Color(0.04f, 0.05f, 0.08f, Mathf.Clamp01(a * LookOpacity.Value / 100f)); }
    static float MenuUnit { get { float b = Screen.height / 1080f; return Mathf.Min(b * LookSize.Value / 100f, (Screen.width - 40 * b) / 720f); } }
    static float BigUnit { get { float b = Screen.height / 1080f; return b * Mathf.Min(LookSize.Value, 105) / 100f; } }   // the track, car and calendar screens already fill the height
    static float MenuLeft(float w, float u) { return LookSide.Value == 0 ? 36 * u : LookSide.Value == 1 ? (Screen.width - w) / 2f : Screen.width - w - 36 * u; }
    // Fonts come from three places: Windows, the game itself (only in memory while something uses them, so they are held on to), and font files in the mod's own "fonts" folder.
    static readonly string[,] gameFonts = { { "Teko (game)", "Teko-Medium" }, { "Orbitron (game)", "Orbitron-Regular" }, { "Bebas Neue (game)", "BebasNeue" } };
    static readonly Dictionary<string, Font> fontCache = new Dictionary<string, Font>(); static float fontTry; static string FontFolder { get { return Path.Combine(Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location), "fonts"); } }
    static Font FontOf(string name)
    {
        Font f; if (name == "Default") return null; if (fontCache.TryGetValue(name, out f) && f != null) return f; f = null;
        for (int i = 0; i < gameFonts.GetLength(0); i++) if (gameFonts[i, 0] == name) { f = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(q => q.name.StartsWith(gameFonts[i, 1])); if (f == null && i == 0) f = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(q => q.name == "Teko-Regular"); /* in the main menu only this weight is in memory */ if (f != null) f.hideFlags |= HideFlags.DontUnloadUnusedAsset; fontCache[name] = f; return f; }
        var file = fontFiles.FirstOrDefault(q => q.Key == name).Value; try { f = file != null ? new Font(file) : Font.CreateDynamicFontFromOSFont(name, 20); } catch (Exception e) { I.Logger.LogError("Font " + name + ": " + e.Message); } if (f != null) f.hideFlags = HideFlags.HideAndDontSave; fontCache[name] = f; return f;
    }
    static readonly List<KeyValuePair<string, string>> fontFiles = new List<KeyValuePair<string, string>>();
    // Some fonts are much wider than others at the same size. OpenDyslexic is, so it is drawn a little smaller to fit the same space.
    Font wideFor; bool wideFont;   // asking a font for its name makes a new text every time
    int FontPx(float size) { var f = rowStyle.font; if (!ReferenceEquals(f, wideFor)) { wideFor = f; wideFont = f != null && f.name.Contains("OpenDyslexic"); } return Mathf.RoundToInt(wideFont ? size * 0.75f : FaceIsNarrow ? size * FaceSize : size); }
    static void FindFonts()
    {
        fontFiles.Clear(); if (Directory.Exists(FontFolder)) foreach (var f in Directory.GetFiles(FontFolder).Where(q => q.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || q.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))) { string n = Path.GetFileNameWithoutExtension(f).Replace("-Regular", ""); fontFiles.Add(new KeyValuePair<string, string>(n, f)); }
        var os = Font.GetOSInstalledFontNames(); fontsHere = new[] { "Default" }.Concat(Enumerable.Range(0, gameFonts.GetLength(0)).Select(i => gameFonts[i, 0])).Concat(fontFiles.Select(q => q.Key)).Concat(fontNames.Skip(1).Where(f => os.Contains(f))).ToArray();
    }
    void UseFont()
    {
        if (fontLoaded == LookFont.Value && (fontNow != null || fontLoaded == "Default" || Time.unscaledTime < fontTry)) return;
        fontLoaded = LookFont.Value; fontTry = Time.unscaledTime + 1f; fontNow = FontOf(fontLoaded); rowStyle.font = fontNow;   // a game font may not be there yet right after starting: try again a little later
    }

    static void SetupLook(ConfigFile cfg)
    {
        LookFont = cfg.Bind("Menu look", "Font", "Default", "Font of the mod's menu."); LookSize = cfg.Bind("Menu look", "Size", 100, new ConfigDescription("Size of the mod's menu and its text, in percent.", new AcceptableValueRange<int>(70, 140)));
        LookColour = cfg.Bind("Menu look", "Colour", 0, new ConfigDescription("Highlight color.", new AcceptableValueRange<int>(0, colours.Length))); OwnColour = cfg.Bind("Menu look", "OwnColour", "FFC733", "Your own highlight color, as a web color code."); LookOpacity = cfg.Bind("Menu look", "Opacity", 100, new ConfigDescription("How solid the menu background is, in percent of the normal look.", new AcceptableValueRange<int>(20, 140)));
        LookSide = cfg.Bind("Menu look", "Side", 0, new ConfigDescription("0 left, 1 middle, 2 right.", new AcceptableValueRange<int>(0, 2))); PerfSize = cfg.Bind("Menu look", "PerformanceDisplaySize", 100, new ConfigDescription("Size of the performance display, in percent.", new AcceptableValueRange<int>(70, 160))); PerfOpacity = cfg.Bind("Menu look", "PerformanceDisplayOpacity", 78, new ConfigDescription("How solid its background is, in percent.", new AcceptableValueRange<int>(0, 100))); if (PerfOpacity.Value == 62) PerfOpacity.Value = 78;   /* the old standard, too weak in front of bright places */
        FindFonts(); if (!fontsHere.Contains(LookFont.Value)) LookFont.Value = "Default";
        Action<string, string, string, Func<string>, Action<int>, Action> add = (sec, label, help, value, change, reset) => rows.Add(new Row { page = LookPage, section = sec, label = label, help = help, value = value, change = change, reset = reset });
        Func<ConfigEntry<int>, int, int, int, Action<int>> step = (e, by, lo, hi) => d => e.Value = Mathf.Clamp(e.Value + d * by, lo, hi);
        LookStyle = cfg.Bind("Menu look", "Style", 0, new ConfigDescription("0 like the game's race display, 1 basic.", new AcceptableValueRange<int>(0, 1)));
        add("MENU", "Style", "GAME matches the look of the race display. BASIC is plain.", () => styleNames[LookStyle.Value], step(LookStyle, 1, 0, 1), () => LookStyle.Value = 0);
        add("MENU", "Font", "The font of this menu. OpenDyslexic is made for people with dyslexia.", () => LookFont.Value.ToUpper(), d => LookFont.Value = fontsHere[(Array.IndexOf(fontsHere, LookFont.Value) + d + fontsHere.Length) % fontsHere.Length], () => LookFont.Value = "Default");
        add("MENU", "Size", "How big this menu and its text are.", () => LookSize.Value + "%", step(LookSize, 5, 70, 140), () => LookSize.Value = 100);
        add("MENU", "Color", "The highlight color. YOUR OWN opens a color wheel.", () => LookColour.Value == OwnIndex ? "YOUR OWN" : colourNames[LookColour.Value], d => LookColour.Value = (LookColour.Value + d + colourNames.Length) % colourNames.Length, () => LookColour.Value = 0);
        add("MENU", "Background", "How solid the menu is. Lower shows more of the game behind it.", () => LookOpacity.Value + "%", step(LookOpacity, 10, 20, 140), () => LookOpacity.Value = 100);
        add("MENU", "Menu position", "The side of the screen the menu is on.", () => sideNames[LookSide.Value], step(LookSide, 1, 0, 2), () => LookSide.Value = 0);
        add("PERFORMANCE DISPLAY", "Display size", "The size of the numbers and the graph.", () => PerfSize.Value + "%", step(PerfSize, 5, 70, 160), () => PerfSize.Value = 100);
        add("PERFORMANCE DISPLAY", "Display background", "How solid the background is. 0% shows only the text.", () => PerfOpacity.Value + "%", step(PerfOpacity, 5, 0, 100), () => PerfOpacity.Value = 78);
        rows.Add(new Row { page = LookPage, section = "ALL", label = "Reset the menu look", help = "Resets everything on this page.", value = () => "", press = ResetLook });
        rows.Insert(rows.FindIndex(q => q.label == "Skip the intro"), new Row { page = 2, section = "THIS MENU", label = "Menu look", help = "Style, font, size, color and position of this menu.", value = () => LookIsNormal ? "NORMAL" : "YOUR OWN", press = () => { page = LookPage; selected = rows.FindIndex(q => q.page == LookPage); PageChanged(); } });
    }
    static bool LookIsNormal { get { return LookStyle.Value == 0 && LookFont.Value == "Default" && LookSize.Value == 100 && LookColour.Value == 0 && LookOpacity.Value == 100 && LookSide.Value == 0; } }
    static void ResetLook() { foreach (var r in rows.Where(q => q.page == LookPage && q.reset != null)) r.reset(); }
    static bool SubPage { get { return page == FixPage || page == LookPage || page == ShortPage; } }
    static void LeaveSubPage() { string from = page == ShortPage ? "Shortcuts" : page == LookPage ? "Menu look" : "See every change"; page = 2; selected = rows.FindIndex(q => q.label == from); PageChanged(); }

    IEnumerator LookPageTest()
    {
        var keep = new[] { LookSize.Value, LookColour.Value, LookOpacity.Value, LookSide.Value, PerfSize.Value, PerfOpacity.Value }; string font = LookFont.Value; int level = PerfLevel.Value; PerfLevel.Value = 3; W("  LOOKPAGE fonts here: " + string.Join(", ", fontsHere.Select(q => q + (q == "Default" ? "" : FontOf(q) == null ? " MISSING" : FontOf(q).dynamic ? "" : " (fixed size)")))); W("  LOOKPAGE fonts in memory: " + string.Join(", ", Resources.FindObjectsOfTypeAll<Font>().Select(q => q.name)));
        ResetLook(); page = LookPage; selected = rows.FindIndex(q => q.page == LookPage); OpenMenu(true); yield return new WaitForSecondsRealtime(0.7f);
        Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "ui_" + n + ".png")); shot("normal"); yield return new WaitForSecondsRealtime(0.4f); OpenChoices(rows.First(q => q.label == "Font")); yield return new WaitForSecondsRealtime(0.3f); shot("fonts"); yield return new WaitForSecondsRealtime(0.4f); popRow = null; foreach (var g in new[] { "Teko (game)", "Orbitron (game)", "OpenDyslexic" }) { LookFont.Value = g; yield return new WaitForSecondsRealtime(1.6f);   /* a font needs a moment the first time */ shot(g.Split(' ')[0]); yield return new WaitForSecondsRealtime(0.4f); }
        LookFont.Value = fontsHere.Last(q => q != "Comic Sans MS"); LookSize.Value = 140; LookColour.Value = 6; LookOpacity.Value = 40; LookSide.Value = 2; PerfSize.Value = 140; PerfOpacity.Value = 20; yield return new WaitForSecondsRealtime(1.4f); shot("big"); yield return new WaitForSecondsRealtime(0.4f);
        LookFont.Value = fontsHere[1]; LookSize.Value = 75; LookColour.Value = 3; LookSide.Value = 1; LookOpacity.Value = 140; page = 0; selected = 0; PageChanged(); yield return new WaitForSecondsRealtime(0.5f); shot("small"); yield return new WaitForSecondsRealtime(0.4f);
        LookSize.Value = 140; page = 3; selected = rows.FindIndex(q => q.label == "Story calendar"); PageChanged(); OpenCalendar(); yield return new WaitForSecondsRealtime(0.3f); shot("calendar"); yield return new WaitForSecondsRealtime(0.4f);
        page = LookPage; dayGrid = false; ResetLook(); W("  LOOKPAGE after reset normal=" + LookIsNormal); LeaveSubPage(); W("  LOOKPAGE back on: " + rows[selected].label); OpenMenu(false);
        LookFont.Value = font; LookSize.Value = keep[0]; LookColour.Value = keep[1]; LookOpacity.Value = keep[2]; LookSide.Value = keep[3]; PerfSize.Value = keep[4]; PerfOpacity.Value = keep[5]; PerfLevel.Value = level;
    }
}
