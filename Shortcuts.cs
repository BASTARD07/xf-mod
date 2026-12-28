using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Keys, or the left stick pressed in plus a button, that jump straight to a part of the mod's menu or do one thing at once.
public partial class XFPerfFix
{
    class Quick { public string id, label, help; public Action go; public Func<string> why; public KeyCode key; public string pad = ""; public Row row; }
    const int ShortPage = 12; static ConfigEntry<string> ShortStore; static readonly List<Quick> quicks = new List<Quick>(); static Quick binding; static bool stickIn, openedByKey; static string bindSaid; static float bindSaidAt; static KeyCode testKey;
    static readonly string[] padButtons = { "A", "B", "X", "Y", "L1", "R1", "D_Up", "D_Down", "D_Left", "D_Right", "Start" }; static readonly string[] padWords = { "A", "B", "X", "Y", "LB", "RB", "UP", "DOWN", "LEFT", "RIGHT", "MENU" }, psWords = { "CROSS", "CIRCLE", "SQUARE", "TRIANGLE", "L1", "R1", "UP", "DOWN", "LEFT", "RIGHT", "OPTIONS" };
    // Buttons to hold: each of them gives the whole set of buttons above a second job. The game hardly uses the first one.
    static readonly string[] padHolds = { "Select", "LeftAnalogPress", "RightAnalogPress", "L2" }, holdWords = { "VIEW", "LEFT STICK", "RIGHT STICK", "LT" }, psHolds = { "SHARE", "L3", "R3", "L2" }; static string padHeld, tryPad;
    // Which button is held for a shortcut. As long as one counts as held, every other button is taken for a shortcut and does nothing else, so a wrong "held" makes the whole menu deaf.
    // That happened after switching to another window and back: the letting go never reached the game. So: only a real controller counts, nothing counts after coming back until it was let go once, and in the menu nobody holds a button for longer than a few seconds.
    static string heldWas, testHeld; static float heldSince; static bool heldAway, testAway;
    static string HeldNow(Rewired.Player p)
    {
        if (p == null) return null; if (!Application.isFocused || testAway) heldAway = true; string h = testHeld; if (h == null) { if (p.GetButton("LeftAnalogPress") && p.GetButton("RightAnalogPress")) return null; /* both sticks together open the menu */ foreach (var q in padHolds) if (p.GetButton(q) && FromPad(p, q)) { h = q; break; } }
        if (h == null) { heldAway = false; heldWas = null; return null; } if (heldAway) return null; if (h != heldWas) { heldWas = h; heldSince = Time.unscaledTime; } return menuOpen && Time.unscaledTime - heldSince > 5f ? null : h;
    }
    // The texts name the buttons of an Xbox controller. With a PlayStation controller in hand they say what is printed on that one.
    static readonly Dictionary<string, string> psTexts = new Dictionary<string, string>();
    static string PadNames(string s)
    {
        if (padKind != 1 || string.IsNullOrEmpty(s)) return s; string t; if (psTexts.TryGetValue(s, out t)) return t; if (psTexts.Count > 400) psTexts.Clear();
        return psTexts[s] = System.Text.RegularExpressions.Regex.Replace(s, @"\b(VIEW|LT|RT|LB|RB)\b", m => m.Value == "VIEW" ? "SHARE" : m.Value == "LT" ? "L2" : m.Value == "RT" ? "R2" : m.Value == "LB" ? "L1" : "R1");
    }
    static string GoodPad(string s) { if (padButtons.Contains(s)) s = "LeftAnalogPress+" + s; var v = s.Split('+'); return v.Length == 2 && padHolds.Contains(v[0]) && padButtons.Contains(v[1]) ? s : ""; }   // before, only the left stick could be held
    static string PadText(string s) { var v = s.Split('+'); bool ps = padKind == 1; return v.Length != 2 ? "" : (ps ? psHolds : holdWords)[Array.IndexOf(padHolds, v[0])] + " + " + (ps ? psWords : padWords)[Array.IndexOf(padButtons, v[1])]; }
    static readonly KeyCode[] keysToTry = ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Where(k => k != KeyCode.None && k < KeyCode.Mouse0 || k >= KeyCode.Mouse2 && k <= KeyCode.Mouse6).Distinct().ToArray();
    static bool Reserved(KeyCode k) { return k == KeyCode.Slash || k == MenuKey.Value || k == KeyCode.F2 || k == ToggleKey.Value || k == JumpKey.Value || k == KeyCode.F7 || k == KeyCode.Return || k == KeyCode.Escape; }
    static bool AnyOverlay { get { return naming || gridOpen || cupGrid || kesGrid || netGrid || campGrid || dayGrid || songGrid || pairGrid || upGrid; } }

