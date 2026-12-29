using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using FluffyUnderware.Curvy;
using HarmonyLib;
using UnityEngine;

// The computer drivers. The game has them follow a line along the track, but on lower levels it also halves their steering, lets them aim too near or too far ahead,
// and they boost straight into bends. Here they steer fully, aim an even distance ahead, boost where it is straight, spread out, pass slower cars and find their way back.
// How strong they are (engine, boost, how good a line) stays as the game sets it.
public partial class XFPerfFix
{
    static ConfigEntry<int> RivalMode, RivalBand; static readonly string[] rivalNames = { "ORIGINAL", "MODIFIED, NOT STORY OR CUPS", "MODIFIED EVERYWHERE" }, bandNames = { "ORIGINAL", "GENTLE", "OFF" };
    static bool RivalPlace(int mode) { return mode == 2 || mode == 1 && (practice || netRace); }
    static bool RivalsBetter { get { return RivalPlace(RivalMode.Value); } }
    static float BandShare { get { return !RivalsBetter ? 1f : RivalBand.Value == 0 ? 1f : RivalBand.Value == 1 ? 0.35f : 0f; } }

    class Rival { public float aim, perM, since, bend, lane, pass, turn = 1f, slow, fell, was; public float place, lowPlace, push; public bool shifted, ready, dealt; public OtherCarCollisions touch; public CurvySpline low; }
    static readonly Dictionary<CarInput, Rival> rivals = new Dictionary<CarInput, Rival>(); static readonly System.Random laneDice = new System.Random();
    static readonly AccessTools.FieldRef<CarInput, float> ciPlace = Soft.Ref<CarInput, float>("SplinePos"), ciLow = Soft.Ref<CarInput, float>("LowSplinePos"), ciAdd = Soft.Ref<CarInput, float>("point_add"), ciWander = Soft.Ref<CarInput, float>("FinalWander");
    static readonly Action<CarInput> ciFind = Soft.Call<Action<CarInput>>(AccessTools.Method(typeof(CarInput), "GetSplinePos"));
    static bool rampOff = true, lanesOn = true, passOn = true, boostWise = true; static float boostBold = 2f;   // for the measurements only

