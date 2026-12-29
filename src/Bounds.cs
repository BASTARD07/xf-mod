using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Going anywhere on the map: no being put back and no being retired for leaving the track.
public partial class XFPerfFix
{
    static bool noBounds, lettingBack; static float carAirSince = -1, footAirSince = -1; static int outOfBoundsHits; const float FallLimit = 10f;
    static void SetupBounds(Harmony h)
    {
        I.Patch(h, typeof(CarObjectInteraction), "OnPitAction", nameof(CarOut), null); I.Patch(h, typeof(PitRespawner), "OnTriggerEnter", nameof(FootOut), null);
        int at = rows.FindIndex(q => q.section == "IN THE CAR"); var a = new Row { section = "MAP", label = "No boundaries", help = "Leave the track without being put back or disqualified. You're only put back after falling for 10 seconds.", value = () => noBounds ? "ON" : "OFF", change = d => noBounds = d > 0, press = () => noBounds = !noBounds, reset = () => noBounds = false };
        var b = new Row { section = "MAP", label = "Reset position", help = "Returns you to the last safe spot, in the car or on foot.", value = () => "", press = () => { I.OpenMenu(false); PutBack(); } }; a.notice = b.notice = "SAVED"; a.noticeText = "Story and cups are saved, lap records are not."; b.noticeText = "Only moves you. Progress is saved as normal.";
        rows.Insert(at, b); rows.Insert(at, a);
    }
    static bool CarOut(CarObjectInteraction __instance) { if (!lettingBack && NetFell(__instance)) return false; if (!lettingBack && SectionCatches(__instance)) return false; if (!noBounds || lettingBack || __instance.Car == null || !__instance.Car.IsPlayer || __instance != MyCar) return true;   /* in split screen only the first car is watched and put back, so the second keeps the game's own rule */ carCheated = true; outOfBoundsHits++; return false; }
    static bool FootOut(PitRespawner __instance, Collider col) { return !(noBounds && !lettingBack && __instance.Inp != null && __instance.Inp.Player && col.CompareTag("PitCollider")); }
    static CarObjectInteraction MyCar { get { var m = RaceManager.CurrentRaceManager; if (m != null && m.PlayerCar1 != null) return m.PlayerCar1; var c = CarCamera.MainCamera; return c != null && c.isActiveAndEnabled && c.Car != null ? c.Car.GetComponent<CarObjectInteraction>() : null; } }
    static void PutBack()
    {
        var car = MyCar; carAirSince = footAirSince = -1;
        if (car != null && car.Car != null && car.ResetPos == null) { var m = RaceManager.CurrentRaceManager; var e = m == null || m.CurrentCars == null ? null : m.CurrentCars.FirstOrDefault(q => q.CarInteraction == car); if (e != null) car.ResetPos = e.StartPosition; }   // no checkpoint yet: back to the start
        if (car != null && car.Car != null && car.ResetPos != null)
        {
            bool dq = car.DisqualifyOnOutOfBounds; car.DisqualifyOnOutOfBounds = false; lettingBack = true; try { AccessTools.Method(typeof(CarObjectInteraction), "OnPitAction").Invoke(car, null); } catch (Exception e) { I.Logger.LogError("Reset position: " + e.Message); } lettingBack = false; car.DisqualifyOnOutOfBounds = dq; return;   // being put back this way never retires you
        }
        var foot = FindObjectsByType<PitRespawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.Inp != null && q.Inp.Player); if (foot == null || foot.Positions == null || foot.Positions.Count == 0) { var me = FootMe; if (me != null && footSafe.HasValue) MoveFoot(me, footSafe.Value); return; }
        MoveFoot(foot.Char, foot.Positions[0]);
    }
    static void MoveFoot(CharacterPhysics c, Vector3 to)
    {
        c.rigid.position = c.transform.position = to + Vector3.up * 0.3f; c.rigid.linearVelocity = Vector3.zero;
    }
    static CharacterPhysics FootMe { get { var i = FindObjectsByType<CharacterInput>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.Player); if (i == null) return null; var c = i.GetComponentInParent<CharacterPhysics>(); return c != null ? c : i.GetComponentInChildren<CharacterPhysics>(); } }
    // The proving grounds are closed in by two sheets: one shows the X's when you come near, the other goes all the way round and is never drawn. The land carries on behind them.
    static readonly System.Collections.Generic.List<Collider> walls = new System.Collections.Generic.List<Collider>(); static bool wallsOff; static int wallScene; static Vector3? footSafe, footHome;
    static bool IsWall(Collider c) { if (c.isTrigger || !c.enabled) return false; var r = c.GetComponent<Renderer>(); return r != null && (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("InvisibleWall") || !r.enabled && c.name == "inv"); }
    static void WatchWalls()
    {
        int scene = SceneManager.GetActiveScene().handle; if (scene != wallScene) { wallScene = scene; walls.Clear(); wallsOff = false; footSafe = footHome = null; } if (wallsOff == noBounds) return; wallsOff = noBounds;
        if (noBounds) { walls.Clear(); walls.AddRange(FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(IsWall)); foreach (var w in walls) w.enabled = false; if (walls.Count > 0) I.W("walls opened: " + string.Join(", ", walls.Select(q => q.name))); return; }
        foreach (var w in walls) if (w != null) w.enabled = true; var ring = walls.FirstOrDefault(q => q != null && q.name == "inv"); var me = ring == null ? null : FootMe; if (me == null || !footHome.HasValue) return; var b = ring.bounds; var at = me.transform.position; if (at.x < b.min.x || at.x > b.max.x || at.z < b.min.z || at.z > b.max.z) MoveFoot(me, footHome.Value);   // closed again while outside: back in
    }
    static float nextFall;
    static void WatchFalling()
    {
        WatchWalls();
        if (!noBounds || Time.unscaledTime < nextFall) return; nextFall = Time.unscaledTime + 0.25f; var car = MyCar;
        if (car != null && car.Car != null && car.Car.rigid != null) { if (car.Car.Grounded || car.Car.rigid.linearVelocity.y > -5f) carAirSince = Time.time; else if (carAirSince < 0) carAirSince = Time.time; if (Time.time - carAirSince > FallLimit) { I.W("fell for " + FallLimit + " s, putting the car back"); PutBack(); } return; }
        var me = FootMe; if (me == null || me.rigid == null) return; if (me.Grounded) { footSafe = me.transform.position; if (!footHome.HasValue) footHome = footSafe; }
        if (me.Grounded || me.rigid.linearVelocity.y > -2f) footAirSince = Time.time; else if (footAirSince < 0) footAirSince = Time.time; if (Time.time - footAirSince > FallLimit) { I.W("fell for " + FallLimit + " s, putting the player back"); PutBack(); }
    }
}
