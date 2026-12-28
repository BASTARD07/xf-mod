using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// How much was won or lost: at the line against the best lap (large) and the last one (small), and while driving against the best lap at the same place on the track.
// Only like is compared with like: a lap from standing still is always slower than one that crosses the line at full speed.
public partial class XFPerfFix
{
    static ConfigEntry<int> LapDiff; static readonly string[] lapDiffNames = { "OFF", "AFTER EACH LAP", "ALWAYS" }; static float cardAt = -99, cardTime, cardBest, cardLast, prevLap; static bool cardOwn, cardNew, cardFly, cardCounts, prevFly; static float liveDiff, nextLive, liveClock; static bool liveOn; static int liveAt = -1; static Drive liveOf;
    static readonly Color faster = new Color(0.55f, 1f, 0.62f), slower = new Color(1f, 0.62f, 0.56f);
    static void SetupLapTimes(ConfigFile cfg)
    {
        LapStart = cfg.Bind("Practice", "AfterEveryLap", 0, new ConfigDescription("In practice, after every lap: 0 drive on, 1 back to the start line, 2 with the ghost's place and speed at the line.", new AcceptableValueRange<int>(0, 2))); LapDiff = cfg.Bind("Practice", "LapDifference", 2, new ConfigDescription("Shows time won or lost in practice: 0 off, 1 at the line, 2 also while driving.", new AcceptableValueRange<int>(0, 2))); int at = rows.FindIndex(q => q.label == "Nearby ghost");
        rows.Insert(at < 0 ? rows.Count : at + 1, new Row { section = "GHOST", label = "Lap time difference", help = "Compares you with your best and last lap. ALWAYS shows it while you drive too. Green is faster, red is slower.", value = () => lapDiffNames[LapDiff.Value], change = d => LapDiff.Value = (LapDiff.Value + d + 3) % 3, list = () => lapDiffNames, now = () => LapDiff.Value, pick = k => LapDiff.Value = k, reset = () => LapDiff.Value = 2 });
        rows.Insert(rows.FindIndex(q => q.label == "Lap time difference") + 1, new Row { section = "GHOST", label = "After every lap", help = "DRIVE ON: keep going. BACK TO THE LINE: start again at the starting line. LIKE MY GHOST: start with your ghost's speed and O2, without a lap record.", value = () => lapStarts[LapStart.Value], change = d => LapStart.Value = (LapStart.Value + d + 3) % 3, list = () => lapStarts, now = () => LapStart.Value, pick = k => LapStart.Value = k, reset = () => LapStart.Value = 0 });
        SetupBestLook(cfg); SetupBoard(cfg);
    }
    // ------------------------------------------------------------ the ghost as a racer: in a small list on the left, and in the game's own place display
    static bool ghostRace, ghostAhead, ghostDone; static float ghostDoneAt, ghostEnd; static float ghostGap, nextGap; static int gapAt = -1; static Drive gapOf; static float[] gapWay;
    // How far both have come on the ghost's own lap, in metres along its way.
    static void GhostRace(Drive d, CarPhysics c, float ghostTime)
    {
        if (d == null) { if (ghostRace) { ghostRace = false; var m = RaceManager.CurrentRaceManager; if (m != null && m.PlayerCar1 != null && Rivals == 0) { m.PlayerCar1.GridPosition = 1; m.PlayerCar1.MaxRacers = 1; } } gapAt = -1; return; } if (Time.unscaledTime < nextGap && gapOf == d) return; nextGap = Time.unscaledTime + 0.066f; int n = d.way.Count;
        if (gapOf != d) { gapOf = d; gapAt = -1; gapWay = new float[n]; for (int i = 1; i < n; i++) gapWay[i] = gapWay[i - 1] + (d.way[i].pos - d.way[i - 1].pos).magnitude; }
        var at = c.rigid.position; int near = -1; float least = 90f * 90f; int from = gapAt < 0 || rewinding ? 0 : Mathf.Max(0, gapAt - 30), to = gapAt < 0 || rewinding ? n : Mathf.Min(n, gapAt + 90); for (int i = from; i < to; i++) { float q = (d.way[i].pos - at).sqrMagnitude; if (q < least) { least = q; near = i; } } if (near < 0) { gapAt = -1; return; } if (lapClock < 3f && near > n / 2) near = 0;   // start and finish are the same place
        gapAt = near; float mine = gapWay[near] + Mathf.Clamp(Vector3.Dot(at - d.way[near].pos, d.way[near].speed.normalized), -20f, 20f); int g = ghostTime >= d.way[n - 1].t ? n - 1 : Mathf.Clamp(d.way.FindIndex(q => q.t >= ghostTime), 0, n - 1); float its = gapWay[g] - (g > 0 ? Mathf.Max(0f, d.way[g].t - ghostTime) * d.way[g].speed.magnitude : 0f); ghostGap = its - mine; if (!ghostRace) ghostAhead = ghostGap > 0; ghostRace = true; if (ghostDone) ghostAhead = true; else if (Mathf.Abs(ghostGap) > 4f) ghostAhead = ghostGap > 0;   // no flicker while both are side by side
    }
    static void GhostPosition(RaceManager __instance) { if (!ghostRace || RealRace || Rivals > 0 || __instance.PlayerCar1 == null || __instance.PlayerCar1.RaceComplete) return; lock (placeLock) { __instance.PlayerCar1.GridPosition = ghostAhead ? 2 : 1; __instance.PlayerCar1.MaxRacers = 2; } }
    // The game's own lettering for the windows of a race. It is narrow, so it can be larger: the factor for the size comes back.
    float RaceFont() { if (LookFont.Value != "Default") return 1f; var f = FontOf(gameFonts[0, 0]); if (f == null) return 1f; rowStyle.font = f; return 1.4f; }
    void DrawGhostList()
    {
        if (!ghostRace || RealRace || menuOpen || !TrialRun) return; float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), w = 330 * u, line = 28 * u, x = 24 * u, y = Mathf.Max(Screen.height * 0.42f, Mathf.Max(boardEnd, netEnd) + 6 * u), h = line * 3 + 12 * u; bool wrap = rowStyle.wordWrap; var font = rowStyle.font; rowStyle.wordWrap = false; float k = RaceFont(); Fill(new Rect(x, y, w, h), new Color(0.04f, 0.05f, 0.08f, 0.8f)); Fill(new Rect(x, y, 3 * u, h), Accent); Draw(new Rect(x + 14 * u, y + 5 * u, w - 20 * u, line), "AGAINST YOUR GHOST", Accent, TextAnchor.MiddleLeft, 15 * u * k, true);
        for (int i = 0; i < 2; i++) { bool its = (i == 0) == ghostAhead; var r = new Rect(x + 14 * u, y + 5 * u + line * (i + 1), w - 28 * u, line); Draw(r, (i + 1) + "   " + (its ? (GhostShow.Value == 1 ? "Best lap" : "Last lap") + (ghostOf != null && ghostOf.car != carNow && !ghostDone ? ", " + CarWords(ghostOf.car) : "") : "You"), its ? GhostWords : Color.white, TextAnchor.MiddleLeft, 16 * u * k, !its); Draw(r, its ? ghostDone ? "FINISHED  " + Clock(ghostOf == null ? 0 : ghostOf.lap) : Gap(ghostGap) : Clock(lapClock), Color.white, TextAnchor.MiddleRight, 16 * u * k); }
        rowStyle.wordWrap = wrap; rowStyle.font = font;
    }
    // Crossing the line faster than last time already wins something. Only a standing start is the same every time, so practice can put you back on the grid after every lap by itself.
    static ConfigEntry<int> LapStart; static readonly string[] lapStarts = { "DRIVE ON", "BACK TO THE LINE", "LIKE MY GHOST" }; static bool lineNext, keepPrev, lapSynced; static float cardSpeed; static string Kph(float mps) { float k = kphPer > 0.1f ? kphPer : 7.5f; return (mps < 0 ? "-" : "+") + Mathf.Abs(mps * k).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " KP/H"; }
    static void NextStanding() { if (!lineNext) return; lineNext = false; if (!CanGoBack || rewinding) return; if (LapStart.Value == 2) { LikeGhost(); return; } keepPrev = true; ToStartLine(); }
    // Puts the car into the state the ghost had at the line: place, direction, speed and O2. From there on both have exactly the same chances.
    static void LikeGhost()
    {
        var d = ghostBest; if (!flyNow || !Flying(d)) return; var me = RaceManager.CurrentRaceManager.PlayerCar1; var r = me.Car.rigid; var s = d.way[0]; if ((s.pos - r.position).sqrMagnitude > 150f * 150f) return; me.Car.transform.SetPositionAndRotation(s.pos, s.rot); r.position = s.pos; r.rotation = s.rot; r.linearVelocity = s.speed; r.angularVelocity = Vector3.zero; if (d.o2 >= 0) me.Car.CurrentO2 = d.o2; PutBoost(me, d.state); me.Car.LastSpeedMagnitude = me.Car.SpeedMagnitude = s.speed.magnitude;
        lapClock = s.t; recording = new Drive { track = ghostTrack, car = carNow, o2 = me.Car.CurrentO2, state = TakeBoost(me) }; nextTrace = lapClock; past.Clear(); resetFrames = 2; lapSynced = true; foreach (var t in me.GetComponentsInChildren<TrailRenderer>()) t.Clear(); I.W("lap starts like the ghost: speed " + s.speed.magnitude.ToString("F0") + " o2 " + me.Car.CurrentO2.ToString("F1") + " built-up boost " + me.Car.OverBoosting.ToString("F2") + (d.state == null ? " (this ghost is older and did not keep it)" : ""));
    }
    static string Gap(float m) { int n = Mathf.RoundToInt(m); return n == 0 ? "0 m" : Mathf.Abs(n) + (n > 0 ? " m ahead" : " m behind"); }
    static string Diff(float f) { return (f < 0 ? "-" : "+") + Secs(Mathf.Abs(f)); }
    // Called at the line, before the lap becomes the new best one.
    // The window compares with the best lap of this car. When the ghost beside you was another lap, driven in another car, a second window says afterwards how you did against it.
    static float vsDiff = float.NaN, vsTime; static string vsCar = ""; const float VsStay = 3.4f, VsFor = VsStay + 0.13f + FlickerTime; static float CardEnd { get { return float.IsNaN(vsDiff) ? CardFor : CardFor + VsFor; } }
    static void AgainstGhost(Drive best) { vsDiff = float.NaN; var g = ghostOf; if (GhostShow.Value != 1 || g == null || !ghostJoined || Flying(g) != flyNow || g.lap <= 0 || best != null && (g == best || g.car == best.car)) return; vsDiff = cardTime - g.lap; vsTime = g.lap; vsCar = CarWords(g.car); }
    void DrawVs(float u, float k, float mid, float top, float age, Color dark)
    {
        float f1 = Flick(age) * FlickOut(age - VsStay - 0.13f), f3 = Flick(age - 0.13f) * FlickOut(age - VsStay); bool won = vsDiff < 0; var main = won ? faster : slower; string title = Mathf.Abs(vsDiff) < 0.0005f ? "TIED WITH THE GHOST" : won ? "FASTER THAN THE GHOST" : "SLOWER THAN THE GHOST"; float tw = Mathf.Max(300 * u, TextWidth(title, 26 * u * k, true) + 110 * u);
        Plate(mid, top, tw, 34 * u, new Color(main.r, main.g, main.b, 0.97f * f1)); Draw(new Rect(mid - tw / 2f, top + 1 * u, tw, 34 * u), title, See(OnTint(main), f1), TextAnchor.MiddleCenter, 26 * u * k, true); float py = top + 32 * u, pw = 430 * u, ph = 72 * u; Plate(mid, py, pw, ph, See(dark, f1)); Words(mid - 150 * u, py + 3 * u, 300 * u, ph, Diff(vsDiff), See(main, f1), TextAnchor.MiddleCenter, 58 * u * k); Fill(new Rect(mid - pw / 2f + ph, py + ph - 4 * u, pw - 2 * ph, 4 * u), See(main, f1));
        string foot = vsCar.ToUpper() + "   " + Clock(vsTime); float fw = Mathf.Max(300 * u, TextWidth(foot, 21 * u * k, true) + 100 * u); Plate(mid, py + ph + 2 * u, fw, 32 * u, new Color(0.09f, 0.1f, 0.15f, 0.9f * f3)); Draw(new Rect(mid - fw / 2f, py + ph + 3 * u, fw, 32 * u), foot, See(GhostWords, f3), TextAnchor.MiddleCenter, 21 * u * k, true);
    }
    static void LapCard(CarObjectInteraction me)
    {
        cardTime = me.NewLapTimeForUI > 0 && Mathf.Abs(me.NewLapTimeForUI - lapClock) < 0.2f ? me.NewLapTimeForUI : lapClock; var best = bests[flyNow ? 1 : 0]; cardFly = flyNow; cardCounts = lapClean; cardBest = best == null ? 0 : cardTime - best.lap; cardNew = lapClean && (best == null || cardTime < best.lap); if (GhostAnyCar.Value && best != null && best.car != carNow && !cardNew) { var own = bests.Of(flyNow, carNow); if (own == null || cardTime < own.lap) cardOwn = lapClean; else cardOwn = false; } else cardOwn = false; if (best == null) cardBest = float.NaN; cardLast = prevLap > 0 && prevFly == flyNow ? cardTime - prevLap : float.NaN; cardSpeed = flyNow && best != null && recording != null && recording.way.Count > 0 ? recording.way[0].speed.magnitude - best.way[0].speed.magnitude : float.NaN; AgainstGhost(best); prevLap = cardTime; prevFly = flyNow; lineNext = LapStart.Value > 0 && practice; cardAt = Time.unscaledTime;
    }
    static void LiveDiff(CarPhysics c)
    {
        var d = bests[flyNow ? 1 : 0]; if (LapDiff.Value < 2 || d == null || d.way.Count < 20 || lapClock < 1f || rewinding) { liveOn = false; return; } if (Time.unscaledTime < nextLive) return; nextLive = Time.unscaledTime + 0.1f; var at = c.rigid.position; int n = d.way.Count, from = 0, to = n; if (liveOf == d && liveAt >= 0 && lapClock >= liveClock) { from = Mathf.Max(0, liveAt - 20); to = Mathf.Min(n, liveAt + 80); } liveClock = lapClock; int all = lapClock < 5f ? n / 2 : n; to = Mathf.Min(to, all); if (from >= to) from = 0;   // start and finish are the same place: early in a lap only its first half can be meant
        for (int pass = 0; pass < 2; pass++) { int near = -1; float least = 80f * 80f; for (int i = from; i < to; i++) { float q = (d.way[i].pos - at).sqrMagnitude; if (q < least) { least = q; near = i; } } if (near >= 0) { var s = d.way[near]; float g = s.speed.magnitude; liveAt = near; liveOf = d; liveDiff = lapClock - (s.t + (g > 5f ? Mathf.Clamp(Vector3.Dot(at - s.pos, s.speed / g) / g, -0.2f, 0.2f) : 0f)); liveOn = true; return; } from = 0; to = all; } liveOn = false; liveAt = -1;
    }
    // ------------------------------------------------------------ the look: slanted plates in the game's own lettering, sliding in from the top
    static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
    // The game's own flicker, measured on its FINAL LAP sign in steps of a sixtieth of a second: 9 is on, 0 is off, and then it stays. Leaving is the same backwards.
    const string flicker = "9900999900999900990099009900990099"; const float FlickerTime = 34 / 60f;
    static float Flick(float t) { int i = (int)(t * 60); return t < 0 ? 0 : i >= flicker.Length || flicker[i] == '9' ? 1 : 0; }
    static float FlickOut(float t) { int i = (int)(t * 60); return t < 0 ? 1 : i < flicker.Length && flicker[flicker.Length - 1 - i] == '9' ? 1 : 0; }
    static Color See(Color c, float f) { c.a *= f; return c; }
    void Plate(float mid, float y, float w, float h, Color c) { Panel(mid - w / 2f, y, w, h, c, true); }
    void Words(float x, float y, float w, float h, string text, Color c, TextAnchor a, float size) { Draw(new Rect(x + 1.5f, y + 1.5f, w, h), text, new Color(0, 0, 0, c.a * 0.55f), a, size, true); Draw(new Rect(x, y, w, h), text, c, a, size, true); }
    void DrawLapTimes()
    {
        bool preview = BestPreview; if (!preview && (LapDiff.Value == 0 || menuOpen || RealRace || !TrialRun || ghostTrack == null)) return; if (slantL == null) { slantL = Slant(false); slantR = Slant(true); } float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), age = Time.unscaledTime - cardAt, mid = Screen.width / 2f, top = (part != Part.None && secSeen || rewinding ? 90 : 16) * u; if (BarPlace.Value == 1 && BarShow.Value > 0) top += 98 * u;
        bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; var font = rowStyle.font; bool own = LookFont.Value == "Default"; if (own) { var teko = FontOf(gameFonts[0, 0]); if (teko != null) rowStyle.font = teko; else own = false; } float k = own ? 1f : 0.7f; var dark = new Color(0.04f, 0.05f, 0.08f, 0.86f);
        float cu = Screen.width < Screen.height * 1.7f ? u * 0.95f : u;   // on narrower screens the game's own bars reach further in
        if (preview) DrawBestPreview(u, k, dark); else if (age < CardFor) DrawCard(cu, k, mid, top, age, dark); else if (age < CardEnd) DrawVs(cu, k, mid, top, age - CardFor, dark);
        else if (ghostDone && recording != null)
        {   // the ghost is home, you are not: the time since then runs on until you cross the line
            float t = Time.unscaledTime - ghostDoneAt, f = Flick(t), f2 = f, behind = Mathf.Max(0, lapClock - ghostShift - ghostEnd), pulse = 0.75f + 0.25f * Mathf.Sin(t * 6f); var c = GhostTint; float y = top; Plate(mid, y, 430 * u, 34 * u, new Color(c.r, c.g, c.b, 0.95f * f)); Draw(new Rect(mid - 200 * u, y + 1 * u, 400 * u, 34 * u), "YOUR GHOST HAS FINISHED   " + Clock(ghostOf == null ? 0 : ghostOf.lap), new Color(0.03f, 0.04f, 0.07f, f), TextAnchor.MiddleCenter, 24 * u * k, true);
            Plate(mid, y + 36 * u, 300 * u, 50 * u, See(dark, f2)); Words(mid - 150 * u, y + 37 * u, 300 * u, 50 * u, "+" + Secs(behind, "0.00"), new Color(slower.r, slower.g, slower.b, pulse * f2), TextAnchor.MiddleCenter, 44 * u * k);
        }
        else if (LapDiff.Value == 2 && liveOn && recording != null) { var c = liveDiff <= 0 ? faster : slower; Plate(mid, top, 210 * u, 42 * u, new Color(0.04f, 0.05f, 0.08f, 0.68f)); Fill(new Rect(mid - 63 * u, top + 39 * u, 126 * u, 3 * u), c); Words(mid - 105 * u, top + 1 * u, 210 * u, 40 * u, (liveDiff < 0 ? "-" : "+") + Secs(Mathf.Abs(liveDiff), "0.00"), c, TextAnchor.MiddleCenter, 34 * u * k); }
        rowStyle.font = font; rowStyle.wordWrap = wrap;
    }
    const float CardStay = 5.2f, CardFor = CardStay + 0.13f + FlickerTime;
    void DrawCard(float u, float k, float mid, float top, float age, Color dark)
    {
        // the bottom row comes last and leaves first
        float f1 = Flick(age) * FlickOut(age - CardStay - 0.13f), f2 = f1, f3 = Flick(age - 0.13f) * FlickOut(age - CardStay); bool first = float.IsNaN(cardBest); bool rain = cardNew && BestRainbow; Color main = cardNew ? BestTint : first ? Color.white : cardBest <= 0 ? faster : slower, ink = OnTint(main), dim = new Color(0.78f, 0.8f, 0.86f); bool foot = !float.IsNaN(cardLast) || !float.IsNaN(cardSpeed);
        if (foot)
        {
            float y = top + 122 * u; Plate(mid, y, 540 * u, 34 * u, new Color(0.09f, 0.1f, 0.15f, 0.9f * f3)); bool both = !float.IsNaN(cardLast) && !float.IsNaN(cardSpeed); float half = 225 * u; Action<float, string, string, Color> pair = (at, name, val, c) => { float nw = TextWidth(name, 19 * u * k, false), vw = TextWidth(val, 23 * u * k, true), x = at - (nw + vw + 10 * u) / 2f; Draw(new Rect(x, y + 1 * u, nw + 20 * u, 34 * u), name, See(dim, f3), TextAnchor.MiddleLeft, 19 * u * k); Draw(new Rect(x + nw + 10 * u, y + 1 * u, vw + 20 * u, 34 * u), val, See(c, f3), TextAnchor.MiddleLeft, 23 * u * k, true); };
            if (!float.IsNaN(cardLast)) pair(both ? mid - half / 2f - 4 * u : mid, "LAST LAP", Diff(cardLast), cardLast <= 0 ? faster : slower); if (!float.IsNaN(cardSpeed)) pair(both ? mid + half / 2f + 4 * u : mid, "START SPEED VS BEST", Kph(cardSpeed), Color.white);
        }
        float py = top + 32 * u, pw = 660 * u, ph = 88 * u; Plate(mid, py, pw, ph, See(dark, f2)); var white = See(Color.white, f2); if (first) Words(mid - 250 * u, py + 3 * u, 500 * u, ph, Clock(cardTime), white, TextAnchor.MiddleCenter, 74 * u * k);
        else { Words(mid - 262 * u, py + 3 * u, 245 * u, ph, Clock(cardTime), white, TextAnchor.MiddleCenter, 60 * u * k); Draw(new Rect(mid - 25 * u, py + 3 * u, 60 * u, ph), "/", new Color(1, 1, 1, 0.3f * f2), TextAnchor.MiddleCenter, 66 * u * k); float run = cardBest * Ease((age - 0.35f) / 0.6f); if (rain) RainbowWords(new Rect(mid + 14 * u, py + 3 * u, 236 * u, ph), Diff(run), 60 * u * k, f2); else Words(mid + 14 * u, py + 3 * u, 236 * u, ph, Diff(run), See(cardNew ? AsWords(main) : main, f2), TextAnchor.MiddleCenter, 60 * u * k); }
        // a light runs across once; for a new best again and again
        float lap = cardNew ? 1.5f : 99f, sweep = Mathf.Repeat(age - 0.35f, lap) / 0.55f; if (age > 0.35f && sweep < 1f) { float sx = Mathf.Lerp(mid - pw / 2f + ph, mid + pw / 2f - ph - 40 * u, sweep); for (int i = 0; i < 6; i++) Flat(new Rect(sx + i * 7 * u, py, 7 * u, ph), new Color(1, 1, 1, 0.13f * f2 * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI))); }
        var under = new Rect(mid - pw / 2f + ph, py + ph - 4 * u, (pw - 2 * ph) * Ease((age - 0.25f) / 0.5f), 4 * u); if (rain) RainbowStrip(under, under.x, pw - 2 * ph, f2); else Fill(under, See(main, f2));
        string title = cardNew ? first ? (cardFly ? "FIRST ROLLING START LAP" : "FIRST LAP") + (bests.all.Values.Any(q => q.car != carNow) ? " WITH THIS CAR" : "") : "NEW BEST LAP" : cardOwn ? "BEST WITH THIS CAR" : cardCounts ? cardBest <= 0 ? "FASTER THAN YOUR BEST" : "SLOWER THAN YOUR BEST" : "LAP DOES NOT COUNT"; float tw = Mathf.Max(300 * u, TextWidth(title, 26 * u * k, true) + 110 * u), ty = top; if (rain) RainbowPlate(mid, ty, tw, 34 * u, 0.97f * f1); else Plate(mid, ty, tw, 34 * u, new Color(main.r, main.g, main.b, 0.97f * f1)); Draw(new Rect(mid - tw / 2f, ty + 1 * u, tw, 34 * u), title, See(ink, f1), TextAnchor.MiddleCenter, 26 * u * k, true);
    }
    static string CardText { get { return Clock(cardTime) + " best " + (float.IsNaN(cardBest) ? "-" : Diff(cardBest)) + " last " + (float.IsNaN(cardLast) ? "-" : Diff(cardLast)) + " new=" + cardNew + " full speed=" + cardFly + " counts=" + cardCounts + " start speed " + (float.IsNaN(cardSpeed) ? "-" : Kph(cardSpeed)) + (float.IsNaN(vsDiff) ? "" : " | against the ghost " + Diff(vsDiff) + " (" + vsCar + " " + Clock(vsTime) + ")"); } }
}
