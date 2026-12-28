using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// A colour of the player's own for the menu: a wheel for the colour, a bar for the brightness. The menu itself is the preview.
public partial class XFPerfFix
{
    static ConfigEntry<string> OwnColour; static bool wheelOpen; static Vector2 wheelAt; static float wheelBright = 1f; static Texture2D wheelTex; static Rect wheelRect, wheelBar; static int wheelGrip; static int wheelWas; static string wheelWasHex; const float Darkest = 0.4f;   // darker than this could not be read on the dark menu
    static int OwnIndex { get { return colours.Length; } }
    static Color OwnNow { get { Color c; return ColorUtility.TryParseHtmlString("#" + OwnColour.Value, out c) ? c : colours[0]; } }
    static string OwnHex { get { return OwnColour.Value.ToUpper(); } }
    // The wheel serves the menu's own colour (0), the ghost's (1) and the best lap's (2).
    static int wheelFor; static ConfigEntry<int> WheelIndex { get { return wheelFor == 2 ? BestColour : wheelFor == 1 ? GhostColour : LookColour; } } static ConfigEntry<string> WheelHex { get { return wheelFor == 2 ? BestOwn : wheelFor == 1 ? GhostOwn : OwnColour; } } static int WheelOwn { get { return wheelFor == 2 ? BestOwnAt : OwnIndex; } }
    static Color ColourOf(string hex, Color other) { Color c; return ColorUtility.TryParseHtmlString("#" + hex, out c) ? c : other; }
    static void OpenWheel(int what = 0)
    {
        popRow = null; wheelFor = what; wheelWas = WheelIndex.Value; wheelWasHex = WheelHex.Value; if (WheelIndex.Value != WheelOwn && WheelHex.Value == (string)WheelHex.DefaultValue) WheelHex.Value = ColorUtility.ToHtmlStringRGB(what == 2 ? BestTint : what == 1 ? GhostTint : Accent);   // the first time, start from the colour in use
        float h, s, v; Color.RGBToHSV(ColourOf(WheelHex.Value, colours[0]), out h, out s, out v); wheelAt = new Vector2(Mathf.Cos(h * 2 * Mathf.PI), Mathf.Sin(h * 2 * Mathf.PI)) * s; wheelBright = Mathf.Max(Darkest, v); wheelGrip = 0; WheelIndex.Value = WheelOwn; wheelOpen = true;
    }
    static void TakeWheel() { float h = Mathf.Atan2(wheelAt.y, wheelAt.x) / (2 * Mathf.PI); WheelHex.Value = ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(h < 0 ? h + 1 : h, Mathf.Clamp01(wheelAt.magnitude), wheelBright)); }
    static bool UpdateWheel(float x, float y, bool ok, bool back, int turn, bool reset)
    {
        if (!wheelOpen) return false; ok |= Input.GetKeyDown(KeyCode.Return); back |= Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1); if (Input.GetKeyDown(KeyCode.E)) turn = 1; if (Input.GetKeyDown(KeyCode.Q)) turn = -1; reset |= Input.GetKeyDown(KeyCode.R);
        if (Input.GetKey(KeyCode.DownArrow)) y = 1; if (Input.GetKey(KeyCode.UpArrow)) y = -1; if (Input.GetKey(KeyCode.RightArrow)) x = 1; if (Input.GetKey(KeyCode.LeftArrow)) x = -1;
        if (back) { WheelIndex.Value = wheelWas; WheelHex.Value = wheelWasHex; wheelOpen = false; return true; } if (ok) { wheelOpen = false; return true; }
        var move = new Vector2(x, -y); if (move.magnitude > 0.2f) { wheelAt = Vector2.ClampMagnitude(wheelAt + Vector2.ClampMagnitude(move, 1) * Time.unscaledDeltaTime * 1.3f, 1); TakeWheel(); } if (turn != 0) { wheelBright = Mathf.Clamp(wheelBright + turn * 0.1f, Darkest, 1); TakeWheel(); } if (reset) { wheelAt = Vector2.zero; wheelBright = 1; TakeWheel(); }
        var at = MouseAt; if ((Input.mousePosition - mouseWas).sqrMagnitude > 4f) mouseSeen = Time.unscaledTime; mouseWas = Input.mousePosition; if (Input.GetMouseButtonDown(0)) { var c = (at - wheelRect.center) / (wheelRect.width / 2f); wheelGrip = c.magnitude <= 1.05f ? 1 : wheelBar.Contains(at) ? 2 : 0; } if (!Input.GetMouseButton(0)) wheelGrip = 0;
        if (wheelGrip == 1) { var c = (at - wheelRect.center) / (wheelRect.width / 2f); wheelAt = Vector2.ClampMagnitude(new Vector2(c.x, -c.y), 1); TakeWheel(); } else if (wheelGrip == 2) { wheelBright = Mathf.Lerp(1, Darkest, Mathf.Clamp01((at.y - wheelBar.y) / wheelBar.height)); TakeWheel(); }
        return true;
    }
    static Texture2D WheelTexture()
    {
        if (wheelTex != null) return wheelTex; const int N = 320; wheelTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var p = new Vector2((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1); float r = p.magnitude, h = Mathf.Atan2(p.y, p.x) / (2 * Mathf.PI); var c = Color.HSVToRGB(h < 0 ? h + 1 : h, Mathf.Clamp01(r), 1); c.a = Mathf.Clamp01((1 - r) * N / 2f); px[y * N + x] = c; } wheelTex.SetPixels(px); wheelTex.Apply(false); return wheelTex;
    }
    void DrawWheel(float menuLeft, float menuW, float u, Color accent, Color dim)
    {
        if (!wheelOpen) return; float w = 372 * u, h = 432 * u, x = menuLeft + menuW + 8 * u; if (x + w > Screen.width - 6 * u) x = menuLeft - w - 8 * u; if (x < 6 * u) x = menuLeft + menuW - w - 20 * u; float y = Mathf.Clamp(Screen.height * 0.16f, 8 * u, Mathf.Max(8 * u, Screen.height - h - 8 * u));
        Fill(new Rect(x, y, w, h), new Color(0.04f, 0.05f, 0.08f, 0.97f)); Fill(new Rect(x, y, w, 3 * u), accent); Draw(new Rect(x + 16 * u, y + 8 * u, w, 26 * u), wheelFor == 2 ? "BEST LAP COLOR" : wheelFor == 1 ? "GHOST COLOR" : "YOUR OWN COLOR", accent, TextAnchor.MiddleLeft, 14 * u, true); Draw(new Rect(x, y + 8 * u, w - 16 * u, 26 * u), "#" + WheelHex.Value.ToUpper(), dim, TextAnchor.MiddleRight, 14 * u);
        wheelRect = new Rect(x + 20 * u, y + 46 * u, 270 * u, 270 * u); var old = GUI.color; GUI.color = new Color(wheelBright, wheelBright, wheelBright, 1); GUI.DrawTexture(wheelRect, WheelTexture()); GUI.color = old;
        var dot = wheelRect.center + new Vector2(wheelAt.x, -wheelAt.y) * wheelRect.width / 2f; float d = 24 * u; Stamp(new Rect(dot.x - d / 2, dot.y - d / 2, d, d), Color.black, "disc"); Stamp(new Rect(dot.x - d * 0.42f, dot.y - d * 0.42f, d * 0.84f, d * 0.84f), Color.white, "disc"); Stamp(new Rect(dot.x - d * 0.32f, dot.y - d * 0.32f, d * 0.64f, d * 0.64f), accent, "disc");
        wheelBar = new Rect(x + w - 58 * u, wheelRect.y, 34 * u, wheelRect.height); float hue, sat, val; Color.RGBToHSV(ColourOf(WheelHex.Value, colours[0]), out hue, out sat, out val); const int parts = 40; for (int i = 0; i < parts; i++) Fill(new Rect(wheelBar.x, wheelBar.y + wheelBar.height * i / parts, wheelBar.width, wheelBar.height / parts + 1), Color.HSVToRGB(hue, sat, Mathf.Lerp(1, Darkest, i / (parts - 1f))));
        float by = wheelBar.y + wheelBar.height * (1 - wheelBright) / (1 - Darkest); Fill(new Rect(wheelBar.x - 5 * u, by - 3 * u, wheelBar.width + 10 * u, 6 * u), Color.black); Fill(new Rect(wheelBar.x - 4 * u, by - 2 * u, wheelBar.width + 8 * u, 4 * u), Color.white);
        LookAtPad(); Draw(new Rect(x + 20 * u, y + 326 * u, w - 36 * u, 24 * u), padNow ? "Move the left stick to choose." : "Click or drag, or use the arrow keys.", Color.white, TextAnchor.MiddleLeft, 15 * u); Keys(new Rect(x + 20 * u, y + 356 * u, w - 36 * u, 26 * u), "L1 R1 / Q E: brightness    Y / R: white", dim, TextAnchor.MiddleLeft, 14 * u); Keys(new Rect(x + 20 * u, y + 390 * u, w - 36 * u, 26 * u), "A / Enter: keep it    B / Esc: cancel", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    IEnumerator WheelTest()
    {
        int keep = LookColour.Value; string hex = OwnColour.Value; page = LookPage; OpenMenu(true); PageChanged(); selected = rows.FindIndex(q => q.label == "Color"); LookColour.Value = 5; OwnColour.Value = (string)OwnColour.DefaultValue; yield return new WaitForSecondsRealtime(0.3f);
        OpenChoices(rows[selected]); popAt = OwnIndex; TakeChoice(); yield return new WaitForSecondsRealtime(0.3f); W("  WHEEL opened from the list=" + wheelOpen + ", starts from blue=#" + OwnHex + " (blue is #" + ColorUtility.ToHtmlStringRGB(colours[5]) + ")"); var at0 = wheelAt; for (int i = 0; i < 40; i++) { UpdateWheel(1, 0, false, false, 0, false); yield return null; } W("  WHEEL stick right moved the dot by " + (wheelAt - at0).magnitude.ToString("F2") + " to #" + OwnHex);
        wheelAt = new Vector2(-0.3f, 0.75f); TakeWheel(); UpdateWheel(0, 0, false, false, -1, false); W("  WHEEL darker=#" + OwnHex + " in use=" + (Accent == OwnNow)); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "wheel.png")); yield return new WaitForSecondsRealtime(0.4f);
        UpdateWheel(0, 0, true, false, 0, false); string kept = OwnHex; OpenWheel(); wheelAt = Vector2.zero; TakeWheel(); UpdateWheel(0, 0, false, true, 0, false); W("  WHEEL kept=#" + kept + ", after changing it and cancelling=#" + OwnHex + ", open=" + wheelOpen); LookColour.Value = keep; OwnColour.Value = hex; OpenMenu(false);
    }
}
