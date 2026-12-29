using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// What a car still has in it when a lap begins: boost that is running, the bonus that grows with every boost (OverBoosting) and overdrive. A lap that is meant to start equal has to start equal in these as well.
public partial class XFPerfFix
{
    static readonly string[] carBoost = { "OverBoosting", "OverBoostingCounter", "Boosting", "BoostingCounter", "BoostingCooldown", "Overdrive", "OverdriveCounter", "OverdriveEvaluation", "OverdriveUses", "OverdriveAvailable", "OverdriveSignal" }, padBoost = { "Boosting", "BoostingCounter", "BoostContinuousForce", "BoostCoolDownCounter", "boostDuration" };
    // A car that has done nothing yet, in the same order. A boost can begin when its counter is just below zero.
    static readonly float[] freshBoost = { 0, -0.01f, 0, -0.01f, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1 }; static FieldInfo[] boostFields; static FieldInfo holdField;
    static FieldInfo[] BoostFields { get { if (boostFields == null) { const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; boostFields = carBoost.Select(q => typeof(CarPhysics).GetField(q, all)).Concat(padBoost.Select(q => typeof(CarObjectInteraction).GetField(q, all))).ToArray(); holdField = typeof(CarInput).GetField("overdriveHold", all); if (boostFields.Any(q => q == null)) I.Logger.LogError("Boost: a value of the game was not found"); } return boostFields; } }
    static float[] TakeBoost(CarObjectInteraction me) { var f = BoostFields; var s = new float[f.Length]; for (int i = 0; i < f.Length; i++) if (f[i] != null) s[i] = Convert.ToSingle(f[i].GetValue(i < carBoost.Length ? (object)me.Car : me)); return s; }
    static void PutBoost(CarObjectInteraction me, float[] s)
    {
        var f = BoostFields; if (s == null || s.Length != f.Length) s = freshBoost; for (int i = 0; i < f.Length; i++) if (f[i] != null) f[i].SetValue(i < carBoost.Length ? (object)me.Car : me, Convert.ChangeType(s[i], f[i].FieldType)); DropHold(me);
    }
    static void DropHold(CarObjectInteraction me) { var f = BoostFields; if (f != null && holdField != null) foreach (var c in me.GetComponentsInChildren<CarInput>()) holdField.SetValue(c, 0f); }   // a half-charged overdrive
    // Boost pads get stronger when they are used often, and calm down by themselves. For a new start they are calm at once.
    static void CalmPads() { foreach (var p in FindObjectsByType<BoostPadData>(FindObjectsSortMode.None)) if (p.Charge > 0) p.Charge = 0.0001f; }

    // ------------------------------------------------------------ starting over with the best lap: of this track and this car, from standing still and at full speed. The files are only moved aside, so it can be taken back.
    static string goneFor; static bool goneHere; static bool Here(ShelfLap q) { return q.track == ghostTrack && q.car == carNow; }
    static bool GoneHere { get { string k = ghostTrack + "|" + carNow; if (goneFor != k) { goneFor = k; try { goneHere = GoneFolders.Any(d => LapsIn(d).Any(Here)); } catch { goneHere = false; } } return goneHere && bests.Of(false, carNow) == null && bests.Of(true, carNow) == null; } }
    static bool OnTrack { get { return ghostTrack != null && TrialRun && !RealRace && ghostTrack == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } }
    static string BestTimes { get { var a = bests.Of(false, carNow); var b = bests.Of(true, carNow); return !OnTrack ? "ON A TRACK ONLY" : a == null && b == null ? "NONE YET" : string.Join(" / ", new[] { a, b }.Where(q => q != null).Select(q => Clock(q.lap)).ToArray()); } }
    static void ResetBest() { if (!OnTrack && !testRun) return; if (DeleteLaps(Here) == 0) { SaidGone(0); return; } prevLap = 0; I.W("best laps reset: " + ghostTrack + " " + carNow); Bubble(Tell.Done, "BEST LAPS DELETED", "You can restore them just below, until you drive a new best lap here with this car.", 5f); }
    static void BringBackBest() { if (BringBack(Here) > 0) Bubble(Tell.Done, "BEST LAPS RESTORED", BestTimes, 3f); }
    static void SetupReset()
    {
        int at = rows.FindIndex(q => q.label == "Best lap color") + 1; rows.Insert(at, new Row { section = "GHOST", label = "Delete my best laps", help = "Deletes this car's best laps and ghosts on this track. The game's own records stay.", value = () => ShelfAsked("reset") ? "PRESS AGAIN TO DELETE" : BestTimes, press = () => { if (OnTrack && (bests.Of(false, carNow) != null || bests.Of(true, carNow) != null)) AskTwice("reset", "Your best laps on this track with this car. Press again to delete them.", ResetBest); } });
        rows.Insert(at + 1, new Row { section = "GHOST", label = "Restore my best laps", help = "Restores the laps you just deleted. Only works until you set a new one with this car.", hide = () => !OnTrack || !GoneHere, value = () => "", press = BringBackBest });
    }
}
