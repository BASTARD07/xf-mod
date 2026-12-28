using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Finding an option by typing. On a controller the letters are on the screen. Small typing mistakes are forgiven, and other names for the same thing are understood.
public partial class XFPerfFix
{
    static bool searching, searchPad, searchInList, searchAsk, viewClean; static string searchText = "", searchedFor; static int searchAt, keyAt; static float keyMid; static float viewSince; static List<Row> found = new List<Row>(); 
    // The letters for a controller, laid out like a keyboard: every row a little further in, delete on the right, space below. Widths are in keys, ten to a row.
    struct PadKey { public char c; public float x, w; public int row; public float Mid { get { return x + w / 2; } } } static readonly PadKey[] padKeys = MakePad();
    static PadKey[] MakePad()
    {
        var l = new List<PadKey>(); string[] lines = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" }; float[] start = { 0f, 0.5f, 1f }; for (int j = 0; j < 3; j++) for (int i = 0; i < lines[j].Length; i++) l.Add(new PadKey { c = lines[j][i], x = start[j] + i, w = 1, row = j }); l.Add(new PadKey { c = '<', x = 8, w = 2, row = 2 }); l.Add(new PadKey { c = '_', x = 2, w = 6, row = 3 }); return l.ToArray();
    }
    static int PadAt(char c) { return Array.FindIndex(padKeys, q => q.c == c); }
    static void PadType(char c) { TypeSearch(c == '<' ? '\b' : c == '_' ? ' ' : char.ToLowerInvariant(c)); }
    // Sideways goes round within the row. Up and down go to the key that is really above or below, and remember the column, so going down to the space bar and up again leads back.
    static void PadSide(int d) { int row = padKeys[keyAt].row, first = Array.FindIndex(padKeys, q => q.row == row), n = padKeys.Count(q => q.row == row); keyAt = first + (keyAt - first + d + n) % n; keyMid = padKeys[keyAt].Mid; }
    static bool PadUpDown(int d)
    {
        int row = padKeys[keyAt].row + d; if (row > 3) return false; if (row < 0) return true; int best = -1; float least = 99; for (int i = 0; i < padKeys.Length; i++) { var k = padKeys[i]; if (k.row != row) continue; float off = Mathf.Max(0, Mathf.Abs(k.Mid - keyMid) - (k.w - 1) / 2); if (off < least - 0.01f) { least = off; best = i; } } keyAt = best; return true;
    }
    static Rect searchField;
    static string PageName(Row r) { return r.page < pages.Length ? pages[r.page] : r.page == FixPage ? "MOD > EVERY CHANGE" : r.page == LookPage ? "MOD > LOOK" : "MOD"; }
    // First what fits every word that matters, then, if that is little, what comes close to it. foundSure: how many are of the first kind.
    static int foundSure;
    static List<Row> Find(string text)
    {
        foundSure = 0; var words = WordBook.Words(text); if (words.Length == 0) return new List<Row>(); var good = new List<KeyValuePair<Row, int>>(); var close = new List<KeyValuePair<Row, int>>();
        foreach (var r in rows) { if (r.page == ShortPage || r.folder != null || r.hide != null && r.hide() && r.label != MeasureLabel) continue; bool sure; int all = WordBook.Score(words, r.label, r.section, PageName(r), r.help, out sure); if (r.page == FixPage) all = all * 6 / 10; if (all > 0) (sure ? good : close).Add(new KeyValuePair<Row, int>(r, all)); }
        Func<List<KeyValuePair<Row, int>>, int, List<Row>> best = (l, n) => l.OrderByDescending(q => q.Value).ThenBy(q => rows.IndexOf(q.Key)).Select(q => q.Key).Take(n).ToList(); var list = best(good, 9); foundSure = list.Count; if (list.Count < 3) list.AddRange(best(close, 5)); return list;
    }
    static void OpenSearch(bool pad) { EndCompare(); searching = true; searchPad = pad; searchInList = false; searchText = ""; searchedFor = null; searchAt = 0; keyAt = PadAt('G'); keyMid = padKeys[keyAt].Mid; found.Clear(); }
    static void GoFound(int i) { if (i < 0 || i >= found.Count) return; var r = found[i]; searching = false; page = r.page; SetFilter(r.label == MeasureLabel ? 1 : 0); selected = rows.IndexOf(r); PageChanged(); flashRow = r; flashAt = Time.unscaledTime; }
    static Row flashRow; static float flashAt = -9;   // the row that was found lights up for a moment
    static void TypeSearch(char c) { if (c == '\b') searchText = searchText.Length > 0 ? searchText.Substring(0, searchText.Length - 1) : ""; else if (!char.IsControl(c) && searchText.Length < 34 && (c != ' ' || searchText.Length > 0)) searchText += c; }
    // The game's own buttons also lie on normal keys: Backspace is its B, which closed the search in the middle of a word. While typing, a key is only a key, and buttons count only from a real controller.
    static bool oldTyping; static bool TypingNow { get { return !oldTyping && (searching || naming || typing != null); } }
    static bool FromKeys(Rewired.Player p, string button) { try { return p.IsCurrentInputSource(button, Rewired.ControllerType.Keyboard); } catch { return false; } }
    static bool FromPad(Rewired.Player p, string button) { try { return p.IsCurrentInputSource(button, Rewired.ControllerType.Joystick); } catch { return false; } } static int PadHeld(Rewired.Player p, string button) { return p.GetButton(button) && FromPad(p, button) ? 1 : 0; }
    // VIEW tapped alone opens it. Held with another button it is a shortcut, as before.
    static void WatchView(Rewired.Player p) { if (p.GetButtonDown("Select")) { viewClean = !TypingNow || FromPad(p, "Select"); viewSince = Time.unscaledTime; } if (viewClean && padButtons.Any(b => p.GetButtonDown(b))) viewClean = false; if (p.GetButtonUp("Select") && viewClean && Time.unscaledTime - viewSince < 0.45f) searchAsk = true; }
    static bool UpdateSearch(float x, float y, bool ok, bool back, bool erase, bool space, int turn)
    {
        bool ask = searchAsk; searchAsk = false; if (AnyOverlay || popRow != null || typing != null || binding != null || wheelOpen) { searching = false; return false; } bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (!searching) { if (ask) { OpenSearch(true); return true; } if (ctrl && Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Slash) || Input.inputString.IndexOf('/') >= 0 || Input.GetMouseButtonDown(0) && searchField.Contains(MouseAt)) { OpenSearch(false); return true; } return false; }
        if (ask) { searching = false; return true; } string keys = Input.inputString; if (keys.Length > 0) { searchPad = false; foreach (char c in keys) if (c != '\r' && c != '\n' && !(c == '/' && searchText == "")) TypeSearch(c); }
        if (Input.GetKeyDown(KeyCode.Escape) || back) { searching = false; return true; } bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); if (Input.GetKey(KeyCode.DownArrow)) y = 1; if (Input.GetKey(KeyCode.UpArrow)) y = -1; int sy = HoldStep(navY, y), sx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x);
        if (!searchPad && (ok || Mathf.Abs(x) > 0.5f && !Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow))) searchPad = true;
        if (searchPad)
        {
            if (erase) TypeSearch('\b'); if (space) TypeSearch(' '); if (turn != 0 && found.Count > 0) searchInList = turn > 0;
            if (searchInList) { if (found.Count == 0) searchInList = false; else { if (sy != 0) { searchAt += sy; if (searchAt < 0) { searchAt = 0; searchInList = false; } searchAt = Mathf.Min(searchAt, found.Count - 1); } if (ok) { GoFound(searchAt); return true; } } }
            else { if (sx != 0) PadSide(sx); if (sy != 0 && !PadUpDown(sy) && found.Count > 0) { searchInList = true; searchAt = 0; } if (ok) PadType(padKeys[keyAt].c); }
        }
        else if (sy != 0 && found.Count > 0) searchAt = Mathf.Clamp(searchAt + sy, 0, found.Count - 1); if (searchText != searchedFor) { searchedFor = searchText; found = Find(searchText); searchAt = 0; } if (enter) { GoFound(searchAt); return true; }
        if (Input.GetMouseButtonDown(0)) { foreach (var s in spots.ToList()) if (s.click != null && s.r.Contains(MouseAt)) { s.click(); return true; } if (!searchField.Contains(MouseAt)) searching = false; } return true;
    }
    void DrawSearch(float u, Color accent, Color dim)
    {
        float w = 450 * u, x = menuPanel.xMax + 10 * u; if (x + w > Screen.width - 8 * u) x = menuPanel.x - w - 10 * u; if (x < 8 * u) { x = Mathf.Min(menuPanel.xMax - w - 20 * u, Screen.width - w - 8 * u); } float y = menuPanel.y, h = 40 * u; searchField = new Rect(x, y, w, h); bool on = searching; Fill(searchField, new Color(0.04f, 0.05f, 0.08f, on ? 0.97f : 0.72f)); Fill(new Rect(x, y, w, (on ? 3 : 2) * u), on ? accent : new Color(accent.r, accent.g, accent.b, 0.5f)); var t = new Rect(x + 14 * u, y, w - 28 * u, h);
        if (!on) { Keys(t, padNow ? PadNames("Search:  tap VIEW") : "Search the options:  press  /", dim, TextAnchor.MiddleLeft, 15 * u); return; }
        spots.Clear(); float tsize = 18 * u; if (searchText.Length > 20) { float tw = TextWidth(searchText + "|", 18 * u, true); if (tw > t.width) tsize *= t.width / tw; } Draw(t, searchText == "" ? "Type what you are looking for" : searchText + (Time.unscaledTime % 1f < 0.5f ? "|" : " "), searchText == "" ? dim : Color.white, TextAnchor.MiddleLeft, tsize, searchText != ""); float ty = y + h;
        if (searchPad) { float cell = (w - 20 * u) / 10f, ch = 38 * u; Fill(new Rect(x, ty, w, ch * 4 + 12 * u), new Color(0.04f, 0.05f, 0.08f, 0.97f)); for (int i = 0; i < padKeys.Length; i++) { var q = padKeys[i]; var r = new Rect(x + 12 * u + q.x * cell, ty + 6 * u + q.row * ch, q.w * cell - 4 * u, ch - 4 * u); bool me = !searchInList && i == keyAt; Fill(r, me ? Chosen(0.85f) : new Color(1, 1, 1, 0.07f)); Draw(r, q.c == '<' ? "DELETE" : q.c == '_' ? "SPACE" : q.c.ToString(), me ? new Color(0.05f, 0.05f, 0.07f) : Color.white, TextAnchor.MiddleCenter, (q.c == '<' || q.c == '_' ? 12 : 17) * u, true); char c = q.c; Hot(r, null, () => PadType(c)); } ty += ch * 4 + 12 * u; }
        bool hint = foundSure < found.Count; float line = 46 * u, head = hint ? 26 * u : 0, lh = searchText == "" ? 0 : found.Count == 0 ? 40 * u : found.Count * line + 10 * u + head; Fill(new Rect(x, ty, w, lh + 30 * u), new Color(0.04f, 0.05f, 0.08f, 0.97f)); if (searchText != "" && found.Count == 0) Draw(new Rect(x + 14 * u, ty, w - 28 * u, 40 * u), "Nothing found. Try another word.", dim, TextAnchor.MiddleLeft, 16 * u);
        bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; if (hint && searchText != "") Draw(new Rect(x + 14 * u, ty + 5 * u + foundSure * line, w - 28 * u, 24 * u), foundSure == 0 ? "No exact match. Did you mean:" : "Similar:", dim, TextAnchor.MiddleLeft, 14 * u); for (int i = 0; i < found.Count; i++) { var r = found[i]; bool me = i == searchAt && (!searchPad || searchInList); var b = new Rect(x + 6 * u, ty + 5 * u + i * line + (i >= foundSure ? head : 0), w - 12 * u, line - 4 * u); Fill(b, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.05f)); Draw(new Rect(b.x + 10 * u, b.y + 3 * u, b.width - 20 * u, 22 * u), r.label.Trim(), Color.white, TextAnchor.MiddleLeft, 17 * u, me); string v = ""; try { v = r.value == null ? "" : r.value(); } catch { } if (v.Length > 26) v = v.Substring(0, 25) + "..."; Draw(new Rect(b.x + 10 * u, b.y + 3 * u, b.width - 20 * u, 22 * u), v, accent, TextAnchor.MiddleRight, 14 * u); Draw(new Rect(b.x + 10 * u, b.y + 23 * u, b.width - 20 * u, 17 * u), PageName(r) + (r.section.Trim() == "" ? "" : "  >  " + r.section), new Color(0.8f, 0.83f, 0.88f), TextAnchor.MiddleLeft, (FaceIsNarrow ? 14 : 12) * u); int k = i; Hot(b, null, () => GoFound(k)); } rowStyle.wordWrap = wrap;
        Keys(new Rect(x + 14 * u, ty + lh + 2 * u, w - 28 * u, 24 * u), searchPad ? searchInList ? "A / Enter: go there    B / Esc: close" : "A / Enter: type    X / C: delete    B / Esc: close" + (found.Count > 0 ? "    Down: results" : "") : "Enter: go there    Esc: close", dim, TextAnchor.MiddleLeft, 13 * u);
    }

    // Real key presses, sent through Windows and only while the game is in front: typing, deleting one letter, and holding Backspace. First the way it was, then the way it is.
    [System.Runtime.InteropServices.DllImport("user32")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra); [System.Runtime.InteropServices.DllImport("user32")] static extern uint MapVirtualKeyW(uint key, uint kind);
}
