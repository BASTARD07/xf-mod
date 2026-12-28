using System;
using System.Collections.Generic;
using UnityEngine;

// Keeps a touch between two cars on the road. The game pushes along the line between them; a car of another player that is shown a little higher or lower
// would press one through the road, because a car only floats 20 cm above it. And if a car gets below the road all the same, it is lifted back up at once.
public partial class XFPerfFix
{
    static bool pushFlat = true, liftUp = true; static Vector3 forceWas; static int lifts; static float deepest;   // the two switches are for the test only
    static Vector3 Flat(CarPhysics c, Vector3 d) { if (!pushFlat || c == null || c.self == null) return d; var f = Vector3.ProjectOnPlane(d, c.self.up); return f.sqrMagnitude < 0.0025f ? c.self.right * (Vector3.Dot(d, c.self.right) < 0 ? -1f : 1f) : f.normalized * d.magnitude; }
    static void TouchBegins(CarPhysics c) { forceWas = c.rigid.GetAccumulatedForce(); }
    // After the game has worked out the push: what of it goes up or down is taken back.
    static void NetTouched(OtherCarCollisions __instance, Collider __0)
    {
        if (touched != __instance || touched == null) return; touched = null; if (!pushFlat || __0 == null) return; OtherCarCollisions o; if (!__0.TryGetComponent(out o) || FarOf(o) == null || __instance.Reference == null || __instance.Reference.Car == null || FarOf(__instance) != null) return;
        var c = __instance.Reference.Car; var up = c.self.up; float v = Vector3.Dot(c.rigid.GetAccumulatedForce() - forceWas, up); if (Mathf.Abs(v) > 0.001f) c.rigid.AddForce(-up * v, ForceMode.Force); forceWas = c.rigid.GetAccumulatedForce();
    }

