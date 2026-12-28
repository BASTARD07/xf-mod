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
        var me = new Quick { id = RowId(r), label = r.label.Trim(), help = r.help, why = () => r.hide != null && r.hide() ? "This option is not available right now." : null, go = () => UseRow(r) }; quicks.Add(me);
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
        if (other != null) { if (pad == null) other.key = KeyCode.None; else other.pad = ""; } moveUntil = 0; if (pad == null) q.key = k; else q.pad = pad; SaveShortcuts(); SayBind(name + " now does \"" + q.label + "\". Press it here again to take it away."); return true;
    }
    static string KeyTag(Quick q) { return q == null || q.key == KeyCode.None && q.pad == "" ? null : padNow && q.pad != "" ? PadText(q.pad) : q.key != KeyCode.None ? KeyWord(q.key) : null; }

    // ------------------------------------------------------------ a key for a single car: changes to it at once, without any menu
    static Quick CarQuick(int x, int y, bool make)
    {
        string id = "car:" + x + "." + y; var q = quicks.FirstOrDefault(z => z.id == id); if (q != null || !make || x < 0 || x >= carNames.Length || y < 0 || y >= carNames[x].Length) return q; string key = x + "," + y, name = x == 0 && y == 5 ? "Your story car" : CarPart(x, y, 0) + ", " + CarPart(x, y, 1);
        var me = new Quick { id = id, label = name, help = "Changes to this car at once. Works in practice.", why = () => !CarOpen(x) ? "This car is still locked." : CanSwap ? null : "Changing cars works in practice only." }; me.go = () => { PracticeCar.Value = key; I.StartCoroutine(I.SwapCar()); }; quicks.Add(me);
        me.row = new Row { page = ShortPage, section = "CARS", label = name, help = me.help + " To add more, point at a car in the car list and press a key.", hide = () => me.key == KeyCode.None && me.pad == "" && binding != me, value = () => binding == me ? "PRESS IT NOW..." : ShortText(me), press = () => { binding = me; bindSaid = null; }, reset = () => { me.key = KeyCode.None; me.pad = ""; SaveShortcuts(); } }; rows.Add(me.row); return me;
    }
    static bool PointCar(string pad) { KeyCode k; if (!FreeKey(pad, out k) || k != KeyCode.None && k == openKey) return false; if (GameKey(k)) return true; int x = CarsInReach()[carX]; var q = CarQuick(x, carY, true); return q != null && GiveKey(q, k, pad); }

    // A small empty key with a plus: this can have a key of its own.
    static void EmptyKey(Rect r, float u) { var c = new Color(1, 1, 1, 0.6f); float t = Mathf.Max(1, 1.5f * u), low = 3 * u; Fill(new Rect(r.x + t, r.y, r.width - 2 * t, t), c); Fill(new Rect(r.x, r.y + t, t, r.height - 2 * t), c); Fill(new Rect(r.xMax - t, r.y + t, t, r.height - 2 * t), c); Fill(new Rect(r.x + t, r.yMax - low, r.width - 2 * t, low), c); float cy = r.y + (r.height - low) / 2 + t * 0.5f, arm = 3.5f * u; Fill(new Rect(r.center.x - arm, cy - t / 2, arm * 2, t), c); Fill(new Rect(r.center.x - t / 2, cy - arm, t, arm * 2), c); }
    static string RowKey(Row r) { return r.page == ShortPage ? null : KeyTag(QuickOf(r, false)); }

    IEnumerator PointTest()
    {
        page = MusicPage; selected = rows.FindIndex(q => q.page == MusicPage); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); W("  POINT music page: " + string.Join(" | ", rows.Where(q => q.page == MusicPage).GroupBy(q => q.section).Select(q => q.Key + ": " + string.Join(", ", q.Select(z => z.label))))); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "musicpage.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        string keep = ShortStore.Value; var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } Action<string> at = l => { var r = rows.First(q => q.label == l && q.page != ShortPage); page = r.page; selected = rows.IndexOf(r); PageChanged(); }; yield return null; OpenMenu(true);
        at("Infinite hull"); yield return null; yield return TapKey(KeyCode.J); W("  POINT J on Infinite hull: " + bindSaid + " tag=" + RowKey(rows[selected])); yield return TapKey(KeyCode.W); W("  POINT W: " + bindSaid); yield return TapKey(KeyCode.Alpha3); W("  POINT 3: " + bindSaid); at("Song pairs"); yield return TapKey(KeyCode.K); W("  POINT K on Song pairs: " + bindSaid); at("Top speed"); yield return TapKey(KeyCode.K); string first = bindSaid; bool notYet = QuickOf(rows[selected], false) == null || QuickOf(rows[selected], false).key == KeyCode.None; yield return TapKey(KeyCode.K); W("  POINT K on Top speed: " + first + " | moved at once=" + !notYet + " | again: " + bindSaid); at("Song pairs"); yield return TapKey(KeyCode.L); at("Acceleration"); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "point_icon.png")); yield return new WaitForSecondsRealtime(0.4f); at("Infinite hull"); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "point.png")); yield return new WaitForSecondsRealtime(0.4f); string stored = ShortStore.Value; OpenMenu(false);
        yield return TapKey(KeyCode.J); bool on = infHull; string said = toast; yield return TapKey(KeyCode.J); W("  POINT pressing J while playing: " + said + ", again: " + toast + " | worked=" + (on && !infHull)); yield return TapKey(KeyCode.L); bool open = menuOpen && pairGrid; yield return TapKey(KeyCode.L); W("  POINT L opens the pairs=" + open + ", L again closes=" + !menuOpen); yield return TapKey(KeyCode.K); W("  POINT K opens the menu on: " + (menuOpen ? rows[selected].label : "nothing")); yield return TapKey(KeyCode.K); W("  POINT K again: menu open=" + menuOpen + ", still set=" + (quicks.First(q => q.label == "Top speed").key == KeyCode.K));
        page = 1; OpenMenu(true); at("Infinite hull"); tryPad = "Select+X"; yield return null; yield return null; string p1 = bindSaid; at("Infinite fuel"); tryPad = "L2+X"; yield return null; yield return null; string p2 = bindSaid; stored = ShortStore.Value; OpenMenu(false); yield return null; tryPad = "Select+X"; yield return null; yield return null; string p3 = toast; tryPad = "L2+X"; yield return null; yield return null; W("  POINT controller: " + p1 + " | " + p2 + " | pressed: " + p3 + ", " + toast + " | old setting read as " + PadText(GoodPad("X"))); infHull = infFuel = false;
        page = 3; OpenMenu(true); OpenGrid(); OpenCarGrid(); carX = Mathf.Min(1, OpenCars.Count - 1); carY = 2; yield return TapKey(KeyCode.N); string b1 = bindSaid; carX = 0; carY = 0; tryPad = "Select+Y"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "point_cars.png")); yield return new WaitForSecondsRealtime(0.4f); W("  POINT cars: " + b1 + " | " + bindSaid + " | list still open=" + (menuOpen && carGrid)); stored = ShortStore.Value; OpenMenu(false); yield return TapKey(KeyCode.N); W("  POINT car key in the menu: " + toast);
        string pc = PracticeCar.Value; int pr = PracticeRacers.Value; PracticeCar.Value = "0,0"; PracticeRacers.Value = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float c0 = Time.unscaledTime; while (Time.unscaledTime - c0 < 12f && !CanSwap) yield return null; yield return new WaitForSecondsRealtime(1f); string from = MyCar.CarName; float c1 = Time.unscaledTime; yield return TapKey(KeyCode.N); while (swapping) yield return null; yield return new WaitForSecondsRealtime(0.5f); string to1 = MyCar.CarName; bool never = !menuOpen; tryPad = "Select+Y"; yield return null; yield return null; while (swapping) yield return null; yield return new WaitForSecondsRealtime(0.5f); W("  POINT while racing: " + from + " > " + to1 + " > " + MyCar.CarName + ", menu never opened=" + never); PracticeCar.Value = pc; PracticeRacers.Value = pr; yield return TravelNow("MENU - MAIN MENU", null);
        foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } LoadShortcuts(stored); W("  POINT after starting again: " + string.Join(", ", quicks.Where(q => q.key != KeyCode.None || q.pad != "").Select(q => q.label + "=" + ShortText(q)))); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = keep;
    }
}
