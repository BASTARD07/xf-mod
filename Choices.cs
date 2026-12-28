using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Options with a set of choices: stepping goes round, and A opens a list beside the menu where nothing changes until one is picked.
public partial class XFPerfFix
{
    static Row popRow; static int popAt; static readonly MenuExtensions popY = new MenuExtensions(), popX = new MenuExtensions();
    static bool Can(Row r, int k) { return r.can == null || r.can(k); }
    static void Step(Row r, int d, bool fresh)
    {
        if (r.list == null) { if (!fresh && (IsSwitch(r) || shelfAsk != null && Time.unscaledTime - shelfAskAt < 4f)) return; r.change(d); return; } /* a switch does not flicker, and "press again" means again */ int n = r.list().Length, at = r.now(), to = at;
        for (int k = 0; k < n; k++) { to += d; if (to < 0 || to >= n) { if (!fresh) return; to = (to + n) % n; } if (Can(r, to)) break; }   // holding the stick stops at the end, a new press goes round
        if (to != at) { EndCompare(); r.pick(to); }
    }
    static void OpenChoices(Row r) { EndCompare(); popRow = r; popAt = Mathf.Clamp(r.now(), 0, r.list().Length - 1); }
    static void TakeChoice() { var r = popRow; popRow = null; if (r != null && ((r.label == "Color" || r.label == "Ghost color") && popAt == OwnIndex || r.label == "Best lap color" && popAt == BestOwnAt)) { OpenWheel(r.label == "Ghost color" ? 1 : r.label == "Best lap color" ? 2 : 0); return; } if (r != null && Can(r, popAt) && popAt != r.now()) r.pick(popAt); }
    static bool UpdateChoices(float x, float y, bool ok, bool back)
    {
        if (popRow == null) return false; if (back || Input.GetKeyDown(KeyCode.Backspace)) { popRow = null; return true; } if (ok) { TakeChoice(); return true; }
        int n = popRow.list().Length, d = HoldStep(popY, y); if (d != 0) for (int k = 0; k < n; k++) { popAt = (popAt + d + n) % n; if (Can(popRow, popAt)) break; } HoldStep(popX, x); return true;
    }
    void DrawChoices(float menuLeft, float menuW, float u, Color accent, Color dim)
    {
        if (popRow == null) return; var names = popRow.list(); int now = popRow.now(); bool showFonts = popRow.label == "Font" && popRow.page == LookPage; rowStyle.fontSize = FontPx(18 * u); rowStyle.fontStyle = FontStyle.Bold; float w = Mathf.Max((showFonts ? 380 : 230) * u, names.Max(q => rowStyle.CalcSize(new GUIContent(q)).x) + 64 * u), line = 36 * u, h = names.Length * line + 62 * u;
        float x = menuLeft + menuW + 8 * u; if (x + w > Screen.width - 6 * u) x = menuLeft - w - 8 * u; if (x < 6 * u) x = menuLeft + menuW - w - 20 * u; float y = Mathf.Clamp(popRow.valueAt.y - 40 * u, 8 * u, Mathf.Max(8 * u, Screen.height - h - 8 * u));
        Hot(new Rect(0, 0, Screen.width, Screen.height), null, () => popRow = null); Hot(new Rect(x, y, w, h), null, () => { });   // a click beside the list closes it
        Fill(new Rect(x, y, w, h), new Color(0.04f, 0.05f, 0.08f, 0.97f)); Fill(new Rect(x, y, w, 3 * u), accent); Draw(new Rect(x + 16 * u, y + 8 * u, w, 26 * u), popRow.label.ToUpper(), accent, TextAnchor.MiddleLeft, 14 * u, true);
        for (int i = 0; i < names.Length; i++)
        {
            var r = new Rect(x + 8 * u, y + 36 * u + i * line, w - 16 * u, line - 3 * u); bool me = i == popAt, can = Can(popRow, i); if (me) Fill(r, Chosen(0.3f)); if (i == now && !(me && styling)) Fill(new Rect(r.x, r.y + 5 * u, 4 * u, r.height - 10 * u), accent);
            if (showFonts) { if (fontsHere[i] == "Default" && styling && raceFace != null) rowStyle.font = raceFace; else rowStyle.font = FontOf(fontsHere[i]); }   // each name in its own lettering
            Draw(new Rect(r.x + 14 * u, r.y, r.width, r.height), names[i], !can ? new Color(0.5f, 0.52f, 0.56f) : me || i == now ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 18 * u, me || i == now); int k = i; if (can) Hot(r, () => popAt = k, () => { popAt = k; TakeChoice(); });
        }
        Face(true);
        Keys(new Rect(x + 16 * u, y + h - 26 * u, w, 22 * u), "A / Enter: choose    B / Esc: back", dim, TextAnchor.MiddleLeft, 12 * u);
    }

