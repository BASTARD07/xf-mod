using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FluffyUnderware.Curvy;
using UnityEngine;

// Measures how the computer drivers get round a track: as in the game, and with the mod's changes.
public partial class XFPerfFix
{
    class RivalLog { public int walls, cars, falls, flips, slow, brake, steps; public float way, last = -1, sign, side, speed; public List<float> sides = new List<float>(); }
    static Dictionary<CarPhysics, RivalLog> rivalLogs;
    static void RivalBump(CarPhysics __instance, string __0, bool __3) { RivalLog l; if (rivalLogs == null || __3 || !rivalLogs.TryGetValue(__instance, out l)) return; if (__0 == "Untagged" || __0 == "Bumpy" || __0 == "WetRoad") l.walls++; else if (__0 == "OtherCar" || __0 == "Small" || __0 == "Big") l.cars++; }
    static bool bumpHook;
    IEnumerator RivalMeasure(string[] names, string kinds, int level, float seconds)
    {
        if (!bumpHook) { bumpHook = true; I.Patch(new HarmonyLib.Harmony("xf.test.rivals"), typeof(CarPhysics), "SideCollisionHappened", null, nameof(RivalBump)); }
        int racers = PracticeRacers.Value, mode0 = RivalMode.Value, band0 = RivalBand.Value; string slots0 = SlotStore.Value; bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; PracticeRacers.Value = 12; foreach (var s in slots) { s.x = -1; s.y = 0; s.level = level; }
        LoadPlanets(false); yield return NetWait(10, () => tracks.Count > 0);
        foreach (var name in names) foreach (char kind in kinds)
        {
            RivalMode.Value = kind == '0' ? 0 : 1; rampOff = kind != 'r'; lanesOn = passOn = kind != 'l'; boostWise = kind != 'b'; boostBold = kind >= '2' && kind <= '9' ? kind - '0' : 2f; UnityEngine.Random.InitState(7); yield return TravelNow(tracks.First(q => q.EndsWith(name, StringComparison.OrdinalIgnoreCase)), null); yield return NetWait(20, () => RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started && MyCar != null); var m = RaceManager.CurrentRaceManager; if (m == null || MyCar == null) { W("  RIVALS " + name + " did not start"); continue; }
            var line = m.CenterSpline; var cars = m.CurrentCars.Where(q => q.CarInteraction != MyCar && q.CarInput != null && q.CarInput.IsAi).ToList(); rivalLogs = new Dictionary<CarPhysics, RivalLog>(); foreach (var c in cars) rivalLogs[c.CarScript] = new RivalLog(); autopilot = true; float mineWas = -1, mineWay = 0; Time.timeScale = 3f; float t0 = Time.time; int step = 0; var falls = new Dictionary<CarPhysics, Vector3>(); bool weak = false;
            while (Time.time - t0 < seconds && m != null && MyCar != null)
            {
                yield return new WaitForFixedUpdate(); if (MyCar == null) break; if (step % 12 == 0) { float md = line.TFToDistance(line.GetNearestPointTF(MyCar.Car.transform.position)); if (mineWas >= 0) { float g = md - mineWas; if (g < -line.Length / 2) g += line.Length; if (Mathf.Abs(g) < 200f) mineWay += g; } mineWas = md; } if (Time.timeScale != 3f) Time.timeScale = 3f; bool tenth = step++ % 12 == 0; if (level == 1 && !weak && m.RaceTime > 20f) { weak = true; foreach (var c in cars) { c.CarInput.AccelModifier *= 0.5f; c.CarInput.TurningModifier *= 0.5f; } }   /* what a race on NORMAL does; practice does not */ foreach (var c in cars)
                {
                    var car = c.CarScript; if (car == null) continue; var l = rivalLogs[car]; float s = c.CarInput.TurningToSpline; Vector3 was; if (falls.TryGetValue(car, out was) && (car.transform.position - was).magnitude > 12f) l.falls++; falls[car] = car.transform.position; if (Mathf.Abs(s) > 0.25f * car.TurningPower * Time.fixedDeltaTime && Mathf.Sign(s) != l.sign) { l.flips++; l.sign = Mathf.Sign(s); } if (!tenth) continue;
                    l.steps++; if (car.SpeedMagnitude < 10f && Time.time - t0 > 6f) l.slow++; if (car.CurrentAccel < 0) l.brake++; l.speed += car.SpeedMagnitude; float tf = line.GetNearestPointTF(car.transform.position), d = line.TFToDistance(tf); if (l.last >= 0) { float g = d - l.last; if (g < -line.Length / 2) g += line.Length; if (g > line.Length / 2) g -= line.Length; if (Mathf.Abs(g) < 200f) l.way += g; } l.last = d; var up = line.GetOrientationFast(tf) * Vector3.up; l.sides.Add(Vector3.Dot(car.transform.position - line.InterpolateFast(tf), Vector3.Cross(up, line.GetTangentFast(tf)).normalized));
                }
            }
            Time.timeScale = 1f; autopilot = false; var all = rivalLogs.Values.ToList(); rivalLogs = null; float km = Mathf.Max(0.1f, all.Sum(q => Mathf.Max(0, q.way)) / 1000f); var sorted = all.Select(q => q.way).OrderByDescending(q => q).ToList(); var spread = all.SelectMany(q => q.sides).ToList(); float mean = spread.Count == 0 ? 0 : spread.Average();
            W("  RIVALS " + name + " " + (kind == '0' ? "as in the game" : kind == '1' ? "better" : kind == 'r' ? "better, soft start" : kind == 'l' ? "better, one lane" : kind == 'b' ? "better, boost anywhere" : "better, boost up to " + kind) + ", level " + levelNames[level] + ": cars " + cars.Count + ", average way " + (km * 1000 / Mathf.Max(1, all.Count)).ToString("F0") + " m, first " + sorted.FirstOrDefault().ToString("F0") + ", last " + sorted.LastOrDefault().ToString("F0") + ", walls per km " + (all.Sum(q => q.walls) / km).ToString("F2") + ", touches per km " + (all.Sum(q => q.cars) / km).ToString("F2") + ", me " + mineWay.ToString("F0") + " m, falls " + all.Sum(q => q.falls) + ", steering changes per s " + (all.Sum(q => q.flips) / (seconds * Mathf.Max(1, all.Count))).ToString("F1") + ", standing " + (all.Sum(q => q.slow) * 0.1f).ToString("F0") + " s, braking " + (100f * all.Sum(q => q.brake) / Mathf.Max(1, all.Sum(q => q.steps))).ToString("F0") + "%, spread sideways " + Mathf.Sqrt(spread.Count == 0 ? 0 : spread.Average(q => (q - mean) * (q - mean))).ToString("F1") + " m");
            if (kind == '1' && MyCar != null) NetPicture("rivals_" + name.Replace(" ", "") + kind); yield return null;
        }
        rampOff = lanesOn = passOn = boostWise = true; boostBold = 2f; RivalMode.Value = mode0; RivalBand.Value = band0; SlotStore.Value = slots0; LoadSlots(); PracticeRacers.Value = racers; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