    static void SetupRivals(ConfigFile cfg, Harmony h)
    {
        RivalMode = cfg.Bind("Rivals", "Driving", 0, new ConfigDescription("How the computer drivers drive: 0 as in the game, 1 modified in practice and online, 2 modified everywhere, also in the story and in cups.", new AcceptableValueRange<int>(0, 2)));
        RivalBand = cfg.Bind("Rivals", "RubberBanding", 0, new ConfigDescription("The game slows down drivers who are ahead of you and speeds up those behind: 0 as in the game, 1 gentle, 2 off.", new AcceptableValueRange<int>(0, 2)));
        I.Patch(h, typeof(CarInput), "FixedUpdate", nameof(RivalBefore), nameof(RivalAfter)); I.Patch(h, typeof(CarInput), "GetSplinePos", nameof(RivalLines), nameof(RivalLooks)); I.Patch(h, typeof(CarInput), "FakeUpdate", null, nameof(RivalBanding));
        I.Patch(h, typeof(CarPhysics), "Boost", nameof(RivalBoost), null); I.Patch(h, typeof(SplineTrigger), "ChooseRandomSpline", nameof(RivalRoute), null); I.Patch(h, typeof(SplineTrigger), "ExecuteStay", nameof(RivalFree), null); I.Patch(h, typeof(CarObjectInteraction), "OnPitAction", nameof(RivalFalls), nameof(RivalBack));
        rows.Add(new Row { page = 3, section = "COMPUTER DRIVERS", label = "Driving style", help = "MODIFIED changes how they steer, boost and overtake, in practice and online. EVERYWHERE also includes all other races, the story and cups.", value = () => rivalNames[RivalMode.Value], change = d => RivalMode.Value = (RivalMode.Value + d + 3) % 3, list = () => rivalNames, now = () => RivalMode.Value, pick = k => RivalMode.Value = k, reset = () => RivalMode.Value = 0 });
        rows.Add(new Row { page = 3, section = "COMPUTER DRIVERS", label = "Rubber banding", help = "The game slows drivers far ahead of you and speeds up those behind. GENTLE does it less. Needs Driving style set to MODIFIED.", value = () => bandNames[RivalBand.Value], change = d => RivalBand.Value = (RivalBand.Value + d + 3) % 3, list = () => bandNames, now = () => RivalBand.Value, pick = k => RivalBand.Value = k, reset = () => RivalBand.Value = 0 });
        SceneManagerHook();
    }
    static bool onLagos; static void SceneManagerHook() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) onLagos = s.name.EndsWith("Lagos"); }; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += s => { foreach (var q in rivals.Keys.Where(q => q == null).ToList()) rivals.Remove(q); }; }
    static Rival RivalOf(CarInput i) { Rival r; if (!rivals.TryGetValue(i, out r)) rivals[i] = r = new Rival { lane = (float)laneDice.NextDouble() * 8f - 4f, turn = i.TurningModifier }; return r; }
    static bool AiDrives(CarInput i) { return i != null && i.IsAi && !i.Replay && i.Car != null && i.Path != null && i.PathLow != null && i.Path.Length > 1f && (farCars.Count == 0 || !farCars.ContainsKey(i.Car)); }

    // The line a driver is on: back to the usual ones where a side road has ended without the game noticing.
    static void NormalLines(CarInput i) { var m = RaceManager.CurrentRaceManager; if (m == null || m.CenterSpline == null) return; i.Path = m.CenterSpline; i.PathLow = m.ProSpline2 != null ? m.ProSpline2 : m.CenterSpline; }
    static void RivalLines(CarInput __instance) { var i = __instance; Rival r; if (rivals.TryGetValue(i, out r) && r.shifted) { ciPlace(i) = r.place; ciLow(i) = r.lowPlace; r.shifted = false; } }
    // Fifteen times a second: where to aim, how sharp it gets ahead, and which side of the road.
    static void RivalLooks(CarInput __instance)
    {
        var i = __instance; if (!RivalsBetter || !AiDrives(i)) return; var m = RaceManager.CurrentRaceManager; if (m == null || m.CenterSpline == null) return; var r = RivalOf(i); var car = i.Car;
        if (!i.Path.Closed && i.Path != m.CenterSpline && i.Path != m.ProSpline && ciPlace(i) > 0.995f) { NormalLines(i); ciPlace(i) = i.Path.GetNearestPointTF(car.transform.position); ciLow(i) = i.PathLow.GetNearestPointTF(car.transform.position); }
        var p = i.Path; float v = car.SpeedMagnitude, place = ciPlace(i), d0 = p.TFToDistance(place), off = Mathf.Lerp(i.AI_SplineOffsetMin, i.AI_SplineOffsetMax + i.AI_FinalSplineOffset, car.NormalizedSpeed), want = p.TFToDistance(Mathf.Min(1f, place + off)) - d0, look = Mathf.Clamp(want, 8f + 0.1f * v, 30f + 0.4f * v), d1 = d0 + look;
        r.aim = (p.Closed && d1 > p.Length ? 1f + p.DistanceToTF(d1 - p.Length) : p.DistanceToTF(Mathf.Min(d1, p.Length))) - place; r.perM = r.aim / Mathf.Max(1f, look); r.since = 0; r.ready = true;
        // The sharpest bend between here and where the boost would take the car, sideways only: a loop or a hill is no reason to brake.
        float bend = 0; for (int k = 0; k < 4; k++) { float a = d0 + 20f + k * 1.35f * v / 4f; float ta = At(p, a), tb = At(p, a + 50f); var up = p.GetOrientationFast(ta) * Vector3.up; var fa = Vector3.ProjectOnPlane(p.GetTangentFast(ta), up); var fb = Vector3.ProjectOnPlane(p.GetTangentFast(tb), up); if (fa.sqrMagnitude > 0.01f && fb.sqrMagnitude > 0.01f) bend = Mathf.Max(bend, Vector3.Angle(fa, fb) * Mathf.Deg2Rad / 50f); } r.bend = bend;
        float calm = 1f - Mathf.Clamp01(bend * v / 0.5f), to = 0; if (passOn && m.CurrentCars != null)
        {
            var pos = car.transform.position; var fwd = car.transform.forward; var right = car.transform.right; float best = 999f; var others = m.CurrentCars; for (int k = 0; k < others.Count; k++) { var q = others[k]; var o = q == null ? null : q.CarScript; if (o == null || o == car) continue; var d = o.transform.position - pos; float ahead = Vector3.Dot(d, fwd), close = v - o.SpeedMagnitude; if (ahead < 1.5f || ahead > 12f + Mathf.Clamp(close, 0f, 40f) || close < -3f || ahead > best) continue; float side = Vector3.Dot(d, right); if (Mathf.Abs(side) > 2.8f || Mathf.Abs(Vector3.Dot(d, car.transform.up)) > 4f) continue; best = ahead; to = (side > 0 ? -3.6f : 3.6f) + side; }
        }
        r.pass = Mathf.MoveTowards(r.pass, to, (to == 0 ? 2.5f : 7f) * Mathf.Max(0.02f, i.SplinePathCheckFrequency)); float aside = Mathf.Clamp((lanesOn ? r.lane * calm : 0f) + r.pass, -6f, 6f); if (Mathf.Abs(aside) < 0.3f) return;
        // Only where there is road under it.
        float t1 = At(p, d1); var mid = p.InterpolateFast(t1); var u1 = p.GetOrientationFast(t1) * Vector3.up; var r1 = Vector3.Cross(u1, p.GetTangentFast(t1)).normalized; float total = ciWander(i) + aside; RaycastHit h; for (int k = 0; k < 3; k++) { var at = mid + r1 * (total + Mathf.Sign(total) * 2f); if (Physics.Raycast(at + u1 * 2f, -u1, out h, 5f, car.CollisionLayer, QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, u1) > 0.93f) { ciWander(i) = total; return; } total *= 0.5f; }
    }
    static float At(CurvySpline p, float d) { return p.DistanceToTF(p.Closed ? Mathf.Repeat(d, p.Length) : Mathf.Clamp(d, 0, p.Length)); }

    static void RivalBefore(CarInput __instance)
    {
        var i = __instance; Rival r; if (!AiDrives(i)) return; bool on = RivalsBetter; if (!on) { if (rivals.TryGetValue(i, out r)) { i.TurningModifier = r.turn; if (r.touch != null) r.touch.SmallPushForce = r.push; if (r.low != null && RaceManager.CurrentRaceManager != null && i.PathLow == RaceManager.CurrentRaceManager.CenterSpline) i.PathLow = r.low; rivals.Remove(i); } return; }
        if (RaceManager.CurrentRaceManager == null) return; r = RivalOf(i); if (!r.dealt) { r.dealt = true; var touch = i.GetComponentInChildren<OtherCarCollisions>(true); if (touch != null && touch.SmallPushForce > 0 && !i.Car.IsPlayer) { r.touch = touch; r.push = touch.SmallPushForce; touch.SmallPushForce = -100f; } }   // a few cars pull others towards them by mistake, all the rest push away
        if (onLagos && i.PathLow == RaceManager.CurrentRaceManager.LowSpline && RaceManager.CurrentRaceManager.CenterSpline != null) { r.low = i.PathLow; i.PathLow = RaceManager.CurrentRaceManager.CenterSpline; }   // the last piece of that line runs 90 m backwards
        float ramp = i.RaceManagerModifier; i.TurningModifier = rampOff && ramp > 0.02f && ramp < 1f ? Mathf.Min(1f / (ramp * ramp), 60f) : 1f;   // the soft start is meant for the engine; it was taken from the steering, twice
        r.since += Time.fixedDeltaTime; if (!r.ready) return; var car = i.Car; float off = Mathf.Lerp(i.AI_SplineOffsetMin, i.AI_SplineOffsetMax + i.AI_FinalSplineOffset, car.NormalizedSpeed), add = r.aim + car.SpeedMagnitude * r.since * r.perM;
        ciAdd(i) = add - off - car.NormalizedSpeed * Time.fixedDeltaTime * i.AI_PathCompensation; r.place = ciPlace(i); r.lowPlace = ciLow(i); r.shifted = true; if (i.Path.Closed && r.place + add > 1f) ciPlace(i) = r.place - 1f; if (i.PathLow.Closed && r.lowPlace + add > 1f) ciLow(i) = r.lowPlace - 1f;
        // Stuck: put back like a car that fell off, where the game allows that.
        var m = RaceManager.CurrentRaceManager; if (i.Obj == null || m == null || !m.Started || m.RaceTime < 8f || i.Obj.RaceComplete || i.Obj.Disqualified || i.Obj.DisqualifyOnOutOfBounds || i == (MyCar == null ? null : MyCar.Inp)) { r.slow = 0; return; } r.slow = car.SpeedMagnitude < 8f ? r.slow + Time.fixedDeltaTime : 0; if (r.slow > 4f) { r.slow = 0; i.Obj.OnPitAction(); }
    }
    static void RivalAfter(CarInput __instance) { RivalLines(__instance); }
    static bool RivalRoute(SplineTrigger __instance, CarInput __0) { if (!RivalsBetter || __instance.Splines == null || __instance.Splines.Length == 0 || __0 == null) return true; var s = __instance.Splines[UnityEngine.Random.Range(0, __instance.Splines.Length)]; if (s != null) __0.Path = __0.PathLow = s; return false; }   // the game never takes the last of the roads
    static void RivalBoost(CarPhysics __instance, ref bool __0)
    {
        if (!__0 || !boostWise || rivals.Count == 0 || __instance.CarObjects == null) return; var i = __instance.CarObjects.Inp; Rival r; if (i == null || !i.IsAi || !rivals.TryGetValue(i, out r)) return; float bold = boostBold + 0.5f * Mathf.Clamp01(i.PilotSkill); if (r.bend * (__instance.SpeedMagnitude + 45f) > bold) __0 = false;
    }
    static void RivalFalls(CarObjectInteraction __instance) { Rival r; if (rivals.Count > 0 && __instance.Inp != null && rivals.TryGetValue(__instance.Inp, out r)) r.was = __instance.Car.SpeedMagnitude; }
    static void RivalBack(CarObjectInteraction __instance, bool __runOriginal)
    {
        var o = __instance; Rival r; if (!__runOriginal || rivals.Count == 0 || o.Inp == null || !o.Inp.IsAi || o.RaceComplete || o.DisqualifyOnOutOfBounds || o.ResetPos == null || !rivals.TryGetValue(o.Inp, out r) || Time.time - r.fell < 0.5f) return; r.fell = Time.time; o.Car.rigid.linearVelocity = o.ResetPos.transform.forward * Mathf.Clamp(r.was * 0.5f, 25f, 90f); NormalLines(o.Inp); if (ciFind != null) ciFind(o.Inp);
    }
    static void RivalBanding(CarInput __instance) { var i = __instance; if (i.IsAi && i.UseRubberBandaid) i.RB_FinalMultiplier = Mathf.Lerp(1f, i.RB_FinalMultiplier, BandShare); }
    static bool RivalFree(SplineTrigger __instance, CarInput __0) { if (!__instance.ApplySlowdown || BandShare > 0.01f || __instance.StopAccelerating) return true; return false; }   // no braking near the finish either
}
