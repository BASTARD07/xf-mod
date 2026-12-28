using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

// "In the car" options. Never saved, and lap records are not kept while any of them is on.
public partial class XFPerfFix
{
    static bool infHull, infFuel, infO2, fullRam, overdriveAll, carCheated; static int topSpeed = 100, carAccel = 100, fixedKph; static float kphPer = 0; static CarUI kphFrom;
    class CarNormal { public float hull, fuel; public AnimationCurve ram; public float max, power, drag, reverse, vac1, vac2, boost; public bool scaled, boosting; }
    static readonly ConditionalWeakTable<CarPhysics, CarNormal> carNormals = new ConditionalWeakTable<CarPhysics, CarNormal>();
    static bool CarTuned { get { return infHull || infFuel || infO2 || fullRam || topSpeed != 100 || carAccel != 100 || fixedKph > 0 || overdriveAll || noBounds || autopilot; } }

    static void SetupCarTune(Harmony h)
    {
        I.Patch(h, typeof(CarCamera), "LateUpdate", null, nameof(CameraBack)); I.Patch(h, typeof(CarPhysics), "FixedUpdate", nameof(CarBefore), nameof(CarAfter));
        I.Patch(h, typeof(CarInput), "FixedUpdate", nameof(AllowOverdrive), null);
        I.Patch(h, typeof(CarPhysics), "Boost", nameof(BoostBefore), nameof(BoostAfter));
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) carCheated = wentBack = false; };
        var list = new List<Row>(); const string sec = "IN THE CAR";
        Action<string, string, Func<bool>, Action<bool>> sw = (label, help, get, set) => list.Add(new Row { section = sec, label = label, help = help, value = () => get() ? "ON" : "OFF", change = d => set(d > 0), press = () => set(!get()), reset = () => set(false) });
        sw("Autopilot", "The computer drives your car while you watch. Turn it off to drive again.", () => autopilot, v => autopilot = v);
        list.Add(new Row { section = sec, label = "Autopilot skill", help = "How well the autopilot drives. Higher levels take faster lines and boost harder.", value = () => levelNames[autoLevel], change = d => { autoLevel = Mathf.Clamp(autoLevel + d, 1, levelNames.Length - 1); if (autoDriving && autoCar != null) AutoSkill(autoCar.Inp); }, list = () => levelNames.Skip(1).ToArray(), now = () => autoLevel - 1, pick = k => { autoLevel = k + 1; if (autoDriving && autoCar != null) AutoSkill(autoCar.Inp); }, reset = () => autoLevel = 3 });
        sw("Infinite hull", "Crashes and heat never damage your car.", () => infHull, v => infHull = v); sw("Infinite fuel", "The fuel tank never empties.", () => infFuel, v => infFuel = v);
        sw("Infinite O2", "Boost for as long as you like.", () => infO2, v => infO2 = v); sw("Full RAM", "The air intake always runs at full power, so O2 refills quickly.", () => fullRam, v => fullRam = v);
        sw("Overdrive everywhere", "Use OVERDRIVE even where the game blocks it, such as in time trials or early in a race.", () => overdriveAll, v => overdriveAll = v);
        list.Add(new Row { section = sec, label = "Top speed", help = "100% is the normal game. Very high speeds can throw you off the track.", value = () => topSpeed + "%", change = d => topSpeed = Mathf.Clamp(topSpeed + d * 10, 10, 500), reset = () => topSpeed = 100 });
        list.Add(new Row { section = sec, label = "Acceleration", help = "How quickly the car reaches its top speed. 100% is the normal game.", value = () => carAccel + "%", change = d => carAccel = Mathf.Clamp(carAccel + d * 10, 10, 500), reset = () => carAccel = 100 });
        list.Add(new Row { section = sec, label = "Fixed speed", help = "Your car holds exactly this speed while you accelerate.", value = () => fixedKph == 0 ? "OFF" : fixedKph.ToString("N0") + " KP/H", change = d => fixedKph = Mathf.Clamp(fixedKph + d * 50, 0, 6000), reset = () => fixedKph = 0 });
        list.Add(new Row { section = sec, label = "Reset car settings", help = "Turns off all car cheats and resets the speeds.", value = () => "", press = ResetCarTune });
        rows.InsertRange(rows.FindLastIndex(q => q.page == 1) + 1, list);
    }
    static void ResetCarTune() { infHull = infFuel = infO2 = fullRam = overdriveAll = autopilot = false; topSpeed = carAccel = 100; fixedKph = 0; }

    // The game switches overdrive off for time trials, which is the mode practice runs in, and turns it on later in a race.
    // Attacks: races of the mod run as a time trial for the game, and there it never switches them on. So this does it, after the same time as in a normal race: online when cars can touch, and in practice when others drive along.
    static CarInput fightBy; static bool Fights { get { return netRace ? netContact : practice && !roamOn && !PracticeCounts && othersNow > 0; } }
    static float FightFrom(RaceManager m) { return m.Racecontainer == null || m.Racecontainer.Race == null ? 5f : Mathf.Clamp(m.Racecontainer.Race.CombatEnableTime, 0f, 20f); }
    static void AllowAttack(CarInput inp)
    {
        var m = RaceManager.CurrentRaceManager; bool want = Fights && m != null && m.Started && m.RaceTime > FightFrom(m); if (want && !inp.AttackEnabled) { inp.AttackEnabled = true; fightBy = inp; if (inp.Obj != null) inp.Obj.CombatEnabledSignal = true; I.W("attacks on after " + m.RaceTime.ToString("F1") + " s"); } else if (!want && fightBy == inp) { inp.AttackEnabled = false; fightBy = null; }
    }
    static CarInput overBy; static void AllowOverdrive(CarInput __instance) { if (__instance.IsAi) return; AllowAttack(__instance); if (practice && !PracticeCounts || overdriveAll) { if (!__instance.OverdriveEnabled) { overBy = __instance; __instance.OverdriveEnabled = true; } } else if (overBy == __instance) { __instance.OverdriveEnabled = false; overBy = null; } }   // only what was switched on here is switched off again
    static bool testOverdrive;
    IEnumerator OverdriveTest()
    {
        foreach (bool ours in new[] { false, true })
        {
            yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); if (!ours) practice = false; float t0 = Time.unscaledTime; testThrottle = true;   // without practice this is the game's plain time trial
            while (Time.unscaledTime - t0 < 20f && (CarCamera.MainCamera == null || CarCamera.MainCamera.Car == null || CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude < 12f)) yield return null;
            var c = CarCamera.MainCamera.Car; float hull = c.Hull, fuel = c.FuelAmmount, v = c.rigid.linearVelocity.magnitude; bool went = false; testOverdrive = true; float s0 = Time.unscaledTime; while (Time.unscaledTime - s0 < 3f) { yield return null; went |= c.Overdrive; } testOverdrive = false; testThrottle = false;
            W("  OVERDRIVE " + (ours ? "practice" : "the game's own time trial") + ": started=" + went + ", speed " + v.ToString("F0") + " -> " + c.rigid.linearVelocity.magnitude.ToString("F0") + ", hull " + hull.ToString("F2") + " -> " + c.Hull.ToString("F2") + ", fuel " + fuel.ToString("F2") + " -> " + c.FuelAmmount.ToString("F2")); practice = true;
        }
    }

    static void KeepFull(CarPhysics c, CarNormal n)
    {
        n.hull = infHull ? Mathf.Max(n.hull, c.Hull) : c.Hull; n.fuel = infFuel ? Mathf.Max(n.fuel, c.FuelAmmount) : c.FuelAmmount;   // never drops below the most it has had since switching on
        c.Hull = n.hull; c.FuelAmmount = n.fuel; if (infO2) c.CurrentO2 = c.MaxO2;
    }
    // The car's own numbers are changed only while its step runs, so the garage, parts and other code always see the real ones.
    static AnimationCurve ramOf, ramFull;
    static void CarBefore(CarPhysics __instance)
    {
        var c = __instance; if (!c.IsPlayer || !CarTuned) return; carCheated = true; var n = carNormals.GetOrCreateValue(c); KeepFull(c, n);
        n.scaled = true; n.max = c.MaxSpeed; n.power = c.EnginePower; n.drag = c.BaseDrag; n.reverse = c.ReversingMaxSpeed; n.vac1 = c.Vaccum_O2_EnginePower; n.vac2 = c.Vaccum_No_O2_EnginePower; n.ram = c.RamGainOverDrag;
        float k = topSpeed / 100f, a = carAccel / 100f; c.MaxSpeed *= k; c.ReversingMaxSpeed *= k; c.EnginePower *= k * a; c.Vaccum_O2_EnginePower *= k * a; c.Vaccum_No_O2_EnginePower *= k * a; c.BaseDrag *= a;
        if (fullRam && n.ram != null && n.ram.length > 0) { if (!ReferenceEquals(ramOf, n.ram)) { ramOf = n.ram; ramFull = AnimationCurve.Constant(0, 1, n.ram.keys.Max(q => q.value)); } c.RamGainOverDrag = ramFull; }
    }
    static void CarAfter(CarPhysics __instance)
    {
        var c = __instance; if (!c.IsPlayer) return; CarNormal n; if (!carNormals.TryGetValue(c, out n) || !n.scaled) return;
        n.scaled = false; c.MaxSpeed = n.max; c.EnginePower = n.power; c.BaseDrag = n.drag; c.ReversingMaxSpeed = n.reverse; c.Vaccum_O2_EnginePower = n.vac1; c.Vaccum_No_O2_EnginePower = n.vac2; c.RamGainOverDrag = n.ram; KeepFull(c, n);
        if (fixedKph <= 0 || c.CurrentAccel <= 0) return;
        if (kphFrom == null) { kphFrom = FindAnyObjectByType<CarUI>(); if (kphFrom != null) kphPer = kphFrom.KphMultiplier; }
        if (kphPer > 0) { var v = c.rigid.linearVelocity; if (v.sqrMagnitude > 0.01f) c.rigid.linearVelocity = v.normalized * (fixedKph / kphPer); }
    }
    static void BoostBefore(CarPhysics __instance)
    {
        var c = __instance; if (!c.IsPlayer || topSpeed == 100 && carAccel == 100) return; var n = carNormals.GetOrCreateValue(c); n.boosting = true; n.boost = c.O2_BoostPower; c.O2_BoostPower *= topSpeed / 100f * carAccel / 100f;
    }
    static void BoostAfter(CarPhysics __instance) { CarNormal n; if (__instance.IsPlayer && carNormals.TryGetValue(__instance, out n) && n.boosting) { n.boosting = false; __instance.O2_BoostPower = n.boost; } }

    IEnumerator CarTuneTest()
    {
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; testThrottle = true;
        while (Time.unscaledTime - t0 < 20f && (CarCamera.MainCamera == null || CarCamera.MainCamera.Car == null || CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude < 5f)) yield return null;
        var c = CarCamera.MainCamera == null ? null : CarCamera.MainCamera.Car; if (c == null) { W("  CARTUNE no car"); testThrottle = false; yield break; }
        var pos = c.rigid.position; var rot = c.rigid.rotation; float max = c.MaxSpeed, power = c.EnginePower, drag = c.BaseDrag; W("  CARTUNE start after " + (Time.unscaledTime - t0).ToString("F1") + "s max=" + max + " power=" + power + " drag=" + drag + " hull=" + c.Hull + " fuel=" + c.FuelAmmount + " maxO2=" + c.MaxO2);
        foreach (var t in new[] { "normal", "top200", "accel200", "fixed1000", "infinite" })
        {
            ResetCarTune(); if (t == "top200") topSpeed = 200; if (t == "accel200") carAccel = 200; if (t == "fixed1000") fixedKph = 1000; if (t == "infinite") { infHull = infFuel = infO2 = fullRam = true; }
            c.rigid.position = pos; c.rigid.rotation = rot; c.rigid.linearVelocity = c.transform.forward * 5f; c.rigid.angularVelocity = Vector3.zero; if (t == "infinite") { yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); c.Hull -= 0.3f; c.FuelAmmount -= 0.3f; c.CurrentO2 = 0; }
            string line = ""; for (int k = 0; k < 3; k++) { yield return new WaitForSecondsRealtime(1f); line += (c.rigid.linearVelocity.magnitude * (kphPer > 0 ? kphPer : FindAnyObjectByType<CarUI>().KphMultiplier)).ToString("F0") + " "; }
            W("  CARTUNE " + t + ": km/h after 1,2,3 s = " + line + "| hull=" + c.Hull.ToString("F2") + " fuel=" + c.FuelAmmount.ToString("F2") + " O2=" + c.CurrentO2.ToString("F1") + "/" + c.MaxO2 + " ram=" + c.CurrentRam.ToString("F2") + " | own numbers kept=" + (c.MaxSpeed == max && c.EnginePower == power && c.BaseDrag == drag));
        }
        ResetCarTune(); testThrottle = false; page = 1; selected = rows.FindIndex(q => q.label == "Fixed speed"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "player.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
    }
}
