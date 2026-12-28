using System;
using BepInEx.Configuration;
using UnityEngine;

// The colour of a new personal best in the lap window: gold, purple as in most racing games, a shimmering rainbow, or the player's own.
public partial class XFPerfFix
{
    static ConfigEntry<int> BestColour; static ConfigEntry<string> BestOwn; static readonly string[] bestNames = { "GOLD", "PURPLE", "RAINBOW", "YOUR OWN" }; const int BestOwnAt = 3; static readonly Color gold = new Color(1f, 0.79f, 0.22f), purple = new Color(0.88f, 0.74f, 1f); static Texture2D rainbowTex;
    static bool BestRainbow { get { return BestColour != null && BestColour.Value == 2; } }
    static Color BestTint { get { return BestColour == null || BestColour.Value == 0 ? gold : BestColour.Value == 1 ? purple : BestColour.Value == 2 ? Hue(0.5f) : ColourOf(BestOwn.Value, gold); } }
    // The same colour for words on the dark plate: as bright as the surface, and never too dark to read.
    static Color AsWords(Color c) { float a = c.a; for (int i = 0; i < 12 && c.grayscale < 0.5f; i++) c = Color.Lerp(c, Color.white, 0.1f); c = c.gamma; c.a = a; return c; }
    static Color OnTint(Color c) { return c.grayscale < 0.42f ? Color.white : new Color(0.03f, 0.04f, 0.07f); }   // words on the coloured plate stay readable on dark colours too
    // The rainbow like light on polished metal: soft colours that wander slowly, with a paler shine in between. at: 0 to 1 across the plate.
    static float RainbowShift { get { return Time.unscaledTime * 0.16f % 1f; } }
    static Color RainbowAt(float t) { t = Mathf.Repeat(t, 1f); float shine = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(t * 4 * Mathf.PI), 6f); var c = Color.HSVToRGB(t, 0.62f, 1f); return Color.Lerp(c, Color.white, 0.12f + 0.5f * shine); }
    static Color Hue(float at) { return RainbowAt(at * 0.8f - RainbowShift); }
    static Texture2D RainbowTex()
    {
        if (rainbowTex != null) return rainbowTex; const int n = 512; rainbowTex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; for (int i = 0; i < n; i++) rainbowTex.SetPixel(i, 0, RainbowAt((i + 0.5f) / n)); rainbowTex.Apply(false); return rainbowTex;
    }
    static void RainbowStrip(Rect r, float from, float width, float see) { var old = GUI.color; GUI.color = new Color(1, 1, 1, see); GUI.DrawTextureWithTexCoords(r, RainbowTex(), new Rect((r.x - from) / width * 0.8f - RainbowShift, 0, r.width / width * 0.8f, 1)); GUI.color = old; }
    // The slanted plate, line by line, so the colours run right into its corners.
    void RainbowPlate(float mid, float y, float w, float h, float see)
    {
        w = Mathf.Round(w); h = Mathf.Round(h); y = Mathf.Round(y); float x = Mathf.Round(mid - w / 2f), step = Mathf.Max(1, Mathf.Round(h / 40f)); for (float j = 0; j < h; j += step) RainbowStrip(new Rect(x + j, y + j, w - 2 * j, Mathf.Min(step, h - j)), x, w, see);
    }
    // Every letter in the colour of its place.
    void RainbowWords(Rect r, string text, float size, float see)
    {
        float all = TextWidth(text, size, true), x = r.center.x - all / 2f, at = x; for (int i = 0; i < text.Length; i++) { float next = x + TextWidth(text.Substring(0, i + 1), size, true); var c = AsWords(Hue((at - x) / Mathf.Max(1, all))); c.a = see; Words(at, r.y, next - at + 20, r.height, text.Substring(i, 1), c, TextAnchor.MiddleLeft, size); at = next; }
    }
    static void SetupBestLook(ConfigFile cfg)
    {
        BestColour = cfg.Bind("Practice", "BestLapColour", 0, new ConfigDescription("The color of a new best lap: 0 gold, 1 purple, 2 rainbow, 3 your own.", new AcceptableValueRange<int>(0, 3))); BestOwn = cfg.Bind("Practice", "BestLapOwnColour", "FFC938", "Your own color for a new best lap, as a web color code.");
        rows.Insert(rows.FindIndex(q => q.label == "Lap time difference") + 1, new Row { section = "GHOST", label = "Best lap color", help = "The color of the message for a new best lap. YOUR OWN opens a color wheel.", value = () => bestNames[BestColour.Value], change = d => BestColour.Value = (BestColour.Value + d + 4) % 4, list = () => new[] { "GOLD", "PURPLE", "RAINBOW", "YOUR OWN..." }, now = () => BestColour.Value, pick = k => BestColour.Value = k, reset = () => BestColour.Value = 0 }); SetupReset();
    }
    static bool BestPreview { get { return menuOpen && !searching && (wheelOpen ? wheelFor == 2 : selected >= 0 && selected < rows.Count && page == rows[selected].page && rows[selected].label == "Best lap color" && !AnyOverlay); } }
    // An example of the window in the free space beside the menu.
    void DrawBestPreview(float u, float k, Color dark)
    {
        bool right = menuPanel.center.x > Screen.width / 2f; float from = right ? 0 : wheelOpen ? wheelBar.xMax + 24 * u : menuPanel.xMax, to = right ? wheelOpen ? wheelRect.x - 24 * u : menuPanel.x : Screen.width, room = to - from; u *= Mathf.Min(1f, room / (700f * u)); float t = cardTime, b = cardBest, l = cardLast, s = cardSpeed; bool n = cardNew, o = cardOwn, c = cardCounts, f = cardFly;
        cardTime = 83.456f; cardBest = -0.352f; cardLast = -0.81f; cardSpeed = float.NaN; cardNew = cardCounts = cardFly = true; cardOwn = false; DrawCard(u, k, (from + to) / 2f, Screen.height * 0.36f, 1f + Mathf.Repeat(Time.unscaledTime, 4.5f), dark); cardTime = t; cardBest = b; cardLast = l; cardSpeed = s; cardNew = n; cardOwn = o; cardCounts = c; cardFly = f;
    }
}
