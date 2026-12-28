using System;
using BepInEx.Configuration;
using UnityEngine;

// Two looks for the mod's menu. GAME uses the shapes and the lettering of the game's own race display: slanted bars, cut corners, narrow capitals. BASIC is the plain look from before.
// Everything on every page is drawn through Fill and Draw, so the look is decided here and nowhere else.
public partial class XFPerfFix
{
    static ConfigEntry<int> LookStyle; static readonly string[] styleNames = { "GAME", "BASIC" }; static bool styling; static Font raceFace; static float raceTry; static Texture2D slopeA, slopeB, fadeOut; const float FaceSize = 1.36f, Lean = 0.34f;   /* one angle for every slanted edge, however tall: shapes inside each other stay parallel */
    static bool GameLook { get { return LookStyle != null && LookStyle.Value == 0; } }

    // For everything the mod draws: the menu, and the windows in a race.
    void StyleOn(bool on)
    {
        styling = on && GameLook; if (!styling) { rowStyle.font = fontNow; return; } if (slopeA == null) { slopeA = Slant(false); slopeB = Slant(true); const int n = 64; fadeOut = new Texture2D(n, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < n; x++) fadeOut.SetPixel(x, 0, new Color(1, 1, 1, Mathf.Lerp(1f, 0.22f, Mathf.Pow(x / (n - 1f), 0.8f)))); fadeOut.Apply(); }
        if (raceFace == null && Time.unscaledTime > raceTry) { raceTry = Time.unscaledTime + 0.15f; raceFace = System.Linq.Enumerable.FirstOrDefault(Resources.FindObjectsOfTypeAll<Font>(), q => q.name == "Teko-Regular"); if (raceFace == null) raceFace = FontOf(gameFonts[0, 0]); else raceFace.hideFlags |= HideFlags.DontUnloadUnusedAsset; }   // the one the main menu already has in memory: held on to, so that it is there on every track as well
        Face(true);
    }
    // Names and values in the game's lettering, whole sentences in a plain one: narrow capitals are good to look at but not to read.
    void Face(bool narrow) { rowStyle.font = narrow && styling && LookFont.Value == "Default" && raceFace != null ? raceFace : fontNow; }
    bool FaceIsNarrow { get { return styling && raceFace != null && ReferenceEquals(rowStyle.font, raceFace); } }

    static float EdgeRoom { get { return styling ? 25 : 14; } }   // how far a button's icon stays away from its leaning left edge
    static void Flat(Rect r, Color c) { FitFill(r, c.a); var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
    static void StyledFill(Rect r, Color c)
    {
        float b = Screen.height / 1080f, h = r.height, w = r.width; if (w <= 6 * b && h >= 17 * b && h <= 66 * b) { float t = Mathf.Round(h * Lean); Bar(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), t + Mathf.Max(2, Mathf.Round(w)), Mathf.Round(h)), t, c, false); return; } /* the thin line at the left end of a bar leans with it */ if (h < 17 * b || w < 26 * b || w >= Screen.width - 1 || h > 70 * b && c.a > 0.99f && c.maxColorComponent < 0.12f && w > Screen.width * 0.98f) { Flat(r, c); return; }
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(w), Mathf.Round(h)); w = r.width; h = r.height;
        if (h <= 66 * b)
        {
            if (w < h * 1.5f) { Flat(r, c); return; } var a = Accent; bool chosen = c.a < 0.8f && Mathf.Abs(c.r - a.r) + Mathf.Abs(c.g - a.g) + Mathf.Abs(c.b - a.b) < 0.01f; float s = Mathf.Round(h * Lean); if (!chosen) { Bar(r, s, c, false); return; }
            r.x -= Mathf.Round(9 * b); r.width += Mathf.Round(9 * b); c.a = Mathf.Clamp01(c.a * 1.9f); Bar(r, s, c, true); a.a = 1; Bar(new Rect(r.x, r.y, s + Mathf.Round(5 * b), h), s, a, false); return;   // the chosen line: strong on the left, fading out, with a bright edge
        }
        float k = Mathf.Round(Mathf.Min(h * 0.14f, 26 * b)); Flat(new Rect(r.x, r.y, w, h - k), c); Flat(new Rect(r.x, r.yMax - k, w - k, k), c); var old = GUI.color; GUI.color = c; GUI.DrawTextureWithTexCoords(new Rect(r.xMax - k, r.yMax - k, k, k), slopeB, new Rect(0, 1, 1, -1)); GUI.color = old;   // a corner is cut off
    }
    // A bar that leans to the right. s: how far.
    static void Bar(Rect r, float s, Color c, bool fade)
    {
        var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, s, r.height), slopeA); var mid = new Rect(r.x + s, r.y, r.width - 2 * s, r.height); if (mid.width > 0) GUI.DrawTexture(mid, fade ? fadeOut : Texture2D.whiteTexture); if (fade) { c.a *= 0.22f; GUI.color = c; }
        GUI.DrawTextureWithTexCoords(new Rect(r.xMax - s, r.y, s, r.height), slopeB, new Rect(0, 1, 1, -1)); GUI.color = old;
    }
    // The title of a group: three short strokes, the name, and a thin line to the edge.
    void StyledHead(Rect r, string text, float size, float u, bool inside)
    {
        float x = r.x, h = 11 * u, y = r.center.y - h * 0.5f; if (!inside) { for (int i = 0; i < 3; i++) { var c = Accent; c.a = 1f - i * 0.28f; Bar(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(9 * u), Mathf.Round(h)), Mathf.Round(4 * u), c, false); x += 7 * u; } x += 8 * u; }
        Draw(new Rect(x, r.y, r.width, r.height), text, Accent, TextAnchor.MiddleLeft, size, true); float end = x + TextWidth(text, size, true) + 12 * u; if (r.xMax > end) { var c = Accent; c.a = 0.28f; Flat(new Rect(end, Mathf.Round(r.center.y), r.xMax - end, Mathf.Max(1, Mathf.Round(1.5f * u))), c); }
    }
}
