using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Bounds.cs. Not part of the download.
public partial class XFPerfFix
{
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