    static void SetupShortcuts(ConfigFile cfg)
    {
        ShortStore = cfg.Bind("Mod menu", "Shortcuts", "", "Written by the mod: your shortcuts.");
        Action<string, string, string, Action, Func<string>> add = (id, label, help, go, why) => quicks.Add(new Quick { id = id, label = label, help = help, go = go, why = why ?? (() => null) });
        Action<int, string, Action> open = (p, label, then) => { page = p; int at = label == null ? -1 : rows.FindIndex(q => q.page == p && q.label == label); selected = at >= 0 ? at : FirstOn(p); I.OpenMenu(true); if (then != null) { then(); openedByKey = true; } };
        add("car", "Change car", "Opens the car list and changes your car right away. Practice only.", () => open(PracticePage, "Change car", () => { OpenGrid(); OpenCarGrid(); swapMode = true; }), () => CanSwap ? null : "Changing cars works in practice only.");
        add("track", "Pick a track", "Opens the track picker for practice.", () => open(3, "Pick a track", OpenGrid), null); add("songs", "Song list", "Opens the song list.", () => open(MusicPage, "Song list", () => songGrid = true), null); add("days", "Story calendar", "Opens the story's calendar.", () => open(3, "Story calendar", OpenCalendar), null);
        add("graphics", "Graphics page", "Opens the menu on this page.", () => open(0, null, null), null); add("practice", "Practice page", "Opens the menu on this page.", () => open(PracticePage, null, null), null); add("player", "Cheats page", "Opens the menu on this page.", () => open(1, null, null), null); add("mod", "Mod page", "Opens the menu on this page.", () => open(2, null, null), null); add("music", "Sound page", "Opens the menu on this page.", () => open(MusicPage, null, null), null);
        add("online", "Online page", "Opens the menu on this page. In a room, it opens the room page.", () => { if (net != null) { OpenLobby(); openedByKey = true; } else open(OnlinePage, null, null); }, null); add("saves", "Saves page", "Opens the menu on this page.", () => open(SavesPage, null, null), null);
        add("play", "Music player on or off", "Starts or stops the music player.", () => JukeSwitch(!jukeOn), null); add("next", "Next song", "Skips to the next song in the music player.", () => JukeSkip(true), () => jukeOn ? null : "The music player is off.");
        add("prev", "Previous song", "Goes back to the previous song in the music player.", () => JukeSkip(false), () => jukeOn ? null : "The music player is off.");
        add("keep", "Add to playlist", "Puts the song that is playing into your playlist.", KeepSong, null);
        add("section", "Mark a section", "First press: the section starts here. Second press: it ends here.", MarkSection, null); add("sectionback", "Back to section start", "Goes back to the start of the section.", BackToStart, null); add("secnext", "Next section", "Goes to the next section on this track.", () => NextSection(1), null); add("secprev", "Previous section", "Goes to the previous section on this track.", () => NextSection(-1), null); add("sectionstop", "Delete this section", "Deletes the chosen section. The others stay.", () => ForgetSection(true), null); add("rewind", "Rewind (hold)", "Hold to go back up to 30 seconds. Practice only.", () => { }, null);
        add("back", "Reset position", "Returns you to the last safe spot, without opening the menu.", PutBack, null); add("perf", "Performance display", "Switches between OFF, FPS, FPS + LOWS and FULL.", () => { PerfLevel.Value = (PerfLevel.Value + 1) % 4; nextSum = 0; }, null);
        add("ready", "Ready or not", "Online: says that you are ready, or pauses the countdown when you need a moment.", PressReady, null);
        foreach (var q in quicks)
        {
            var me = q; var r = new Row { page = ShortPage, section = q.id == "car" || q.id == "track" || q.id == "songs" || q.id == "days" ? "OPEN A LIST" : q.id == "graphics" || q.id == "player" || q.id == "practice" || q.id == "mod" || q.id == "music" || q.id == "online" || q.id == "saves" ? "OPEN A PAGE" : "DO AT ONCE", label = q.label, value = () => binding == me ? "PRESS IT NOW..." : ShortText(me), press = () => { binding = me; bindSaid = null; }, reset = () => { me.key = KeyCode.None; me.pad = ""; SaveShortcuts(); } };
            r.help = q.help; me.row = r; rows.Add(r);
        }
        rows.Insert(rows.FindIndex(q => q.label == "Skip the intro"), new Row { page = 2, section = "THIS MENU", label = "Shortcuts", help = "All your shortcuts. To add one, select any option and press a free key. On a controller, hold VIEW, LT or a stick and press a button.", value = () => { int n = quicks.Count(q => q.key != KeyCode.None || q.pad != ""); return n == 0 ? "NONE SET" : n + " SET"; }, press = () => { page = ShortPage; selected = rows.FindIndex(q => q.page == ShortPage); PageChanged(); } });
    }
    // Read back at the end of the setup, when every option exists: any of them can have a key.
    static void LoadShortcuts(string text)
    {
        foreach (var part in text.Split('|')) { int eq = part.LastIndexOf('='); if (eq < 1) continue; string id = part.Substring(0, eq); var v = part.Substring(eq + 1).Split(','); KeyCode k; var q = quicks.FirstOrDefault(z => z.id == id); if (q == null && id.StartsWith("row:")) { var r = rows.FirstOrDefault(z => z.page != ShortPage && RowId(z) == id) ?? RowOfOldId(id); if (r != null) q = MakeRowQuick(r); } if (q == null && id.StartsWith("car:")) { var c = id.Substring(4).Split('.'); int cx, cy; if (c.Length == 2 && int.TryParse(c[0], out cx) && int.TryParse(c[1], out cy)) q = CarQuick(cx, cy, true); } if (q == null) continue; if (Enum.TryParse(v[0], out k)) q.key = k; if (v.Length > 1) q.pad = GoodPad(v[1]); }
    }
    // New buttons that come with a new version: given once, and only where they are free. Whoever takes them away keeps it that way.
    static void GiveNewKeys(ConfigFile cfg) { GiveReadyKey(cfg); var given = cfg.Bind("Mod menu", "SectionButtonsGiven", false, "Written by the mod."); if (given.Value) return; given.Value = true; foreach (var g in new[] { new[] { "secnext", "Select+R1" }, new[] { "secprev", "Select+L1" } }) { var q = quicks.FirstOrDefault(z => z.id == g[0]); if (q != null && q.pad == "" && !quicks.Any(z => z.pad == g[1])) q.pad = g[1]; } SaveShortcuts(); }
    static string ShortText(Quick q) { string k = q.key == KeyCode.None ? "" : KeyWord(q.key), p = PadText(q.pad); return k == "" && p == "" ? "NOT SET" : k + (k != "" && p != "" ? "  or  " : "") + p; }
    static string KeyWord(KeyCode k) { string s = k.ToString(); return (s.StartsWith("Alpha") ? s.Substring(5) : s.StartsWith("Keypad") ? "NUM " + s.Substring(6) : s.StartsWith("Mouse") ? "MOUSE " + (k - KeyCode.Mouse0 + 1) : System.Text.RegularExpressions.Regex.Replace(s, "([a-z])([A-Z])", "$1 $2")).ToUpper(); }
    static void SaveShortcuts() { ShortStore.Value = string.Join("|", quicks.Where(q => q.key != KeyCode.None || q.pad != "").Select(q => q.id + "=" + q.key + "," + q.pad)); }
    // Is this key also one the game listens to?
    static bool GameUses(KeyCode k) { try { return Rewired.ReInput.players.GetPlayer(0).controllers.maps.GetAllMaps(Rewired.ControllerType.Keyboard).Any(m => m.AllMaps.Any(e => e.keyCode == k)); } catch { return false; } }
    static void Bind(KeyCode k, string pad)
    {
        var q = binding; binding = null; var other = quicks.FirstOrDefault(z => z != q && (k != KeyCode.None ? z.key == k : z.pad == pad)); if (other != null) { if (k != KeyCode.None) other.key = KeyCode.None; else other.pad = ""; } if (k != KeyCode.None) q.key = k; else q.pad = pad; SaveShortcuts();
        SayBind(other != null ? "Moved here from \"" + other.label + "\"." : k != KeyCode.None && GameUses(k) ? "Careful: the game uses " + KeyWord(k) + " too, so it will do both." : "Saved.", other == null && k != KeyCode.None && GameUses(k) ? Tell.Ask : Tell.Done);
    }
    static bool Pressed(KeyCode k) { return testKey == k || Input.GetKeyDown(k); }

