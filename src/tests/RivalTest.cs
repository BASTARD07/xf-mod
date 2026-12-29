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
    // How the game itself sets its drivers up: how fast they wake up at the start, and the two curves of the rubber banding.
    IEnumerator RivalSheet(string track)
    {
        int racers = PracticeRacers.Value, mode0 = RivalMode.Value, limit0 = QualitySettings.vSyncCount, cap0 = Application.targetFrameRate; string slots0 = SlotStore.Value; bool save0 = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; PracticeRacers.Value = 12; RivalMode.Value = 0; foreach (var q in slots) { q.x = -1; q.y = 0; q.level = 0; } LoadPlanets(false); yield return NetWait(10, () => tracks.Count > 0); bool curves = false;
        foreach (int fps in new[] { 30, 60, 120, 240 })
        {
            yield return TravelNow(tracks.First(q => q.EndsWith(track, StringComparison.OrdinalIgnoreCase)), null); yield return NetWait(20, () => RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started && MyCar != null); var m = RaceManager.CurrentRaceManager; if (m == null || MyCar == null) continue; autopilot = true; var ai = m.CurrentCars.Where(q => q.CarInput != null && q.CarInteraction != MyCar && q.CarInput.IsAi).Select(q => q.CarInput).ToList(); string line = ""; int sec = 0, frames = 0; float real = Time.unscaledTime, full = -1, half = -1;
            while (m != null && m.RaceTime < 12.5f) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = fps; yield return null; frames++; float avg = ai.Average(q => q == null ? 0 : q.RaceManagerModifier), steer = ai.Average(q => q == null ? 0 : q.RaceManagerModifier * q.RaceManagerModifier); if (half < 0 && steer >= 0.5f) half = m.RaceTime; if (full < 0 && avg >= 0.995f) full = m.RaceTime; if (m.RaceTime >= sec + 1) { sec++; line += " " + sec + "s=" + avg.ToString("F2") + "/" + steer.ToString("F2"); } }
            W("  SHEET start at " + (frames / Mathf.Max(0.1f, Time.unscaledTime - real)).ToString("F0") + " FPS (asked " + fps + "), cars " + ai.Count + ": half steering after " + half.ToString("F1") + " s, awake after " + full.ToString("F1") + " s | engine share/steering share:" + line);
            if (!curves) { curves = true; var a = ai[0]; W("  SHEET over the race: " + string.Join(", ", new[] { 0f, 0.25f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 0.95f, 1f }.Select(x => (x * 100) + "%=" + a.RB_SpeedOverRace.Evaluate(x).ToString("F2")).ToArray())); W("  SHEET laps ahead of the player: " + string.Join(", ", new[] { -0.4f, -0.3f, -0.23f, -0.15f, -0.07f, 0f, 0.01f, 0.03f, 0.05f, 0.08f, 0.12f, 0.2f }.Select(x => (x * 100).ToString("F0") + "%=" + a.RB_SpeedOnPlayerDistance.Evaluate(x * 1250f).ToString("F2")).ToArray())); W("  SHEET drivers: " + string.Join("; ", ai.Select(q => "skill " + q.PilotSkill.ToString("F2") + " learns " + q.PilotLearningOverTime.ToString("F3") + " attacks " + q.Agressive + " boost " + q.AiBoostMultiplier.ToString("F2") + " band " + q.UseRubberBandaid + " " + q.RubberBandaidIntensity.ToString("F1") + " looks each " + q.SplinePathCheckFrequency.ToString("F3")).ToArray())); W("  SHEET start range " + m.AI_StartTurningRange + " speed " + m.AI_MergeOntoPathSpeed + " step " + Time.fixedDeltaTime.ToString("F4")); }
        }
        autopilot = false; QualitySettings.vSyncCount = limit0; Application.targetFrameRate = cap0; RivalMode.Value = mode0; SlotStore.Value = slots0; LoadSlots(); PracticeRacers.Value = racers; Config.SaveOnConfigSet = save0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
