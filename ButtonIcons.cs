using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// Button hints as drawn icons: only the controller's buttons while a controller is used, only the keys otherwise.
public partial class XFPerfFix
{
    static readonly Regex hint = new Regex(@"A / Enter|B / Esc|Y / R|X / C|R2 / F|L2 / G|L1 R1 / Q E"); static bool padNow; static float padLook; static int padKind; static bool? testPad; static int testKind = -1;   // kind 0 Xbox letters, 1 PlayStation shapes
    static readonly Dictionary<string, Texture2D> shapes = new Dictionary<string, Texture2D>();

    static bool handsSeen;   // a key or the mouse was really used
    static void LookAtPad()
    {
        if (!handsSeen && (Input.anyKeyDown || mouseSeen > 0 && Time.unscaledTime - mouseSeen < 1f)) handsSeen = true; if (testPad.HasValue) { padNow = testPad.Value; padKind = Mathf.Max(0, testKind); return; } if (Time.unscaledTime < padLook) return; padLook = Time.unscaledTime + 0.15f; if (!Rewired.ReInput.isReady) return;
        var c = Rewired.ReInput.controllers.GetLastActiveController(); if (c == null || !handsSeen && c.type != Rewired.ControllerType.Joystick) { padNow = Rewired.ReInput.controllers.joystickCount > 0; if (padNow) c = Rewired.ReInput.controllers.Joysticks[0]; else return; } /* nothing touched yet: a controller that is there comes first */ padNow = c.type == Rewired.ControllerType.Joystick; if (Time.unscaledTime - mouseSeen < 0.3f || Input.inputString.Length > 0) padNow = false;
        if (padNow) { string n = (c.hardwareName + " " + c.name).ToLower(); padKind = n.Contains("dualshock") || n.Contains("dualsense") || n.Contains("sony") || n.Contains("playstation") ? 1 : 0; }
    }
    // Shapes are worked out from distances, so they are smooth at any size without picture files.
    static Texture2D Shape(string name)
    {
        Texture2D t; if (shapes.TryGetValue(name, out t) && t != null) return t; const int N = 96; t = new Texture2D(N, N, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color[N * N];
        Func<Vector2, Vector2, Vector2, float> seg = (p, a, b) => { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }; Func<Vector2, float, float, float> box = (p, h, r) => { var q = new Vector2(Mathf.Abs(p.x) - h + r, Mathf.Abs(p.y) - h + r); return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r; };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            var p = new Vector2((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1); float d; const float line = 0.085f; float top = 0.5f, side = 0.5f;
            switch (name)
            {
                case "disc": d = p.magnitude - 0.96f; break;
                case "cap": d = box(p, 0.94f, 0.3f); break;
                case "cross": d = Mathf.Min(seg(p, new Vector2(-0.42f, -0.42f), new Vector2(0.42f, 0.42f)), seg(p, new Vector2(-0.42f, 0.42f), new Vector2(0.42f, -0.42f))) - line; break;
                case "circle": d = Mathf.Abs(p.magnitude - 0.48f) - line; break;
                case "square": d = Mathf.Abs(box(p, 0.44f, 0.04f)) - line; break;
                default: d = Mathf.Min(seg(p, new Vector2(0, top), new Vector2(side, -0.36f)), Mathf.Min(seg(p, new Vector2(side, -0.36f), new Vector2(-side, -0.36f)), seg(p, new Vector2(-side, -0.36f), new Vector2(0, top)))) - line; break;
            }
            px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d * N / 2f));
        }
        t.SetPixels(px); t.Apply(true); shapes[name] = t; return t;
    }
    static void Stamp(Rect r, Color c, string shape) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Shape(shape), ScaleMode.StretchToFill); GUI.color = old; }
    // A wide key or shoulder button: the rounded square's two ends with its middle stretched.
    static void Cap(Rect r, Color c)
    {
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));   // whole pixels, or the three pieces show a line between them
        var old = GUI.color; GUI.color = c; var t = Shape("cap"); float e = Mathf.Round(r.height * 0.4f); GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, e, r.height), t, new Rect(0, 0, 0.4f, 1)); GUI.DrawTextureWithTexCoords(new Rect(r.x + e, r.y, r.width - 2 * e, r.height), t, new Rect(0.4f, 0, 0.2f, 1)); GUI.DrawTextureWithTexCoords(new Rect(r.xMax - e, r.y, e, r.height), t, new Rect(0.6f, 0, 0.4f, 1)); GUI.color = old;
    }

    float TextWidth(string s, float size, bool bold) { rowStyle.fontSize = FontPx(size); rowStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; return s == "" ? 0 : rowStyle.CalcSize(new GUIContent(s)).x; }
    // Draws one button at x and says how wide it was.
    float Button(string what, float x, float midY, float s, bool draw)
    {
        string face = what[0].ToString(); bool letter = what[1] == ' ' && "ABXY".Contains(face);
        if (padNow && letter)
        {
            if (draw)
            {
                var r = new Rect(x, midY - s / 2, s, s); var c = face == "A" ? new Color(0.36f, 0.72f, 0.24f) : face == "B" ? new Color(0.86f, 0.24f, 0.2f) : face == "X" ? new Color(0.2f, 0.48f, 0.9f) : new Color(0.93f, 0.7f, 0.1f);
                if (padKind == 1) { Stamp(r, new Color(0.16f, 0.17f, 0.21f), "disc"); Stamp(r, face == "A" ? new Color(0.55f, 0.7f, 1f) : face == "B" ? new Color(1f, 0.42f, 0.4f) : face == "X" ? new Color(1f, 0.6f, 0.85f) : new Color(0.35f, 0.88f, 0.7f), face == "A" ? "cross" : face == "B" ? "circle" : face == "X" ? "square" : "triangle"); }
                else { Stamp(r, c, "disc"); var f = rowStyle.font; rowStyle.font = null; Draw(new Rect(r.x, r.y - s * 0.02f, s, s), face, Color.white, TextAnchor.MiddleCenter, s * 0.66f, true); rowStyle.font = f; }
            }
            return s;
        }
        bool two = what[1] == '1'; string[] caps = padNow ? two ? padKind == 1 ? new[] { "L1", "R1" } : new[] { "LB", "RB" } : new[] { what[0] == 'L' ? padKind == 1 ? "L2" : "LT" : padKind == 1 ? "R2" : "RT" } : two ? new[] { "Q", "E" } : new[] { what == "A / Enter" ? "Enter" : what == "B / Esc" ? "Esc" : what.Substring(what.LastIndexOf(' ') + 1) }; float w = 0;
        foreach (var k in caps) { float cw = Mathf.Max(s, TextWidth(k, s * 0.6f, true) + s * 0.5f); if (draw) { var r = new Rect(x + w, midY - s / 2, cw, s); Cap(r, padNow ? new Color(0.34f, 0.37f, 0.44f) : new Color(0.86f, 0.88f, 0.92f)); Draw(r, k, padNow ? Color.white : new Color(0.1f, 0.11f, 0.14f), TextAnchor.MiddleCenter, s * 0.6f, true); } w += cw + s * 0.12f; }
        return w - s * 0.12f;
    }
    // Text with button hints in it. The hints are written once for both ("A / Enter") and turned into the right icon here.
    void Keys(Rect r, string text, Color c, TextAnchor a, float size, bool bold = false)
    {
        if (string.IsNullOrEmpty(text) || !hint.IsMatch(text)) { Draw(r, text, c, a, size, bold); return; } LookAtPad(); if (FaceIsNarrow && !bold) { size *= 1.14f; c = Color.Lerp(c, new Color(1, 1, 1, c.a), 0.3f); }   /* narrow and grey was hard to read from a distance */ float s = size * 1.45f, x = r.x, mid = a == TextAnchor.UpperLeft ? r.y + size * 0.62f : r.center.y; int at = 0;
        Action<string> words = w => { if (w == "") return; string t = w.Trim().TrimStart(':').Trim(); int lead = w.Length - w.TrimStart().Length, tail = w.Length - w.TrimEnd().Length; x += lead > 0 && x > r.x ? size * 0.35f : 0; if (t != "") { bool plain = FaceIsNarrow && t.Length > 24 && t[t.Length - 1] == '.'; if (plain) Face(false); float tw = TextWidth(t, size, bold); if (plain) Face(true); Draw(new Rect(x, mid - r.height / 2, tw + size, r.height), t, c, TextAnchor.MiddleLeft, size, bold); x += tw; } x += tail > 2 ? size * 1.5f : tail > 0 ? size * 0.35f : 0; };
        foreach (Match m in hint.Matches(text)) { words(text.Substring(at, m.Index - at)); x += Button(m.Value, x, mid, s, true) + size * 0.4f; at = m.Index + m.Length; } words(text.Substring(at));
    }

    IEnumerator IconTest()
    {
        page = 0; selected = rows.FindIndex(q => q.label == "Shadow sharpness"); OpenMenu(true); foreach (var k in new[] { "xbox", "ps", "keys" }) { testPad = k != "keys"; testKind = k == "ps" ? 1 : 0; page = 0; PageChanged(); selected = rows.FindIndex(q => q.label == "Shadow sharpness"); yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "icons_" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); page = 3; PageChanged(); selected = rows.FindIndex(q => q.label == "Pick a track"); OpenGrid(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "iconsgrid_" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); gridOpen = false; }
        testPad = null; var c = Rewired.ReInput.controllers.GetLastActiveController(); W("  ICONS last used here: " + (c == null ? "nothing yet" : c.type + " " + c.hardwareName) + " | controllers: " + string.Join(", ", Rewired.ReInput.controllers.Joysticks.Select(q => q.hardwareName))); OpenMenu(false);
    }
}
