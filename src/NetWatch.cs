using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Out of the race and watching: the host can choose that a wreck or a fall ends the race for that player. Whoever is out, or has finished, sees the others drive from behind their cars.
public partial class XFPerfFix
{
    const float OutBase = 29000f, WreckBase = 30000f; static ConfigEntry<bool> NetWreck; static bool hostWreck, netWreck, watching, watchCar; static ulong watchId; static float watchFrom, watchSwitch; static bool wrecked;
    static bool IsOut(float finish) { return finish >= OutBase; }
    // Out is told like a finish, with a time behind every real one: the further somebody came, the better.
    static float OutTime(float progress) { return WreckBase + Mathf.Clamp(70f - progress, 0f, 90f) * 10f; }
    static float LateTime(float progress) { return OutBase + Mathf.Clamp(70f - progress, 0f, 90f) * 10f; }   // still driving when the time was up: before everybody who was out
    static double ResultOrder(float finish, float progress) { return IsOut(finish) ? 2e6 + finish : finish > 0 ? finish : 1e6 - progress; }   // double: a float of this size only knows sixteenths of a lap
    static bool SomebodyDrives { get { return netPlayers.Any(CanWatch); } }
    static bool CanWatch(NetPlayer p) { return p.Racing && p.finish < 0 && p.body != null && !p.body.gone && p.moving && Time.unscaledTime - p.placeAt < 4f; }   // nobody is watched who has not been heard of for long