    static void SetupChoices()
    {
        Action<string, Func<string[]>, Func<int>, Action<int>> set = (label, list, now, pick) => { var r = rows.FirstOrDefault(q => q.label == label); if (r == null) { I.Logger.LogError("Choices: no option " + label); return; } r.list = list; r.now = now; r.pick = pick; };
        set("Preset", () => presetNames, () => PresetNow, UsePreset); rows.First(q => q.label == "Preset").can = k => k > 0 || PresetNow == 0 || PresetLook(0) != null;
        set("Textures", () => new[] { "LOWEST", "LOW", "MEDIUM", "HIGH", "BEST" }, rows.First(q => q.label == "Textures").at, k => { pickedTex = k; pickedTexAt = Time.unscaledTime; });
        set("Aspect ratio", () => Shapes().ToArray(), () => Shapes().IndexOf(ShapeOf(ShownSize())), k => PickSize(SizesIn(Shapes()[k])[0]));
        set("Screen resolution", () => SizesIn(ShapeOf(ShownSize())).Select(i => { var v = SizeOf(i); return v.x + " x " + v.y + (i == 0 ? " (MONITOR)" : ""); }).ToArray(), () => Mathf.Max(0, SizesIn(ShapeOf(ShownSize())).FindIndex(i => SizeOf(i) == SizeOf(ShownSize()))), k => PickSize(SizesIn(ShapeOf(ShownSize()))[k]));
        Action after = () => { StartCost(); UpdateRenderScale(); };
        set("Upscaling quality", () => modeNames.Select(q => q.ToUpper()).ToArray(), () => UpscalerMode.Value, k => { UpscalerMode.Value = k; after(); });
        int[] models = { 0, 11, 12, 13 }; set("DLSS model", () => new[] { "AUTOMATIC", "K (DLSS 4)", "L (DLSS 4.5)", "M (DLSS 4.5)" }, () => Mathf.Max(0, Array.IndexOf(models, DlssPreset.Value)), k => { DlssPreset.Value = models[k]; after(); });
        set("Low latency", () => latencyNames, () => LatencyMode.Value, k => { StartCost(); LatencyMode.Value = k; });
        set("On-screen numbers", () => new[] { "OFF", "FPS", "FPS + LOWS", "FULL" }, () => PerfLevel.Value, k => { PerfLevel.Value = k; nextSum = 0; }); int[] secs = { 2, 5, 10, 20 }; set("Graph length", () => secs.Select(q => q + " SECONDS").ToArray(), () => Mathf.Max(0, Array.IndexOf(secs, GraphSeconds.Value)), k => GraphSeconds.Value = secs[k]);
        set("Position", () => corners, () => PerfCorner.Value, k => PerfCorner.Value = k); set("Font", () => fontsHere, () => Mathf.Max(0, Array.IndexOf(fontsHere, LookFont.Value)), k => LookFont.Value = fontsHere[k]);
        set("Color", () => colourNames.Take(OwnIndex).Concat(new[] { "YOUR OWN..." }).ToArray(), () => LookColour.Value, k => LookColour.Value = k); set("Menu position", () => sideNames, () => LookSide.Value, k => LookSide.Value = k);
        // two choices need no list: A flips them. Longer ones open it.
        foreach (var r in rows.Where(q => q.list != null && q.press == null)) { var me = r; r.press = () => { if (me.list().Length > 2) OpenChoices(me); else Step(me, 1, true); }; }
    }

    IEnumerator ChoiceTest()
    {
        W("  CHOICES lists: " + string.Join("; ", rows.Where(q => q.list != null).Select(q => q.label + "=" + q.list().Length + (q.now() >= 0 && q.now() < q.list().Length ? "" : " BAD")))); W("  CHOICES several values but no list: " + string.Join(", ", rows.Where(q => q.change != null && q.list == null && q.type == null && q.value() != "ON" && q.value() != "OFF").Select(q => q.label)));
        string my = MyGraphics.Value; var before = ReadLook(GraphicsEditor.CurrentSettings); var p = rows.First(q => q.label == "Preset"); page = 0; selected = rows.IndexOf(p); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); string start = p.value();
        p.press(); popAt = 4; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "choices.png")); yield return new WaitForSecondsRealtime(0.4f); W("  CHOICES open on BEST LOOKING, nothing changed yet=" + SameLook(ReadLook(GraphicsEditor.CurrentSettings), before)); TakeChoice(); yield return new WaitForSecondsRealtime(0.3f); W("  CHOICES picked: " + p.value());
        Step(p, 1, true); W("  CHOICES one more to the right goes round to: " + p.value() + " (started at " + start + ") same settings=" + SameLook(ReadLook(GraphicsEditor.CurrentSettings), before)); Step(p, -1, false); W("  CHOICES holding left at the start stays: " + p.value()); Step(p, -1, true); W("  CHOICES a new press left goes to: " + p.value()); UsePreset(0); yield return new WaitForSecondsRealtime(0.3f); OpenMenu(false); MyGraphics.Value = my;
    }
}
