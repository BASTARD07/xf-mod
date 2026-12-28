using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

// Tests for CarTune.cs. Not part of the download.
public partial class XFPerfFix
{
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
