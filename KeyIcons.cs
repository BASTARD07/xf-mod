using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Shortcuts as pictures of the buttons, in the way the hints at the bottom show them: a key, or two buttons with a plus between them.
public partial class XFPerfFix
{
    static readonly Color padCap = new Color(0.34f, 0.37f, 0.44f), padDark = new Color(0.16f, 0.17f, 0.21f), keyCap = new Color(0.86f, 0.88f, 0.92f);
    float CapIcon(string text, float x, float mid, float s, bool draw, bool pad)
    {
        float w = Mathf.Max(s, TextWidth(text, s * 0.6f, true) + s * 0.5f); if (draw) { var r = new Rect(x, mid - s / 2, w, s); Cap(r, pad ? padCap : keyCap); Draw(r, text, pad ? Color.white : new Color(0.1f, 0.11f, 0.14f), TextAnchor.MiddleCenter, s * 0.6f, true); } return w;
    }
    // One button of the controller by its name in the game. Says how wide it is.
    float PadIcon(string name, float x, float mid, float s, bool draw)
    {
        bool ps = padKind == 1; var r = new Rect(x, mid - s / 2, s, s); Action<float, float, float, float, Color> bar = (cx, cy, w, h, c) => Flat(new Rect(Mathf.Round(r.x + (cx - w / 2) * s), Mathf.Round(r.y + (cy - h / 2) * s), Mathf.Max(1, Mathf.Round(w * s)), Mathf.Max(1, Mathf.Round(h * s))), c);
        switch (name)
        {
            case "A": case "B": case "X": case "Y": { bool was = padNow; padNow = true; float w = Button(name + " /", x, mid, s, draw); padNow = was; return w; }
            case "L1": return CapIcon(ps ? "L1" : "LB", x, mid, s, draw, true); case "R1": return CapIcon(ps ? "R1" : "RB", x, mid, s, draw, true); case "L2": return CapIcon(ps ? "L2" : "LT", x, mid, s, draw, true);
            case "LeftAnalogPress": case "RightAnalogPress": if (draw) { Stamp(r, new Color(0.62f, 0.66f, 0.74f), "disc"); Stamp(new Rect(r.x + s * 0.09f, r.y + s * 0.09f, s * 0.82f, s * 0.82f), padDark, "disc"); Draw(r, (name[0] == 'L' ? "L" : "R") + (ps ? "3" : "S"), Color.white, TextAnchor.MiddleCenter, s * 0.5f, true); } return s;
            case "Select": if (ps) return CapIcon("SHARE", x, mid, s, draw, true); if (draw) { Stamp(r, padCap, "disc"); foreach (var o in new[] { new Vector2(0.42f, 0.42f), new Vector2(0.58f, 0.58f) }) { bar(o.x, o.y, 0.34f, 0.34f, Color.white); bar(o.x, o.y, 0.2f, 0.2f, padCap); } } return s;
            case "Start": if (ps) return CapIcon("OPTIONS", x, mid, s, draw, true); if (draw) { Stamp(r, padCap, "disc"); for (int i = 0; i < 3; i++) bar(0.5f, 0.35f + i * 0.15f, 0.44f, 0.07f, Color.white); } return s;
        }
        if (draw) { var soft = new Color(0.45f, 0.48f, 0.56f); Stamp(r, padDark, "disc"); bar(0.5f, 0.5f, 0.22f, 0.7f, soft); bar(0.5f, 0.5f, 0.7f, 0.22f, soft); if (name == "D_Up") bar(0.5f, 0.27f, 0.22f, 0.24f, Color.white); else if (name == "D_Down") bar(0.5f, 0.73f, 0.22f, 0.24f, Color.white); else if (name == "D_Left") bar(0.27f, 0.5f, 0.24f, 0.22f, Color.white); else bar(0.73f, 0.5f, 0.24f, 0.22f, Color.white); } return s;
    }
    // The shortcut of an option. both: the key and the buttons, as in the list of shortcuts; otherwise only what fits the device in hand.
    float KeyIcons(Quick q, float x, float mid, float s, bool draw, bool both)
    {
        if (q == null) return 0; float from = x; bool pad = q.pad != "" && (both || padNow), key = q.key != KeyCode.None && (both || !pad); var soft = new Color(0.78f, 0.81f, 0.87f);
        if (key) x += CapIcon(KeyWord(q.key), x, mid, s, draw, false); if (key && pad) { float w = TextWidth("or", s * 0.7f, false); if (draw) Draw(new Rect(x + s * 0.35f, mid - s, w + s, s * 2), "or", soft, TextAnchor.MiddleLeft, s * 0.7f); x += w + s * 0.7f; }
        if (pad) { var v = q.pad.Split('+'); if (v.Length == 2) { x += PadIcon(v[0], x, mid, s, draw); if (draw) { float a = s * 0.3f, t = Mathf.Max(1, Mathf.Round(s * 0.09f)); Flat(new Rect(Mathf.Round(x + s * 0.13f), Mathf.Round(mid - t / 2), Mathf.Round(a), t), soft); Flat(new Rect(Mathf.Round(x + s * 0.13f + a / 2 - t / 2), Mathf.Round(mid - a / 2), t, Mathf.Round(a)), soft); } x += s * 0.56f; x += PadIcon(v[1], x, mid, s, draw); } }
        return x - from;
    }

    // Every kind of button on two pages and in the list, for both kinds of controller and for the keyboard.
    IEnumerator KeyIconTest()
    {
        var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); string store = ShortStore.Value; Config.SaveOnConfigSet = false; string[] tries = { "Select+A", "Select+B", "L2+X", "LeftAnalogPress+Y", "RightAnalogPress+L1", "Select+R1", "L2+D_Up", "Select+D_Down", "LeftAnalogPress+D_Left", "Select+D_Right", "L2+Start" }; foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; }
        int n = 0; foreach (int p in new[] { 1, PracticePage }) { page = p; SetAll(p, true); foreach (var r in rows.Where(q => q.page == p && q.folder == null && q.label != "").Take(24).ToList()) { var q = QuickOf(r, true); if (q == null) continue; q.pad = tries[n % tries.Length]; q.key = n % 3 == 0 ? KeyCode.F + n % 7 : KeyCode.None; n++; } } W("  KEYICONS given " + n);
        foreach (string kind in new[] { "ps", "xbox", "keys" }) { testPad = kind != "keys"; testKind = kind == "xbox" ? 0 : 1; page = 1; PageChanged(); selected = FirstOn(1); OpenMenu(true); yield return StyleShot("icons_" + kind); page = ShortPage; SetAll(ShortPage, true); PageChanged(); selected = FirstOn(ShortPage); yield return StyleShot("icons_list_" + kind); }
        OpenMenu(false); testPad = null; testKind = -1; foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = store; Config.SaveOnConfigSet = true; W("  KEYICONS shortcuts as before=" + quicks.Count(q => q.key != KeyCode.None || q.pad != ""));
    }
}