    // Returns true when a shortcut or the setting of one used this frame.
    static bool UpdateShortcuts(Rewired.Player p)
    {
        padHeld = HeldNow(p); stickIn = padHeld != null; string pad = null; if (stickIn) { pad = padButtons.FirstOrDefault(b => p.GetButtonDown(b)); if (pad != null) pad = padHeld + "+" + pad; } if (tryPad != null) { pad = tryPad; tryPad = null; }
        if (menuOpen && openedByKey && !AnyOverlay && !swapping) { openedByKey = false; I.OpenMenu(false); return true; } if (!menuOpen) { openedByKey = false; openKey = KeyCode.None; openPad = null; }
        if (binding != null)
        {
            if (!menuOpen || page != ShortPage) { binding = null; return false; } if (Pressed(KeyCode.Escape)) { binding = null; return true; } if (pad != null) { Bind(KeyCode.None, pad); return true; } if (p != null && !stickIn && p.GetButtonDown("B")) { binding = null; return true; }
            foreach (var k in keysToTry) if (Pressed(k)) { if (k == KeyCode.Delete || k == KeyCode.Backspace) { binding.row.reset(); binding = null; } else if (Reserved(k)) SayBind(KeyWord(k) + " is already used by this mod's menu. Try another key.", Tell.No, "NOT POSSIBLE"); else Bind(k, null); return true; } return true;
        }
        if (typing != null || popRow != null || wheelOpen || travelling || swapping) return false; if (menuOpen && !AnyOverlay && !openedByKey) return PointBind(pad); if (menuOpen && gridOpen && carGrid && racerPick < 0 && PointCar(pad)) return true;
        foreach (var q in quicks) if (q.key != KeyCode.None && Pressed(q.key) || pad != null && q.pad == pad)
        {
            if (menuOpen && openedByKey) { I.OpenMenu(false); openedByKey = false; return true; } if (menuOpen) return false;   // the same key closes the list again; inside the normal menu, keys keep their usual meaning
            string no = q.why(); if (no != null) { Toast("INFO", no); return true; } q.go(); openKey = menuOpen ? q.key : KeyCode.None; openPad = menuOpen && q.pad != "" ? q.pad : null; return true;
        }
        return false;
    }
    static bool ShortcutHolds(string button) { if (!stickIn || menuOpen) return false; int n = padHeld.Length; for (int i = 0; i < quicks.Count; i++) { var p = quicks[i].pad; if (p.Length == n + 1 + button.Length && p[n] == '+' && p.StartsWith(padHeld, StringComparison.Ordinal) && p.EndsWith(button, StringComparison.Ordinal)) return true; } return false; }   // the game must not also react to a button pressed for a shortcut

