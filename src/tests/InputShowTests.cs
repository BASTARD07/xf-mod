using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Tests for InputShow.cs. Not part of the download.
public partial class XFPerfFix
{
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
