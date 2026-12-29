using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// A shortcut for anything in the menu: point at it and press a free key, or hold a controller button and press another. The same key again takes it away.
public partial class XFPerfFix
{
    static readonly Dictionary<string, string> knownRows = new Dictionary<string, string> { { "Change car", "car" }, { "Pick a track", "track" }, { "Song list", "songs" }, { "Story calendar", "days" }, { "Next song", "next" }, { "Previous song", "prev" }, { "Reset position", "back" }, { "Add to playlist", "keep" }, { "Mark a section", "section" }, { "Back to section start", "sectionback" }, { "Delete this section", "sectionstop" }, { "Rewind", "rewind" } };
    static readonly KeyCode[] menuKeys = { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Tab, KeyCode.Q, KeyCode.E, KeyCode.C, KeyCode.R, KeyCode.F, KeyCode.G, KeyCode.Backspace, KeyCode.Delete, KeyCode.KeypadEnter, KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.AltGr, KeyCode.LeftWindows, KeyCode.RightWindows, KeyCode.CapsLock, KeyCode.Numlock, KeyCode.ScrollLock, KeyCode.Print, KeyCode.SysReq, KeyCode.Pause, KeyCode.Menu };
    static string openPad; static KeyCode openKey, moveKey; static float moveUntil; static string movePad;
    static string RowId(Row r) { return "row:" + r.page + "/" + r.section + "/" + r.label; }
    static Quick QuickOf(Row r, bool make)
    {
        string id; if (r.page == ShortPage) return quicks.FirstOrDefault(q => q.row == r); if (knownRows.TryGetValue(r.label, out id)) return quicks.FirstOrDefault(q => q.id == id); if (r.page == 2 && r.section == "PERFORMANCE DISPLAY" && r.label == "On-screen numbers") return quicks.FirstOrDefault(q => q.id == "perf");
        id = RowId(r); var have = quicks.FirstOrDefault(q => q.id == id); if (have != null || !make) return have; return MakeRowQuick(r);
    }
    static Quick MakeRowQuick(Row r)
    {
        var me = new Quick { id = RowId(r), label = r.label.Trim(), help = r.help, why = () => r.hide != null && r.hide() ? "This option isn't available right now." : null, go = () => UseRow(r) }; quicks.Add(me);
        me.row = new Row { page = ShortPage, section = "FROM THE MENU", label = me.label, help = "You added this one yourself. Add more by selecting any option and pressing a free key.", hide = () => me.key == KeyCode.None && me.pad == "" && binding != me, value = () => binding == me ? "PRESS IT NOW..." : ShortText(me), press = () => { binding = me; bindSaid = null; }, reset = () => { me.key = KeyCode.None; me.pad = ""; SaveShortcuts(); } }; rows.Add(me.row); return me;
    }
    static bool IsSwitch(Row r) { if (r.change == null) return false; string v = r.value(); return v == "ON" || v == "OFF"; }
    // What a shortcut does: a switch is switched, a list opens, an action happens, and anything with more choices opens the menu right there.
    static void UseRow(Row r)
    {
        if (r.label == MeasureLabel) { page = 0; selected = FirstOn(0); I.OpenMenu(true); SetFilter(1); selected = rows.IndexOf(r); PageChanged(); r.press(); return; }   // it stands in the list by cost and needs the menu to stay open
        if (IsSwitch(r)) { r.change(r.value() == "ON" ? -1 : 1); Toast("INFO", r.label.Trim() + ": " + r.value()); return; } page = r.page; selected = rows.IndexOf(r); I.OpenMenu(true); if (r.change != null || r.press == null || r.page == 3) return;
        float before = tellAt; r.press(); if (tellAt != before && tellKind != Tell.Ask && menuOpen && !AnyOverlay) { bool no = tellKind == Tell.No; I.OpenMenu(false); Toast(no ? "NOT POSSIBLE" : "INFO", tellText); return; } if (tellAt != before && tellKind == Tell.Ask || ShelfAsked("reset")) return; if (AnyOverlay) openedByKey = true; else if (menuOpen && page == r.page && binding == null && typing == null) { I.OpenMenu(false); Toast("INFO", r.label.Trim()); }
    }
    static string moveFor;
    static void SayBind(string s, Tell kind = Tell.Done, string title = "KEY SAVED") { bindSaid = s; bindSaidAt = Time.unscaledTime; Bubble(kind, title, s, kind == Tell.Ask ? 6f : 4.5f); }
    // The free key that was just pressed, if any. False when the key belongs to the menu.
    static bool FreeKey(string pad, out KeyCode k) { k = KeyCode.None; if (pad != null) return true; if (Input.anyKeyDown || testKey != KeyCode.None) foreach (var t in keysToTry) if (Pressed(t)) { k = t; break; } return k != KeyCode.None && !Reserved(k) && !menuKeys.Contains(k); }
    static bool GameKey(KeyCode k) { if (k == KeyCode.None || !GameUses(k) && !moveKeys.Contains(k)) return false; SayBind(KeyWord(k) + " is used by the game itself. Pick another key.", Tell.No, "NOT POSSIBLE"); return true; }
    // True when a key pressed in the menu was used for this.
    static bool PointBind(string pad)
    {
        KeyCode k; if (selected < 0 || selected >= rows.Count || rows[selected].folder != null || !Shown(rows[selected]) || !FreeKey(pad, out k)) return false; if (k != KeyCode.None && k == openKey) { openKey = KeyCode.None; I.OpenMenu(false); return true; }   // the key that opened this page closes it
        if (pad != null && pad == openPad) { openPad = null; I.OpenMenu(false); return true; } if (GameKey(k)) return true; if (rows[selected].page == ShortPage && QuickOf(rows[selected], false) == null) return false; var q = QuickOf(rows[selected], true); return q != null && GiveKey(q, k, pad);
    }
    static bool GiveKey(Quick q, KeyCode k, string pad)
    {
        string name = pad == null ? KeyWord(k) : PadText(pad); if (k != KeyCode.None && q.key == k || pad != null && q.pad == pad) { if (pad == null) q.key = KeyCode.None; else q.pad = ""; SaveShortcuts(); SayBind(name + " no longer does \"" + q.label + "\".", Tell.Done, "KEY REMOVED"); return true; }
        var other = quicks.FirstOrDefault(z => z != q && (k != KeyCode.None ? z.key == k : z.pad == pad)); if (other != null && !(Time.unscaledTime < moveUntil && moveKey == k && movePad == pad && moveFor == ChosenPlace)) { moveKey = k; movePad = pad; moveFor = ChosenPlace; moveUntil = Time.unscaledTime + 6f; SayBind(name + " already does \"" + other.label + "\". Press it again to move it here.", Tell.Ask, "ALREADY IN USE"); return true; }
        if (other != null) { if (pad == null) other.key = KeyCode.None; else other.pad = ""; } moveUntil = 0; if (pad == null) q.key = k; else q.pad = pad; SaveShortcuts(); SayBind(name + " now does \"" + q.label + "\". Press it here again to remove it."); return true;
    }
    static string KeyTag(Quick q) { return q == null || q.key == KeyCode.None && q.pad == "" ? null : padNow && q.pad != "" ? PadText(q.pad) : q.key != KeyCode.None ? KeyWord(q.key) : null; }

