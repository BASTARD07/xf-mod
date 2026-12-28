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
    static void ResetBest() { if (!OnTrack && !testRun) return; DeleteLaps(Here); prevLap = 0; I.W("best laps reset: " + ghostTrack + " " + carNow); Bubble(Tell.Done, "BEST LAPS DELETED", "You can restore them just below, until you drive a new best lap here with this car.", 5f); }
    static void BringBackBest() { if (BringBack(Here) > 0) Bubble(Tell.Done, "BEST LAPS RESTORED", BestTimes, 3f); }
    static void SetupReset()
    {
        int at = rows.FindIndex(q => q.label == "Best lap color") + 1; rows.Insert(at, new Row { section = "GHOST", label = "Delete my best laps", help = "Deletes this car's best laps and ghosts on this track. The game's own records stay.", value = () => ShelfAsked("reset") ? "PRESS AGAIN TO DELETE" : BestTimes, press = () => { if (OnTrack && (bests.Of(false, carNow) != null || bests.Of(true, carNow) != null)) AskTwice("reset", "Your best laps on this track with this car. Press again to delete them.", ResetBest); } });
        rows.Insert(at + 1, new Row { section = "GHOST", label = "Restore my best laps", help = "Brings back the laps you just deleted. Only works until you set a new one with this car.", hide = () => !OnTrack || !GoneHere, value = () => "", press = BringBackBest });
    }
    // Both ways with a made-up car, in one go, so no lap of the player's is touched.
    static void ResetTest()
    {
        string car0 = carNow; var d = new Drive { track = ghostTrack, car = "9,9", lap = 50 }; for (int i = 0; i < 30; i++) d.way.Add(new Trace { t = i, rot = Quaternion.identity }); carNow = "9,9"; int others = bests.all.Count; string f = GhostFile(ghostTrack, false, "9,9"); Directory.CreateDirectory(GhostFolder); File.WriteAllBytes(f, d.ToBytes()); bests.Take(d); string a = BestTimes; ResetBest(); string b = BestTimes + ", file gone=" + !File.Exists(f) + ", can come back=" + GoneHere + ", other laps " + others + ">" + bests.all.Count; BringBackBest(); string c = BestTimes + ", file there=" + File.Exists(f) + ", still offered=" + GoneHere; File.Delete(f); bests.Drop("9,9"); carNow = car0; goneFor = null; ghostOf = null; I.W("  BOOST reset the best lap: " + a + " | after " + b + " | brought back " + c);
    }

    // Full throttle and boost from the line: first the real start of the race, then back to the line with as much boost in the car as possible, with the same car and as if it had been changed. All have to be equally fast.
    // The same for a section: every try has to start alike, however much boost is left from the one before. First the same car, then read from the disk, then as if the car had been changed.
    IEnumerator SectionBoostTest()
    {
        int racers = PracticeRacers.Value, ready = SectionReady.Value; bool repeat = SectionRepeat.Value; string car0 = PracticeCar.Value, scene = tracks.First(q => q.EndsWith("Beach")), file = SecFile(scene); PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; SectionReady.Value = 0; SectionRepeat.Value = false; bool had = File.Exists(file); if (had) { File.Copy(file, file + ".mine", true); File.Delete(file); } secTrack = null;
        testThrottle = testBoost = true; yield return TravelNow(scene, null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; yield return new WaitForSecondsRealtime(4f); var m = RaceManager.CurrentRaceManager; var me = MyCar; me.Car.CurrentO2 = 2f; me.Car.OverBoosting = 0.2f; yield return new WaitForFixedUpdate(); MarkSection(); yield return new WaitForSecondsRealtime(1.2f); MarkSection();
        Func<string> now = () => "speed " + me.Car.rigid.linearVelocity.magnitude.ToString("F1") + ", built-up boost " + me.Car.OverBoosting.ToString("F2") + ", o2 " + me.Car.CurrentO2.ToString("F2");
        for (int k = 0; k < 5; k++)
        {
            if (k == 2) LoadSecs(scene); var who = partStart.who; if (k == 3) partStart.who = null; if (k == 4) { var old = File.ReadAllLines(file)[0].Split(' ').Take(25).ToArray(); File.WriteAllText(file, string.Join(" ", old)); LoadSecs(scene); }
            for (int again = 0; again < (k == 4 ? 2 : 1); again++)
            {
                if (k > 0) { me.Car.OverBoosting = 1.5f; me.Car.OverBoostingCounter = 3f; me.Car.CurrentO2 = again == 0 ? 6f : 9f; me.Car.Boosting = true; me.Car.BoostingCounter = 1f; var f = BoostFields; f[11].SetValue(me, true); f[12].SetValue(me, 3f); f[13].SetValue(me, 40f); f[15].SetValue(me, 1.5f); yield return new WaitForSecondsRealtime(0.25f); }
                string before = now(); BackToStart(); string after = now(), way = ""; float r0 = m.RaceTime; foreach (float at in new[] { 0.5f, 1f }) { while (m.RaceTime < r0 + at) yield return null; way += " | " + at.ToString("0.0") + " s " + now(); }
                W("  EQUAL " + (k == 0 ? "first try" : k == 1 ? "same car" : k == 2 ? "from the disk" : k == 3 ? "changed car" : "file of an older version, try " + (again + 1)) + ": before " + before + " | start " + after + way);
            }
            if (k == 3) partStart.who = who;
        }
        testThrottle = testBoost = false; secTrack = null; secs.Clear(); part = Part.None; if (File.Exists(file)) File.Delete(file); if (had) File.Move(file + ".mine", file); PracticeRacers.Value = racers; PracticeCar.Value = car0; SectionReady.Value = ready; SectionRepeat.Value = repeat; yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator BoostTest()
    {
        int racers = PracticeRacers.Value, show = GhostShow.Value, after = LapStart.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; LapStart.Value = 0; testThrottle = testBoost = true; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; var m = RaceManager.CurrentRaceManager; var me = MyCar;
        Func<string> now = () => "speed " + me.Car.rigid.linearVelocity.magnitude.ToString("F1") + ", built-up boost " + me.Car.OverBoosting.ToString("F2") + ", o2 " + me.Car.CurrentO2.ToString("F2"); Action fill = () => { me.Car.OverBoosting = 1.5f; me.Car.OverBoostingCounter = 3f; me.Car.CurrentO2 = me.Car.MaxO2; me.Car.Boosting = true; me.Car.BoostingCounter = 1f; me.Car.BoostingCooldown = 0; var f = BoostFields; f[11].SetValue(me, true); f[12].SetValue(me, 3f); f[13].SetValue(me, 40f); f[15].SetValue(me, 1.5f); };
        for (int k = 0; k < 4; k++)
        {
            if (k > 0) { fill(); yield return new WaitForSecondsRealtime(0.3f); string before = now(); var who = lineStart.who; if (k == 2) lineStart.who = null; if (k == 3) { var d = new Drive { track = ghostTrack, car = carNow, o2 = 0.5f, state = (float[])freshBoost.Clone() }; d.state[0] = 0.4f; for (int i = 0; i < 30; i++) d.way.Add(new Trace { t = i * 0.05f, pos = me.Car.rigid.position, rot = me.Car.rigid.rotation, speed = me.Car.transform.forward * 100f }); var keep = ghostBest; ghostBest = d; flyNow = true; LikeGhost(); ghostBest = keep; W("  BOOST like the ghost, which had speed 100, built-up boost 0.40, o2 0.50: before " + before + " | after " + now()); var back = Drive.From(d.ToBytes()); W("  BOOST kept in the file: o2 " + back.o2.ToString("F2") + ", " + (back.state == null ? "nothing" : string.Join(" ", back.state.Select(q => q.ToString("0.##")).ToArray()))); lineStart.who = who; break; } ToStartLine(); W("  BOOST back to the line" + (k == 2 ? " as after changing cars" : "") + ": before " + before + " | after " + now()); lineStart.who = who; }
            float from = m.RaceTime; string way = ""; foreach (float at in new[] { 1f, 2f, 3f }) { while (m.RaceTime < at) yield return null; way += " | " + at.ToString("F0") + " s " + now(); } W("  BOOST " + (k == 0 ? "the real start" : k == 1 ? "same car" : "changed car") + ", clock from " + from.ToString("F2") + way);
        }
        ResetTest();
        testThrottle = testBoost = false; PracticeRacers.Value = racers; PracticeCar.Value = car0; GhostShow.Value = show; LapStart.Value = after; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
