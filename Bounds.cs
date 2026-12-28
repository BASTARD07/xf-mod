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
        int at = rows.FindIndex(q => q.section == "IN THE CAR"); var a = new Row { section = "MAP", label = "No boundaries", help = "Leave the track without being put back or disqualified. You only return after falling for 10 seconds.", value = () => noBounds ? "ON" : "OFF", change = d => noBounds = d > 0, press = () => noBounds = !noBounds, reset = () => noBounds = false };
        var b = new Row { section = "MAP", label = "Reset position", help = "Returns you to the last safe spot, in the car or on foot.", value = () => "", press = () => { I.OpenMenu(false); PutBack(); } }; a.notice = b.notice = "SAVED"; a.noticeText = "Story and cups are saved, lap records are not."; b.noticeText = "Only moves you. Progress is saved as normal.";
        rows.Insert(at, b); rows.Insert(at, a);
    }
    static bool CarOut(CarObjectInteraction __instance) { if (!lettingBack && NetFell(__instance)) return false; if (!lettingBack && SectionCatches(__instance)) return false; if (!noBounds || lettingBack || __instance.Car == null || !__instance.Car.IsPlayer) return true; carCheated = true; outOfBoundsHits++; return false; }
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
        foreach (var w in walls) if (w != null) w.enabled = true; var ring = walls.FirstOrDefault(q => q != null && q.name == "inv"); var me = ring == null ? null : FootMe; if (me == null || !footHome.HasValue) return; var b = ring.bounds; var at = me.transform.position; if (at.x < b.min.x || at.z < b.min.z || at.z > b.max.z) MoveFoot(me, footHome.Value);   // closed again while outside: back in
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

    IEnumerator WallTest()
    {
        yield return TravelNow("NOMAD - ProvingGrounds Outside", null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 15f && (FootMe == null || !FootMe.Grounded)) yield return null; yield return new WaitForSecondsRealtime(1f); var me = FootMe; if (me == null) { W("  WALLS no player"); yield break; } var start = me.transform.position; var pits = FindObjectsByType<PitRespawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(q => q.Inp != null && q.Inp.Player); W("  WALLS start " + start + ", the game can put this player back itself=" + (pits > 0));
        foreach (bool open in new[] { false, true })
        {
            noBounds = open; yield return new WaitForSecondsRealtime(0.6f); string s = ""; foreach (var d in new[] { Vector3.left, Vector3.forward, Vector3.back }) { MoveFoot(me, start); yield return new WaitForSecondsRealtime(0.4f); float w0 = Time.unscaledTime; while (Time.unscaledTime - w0 < 4.5f) { var v = d * 20f; v.y = 3f; me.rigid.linearVelocity = v; yield return new WaitForFixedUpdate(); } s += d + " got " + Vector3.Dot(me.transform.position - start, d).ToString("F0") + " m, "; if (d == Vector3.left) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, open ? "wall_open.png" : "wall_closed.png")); yield return new WaitForSecondsRealtime(0.3f); } }
            W("  WALLS " + (open ? "option on: " : "as in the game: ") + s + "walls opened=" + walls.Count);
        }
        var land = start + Vector3.left * 90f + Vector3.up * 40f; RaycastHit hit; bool ground = Physics.Raycast(land, Vector3.down, out hit, 200f); if (ground) MoveFoot(me, hit.point); yield return new WaitForSecondsRealtime(2f); W("  WALLS standing outside: ground there=" + ground + " grounded=" + me.Grounded); MoveFoot(me, start + new Vector3(-900, 60, 0)); float f0 = Time.unscaledTime; while (Time.unscaledTime - f0 < 14f && me.transform.position.x < start.x - 600f) yield return null; W("  WALLS fell off the edge of the map: back after " + (Time.unscaledTime - f0).ToString("F1") + " s at " + me.transform.position);
        if (ground) MoveFoot(me, hit.point); yield return new WaitForSecondsRealtime(0.5f); noBounds = false; yield return new WaitForSecondsRealtime(0.5f); W("  WALLS turned off while outside: " + (me.transform.position - start).magnitude.ToString("F0") + " m from the start, walls solid again=" + walls.All(q => q.enabled)); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator BoundsTest()
    {
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; testThrottle = false; var car = MyCar; if (car == null) { W("  BOUNDS no car"); yield break; }
        W("  BOUNDS a safe spot from the game itself=" + (car.ResetPos != null)); car.ResetPos = RaceManager.CurrentRaceManager.CurrentCars.First(q => q.CarInteraction == car).StartPosition; car.DisqualifyOnOutOfBounds = true;
        foreach (bool off in new[] { false, true })
        {
            noBounds = off; outOfBoundsHits = 0; car.Disqualified = false; car.OutOfBoundsTimer = 5f; var far = car.ResetPos.position + Vector3.up * 80f + car.ResetPos.forward * 60f; car.Car.rigid.position = car.Car.transform.position = far; car.Car.rigid.linearVelocity = Vector3.zero; yield return new WaitForFixedUpdate();
            AccessTools.Method(typeof(CarObjectInteraction), "OnPitAction").Invoke(car, null); yield return new WaitForFixedUpdate(); W("  BOUNDS " + (off ? "option on" : "as in the game") + ": put back=" + ((car.Car.transform.position - far).magnitude > 40f) + " retired=" + car.Disqualified + " ignored=" + outOfBoundsHits);
        }
        car.Disqualified = false; PutBack(); yield return new WaitForFixedUpdate(); W("  BOUNDS put me back: distance from the safe spot=" + (car.Car.transform.position - car.ResetPos.position).magnitude.ToString("F1") + " retired=" + car.Disqualified);
        car.Car.rigid.position = car.Car.transform.position = car.ResetPos.position + Vector3.up * 9000f; car.Car.rigid.linearVelocity = Vector3.down * 40f; float s0 = Time.unscaledTime; while (Time.unscaledTime - s0 < 13f && car.Car.transform.position.y > car.ResetPos.position.y + 60f) yield return null; W("  BOUNDS falling with nothing below: back after " + (Time.unscaledTime - s0).ToString("F1") + " s, retired=" + car.Disqualified); noBounds = false;
    }
}