    IEnumerator ShortcutTest()
    {
        string keep = ShortStore.Value; var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; Func<KeyCode, IEnumerator> tap = k => TapKey(k);
        page = ShortPage; selected = rows.FindIndex(q => q.page == ShortPage); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); rows[selected].press(); yield return null; yield return tap(KeyCode.F1); string refused = bindSaid; yield return tap(KeyCode.K); W("  SHORT set Change car to K: " + ShortText(quicks[0]) + " (" + bindSaid + ") | F1 while setting: menu open=" + menuOpen + ", " + refused); selected++; rows[selected].press(); yield return null; yield return tap(KeyCode.K); W("  SHORT K given to Pick a track: car=" + ShortText(quicks[0]) + " track=" + ShortText(quicks[1]) + " (" + bindSaid + ")");
        rows[selected].reset(); selected--; rows[selected].press(); yield return null; yield return tap(KeyCode.K); selected += 2; rows[selected].press(); yield return null; yield return tap(KeyCode.J); yield return new WaitForSecondsRealtime(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "shortcuts.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        yield return tap(KeyCode.K); W("  SHORT K in the main menu: menu open=" + menuOpen + " message=" + toast); yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 10f && !CanSwap) yield return null; yield return new WaitForSecondsRealtime(1f);
        yield return tap(KeyCode.K); W("  SHORT K in practice: car list open=" + (menuOpen && carGrid)); yield return tap(KeyCode.K); W("  SHORT K again: menu open=" + menuOpen); yield return tap(KeyCode.K); carX = 2; carY = 0; ChooseCar(); while (swapping) yield return null; yield return new WaitForSecondsRealtime(0.5f); W("  SHORT car chosen from it: " + (MyCar == null ? "none" : MyCar.CarName) + ", menu open=" + menuOpen); yield return tap(KeyCode.J); W("  SHORT J: song list open=" + songGrid); songGrid = false; yield return null; yield return null; W("  SHORT back from the list: menu open=" + menuOpen);
        foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = keep; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    static IEnumerator TapKey(KeyCode k) { testKey = k; yield return null; testKey = KeyCode.None; yield return null; yield return null; }
}