    // ------------------------------------------------------------ a key for a single car: changes to it at once, without any menu
    static Quick CarQuick(int x, int y, bool make)
    {
        string id = "car:" + x + "." + y; var q = quicks.FirstOrDefault(z => z.id == id); if (q != null || !make || x < 0 || x >= carNames.Length || y < 0 || y >= carNames[x].Length) return q; string key = x + "," + y, name = x == 0 && y == 5 ? "Your story car" : CarPart(x, y, 0) + ", " + CarPart(x, y, 1);
        var me = new Quick { id = id, label = name, help = "Switches to this car right away. Only works in practice.", why = () => !CarOpen(x) ? "This car is still locked." : CanSwap ? null : GamePaused ? "Close the game's pause menu first." : "You can only change cars in practice." }; me.go = () => { PracticeCar.Value = key; I.StartCoroutine(I.SwapCar()); }; quicks.Add(me);
        me.row = new Row { page = ShortPage, section = "CARS", label = name, help = me.help + " To add more, select a car in the car list and press a key.", hide = () => me.key == KeyCode.None && me.pad == "" && binding != me, value = () => binding == me ? "PRESS IT NOW..." : ShortText(me), press = () => { binding = me; bindSaid = null; }, reset = () => { me.key = KeyCode.None; me.pad = ""; SaveShortcuts(); } }; rows.Add(me.row); return me;
    }
    static bool PointCar(string pad) { KeyCode k; if (!FreeKey(pad, out k) || k != KeyCode.None && k == openKey) return false; if (GameKey(k)) return true; int x = CarsInReach()[carX]; var q = CarQuick(x, carY, true); return q != null && GiveKey(q, k, pad); }

    // A small empty key with a plus: this can have a key of its own.
    static void EmptyKey(Rect r, float u) { var c = new Color(1, 1, 1, 0.6f); float t = Mathf.Max(1, 1.5f * u), low = 3 * u; Fill(new Rect(r.x + t, r.y, r.width - 2 * t, t), c); Fill(new Rect(r.x, r.y + t, t, r.height - 2 * t), c); Fill(new Rect(r.xMax - t, r.y + t, t, r.height - 2 * t), c); Fill(new Rect(r.x + t, r.yMax - low, r.width - 2 * t, low), c); float cy = r.y + (r.height - low) / 2 + t * 0.5f, arm = 3.5f * u; Fill(new Rect(r.center.x - arm, cy - t / 2, arm * 2, t), c); Fill(new Rect(r.center.x - t / 2, cy - arm, t, arm * 2), c); }
    static string RowKey(Row r) { return r.page == ShortPage ? null : KeyTag(QuickOf(r, false)); }
}