    static float lobbyAsked; static void ToLobby(float at) { lobbyAsked = at; if (!testNet) lobbyAt = at; }   // back to the room page; in a test only noted
    static void MyOut(string why, bool fell, bool late = false)
    {
        var me = MyCar; if (me == null || myFinish > 0) return; float t = Time.unscaledTime; wrecked = true; myFinish = late ? LateTime(netProgress) : OutTime(netProgress); myBest = me.LapTimes == null || me.LapTimes.Count(q => q > 1) == 0 ? 0 : me.LapTimes.Where(q => q > 1).Min(); netState = NetState.Done; netResult = true; autopilot = false; safeUntil = t + 9999f; ToAll(Note(Msg.Finish, w => { w.Write(raceNo); w.Write(myFinish); w.Write(myBest); }), true); I.W("online: out of the race (" + why + ") at " + netProgress.ToString("F2") + " laps");
        if (!NetHost && CupRuns && cupAt < cup.tracks.Count && Unknown.Count == 0) netReady = true; if (!late) me.Car.Hull = 0.05f; if (me.Inp != null) me.Inp.enabled = false; me.Car.Accelerate(0f); me.Car.Turning(0f, 0f); me.Car.Boosting = false; retireText = late ? "TIME IS UP" : fell ? "OUT OF BOUNDS" : "ENGINE FAILURE"; retireAt = t + (fell || late ? 0.1f : 1.5f); try { if (!fell && !late && me.EngineBlownSmoke != null) Instantiate(me.EngineBlownSmoke, me.transform).transform.localPosition = Vector3.zero; } catch (Exception e) { I.Logger.LogError("Smoke: " + e.Message); }
        if (fell) FreezeMine(); watchFrom = retireAt + 7f; lobbyAt = 0; watchCar = true;
    }
    // Once everybody but one has come in, the last one gets a limited time, so that nobody waits for good. The host starts the clock, and each player looks after the own car.
    static ConfigEntry<int> NetLimit; static int hostLimit = 30; static double limitEnd; static float nextLimit; static readonly int[] limitSteps = { 0, 15, 20, 30, 45, 60, 90 };
    static double LimitLeft { get { return limitEnd <= 0 ? -1 : limitEnd - NetNow; } }
    static void RunLimit(float t)
    {
        bool late = !netRace && lateRace == raceNo && lateRace > 0; if (NetHost && NetLimit.Value > 0 && !netCounted && (late || netRace && !netTrain && netState >= NetState.Racing))
        {
            var people = netPlayers.Where(q => q.Racing).ToList(); int driving = people.Count(q => q.finish < 0) + (!late && myFinish < 0 ? 1 : 0), real = goneIn.Count + people.Count(q => q.finish > 0 && !IsOut(q.finish)) + (myFinish > 0 && !IsOut(myFinish) ? 1 : 0);
            if (limitEnd <= 0 && driving == 1 && real > 0) { limitEnd = NetNow + NetLimit.Value; nextLimit = 0; I.W("online: the last one has " + NetLimit.Value + " s to finish"); }
            if (limitEnd > 0 && t >= nextLimit && LimitLeft > -3) { nextLimit = t + 1f; double end = limitEnd; ToAll(Note(Msg.Limit, w => { w.Write(raceNo); w.Write(end); }), true); }
            if (limitEnd > 0 && LimitLeft < -5) foreach (var p in people) if (p.finish < 0) { p.finish = LateTime(p.progress); p.goneAt = t; }   // no answer from that player any more
        }
        if (!NetHost && netRace && limitEnd > 0 && LimitLeft < -5) foreach (var p in netPlayers) if (p.Racing && p.finish < 0 && t - p.placeAt > 5f) { p.finish = LateTime(p.progress); p.goneAt = t; }   // the host decides this the same way
        if (netRace && limitEnd > 0 && LimitLeft <= 0 && netState == NetState.Racing && myFinish < 0 && MyCar != null && !MyCar.RaceComplete) MyOut("TIME IS UP", false, true);
    }
    void DrawLimit(float u)
    {
        double left = LimitLeft; if (left < 0 || left > 600 || netState < NetState.Racing) return; var last = myFinish < 0 ? null : netPlayers.FirstOrDefault(q => q.Racing && q.finish < 0); if (myFinish > 0 && last == null) return; bool hurry = left <= 10; float w = 300 * u, h = 62 * u, x = (Screen.width - w) / 2f, y = 168 * u; if (styling) Panel(x - h * 0.5f, y, w + h, h, new Color(0.05f, 0.06f, 0.08f, 0.78f), true); else Fill(new Rect(x, y, w, h), new Color(0.05f, 0.06f, 0.08f, 0.78f)); Fill(new Rect(styling ? x - h * 0.5f : x, y, styling ? w + h : w, 3 * u), hurry ? new Color(1f, 0.35f, 0.3f) : Accent); Draw(new Rect(x, y + 6 * u, w, 20 * u), myFinish < 0 ? "FINISH WITHIN" : "TIME LEFT FOR " + last.name.ToUpperInvariant(), Accent, TextAnchor.MiddleCenter, 13 * u, true); Draw(new Rect(x, y + 24 * u, w, 34 * u), Mathf.CeilToInt((float)left) + " S", hurry ? new Color(1f, 0.5f, 0.45f) : Color.white, TextAnchor.MiddleCenter, 26 * u, true);
    }
    static void FreezeMine() { var me = MyCar; if (me == null || me.Car == null || me.Car.rigid == null) return; me.Car.rigid.linearVelocity = me.Car.rigid.angularVelocity = Vector3.zero; me.Car.rigid.constraints = RigidbodyConstraints.FreezeAll; }
    // Falling off or leaving the track, noticed by the game itself.
    static bool NetFell(CarObjectInteraction c) { if (!netRace || !netWreck || c != MyCar || netState < NetState.Racing || netState == NetState.Racing && NetNow - myStart < 2) return false; if (myFinish > 0) return wrecked; MyOut("OFF THE TRACK", true); return true; }