    static Vector3 roadPos, roadUp; static Quaternion roadRot; static Transform roadPart; static float roadTime = -9; static int roadRace = -1;
    // Called with every physics step while racing online.
    static void KeepUp(CarObjectInteraction me)
    {
        var c = me == null ? null : me.Car; if (c == null || c.rigid == null || roamOn || !netRace || netState != NetState.Racing || Time.timeScale == 0) { roadTime = -9; return; } float t = Time.time; if (roadRace != raceNo) { roadRace = raceNo; roadTime = -9; }
        RaycastHit h; var pos = c.rigid.position; var up = c.rigid.rotation * Vector3.up; if (Physics.Raycast(pos + up * 0.1f, -up, out h, 4f, c.CollisionLayer, QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, up) > 0.3f) { roadPos = h.point; roadUp = h.normal; roadRot = c.rigid.rotation; roadPart = h.transform; roadTime = t; return; }
        if (t - roadTime > 1.5f) return;
        // Behind a wall it was in front of a moment ago: pressed through it or thrown over it.
        if (liftUp && t - roadTime > 0.05f && Physics.Linecast(roadPos + roadUp * 0.5f, pos, out h, c.SideWallCollisionLayer, QueryTriggerInteraction.Ignore) && Mathf.Abs(Vector3.Dot(h.normal, roadUp)) < 0.5f)
        {
            lifts++; var away = Vector3.ProjectOnPlane(h.normal, roadUp).normalized; float room = Vector3.Dot(roadPos - h.point, away); c.rigid.position = roadPos + roadUp * 0.25f + away * Mathf.Max(0, 1.5f - room); var on = Vector3.ProjectOnPlane(c.rigid.linearVelocity, roadUp); on -= away * Mathf.Min(0, Vector3.Dot(on, away)); c.rigid.linearVelocity = on; c.rigid.rotation = roadRot;
            I.W("online: put back in front of a wall (" + h.transform.name + "), last touch " + (Time.unscaledTime - touchAt).ToString("F2") + " s before, progress " + netProgress.ToString("F3")); return;
        }
        float below = -Vector3.Dot(pos - roadPos, roadUp); if (below < 0.05f) return;   // in the air, not under it
        if (!Physics.Raycast(pos + roadUp * 7f, -roadUp, out h, 7f, c.CollisionLayer, QueryTriggerInteraction.Ignore) || h.transform != roadPart || Vector3.Dot(h.normal, roadUp) < 0.5f) return; deepest = Mathf.Max(deepest, 7f - h.distance); if (!liftUp) return;
        lifts++; var v = c.rigid.linearVelocity; c.rigid.position = h.point + h.normal * 0.25f; c.rigid.linearVelocity = Vector3.ProjectOnPlane(v, h.normal); c.rigid.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(c.rigid.rotation * Vector3.forward, h.normal), h.normal);
        I.W("online: lifted back onto the road from " + (7f - h.distance).ToString("F2") + " m below, last touch " + (Time.unscaledTime - touchAt).ToString("F2") + " s before, progress " + netProgress.ToString("F3"));
    }

    // The first seconds after the start in numbers, and the moment the road is lost: where the car was, how it moved, what touched it.
    static float nextStep, lostAt; static bool lostTold;
    static string Whereabouts(CarPhysics c)
    {
        var line = RaceManager.CurrentRaceManager.CenterSpline; float tf = line.GetNearestPointTF(c.rigid.position); var way = line.GetTangent(tf).normalized; var up = line.GetOrientationFast(tf) * Vector3.up; var d = c.rigid.position - line.Interpolate(tf); var v = c.rigid.linearVelocity; var right = Vector3.Cross(up, way); RaycastHit h, l; bool road = Physics.Raycast(c.rigid.position + c.self.up * 0.1f, -c.self.up, out h, 30f, c.CollisionLayer, QueryTriggerInteraction.Ignore);
        return "right of the middle " + Vector3.Dot(d, right).ToString("F1") + ", above it " + Vector3.Dot(d, up).ToString("F1") + ", height over the road " + (road ? (h.distance - 0.1f).ToString("F2") + " (" + h.transform.name + ")" : "none") + ", speed " + v.magnitude.ToString("F0") + ", of it to the right " + Vector3.Dot(v, right).ToString("F1") + " and up " + Vector3.Dot(v, up).ToString("F1") + ", wall left " + (Physics.Raycast(c.rigid.position, -c.self.right, out l, 40f, c.SideWallCollisionLayer, QueryTriggerInteraction.Ignore) ? l.distance.ToString("F1") + " " + l.transform.name : "none") + ", right " + (Physics.Raycast(c.rigid.position, c.self.right, out l, 40f, c.SideWallCollisionLayer, QueryTriggerInteraction.Ignore) ? l.distance.ToString("F1") + " " + l.transform.name : "none") + ", tilt to the road " + Vector3.Angle(c.self.up, up).ToString("F0") + ", facing " + Vector3.Angle(c.self.forward, way).ToString("F0") + " off";
    }
    static void TellGround(CarObjectInteraction me)
    {
        if (!netRace || netState != NetState.Racing || me == null || me.Car == null || RaceManager.CurrentRaceManager == null || RaceManager.CurrentRaceManager.CenterSpline == null) { nextStep = lostAt = 0; lostTold = false; return; } float since = (float)(NetNow - myStart), t = Time.unscaledTime;
        if (me.Car.Grounded) { lostAt = 0; lostTold = false; } else if (lostAt == 0) lostAt = t; if (lostAt > 0 && t - lostAt > 0.3f && !lostTold && since < 20f) { lostTold = true; I.W("online: no ground for 0.3 s at " + since.ToString("F1") + " s: " + Whereabouts(me.Car) + ", last touch " + (touchAt < 0 ? "none" : (t - touchAt).ToString("F1") + " s ago")); }
        if (testNet && since < 10f && t >= nextStep) { nextStep = t + 0.5f; I.W("  STEP " + since.ToString("F1") + " s: " + Whereabouts(me.Car)); }
    }

    // Which moments were long, and what happened in them.
    static float freezeAt; static int gcWas; static long heapWas; static string lately = ""; static float latelyAt = -9;
    static void Lately(string what) { lately = what; latelyAt = Time.realtimeSinceStartup; }
    static void WatchFreezes()
    {
        int gc = GC.CollectionCount(0); long heap = GC.GetTotalMemory(false); float dt = Time.unscaledDeltaTime; if (netRace && netState == NetState.Racing && dt > 0.1f && Time.unscaledTime > freezeAt) { freezeAt = Time.unscaledTime + 0.5f; I.W("online: froze for " + (dt * 1000).ToString("F0") + " ms at " + (NetNow - myStart).ToString("F1") + " s, memory cleaned " + (gc - gcWas) + " times, " + (heapWas >> 20) + " to " + (heap >> 20) + " MB, last thing " + (latelyAt < 0 ? "none" : lately + " " + (Time.realtimeSinceStartup - latelyAt).ToString("F2") + " s ago")); }
        gcWas = gc; heapWas = heap;
    }
}
