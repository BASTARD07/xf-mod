using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Shows what is pressed on the controller or the keyboard. While the autopilot drives, its commands are shown the same way: it has no buttons, but it gives the car the same orders as a player.
public partial class XFPerfFix
{
    static ConfigEntry<int> InputShow, InputSize; static readonly string[] inputShows = { "OFF", "AUTOMATIC", "CONTROLLER", "KEYBOARD" };
    struct Inputs { public float steer, up, left, right, lookX, lookY; public bool gas, brake, boost, over, attack, fine; } static Inputs inputNow; static float autoSteer, autoGas, autoStrafe, autoAttack = -9; static bool autoBoost;
    // What the car is told, for the player's own car only. The same four orders come from a player and from the computer driver.
    static bool Mine(CarPhysics c) { return InputShow.Value > 0 && autoDriving && autoCar != null && autoCar.Car == c; }
    static void SawTurn(CarPhysics __instance, float __0) { if (Mine(__instance)) autoSteer = __0 / Mathf.Max(0.001f, Time.fixedDeltaTime); }   // a player's stick arrives multiplied by the length of a step
    static void SawGas(CarPhysics __instance, float __0) { if (Mine(__instance)) autoGas = __0; }
    static void SawBoost(CarPhysics __instance, bool __0) { if (Mine(__instance)) autoBoost = __0 || __instance.Boosting; }
    static void SawStrafe(CarPhysics __instance, float __0) { if (Mine(__instance)) autoStrafe = __0 / Mathf.Max(0.001f, Time.fixedDeltaTime * 120f); }
    static void SawAttack(CarPhysics __instance) { if (Mine(__instance)) autoAttack = Time.unscaledTime; }
    // On foot the same buttons do other things. Looking for the player is slow, so once a second is enough.
    static CharacterInput footInput; static float footLook;
    static bool InputsOnFoot
    {
        get
        {
            if (InputShow == null || InputShow.Value == 0 || menuOpen) return false; if (footInput == null || !footInput.Player || !footInput.isActiveAndEnabled) { if (Time.unscaledTime < footLook) return false; footLook = Time.unscaledTime + 1f; footInput = FindObjectsByType<CharacterInput>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.Player && q.isActiveAndEnabled); if (footInput == null) return false; }
            return footInput.InputEnabled && footInput.PlayerCheckInput && footInput.CharCam != null && Time.timeScale > 0 && !sceneNow.StartsWith("MENU") && !sceneNow.StartsWith("CUTSCENE");   // not while someone talks, and not in menus that show a character
        }
    }
    static bool InputsOn { get { return InputsOnFoot || InputsInCar; } }
    static bool InputsInCar { get { var m = RaceManager.CurrentRaceManager; return InputShow != null && InputShow.Value > 0 && !menuOpen && m != null && m.Started && m.PlayerCar1 != null && m.PlayerCar1.Car != null && !m.PlayerCar1.RaceComplete && !SplitScreenManager.SplitScreenOn; } }
    static void WatchInputs()
    {
        if (!InputsOn) { inputNow = default(Inputs); autoStrafe = autoSteer = 0; return; } float k = Mathf.Clamp01(Time.unscaledDeltaTime * 18f); bool foot = InputsOnFoot; if (autoDriving && !foot)
        {
            var c = RaceManager.CurrentRaceManager.PlayerCar1; inputNow.steer = Mathf.Lerp(inputNow.steer, Mathf.Clamp(autoSteer, -1f, 1f), k); inputNow.up = Mathf.Lerp(inputNow.up, 0, k); inputNow.gas = autoGas > 0.02f; inputNow.brake = autoGas < -0.02f; inputNow.boost = autoBoost; inputNow.over = c.Car.Overdrive; inputNow.attack = Time.unscaledTime - autoAttack < 0.3f; inputNow.fine = false; inputNow.left = Mathf.Clamp01(-autoStrafe); inputNow.right = Mathf.Clamp01(autoStrafe); return;
        }
        if (!Rewired.ReInput.isReady) return; var p = Rewired.ReInput.players.GetPlayer(0); inputNow.steer = Mathf.Clamp(p.GetAxis("LeftAnalogX"), -1, 1); inputNow.up = Mathf.Clamp(p.GetAxis("LeftAnalogY"), -1, 1); inputNow.gas = p.GetButton("A"); inputNow.brake = p.GetButton("B"); inputNow.boost = p.GetButton("X"); inputNow.over = p.GetButton("Y"); inputNow.attack = p.GetButton("R1"); inputNow.fine = p.GetButton("L1"); inputNow.left = Mathf.Clamp01(p.GetAxis("L2")); inputNow.right = Mathf.Clamp01(p.GetAxis("R2"));
        if (foot) { inputNow.left = Mathf.Max(inputNow.left, p.GetButton("L2") ? 1 : 0); inputNow.right = Mathf.Max(inputNow.right, p.GetButton("R2") ? 1 : 0); inputNow.lookX = Mathf.Clamp(p.GetAxis("RightAnalogX"), -1, 1); inputNow.lookY = Mathf.Clamp(p.GetAxis("RightAnalogY"), -1, 1); }
    }

    // ------------------------------------------------------------ the keys the game really uses, also when the player has changed them
    static readonly Dictionary<string, string> keyNames = new Dictionary<string, string>(); static float keysNext;
    static readonly Dictionary<string, string> keysLow = new Dictionary<string, string>();
    static string KeyFor(string action, bool negative)
    {
        if (Time.unscaledTime > keysNext) { keyNames.Clear(); keysLow.Clear(); keysNext = Time.unscaledTime + 10f; } var known = negative ? keysLow : keyNames; string s; if (known.TryGetValue(action, out s)) return s; s = "";
        try { var a = Rewired.ReInput.mapping.GetAction(action); if (a != null) foreach (var m in Rewired.ReInput.players.GetPlayer(0).controllers.maps.GetAllMaps(Rewired.ControllerType.Keyboard).OrderByDescending(q => q.enabled)) { var e = m.AllMaps.FirstOrDefault(q => q.actionId == a.id && (q.axisContribution == Rewired.Pole.Negative) == negative && q.keyCode != KeyCode.None); if (e != null) { s = e.keyCode == KeyCode.LeftArrow ? "<" : e.keyCode == KeyCode.RightArrow ? ">" : e.keyCode == KeyCode.UpArrow ? "^" : e.keyCode == KeyCode.DownArrow ? "v" : KeyWord(e.keyCode).Replace("LEFT ", "L ").Replace("RIGHT ", "R ").Replace("CONTROL", "CTRL"); break; } } } catch { } return known[action] = s;
    }

    void DrawInputs()
    { if (watching) return;
        if (!InputsOn) return; float b = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), u = b * InputSize.Value / 100f; bool keys = InputShow.Value == 3 || InputShow.Value == 2 ? InputShow.Value == 3 : !padNow; LookAtPad(); bool foot = InputsOnFoot, auto = autoDriving && !foot; float w = (!foot ? 292 : keys ? 457 : 366) * u, h = 142 * u, x = 385 * b, y = Screen.height - h - 20 * b; bool wrap = rowStyle.wordWrap; var font = rowStyle.font; rowStyle.wordWrap = false; var off = new Color(1, 1, 1, 0.12f); var dim = new Color(0.62f, 0.65f, 0.72f);
        Fill(new Rect(x, y, w, h), new Color(0.04f, 0.05f, 0.08f, 0.8f)); float word = (FaceIsNarrow ? foot ? 13 : 14 : 11) * u; Fill(new Rect(x, y, w, 2 * u), auto ? Accent : new Color(1, 1, 1, 0.25f)); var q = inputNow; if (auto) Draw(new Rect(x, y + 3 * u, w, 18 * u), "AUTOPILOT", Accent, TextAnchor.MiddleCenter, 12 * u, true);
        if (keys)
        {
            Action<int, int, string, string, bool, Color> cap = (cx, cy, key, what, on, c) => { var r = new Rect(x + (10 + cx * 61) * u, y + (22 + cy * 58) * u, 57 * u, 34 * u); Cap(r, on ? c : new Color(0.3f, 0.32f, 0.38f, 0.75f)); Draw(r, key == "" ? "-" : key, on ? new Color(0.05f, 0.05f, 0.07f) : Color.white, TextAnchor.MiddleCenter, (key.Length > 5 ? 10 : key.Length > 2 ? 12 : 17) * u, true); Draw(new Rect(r.x, r.yMax + 1 * u, r.width, 16 * u), what, on ? c : dim, TextAnchor.MiddleCenter, 10 * u, on); };
            if (foot)
            {
                cap(1, 0, KeyFor("LeftAnalogY", false), "UP", q.up > 0.15f, Color.white); cap(0, 1, KeyFor("LeftAnalogX", true), "LEFT", q.steer < -0.15f, Color.white); cap(1, 1, KeyFor("LeftAnalogY", true), "DOWN", q.up < -0.15f, Color.white); cap(2, 1, KeyFor("LeftAnalogX", false), "RIGHT", q.steer > 0.15f, Color.white);
                cap(3, 0, KeyFor("A", false), "JUMP", q.gas, inGas); cap(4, 0, KeyFor("R2", false), "DASH", q.right > 0.1f, inStep); cap(5, 0, KeyFor("L1", false), "BLOCK", q.fine, Color.white); cap(6, 0, KeyFor("L2", false), "SPECIAL", q.left > 0.1f, inStep); cap(3, 1, KeyFor("X", false), "LIGHT HIT", q.boost, inBoost); cap(4, 1, KeyFor("Y", false), "HEAVY HIT", q.over, inOver); cap(5, 1, KeyFor("B", false), "TALK", q.brake, inBrake);
            }
            else { cap(0, 0, KeyFor("LeftAnalogX", true), "LEFT", q.steer < -0.15f, Color.white); cap(1, 0, KeyFor("LeftAnalogX", false), "RIGHT", q.steer > 0.15f, Color.white); cap(2, 0, KeyFor("A", false), "GAS", q.gas, inGas); cap(3, 0, KeyFor("B", false), "BRAKE", q.brake, inBrake); cap(0, 1, KeyFor("L2", false), "STEP LEFT", q.left > 0.1f, inStep); cap(1, 1, KeyFor("R2", false), "STEP RIGHT", q.right > 0.1f, inStep); cap(2, 1, KeyFor("X", false), "BOOST", q.boost, inBoost); cap(3, 1, KeyFor("Y", false), "OVERDRIVE", q.over, inOver); }
        }
        else
        {
            // shoulder buttons and triggers: a bar that fills as far as it is pulled
            Action<float, float, string, Color> bar = (bx, v, name, c) => { var r = new Rect(bx, y + 22 * u, 58 * u, 13 * u); Fill(r, off); Fill(new Rect(bx, r.y, r.width * v, r.height), c); Draw(r, name, v > 0.5f ? new Color(0.05f, 0.05f, 0.07f) : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleCenter, (FaceIsNarrow ? 12 : 10) * u, true); }; bool ps = padKind == 1; bar(x + 12 * u, q.left, ps ? "L2" : "LT", inStep); bar(x + w - 70 * u, q.right, ps ? "R2" : "RT", inStep);
            Action<float, bool, string> bump = (bx, on, name) => { var r = new Rect(bx, y + 38 * u, 58 * u, 13 * u); Fill(r, on ? Color.white : off); Draw(r, name, on ? new Color(0.05f, 0.05f, 0.07f) : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleCenter, (FaceIsNarrow ? 12 : 10) * u, true); }; bump(x + 12 * u, q.fine, ps ? "L1" : "LB"); bump(x + w - 70 * u, q.attack, ps ? "R1" : "RB");
            var mid = new Vector2(x + 118 * u, y + 74 * u); float ring = 36 * u; Stamp(new Rect(mid.x - ring, mid.y - ring, 2 * ring, 2 * ring), new Color(1, 1, 1, 0.14f), "disc"); Stamp(new Rect(mid.x - ring * 0.9f, mid.y - ring * 0.9f, 1.8f * ring, 1.8f * ring), new Color(0.04f, 0.05f, 0.08f, 0.8f), "disc"); var push = Vector2.ClampMagnitude(new Vector2(q.steer, -q.up), 1f) * ring * 0.62f; float dot = 17 * u; Stamp(new Rect(mid.x + push.x - dot, mid.y + push.y - dot, 2 * dot, 2 * dot), push.magnitude > ring * 0.06f ? Accent : new Color(0.5f, 0.53f, 0.6f), "disc");
            if (foot) { var eye = new Vector2(x + 268 * u, y + 82 * u); float er = 27 * u, ed = 13 * u; Stamp(new Rect(eye.x - er, eye.y - er, 2 * er, 2 * er), new Color(1, 1, 1, 0.14f), "disc"); Stamp(new Rect(eye.x - er * 0.9f, eye.y - er * 0.9f, 1.8f * er, 1.8f * er), new Color(0.04f, 0.05f, 0.08f, 0.8f), "disc"); var look = Vector2.ClampMagnitude(new Vector2(q.lookX, -q.lookY), 1f) * er * 0.62f; Stamp(new Rect(eye.x + look.x - ed, eye.y + look.y - ed, 2 * ed, 2 * ed), look.magnitude > er * 0.06f ? Accent : new Color(0.5f, 0.53f, 0.6f), "disc"); }
            var hub = new Vector2(x + 190 * u, y + 82 * u); Action<float, float, string, string, bool, Color> face = (dx, dy, letter, shape, on, c) => { float s = 25 * u; var r = new Rect(hub.x + dx * 21 * u - s / 2, hub.y + dy * 21 * u - s / 2, s, s); Stamp(r, on ? c : new Color(0.2f, 0.22f, 0.27f, 0.95f), "disc"); if (ps) Stamp(r, on ? new Color(0.05f, 0.05f, 0.07f) : new Color(c.r, c.g, c.b, 0.7f), shape); else { var f = rowStyle.font; rowStyle.font = null; Draw(r, letter, on ? new Color(0.05f, 0.05f, 0.07f) : new Color(c.r, c.g, c.b, 0.85f), TextAnchor.MiddleCenter, s * 0.62f, true); rowStyle.font = f; } };
            face(0, 1, "A", "cross", q.gas, inGas); face(1, 0, "B", "circle", q.brake, inBrake); face(-1, 0, "X", "square", q.boost, inBoost); face(0, -1, "Y", "triangle", q.over, inOver);
            // the words, for everybody who does not know the buttons by heart
            var words = foot ? new[] { "JUMP", "TALK", "LIGHT", "HEAVY", "DASH", "BLOCK", "SPECIAL" } : new[] { "GAS", "BRAKE", "BOOST", "OVERDRIVE", "STEP" }; var lit = foot ? new[] { q.gas, q.brake, q.boost, q.over, q.right > 0.1f, q.fine, q.left > 0.1f } : new[] { q.gas, q.brake, q.boost, q.over, q.left > 0.1f || q.right > 0.1f }; var tint = new[] { inGas, inBrake, inBoost, inOver, inStep, Color.white, inStep }; float wide = words.Sum(z => TextWidth(z, word, true)), gap = (w - 38 * u - wide) / (words.Length - 1), wx = x + 12 * u;   /* ends before the corner that is cut off */ for (int i = 0; i < words.Length; i++) { float ww = TextWidth(words[i], word, true); Draw(new Rect(wx, y + h - 21 * u, ww + 4 * u, 18 * u), words[i], lit[i] ? tint[i] : new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft, word, true); wx += ww + gap; }
        }
        rowStyle.wordWrap = wrap; rowStyle.font = font;
    }
    static readonly Color inGas = new Color(0.45f, 0.85f, 0.35f), inBrake = new Color(1f, 0.42f, 0.36f), inBoost = new Color(0.4f, 0.68f, 1f), inOver = new Color(1f, 0.8f, 0.25f), inStep = new Color(0.85f, 0.7f, 1f);

    static void SetupInputs(ConfigFile cfg, Harmony h)
    {
        InputShow = cfg.Bind("Input display", "Show", 0, new ConfigDescription("Shows what is pressed while driving and on foot: 0 off, 1 the device in use, 2 a controller, 3 a keyboard.", new AcceptableValueRange<int>(0, 3))); InputSize = cfg.Bind("Input display", "Size", 100, new ConfigDescription("Size in percent.", new AcceptableValueRange<int>(70, 160)));
        I.Patch(h, typeof(CarPhysics), "Turning", nameof(SawTurn), null); I.Patch(h, typeof(CarPhysics), "Accelerate", nameof(SawGas), null); I.Patch(h, typeof(CarPhysics), "Boost", null, nameof(SawBoost)); I.Patch(h, typeof(CarPhysics), "Strafeing", nameof(SawStrafe), null); I.Patch(h, typeof(CarPhysics), "StartAttack", nameof(SawAttack), null);
        rows.Add(new Row { page = 2, section = "INPUT DISPLAY", label = "Show my inputs", help = "Shows the buttons you press. With the autopilot on, it shows what the autopilot does. AUTOMATIC matches the device you are using.", value = () => inputShows[InputShow.Value], change = d => InputShow.Value = (InputShow.Value + d + 4) % 4, list = () => inputShows, now = () => InputShow.Value, pick = k => InputShow.Value = k, reset = () => InputShow.Value = 0 });
        rows.Add(new Row { page = 2, section = "INPUT DISPLAY", label = "Input display size", help = "How big the buttons on the screen are.", value = () => InputSize.Value + "%", change = d => InputSize.Value = Mathf.Clamp(InputSize.Value + d * 5, 70, 160), reset = () => InputSize.Value = 100, hide = () => InputShow.Value == 0 });
    }

    IEnumerator InputTest()
    {
        int show = InputShow.Value, racers = PracticeRacers.Value, level = autoLevel; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "input_" + n + ".png")); InputShow.Value = 2; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null;
        testThrottle = testBoost = true; yield return new WaitForSecondsRealtime(1.5f); W("  INPUT by hand: gas=" + inputNow.gas + " boost=" + inputNow.boost + " brake=" + inputNow.brake + ", shown=" + InputsOn); shot("hand"); yield return new WaitForSecondsRealtime(0.4f); testThrottle = testBoost = false; yield return new WaitForSecondsRealtime(0.3f); W("  INPUT nothing pressed: gas=" + inputNow.gas + " boost=" + inputNow.boost); autopilot = true; float lo = 0, hi = 0, raw = 0; int n = 0, gas = 0, boost = 0, brake = 0, step = 0; float s0 = Time.unscaledTime; bool took = false; while (Time.unscaledTime - s0 < 22f) { yield return null; if (!autoDriving) continue; n++; lo = Mathf.Min(lo, inputNow.steer); hi = Mathf.Max(hi, inputNow.steer); raw = Mathf.Max(raw, Mathf.Abs(autoSteer)); if (inputNow.gas) gas++; if (inputNow.boost) boost++; if (inputNow.brake) brake++; if (inputNow.left + inputNow.right > 0.1f) step++; if (!took && n > 200 && Mathf.Abs(inputNow.steer) > 0.35f) { took = true; shot("auto"); } }
        Func<int, string> part = k => (100f * k / Mathf.Max(1, n)).ToString("F0") + "%"; W("  INPUT autopilot: steering from " + lo.ToString("F2") + " to " + hi.ToString("F2") + " (strongest order " + raw.ToString("F2") + " of a full stick), gas " + part(gas) + ", boost " + part(boost) + ", brake " + part(brake) + ", side step " + part(step)); InputShow.Value = 3; yield return new WaitForSecondsRealtime(0.4f); W("  INPUT keys: " + string.Join(" ", new[] { KeyFor("LeftAnalogX", true), KeyFor("LeftAnalogX", false), KeyFor("A", false), KeyFor("B", false), KeyFor("X", false), KeyFor("Y", false), KeyFor("L2", false), KeyFor("R2", false) }.Select(q => "[" + q + "]").ToArray())); shot("keys"); yield return new WaitForSecondsRealtime(0.4f); autopilot = false;
        foreach (var place in new[] { "NOMAD - ProvingGrounds Outside", "STAGE 1 - NOMAD 1" })
        {
            string tag = place.StartsWith("STAGE") ? "fight" : "foot"; yield return TravelNow(place, null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !InputsOnFoot) yield return null; yield return new WaitForSecondsRealtime(3f); W("  INPUT " + tag + ": shown=" + InputsOnFoot + ", in car=" + InputsInCar + ", keys " + string.Join(" ", new[] { KeyFor("LeftAnalogY", false), KeyFor("LeftAnalogY", true), KeyFor("LeftAnalogX", true), KeyFor("LeftAnalogX", false), KeyFor("A", false), KeyFor("R2", false), KeyFor("L1", false), KeyFor("L2", false), KeyFor("X", false), KeyFor("Y", false), KeyFor("B", false) }.Select(q => "[" + q + "]").ToArray()));
            testForward = true; yield return new WaitForSecondsRealtime(0.5f); W("  INPUT " + tag + " walking: up=" + inputNow.up.ToString("F2")); shot(tag + "_keys"); yield return new WaitForSecondsRealtime(0.4f); InputShow.Value = 2; yield return new WaitForSecondsRealtime(0.3f); shot(tag + "_pad"); yield return new WaitForSecondsRealtime(0.4f); testForward = false; InputShow.Value = 3; OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); W("  INPUT " + tag + " gone while the menu is open=" + !InputsOn); OpenMenu(false);
        }
        InputShow.Value = show; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