    static CinematicCamera film; static bool filmWas;
    static void StartWatch() { if (watching || !SomebodyDrives) return; var cam = CarCamera.MainCamera; if (cam == null) return; watching = true; watchId = 0; watchSwitch = 0; film = cam.GetComponent<CinematicCamera>(); filmWas = film != null && film.enabled; if (film != null) film.enabled = false;   /* after the finish the game films its own car from the side of the road, with the same camera */ if (wrecked) { FreezeMine(); var me = MyCar; if (me != null) foreach (var r in me.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true; } NextWatch(1, true); if (menuOpen) { netGrid = false; I.OpenMenu(false); } }
    static void StopWatch() { if (!watching) return; watching = false; HudBack(); if (film != null) film.enabled = filmWas; film = null; var cam = CarCamera.MainCamera; if (cam == null) return; cam.enabled = true; var me = MyCar; if (me != null && me.Car != null && cam.Car != me.Car) Follow(cam, me.Car); }
    static void ForgetWatch() { HideRetire(); StopWatch(); wrecked = watchCar = false; watchFrom = 0; }
    // Everything that can be watched: the people, and the computer drivers, which really drive here if this is the host's PC and are shown like players otherwise.
    class ShownCar { public ulong id; public string name; public Color colour; public CarPhysics car; public float progress, finish; public bool person, drives, real; }
    static List<ShownCar> ShownCars()
    {
        var l = new List<ShownCar>(); foreach (var p in netPlayers) if (p.Racing && p.body != null && !p.body.gone) l.Add(new ShownCar { id = p.id, name = p.name, colour = p.colour, car = p.body.car, progress = p.progress, finish = p.finish, person = true, drives = CanWatch(p) });
        for (int i = 0; i < bots.Count; i++) { var b = bots[i]; bool real = b.real != null && b.real.Car != null; if (real ? b.real.Disqualified : b.body == null || b.body.gone || !b.moving || Time.unscaledTime - b.heard > 4f) continue; l.Add(new ShownCar { id = ulong.MaxValue - (ulong)i, name = CarWords(b.dress.key), colour = new Color(0.8f, 0.83f, 0.88f), car = real ? b.real.Car : b.body.car, progress = b.progress, finish = b.finish, drives = b.finish < 0, real = real }); }
        return l.OrderByDescending(q => q.progress).ToList();
    }
    static ShownCar Watched { get { return ShownCars().FirstOrDefault(q => q.id == watchId); } }
    static void NextWatch(int d, bool person = false) { var l = ShownCars().Where(q => q.drives && (!person || q.person)).ToList(); if (l.Count == 0) return; int i = l.FindIndex(q => q.id == watchId); watchId = l[i < 0 ? 0 : (i + d + l.Count) % l.Count].id; }

    static void RunWatch(float t)
    {
        foreach (var p in netPlayers) if (IsOut(p.finish) && p.body != null && t > p.goneAt) p.body.Hide(); if (netState != NetState.Done) return; if (retireAt > 0 && t >= retireAt) ShowRetire(); if (watchCar && retireMenu != null && !menuOpen && !GamePaused) { bool skip; WatchKeys(out skip); if (skip) watchFrom = 0; } if (watchCar && t >= watchFrom && retireAt == 0) { watchCar = false; HideRetire(); if (SomebodyDrives) { StartWatch(); return; /* the same press must not open the room page as well */ } else { if (wrecked) FreezeMine(); ToLobby(t + 1.5f); } } if (!watching) return; var cam = CarCamera.MainCamera; if (cam == null || cam.Cam == null) { watching = false; return; }
        var hud = cam.Pause == null ? null : cam.Pause.CarUI; if (hud != null && !menuOpen) QuietHud(hud); var on = Watched; if (on == null || !on.drives || !SomebodyDrives) { if (SomebodyDrives) { if (watchSwitch == 0) watchSwitch = t + (on != null ? 2f : 0f); if (t >= watchSwitch) { watchSwitch = 0; NextWatch(1, true); } } else if (watchSwitch < t + 1e5f) { watchSwitch = t + 1e6f; ToLobby(t + 3.5f); } }   /* also when a change to somebody else was just under way: this used to be skipped then, and the picture stayed for good */ else watchSwitch = 0;
        if (!menuOpen && !travelling && !GamePaused) { bool room; int turn = WatchKeys(out room); if (turn != 0) NextWatch(turn); if (room) { OpenLobby(); return; } } on = Watched; if (on == null || on.car == null) return;
        // the game's own camera, only behind another car: distance, zoom, shake, blur and looking around are the same as when driving
        var c = on.car; if (film != null && film.enabled) film.enabled = false; if (cam.Car != c || !cam.enabled) Follow(cam, c); if (MyCar != null && !on.real) c.CurrentAtmoPressure = MyCar.Car.CurrentAtmoPressure; WatchFx(cam, on);   // otherwise the camera thinks it is in airless space and muffles the sound
    }
    // What the game's camera does when the own car boosts, meets a booster pad, uses overdrive, lands or hits a wall: it widens and shakes. The game gives that to its own driver only, so here the watched car gets the same, with the values of that car.
    static readonly AccessTools.FieldRef<CarObjectInteraction, float> padTime = Soft.Ref<CarObjectInteraction, float>("BoostingCounter"); static CarPhysics fxCar; static CarObjectInteraction fxObj; static CarAnimationData fxAnim; static NetCar fxFar; static bool fxBoost, fxOver, fxGround; static float fxBoostOff, fxPad, fxPadAt, fxOverAt, fxAir, fxSpeed, fxSpeedAt, fxWallAt; static int fxPads; static readonly List<Vector2> fxLate = new List<Vector2>(); static bool testNoKick; static int kicks;
    static void WatchFx(CarCamera cam, ShownCar on)
    {
        var c = on.car; float t = Time.unscaledTime, v = c.SpeedMagnitude; if (testNoKick || Time.timeScale == 0) return; Action<float, float> widen = (by, after) => { kicks++; if (after <= 0) cam.ExtraFOV += by; else fxLate.Add(new Vector2(t + after, by)); };
        if (fxCar != c) { fxCar = c; fxObj = c.GetComponent<CarObjectInteraction>(); fxAnim = c.GetComponentInChildren<CarAnimationData>(true); if (!farCars.TryGetValue(c, out fxFar)) fxFar = null; fxBoost = c.Boosting; fxOver = c.Overdrive; fxGround = c.Grounded; fxBoostOff = fxAir = fxWallAt = fxOverAt = t; fxPadAt = -9; fxPads = fxFar == null ? 0 : fxFar.pads; fxPad = fxObj == null ? 0 : padTime(fxObj); fxSpeed = v; fxSpeedAt = t; fxLate.Clear(); cam.ExtraFOV = cam.ExtraFOV_Lerped = cam.FovAddBoosting = 0; return; }   // another car: nothing is carried over from the last one
        for (int i = fxLate.Count - 1; i >= 0; i--) if (t >= fxLate[i].x) { cam.ExtraFOV += fxLate[i].y; fxLate.RemoveAt(i); } if (fxObj == null) return;
        if (c.Boosting && (!fxBoost || fxFar != null && t - fxBoostOff > c.O2_BoostDuration + 0.03f)) { fxBoostOff = t; widen(20f + fxObj.BoostInitialExtraFov, 0); widen(fxObj.BoostLateExtraFov, fxObj.BoostLateExtraFovTime); } fxBoost = c.Boosting;   // with the button held down, one boost follows the other without a gap that could be seen from afar
        float pad = padTime(fxObj); bool hit = fxFar != null ? fxFar.pads != fxPads : pad > fxPad + 0.05f; fxPads = fxFar == null ? 0 : fxFar.pads; fxPad = pad; if (hit) { if (t - fxPadAt > 1.2f) { widen(fxObj.BoostInitialExtraFov, 0); widen(fxObj.BoostLateExtraFov, fxObj.BoostLateExtraFovTime); } else widen(fxObj.BoostLateExtraFov * 0.5f + c.OverBoosting * 5f, 0); fxPadAt = t; }
        if (c.Overdrive && !fxOver) { fxOverAt = t; widen(fxObj.BoostLateExtraFov, fxObj.BoostLateExtraFovTime); cam.ShakeCamera(4, 0f, fxObj.OverdriveInitialShake, 5f); } fxOver = c.Overdrive; if (fxOver) cam.ShakeCamera(3, 0f, (c.OverdriveCurve == null ? 1f : c.OverdriveCurve.Evaluate(t - fxOverAt)) * fxObj.OverdriveShake, 5f);
        float far = (c.transform.position - cam.transform.position).magnitude; if (c.Grounded) { if (!fxGround && t - fxAir > 0.3f && fxAnim != null) cam.ShakeCamera(4, far, fxAnim.GroundedHitShake, 5f); fxAir = t; } fxGround = c.Grounded;
        if (t - fxSpeedAt > 0.12f) { if (fxSpeed - v > Mathf.Max(18f, fxSpeed * 0.16f) && t - fxWallAt > 0.5f && fxAnim != null && !(fxFar != null && fxFar.safe)) { fxWallAt = t; cam.ShakeCamera(4, far, fxAnim.WallHitShake, 5f); } fxSpeed = v; fxSpeedAt = t; }   // so much speed is only lost at a wall
    }
    static readonly System.Reflection.FieldInfo camDir = AccessTools.Field(typeof(CarCamera), "CamDir"), camPlaceNow = AccessTools.Field(typeof(CarCamera), "FinalCameraPosition"), camLast = AccessTools.Field(typeof(CarCamera), "LastPosition");
    // The displays show the own car, so they go. The speed lines at the edges are part of them in the game, but they belong to the view and stay.
    static GameObject quietHud; static readonly List<CanvasGroup> quiet = new List<CanvasGroup>(); static readonly List<UnityEngine.UI.Graphic> quietPart = new List<UnityEngine.UI.Graphic>();
    static void QuietHud(GameObject hud)
    {
        if (!hud.activeSelf) hud.SetActive(true); if (quietHud == hud) return; HudBack(); quietHud = hud; var keep = new HashSet<Transform>(); foreach (var s in FindObjectsByType<SpeedLines>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { foreach (var from in new[] { s.transform, s.Lines == null ? null : s.Lines.transform }) for (var z = from; z != null; z = z.parent) { keep.Add(z); if (z == hud.transform) break; } }
        Action<Transform> walk = null; walk = at => { foreach (Transform c in at) if (keep.Contains(c)) { var g = c.GetComponent<UnityEngine.UI.Graphic>(); if (g != null && g.enabled && c.GetComponent<SpeedLines>() == null && !FindObjectsByType<SpeedLines>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(s => s.Lines == g)) { g.enabled = false; quietPart.Add(g); } walk(c); } else { var group = c.GetComponent<CanvasGroup>(); if (group == null) group = c.gameObject.AddComponent<CanvasGroup>(); if (group.alpha > 0) { group.alpha = 0; quiet.Add(group); } } }; walk(hud.transform);
    }
    static void HudBack() { foreach (var q in quiet) if (q != null) q.alpha = 1; foreach (var q in quietPart) if (q != null) q.enabled = true; quiet.Clear(); quietPart.Clear(); quietHud = null; }
    // The game's own screen for whoever is out. Its buttons lead off the track, so only the picture is used; A or Enter goes on to watching.
    static GameObject retireMenu; static float retireAt; static string retireText = "";
    static void ShowRetire() { retireAt = 0; var cam = CarCamera.MainCamera; var o = cam == null ? null : cam.DisqualifiedMenu; if (o == null) { Toast(retireText, "You are out."); return; } var act = o.GetComponent<DisqualifiedAction>(); if (act != null) { act.enabled = false; if (act.InfoText != null) act.InfoText.text = retireText; } var hud = cam.Pause == null ? null : cam.Pause.CarUI; if (hud != null) hud.SetActive(false); o.SetActive(true); retireMenu = o; var an = o.GetComponent<Animator>(); if (an != null) an.speed = 1.8f; }
    static void HideRetire() { retireAt = 0; if (retireMenu != null) retireMenu.SetActive(false); retireMenu = null; }
    static readonly List<GameObject> realParts = new List<GameObject>();   // what the game has switched off on a computer driver of its own, on only while that one is watched
    static void Follow(CarCamera cam, CarPhysics c)
    {
        if (cam == null || c == null) return; var old = cam.Car; NetCar far; if (old != null && farCars.TryGetValue(old, out far)) far.Driven(false); foreach (var q in realParts) if (q != null) q.SetActive(false); realParts.Clear(); bool mine = MyCar != null && c == MyCar.Car; if (farCars.TryGetValue(c, out far)) far.Driven(true); else if (!mine) { foreach (var q in c.GetComponentsInChildren<DisableIfNotPlayer>(true)) { q.enabled = false; realParts.Add(q.gameObject); if (q.ExtraObjectsToDisable != null) realParts.AddRange(q.ExtraObjectsToDisable.Where(z => z != null)); } realParts.Remove(c.gameObject); foreach (var q in realParts) q.SetActive(true); } if (old != null && old != c && (MyCar == null || old != MyCar.Car)) old.AttachedCamera = null; cam.Car = c; cam.Target = c.CameraCenter != null ? c.CameraCenter : c.transform; cam.TargetFast = c.CameraCenterFast != null ? c.CameraCenterFast : cam.Target; c.AttachedCamera = cam; cam.enabled = true;
        var fwd = cam.Target.forward; if (camDir != null) camDir.SetValue(cam, -fwd); if (camPlaceNow != null) camPlaceNow.SetValue(cam, cam.Target.position); if (camLast != null) camLast.SetValue(cam, c.transform.position); cam.transform.SetPositionAndRotation(cam.Target.position - fwd * 6f + cam.Target.up * 1.5f, Quaternion.LookRotation(fwd, cam.Target.up));   // starts right behind it instead of flying over from the other end of the track
    }
    static int WatchKeys(out bool room)
    {
        if (Time.frameCount - shutFrame < 3) { room = false; return 0; }   // the press that closed the menu
        room = Input.GetKeyDown(KeyCode.Return); int d = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.E) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q) ? 1 : 0); ownRead = true; try { if (Rewired.ReInput.isReady) { var p = Rewired.ReInput.players.GetPlayer(0); room |= p.GetButtonDown("A") && FromPad(p, "A"); if (d == 0) d = (p.GetButtonDown("D_Right") || p.GetButtonDown("R1") ? 1 : 0) - (p.GetButtonDown("D_Left") || p.GetButtonDown("L1") ? 1 : 0); } } finally { ownRead = false; } return d;
    }
    void DrawWatch(float u)
    {
        if (watchCar && retireMenu != null) { var k = new Rect(Screen.width / 2f - 170 * u, Screen.height - 92 * u, 340 * u, 40 * u); Fill(k, new Color(0.05f, 0.06f, 0.08f, 0.78f)); Keys(new Rect(k.x + 20 * u, k.y, k.width - 40 * u, k.height), SomebodyDrives ? "A / Enter: watch the others" : "A / Enter: continue", Color.white, TextAnchor.MiddleLeft, 16 * u); }
        if (!watching) return; var all = ShownCars(); var p = all.FirstOrDefault(q => q.id == watchId); if (p == null) return; int place = 1 + (IsOut(p.finish) ? 0 : goneTimes.Count(q => p.finish <= 0 || q < p.finish)) + all.Count(q => q != p && !IsOut(q.finish) && (p.finish > 0 ? q.finish > 0 && q.finish < p.finish : q.finish > 0 || q.progress > p.progress)) + (myFinish > 0 && !IsOut(myFinish) ? 1 : 0); float w = 560 * u, h = 84 * u, x = (Screen.width - w) / 2f, y = Screen.height - h - (barIn > 0 && BarPlace.Value != 1 ? 40 + 92 * BarSize.Value / 100f : 40) * u;   // above the song that is playing
         Fill(new Rect(x, y, w, h), new Color(0.05f, 0.06f, 0.08f, 0.78f)); Fill(new Rect(x, y, w, 3 * u), p.colour); Draw(new Rect(x + 20 * u, y + 10 * u, w - 40 * u, 32 * u), p.name, p.colour, TextAnchor.MiddleLeft, 22 * u, true); Draw(new Rect(x + 20 * u, y + 10 * u, w - 40 * u, 32 * u), IsOut(p.finish) ? "OUT" : p.finish > 0 ? "FINISHED  " + Clock(p.finish) : PlaceWord(place) + "    LAP " + Mathf.Clamp(Mathf.FloorToInt(p.progress) + 1, 1, raceLaps) + "/" + raceLaps, Color.white, TextAnchor.MiddleRight, 18 * u, true);
        bool more = all.Count(q => q.drives) > 1; Keys(new Rect(x + 20 * u, y + 48 * u, w - 40 * u, 26 * u), (more ? "L1 R1 / Q E: other car     " : "") + "A / Enter: room page", new Color(0.75f, 0.78f, 0.84f), TextAnchor.MiddleLeft, 14 * u);
    }
}
