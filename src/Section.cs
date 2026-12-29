using System;
using UnityEngine.SceneManagement;
using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

// Going back in practice. The left stick pressed in marks where a section starts and ends, a tap on the right one goes back to its start, and holding the right one runs time backwards. The other cars go back as well.
public partial class XFPerfFix
{
    static ConfigEntry<bool> SectionStick, RewindOn, SectionRepeat; static ConfigEntry<int> SectionReady; enum Part { None, Open, Closed } static Part part; static Moment partStart; static Vector3 partEnd, partEndWay; static float partTime, partLast, partBest, partWait, partSaid = -99; static int partTries; static bool partSide, partDone; static string partNews = "";
    // One moment of the race. Of the own car everything that is a plain number, switch or direction; of the others where they are and how they move.
    struct Other { public CarObjectInteraction who; public Rigidbody body; public Vector3 pos, speed, spin; public Quaternion rot; public int lap, checkpoint, laps; }
    class Moment { public float o2 = -1, hull, fuel; public float[] boost; public float lapAt; public CarObjectInteraction who; public Vector3 pos, speed, spin; public Quaternion rot; public object[] car, obj; public int laps, lap, checkpoint; public float raceTime, at, partTime; public bool partSide, partDone; public Other[] others; }
    static readonly HashSet<string> notKept = new HashSet<string> { "IsPlayer", "IsAi", "enabled", "Disqualified", "RaceComplete", "MaxRacers", "GridPosition", "prevpos" }; static FieldInfo[] carFields, objFields;
    static FieldInfo[] Plain(Type t) { return t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(q => !q.IsInitOnly && !notKept.Contains(q.Name) && (q.FieldType.IsPrimitive || q.FieldType.IsEnum || q.FieldType == typeof(Vector3) || q.FieldType == typeof(Vector2) || q.FieldType == typeof(Quaternion))).ToArray(); }
    static bool CanGoBack { get { var m = RaceManager.CurrentRaceManager; return practice && practiceSolo && !RealRace && !swapping && !travelling && m != null && m.Started && m.PlayerCar1 != null && m.PlayerCar1.Car != null && m.PlayerCar1.Car.rigid != null && !m.PlayerCar1.RaceComplete && !SplitScreenManager.SplitScreenOn; } }
    static Moment TakeMoment()
    {
        if (carFields == null) { carFields = Plain(typeof(CarPhysics)); objFields = Plain(typeof(CarObjectInteraction)); } var m = RaceManager.CurrentRaceManager; var me = m.PlayerCar1; var r = me.Car.rigid; var list = new List<Other>(); foreach (var e in m.CurrentCars) { var c = e.CarInteraction; if (c == null || c == me || e.CarScript == null || e.CarScript.rigid == null) continue; var b = e.CarScript.rigid; list.Add(new Other { who = c, body = b, pos = b.position, rot = b.rotation, speed = b.linearVelocity, spin = b.angularVelocity, lap = c.Race_Lap, checkpoint = c.Race_CurrentCheckpoint, laps = c.LapTimes == null ? 0 : c.LapTimes.Count }); }
        return new Moment { o2 = me.Car.CurrentO2, hull = me.Car.Hull, fuel = me.Car.FuelAmmount, boost = TakeBoost(me), who = me, pos = r.position, rot = r.rotation, speed = r.linearVelocity, spin = r.angularVelocity, car = carFields.Select(q => q.GetValue(me.Car)).ToArray(), obj = objFields.Select(q => q.GetValue(me)).ToArray(), laps = me.LapTimes == null ? 0 : me.LapTimes.Count, lap = me.Race_Lap, checkpoint = me.Race_CurrentCheckpoint, raceTime = m.RaceTime, lapAt = lapClock, at = driven, partTime = partTime, partSide = partSide, partDone = partDone, others = list.ToArray() };
    }
    static void PutMoment(Moment s)
    {
        var m = RaceManager.CurrentRaceManager; var me = m.PlayerCar1; var r = me.Car.rigid; if (s.who == me) { for (int i = 0; i < carFields.Length; i++) carFields[i].SetValue(me.Car, s.car[i]); for (int i = 0; i < objFields.Length; i++) objFields[i].SetValue(me, s.obj[i]); } else { me.Race_Lap = s.lap; me.Race_CurrentCheckpoint = s.checkpoint; if (s.o2 >= 0) { me.Car.CurrentO2 = Mathf.Min(s.o2, me.Car.MaxO2); me.Car.Hull = s.hull; me.Car.FuelAmmount = s.fuel; } PutBoost(me, s.boost); }   // another car since then, or read from the disk: only what fits every car
        if (me.LapTimes != null && me.LapTimes.Count > s.laps) me.LapTimes.RemoveRange(s.laps, me.LapTimes.Count - s.laps); m.RaceTime = s.raceTime; r.position = me.Car.transform.position = s.pos; r.rotation = me.Car.transform.rotation = s.rot; r.linearVelocity = s.speed; r.angularVelocity = s.spin; foreach (var t in me.GetComponentsInChildren<TrailRenderer>()) t.Clear();
        foreach (var o in s.others) { if (o.who == null || o.body == null) continue; o.body.position = o.body.transform.position = o.pos; o.body.rotation = o.body.transform.rotation = o.rot; o.body.linearVelocity = o.speed; o.body.angularVelocity = o.spin; o.who.Race_Lap = o.lap; o.who.Race_CurrentCheckpoint = o.checkpoint; if (o.who.LapTimes != null && o.who.LapTimes.Count > o.laps) o.who.LapTimes.RemoveRange(o.laps, o.who.LapTimes.Count - o.laps); }
        if (me.Car.AttachedCamera != null) me.Car.AttachedCamera.CamLookForward(true, s.rot * Vector3.forward); resetFrames = 2; carAirSince = -1; lapClock = s.lapAt; wentBack = true; if (lapSeen != me.Race_Lap) prevLap = 0; lapSeen = me.Race_Lap; lapClean = false;   // the ghost goes back as well, and this lap no longer counts
    }

    static void SetupSection(ConfigFile cfg)
    {
        SectionStick = cfg.Bind("Practice", "SticksGoBack", true, "In practice: left stick pressed in marks a section, right stick goes back to its start or rewinds."); SectionReady = cfg.Bind("Practice", "StandStillAfterGoingBack", 0, new ConfigDescription("How long everything stands still after going back, in tenths of a second.", new AcceptableValueRange<int>(0, 30))); RewindOn = cfg.Bind("Practice", "Rewind", true, "Remembers the last half minute in practice, so time can be run backwards."); SectionRepeat = cfg.Bind("Practice", "SectionRepeats", false, "Goes back to the start of the section by itself at its end.");
        int at = rows.FindIndex(q => q.section == "MAP"); string sec = "GOING BACK (PRACTICE)"; Func<string, Func<string>, Func<string>> here = (no, yes) => () => CanGoBack ? yes() : no; var list = new List<Row> {
            new Row { section = sec, label = "Mark a section", help = "Press once where the section starts and again where it ends. On a controller, press the left stick. Up to 12 per track.", value = here("IN PRACTICE ONLY", () => part == Part.Open ? "END HERE" : "START HERE"), press = () => { I.OpenMenu(false); MarkSection(); } },
            new Row { section = sec, label = "Back to section start", help = "Puts you back at the start of the section with the speed, O2 and hull you had. On a controller, tap the right stick.", value = here("IN PRACTICE ONLY", () => part == Part.None ? "NOT MARKED YET" : partTries + (partTries == 1 ? " TRY" : " TRIES")), press = () => { I.OpenMenu(false); BackToStart(); } },
            new Row { section = sec, label = "Choose a section", help = "Switches to another section on this track. While driving, press VIEW + LB or RB. Each section has its own best time.", value = here("IN PRACTICE ONLY", () => secs.Count == 0 ? "NONE YET" : (secAt + 1) + " OF " + secs.Count + (partBest > 0 && part == Part.Closed ? " (" + Secs(partBest) + ")" : "")), change = d => { if (secs.Count > 0 && CanGoBack) { UseSec((Mathf.Max(0, secAt) + d + secs.Count) % secs.Count); secSeen = true; } }, press = () => { if (secs.Count == 0 || !CanGoBack) return; I.OpenMenu(false); NextSection(0); } },
            new Row { section = sec, label = "When a section ends", help = "DRIVE ON: shows your time and lets you keep going. REPEAT: takes you straight back to the start of the section.", value = () => SectionRepeat.Value ? "REPEAT" : "DRIVE ON", change = d => SectionRepeat.Value = !SectionRepeat.Value, press = () => SectionRepeat.Value = !SectionRepeat.Value, reset = () => SectionRepeat.Value = false },
            new Row { section = sec, label = "Delete this section", help = "Deletes the selected section. On a controller, hold the left stick for one second.", value = () => !CanGoBack || part == Part.None ? "NONE" : ShelfAsked("section") ? "PRESS AGAIN TO DELETE" : "MARKED", press = () => { if (part == Part.Open || part == Part.None || !CanGoBack) { ForgetSection(true); return; } if (!ShelfAsked("section")) { shelfAsk = "section"; shelfAskAt = Time.unscaledTime; return; } shelfAsk = null; ForgetSection(true); } },
            new Row { section = sec, label = "Back to the start line", help = "Puts you back on the starting line right away. Your ghosts and best laps are kept.", value = here("IN PRACTICE ONLY", () => "NEW START"), press = () => { I.OpenMenu(false); ToStartLine(); } },
            new Row { section = sec, label = "Rewind", help = "Hold the right stick to rewind up to 30 seconds. Let go to continue. The other cars rewind too.", value = () => RewindOn.Value ? "ON" : "OFF", change = d => RewindOn.Value = d > 0, press = () => RewindOn.Value = !RewindOn.Value, reset = () => RewindOn.Value = true },
            new Row { section = sec, label = "Stick shortcuts", help = "Press the left stick to mark a section. Tap the right stick to try again, or hold it to rewind. OFF: use your own shortcuts.", value = () => SectionStick.Value ? "ON" : "OFF", change = d => SectionStick.Value = d > 0, press = () => SectionStick.Value = !SectionStick.Value, reset = () => SectionStick.Value = true },
            new Row { section = sec, label = "Pause after rewind", help = "Gives you a moment to get ready after you rewind or jump back.", value = () => SectionReady.Value == 0 ? "OFF" : (SectionReady.Value / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " SECONDS", change = d => SectionReady.Value = Mathf.Clamp(SectionReady.Value + d, 0, 30), reset = () => SectionReady.Value = 0 } };
        foreach (var r in list.Where(q => q.label == "Mark a section" || q.label == "Back to section start" || q.label == "Choose a section" || q.label == "Rewind")) { r.notice = "NOT SAVED"; r.noticeText = "If you go back, the current lap isn't recorded. The next full lap is."; } rows.InsertRange(at < 0 ? rows.Count : at, list);
    }
    static void News(string s) { partNews = s; partSaid = Time.unscaledTime; } static string Secs(float f, string how = "0.000") { return f.ToString(how, System.Globalization.CultureInfo.InvariantCulture); }
    // The game's own pause menu is open: nothing may start the time again under it.
    static bool GamePaused { get { var c = CarCamera.MainCamera; var p = c == null ? null : c.Pause; return p != null && (p.OnSubMenu || p.PauseUI != null && p.PauseUI.activeInHierarchy || p.GraphicsUI != null && p.GraphicsUI.activeInHierarchy || p.SettingsUI != null && p.SettingsUI.activeInHierarchy); } }
    static bool Refuse() { if (GamePaused) return true; if (CanGoBack) return false; Toast("INFO", "This only works in practice, after the race has started."); return true; }
    static void MarkSection()
    {
        if (Refuse() || rewinding) return; if (part != Part.Open && secs.Count >= SecsMost) { Toast("NOT POSSIBLE", SecsMost + " sections is the limit for one track. Delete one first."); return; } var me = RaceManager.CurrentRaceManager.PlayerCar1; if (part == Part.Open) { if (partTime < 1f) return; partEnd = me.Car.rigid.position; var v = me.Car.rigid.linearVelocity; partEndWay = v.magnitude > 1 ? v.normalized : me.Car.transform.forward; part = Part.Closed; secs.Add(new Sec { start = partStart, end = partEnd, way = partEndWay }); secAt = secs.Count - 1; AtTheEnd(); return; }
        partTime = 0; partTries = 0; partLast = partBest = 0; partSide = partDone = false; partStart = TakeMoment(); part = Part.Open; secSeen = true; News("SECTION STARTED. PRESS AGAIN TO END IT");
    }
    // ------------------------------------------------------------ several sections for every track, kept on disk
    class Sec { public Moment start; public Vector3 end, way; public float best, last; public int tries; }
    static readonly List<Sec> secs = new List<Sec>(); static int secAt = -1; static string secTrack; static bool secSeen; const int SecsMost = 12; static readonly System.Globalization.CultureInfo flat = System.Globalization.CultureInfo.InvariantCulture;
    static string SecFile(string track) { return Path.Combine(BepInEx.Paths.BepInExRootPath, "Sections", string.Concat(track.Split(Path.GetInvalidFileNameChars())) + ".txt"); }
    static string SecNumber { get { return secs.Count > 1 && secAt >= 0 && part != Part.Open ? "SECTION " + (secAt + 1) + "/" + secs.Count : part == Part.Open ? "SECTION " + (secs.Count + 1) : "SECTION"; } }
    static void SaveSecs()
    {
#if !RELEASE
        if (monkeyTest) return;
#endif
        if (secTrack == null) return; try { string f = SecFile(secTrack); if (secs.Count == 0) { if (File.Exists(f)) File.Delete(f); return; } Directory.CreateDirectory(Path.GetDirectoryName(f)); Func<Vector3, string> v = q => q.x.ToString("R", flat) + " " + q.y.ToString("R", flat) + " " + q.z.ToString("R", flat);
            WriteSure(f, string.Join("\n", secs.Select(s => string.Join(" ", new[] { v(s.start.pos), s.start.rot.x.ToString("R", flat), s.start.rot.y.ToString("R", flat), s.start.rot.z.ToString("R", flat), s.start.rot.w.ToString("R", flat), v(s.start.speed), v(s.start.spin), v(s.end), v(s.way), s.best.ToString("R", flat), s.tries.ToString(flat), s.start.lap.ToString(flat), s.start.checkpoint.ToString(flat), s.start.raceTime.ToString("R", flat), s.start.lapAt.ToString("R", flat), s.start.o2.ToString("R", flat), s.start.hull.ToString("R", flat), s.start.fuel.ToString("R", flat) }.Concat((s.start.boost ?? freshBoost).Select(q => q.ToString("R", flat))).ToArray())).ToArray())); } catch (Exception e) { I.Logger.LogError("Sections: " + e.Message); }
    }
    static void LoadSecs(string track)
    {
        secTrack = track; secs.Clear(); secAt = -1; secSeen = false; part = Part.None; partStart = null; partDone = true; partSide = false; partWait = 0;   // nothing may be left from another track
        try { string f = SecFile(track); if (File.Exists(f)) foreach (var line in File.ReadAllLines(f).Take(SecsMost)) { var n = line.Split(' ').Select(q => { float r; return float.TryParse(q, System.Globalization.NumberStyles.Float, flat, out r) ? r : float.NaN; }).ToArray(); if (n.Length != 25 && n.Length != 28 + freshBoost.Length || n.Any(q => float.IsNaN(q) || float.IsInfinity(q))) continue; Func<int, Vector3> v = i => new Vector3(n[i], n[i + 1], n[i + 2]);
            secs.Add(new Sec { start = new Moment { o2 = n.Length > 25 ? n[25] : -1, hull = n.Length > 25 ? n[26] : 0, fuel = n.Length > 25 ? n[27] : 0, boost = n.Length > 25 ? n.Skip(28).ToArray() : null, pos = v(0), rot = Quaternion.Normalize(new Quaternion(n[3], n[4], n[5], n[6])), speed = v(7), spin = v(10), lap = 0, checkpoint = (int)n[22], raceTime = n[23], lapAt = n[24], others = new Other[0], car = new object[0], obj = new object[0] }, end = v(13), way = v(16), best = n[19], tries = (int)n[20] }); } } catch (Exception e) { I.Logger.LogError("Sections: " + e.Message); secs.Clear(); secTrack = null; }   // not readable right now: then nothing is written over it either
        if (secs.Count > 0) UseSec(secs.Count - 1);
    }
    static void UseSec(int i) { secAt = i; var s = secs[i]; partStart = s.start; partEnd = s.end; partEndWay = s.way; partBest = s.best; partLast = s.last; partTries = s.tries; partTime = 0; part = Part.Closed; partSide = false; partDone = true; }
    static void NextSection(int d)
    {
        if (Refuse() || rewinding || swapping) return; if (secs.Count == 0) { Toast("INFO", "No sections yet. Press the left stick where one starts and again where it ends, or use Mark a section."); return; } if (part == Part.Open || secAt < 0) { UseSec(secs.Count - 1); if (d < 0) d = 0; } UseSec((secAt + d + secs.Count) % secs.Count); secSeen = true; GoBack(partStart); News("SECTION " + (secAt + 1) + " OF " + secs.Count);
    }
    static void AtTheEnd() { partTries++; partLast = partTime; bool best = partBest == 0 || partLast < partBest; News(partTries == 1 ? "FIRST TIME: " + Secs(partLast) : best ? "NEW BEST: " + Secs(partLast - partBest) : "+" + Secs(partLast - partBest)); if (best) partBest = partLast; partDone = true; if (secAt >= 0 && secAt < secs.Count && secs[secAt].start == partStart) { var q = secs[secAt]; q.best = partBest; q.last = partLast; q.tries = partTries; if (best) SaveSecs(); } if (SectionRepeat.Value) GoBack(partStart); }
    static void BackToStart() { if (Refuse() || rewinding) return; if (part == Part.None) { Toast("INFO", "Mark a section first: press the left stick where it starts."); return; } secSeen = true; GoBack(partStart); }
    static void GoBack(Moment s) { if (s.o2 < 0) { var c = RaceManager.CurrentRaceManager.PlayerCar1.Car; s.o2 = c.CurrentO2; s.hull = c.Hull; s.fuel = c.FuelAmmount; } PutMoment(s); DropHold(RaceManager.CurrentRaceManager.PlayerCar1); if (s == partStart) CalmPads(); partTime = s.partTime; partSide = s.partSide; partDone = s.partDone; if (s == partStart) { partTime = 0; partSide = partDone = false; past.Clear(); } partWait = netRace ? 0 : SectionReady.Value / 10f; if (netRace) safeUntil = Time.unscaledTime + 2.5f; if (partWait > 0) Time.timeScale = 0; else if (!menuOpen && !GamePaused) Time.timeScale = 1; }   // a rewind stops time, so it has to be started again here
    // The very first moment of the run is kept, so a new standing start needs no loading. It is the same as a fresh start, so that lap counts again.
    static Moment lineStart; static RaceManager lineOf;
    static void WatchLine() { var m = RaceManager.CurrentRaceManager; if (m == null || lineOf == m || !CanGoBack) return; lineOf = m; string here = SceneManager.GetActiveScene().name; if (secTrack != here) LoadSecs(here); else if (secs.Count > 0) UseSec(Mathf.Clamp(secAt, 0, secs.Count - 1)); lineStart = m.RaceTime < 0.5f ? TakeMoment() : null; }
    static void ToStartLine()
    {
        if (Refuse() || rewinding || swapping) return; var m = RaceManager.CurrentRaceManager; if (lineStart == null || lineOf != m) { Toast("INFO", "This isn't possible right now. Use Restart on the GO TO page instead."); return; }
        var me = m.PlayerCar1; past.Clear(); driven = nextMoment = 0; lineStart.at = 0; if (part == Part.Open) ForgetSection(false); GoBack(lineStart); if (part != Part.None) { partSide = false; partDone = true; } if (lineStart.who != me) { me.Car.Hull = 1f; me.Car.FuelAmmount = 1f; int o = Array.FindIndex(carFields, q => q.Name == "CurrentO2"); if (o >= 0) me.Car.CurrentO2 = Mathf.Min((float)lineStart.car[o], me.Car.MaxO2); } PutBoost(me, null); CalmPads();
        wentBack = false; carCheated = false; recording = null; lapSeen = -1; lapClock = 0; ghostOf = null; News("START LINE");
    }
    // Takes away the section in use, or the one just being marked. The others stay.
    static void ForgetSection(bool say)
    {
        if (part == Part.None) return; if (say && (!CanGoBack || secTrack != SceneManager.GetActiveScene().name)) { Toast("INFO", "This only works in practice."); return; } bool open = part == Part.Open; part = Part.None; partStart = null; if (!open && secAt >= 0 && secAt < secs.Count) { secs.RemoveAt(secAt); SaveSecs(); } if (secs.Count > 0) UseSec(Mathf.Clamp(open ? secs.Count - 1 : secAt, 0, secs.Count - 1)); else { secAt = -1; secSeen = false; } if (say) Toast("INFO", (open ? "Marking canceled." : "Section deleted.") + (secs.Count > 0 ? " " + secs.Count + " left on this track." : ""));
    }

    // ------------------------------------------------------------ time backwards
    const float MomentEvery = 0.1f; const int MomentsKept = 300; static readonly List<Moment> past = new List<Moment>(); static float driven, nextMoment, backAt; static bool rewinding, testRewind; static float noRewindSaid; static float rewindSince;
    static void Remember() { if (!RewindOn.Value || netRace) { past.Clear(); return; } driven += Time.deltaTime; if (driven < nextMoment && nextMoment - driven <= MomentEvery) return; nextMoment = driven + MomentEvery; past.Add(TakeMoment()); if (past.Count > MomentsKept) past.RemoveAt(0); }
    static void StartRewind() { if (netRace) { if (Time.unscaledTime > noRewindSaid) { noRewindSaid = Time.unscaledTime + 5f; Toast("NOT POSSIBLE", "Rewind is disabled while practicing together."); } return; } if (past.Count < 3 || partWait > 0) return; past.Add(TakeMoment()); rewinding = true; rewindSince = Time.unscaledTime; backAt = driven; Time.timeScale = 0; var c = RaceManager.CurrentRaceManager.PlayerCar1.Car; backCam = c.AttachedCamera; camHeld = true; if (backCam != null) { camPlace = Quaternion.Inverse(c.transform.rotation) * (backCam.transform.position - c.transform.position); camTurn = Quaternion.Inverse(c.transform.rotation) * backCam.transform.rotation; camCar = c.transform.rotation; } }
    // The game's camera only moves while time runs, so while rewinding it is carried along behind the car here.
    static CarCamera backCam; static bool camHeld; static Vector3 camPlace; static Quaternion camTurn, camCar; static readonly FieldInfo camAt = AccessTools.Field(typeof(CarCamera), "FinalCameraPosition"), camTo = AccessTools.Field(typeof(CarCamera), "FinalTargetPosition");
    static void CameraBack(CarCamera __instance)
    {
        if (!camHeld || backCam == null || __instance != backCam || __instance.Car == null) return; var c = __instance.Car.transform; camCar = Quaternion.Slerp(camCar, c.rotation, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime)); __instance.transform.SetPositionAndRotation(c.position + camCar * camPlace, camCar * camTurn);
        if (camTo == null || camAt == null) { camHeld = false; return; } var to = (Vector3)camTo.GetValue(__instance); camAt.SetValue(__instance, to); var d = __instance.transform.position - to; if (d.sqrMagnitude > 0.01f) __instance.CamDir = d.normalized; if (!rewinding && partWait <= 0) camHeld = false;   // so the game's own camera carries on from here
    }
    static string InView(CarPhysics c) { var v = CarCamera.MainCamera.Cam.WorldToViewportPoint(c.transform.position); return (v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1 && v.z < 40 ? "yes" : "NO") + " (" + v.x.ToString("F2") + "," + v.y.ToString("F2") + ", " + v.z.ToString("F0") + " m)"; }
    static void RunRewind()
    {
        backAt = Mathf.Max(past[0].at, backAt - Time.unscaledDeltaTime * Mathf.Lerp(1.2f, 3.5f, (Time.unscaledTime - rewindSince) / 3f)); int i = past.FindLastIndex(q => q.at <= backAt); i = Mathf.Clamp(i, 0, past.Count - 2); var a = past[i]; var b = past[i + 1]; float t = Mathf.Clamp01((backAt - a.at) / Mathf.Max(0.001f, b.at - a.at)); lapClock = b.lapAt >= a.lapAt ? Mathf.Lerp(a.lapAt, b.lapAt, t) : a.lapAt; var me = RaceManager.CurrentRaceManager.PlayerCar1; if (me.Car == null) return;
        me.Car.transform.SetPositionAndRotation(Vector3.Lerp(a.pos, b.pos, t), Quaternion.Slerp(a.rot, b.rot, t)); for (int k = 0; k < a.others.Length && k < b.others.Length; k++) { var o = a.others[k]; var n = b.others[k]; if (o.body != null && o.who == n.who) o.body.transform.SetPositionAndRotation(Vector3.Lerp(o.pos, n.pos, t), Quaternion.Slerp(o.rot, n.rot, t)); } if (me.Car.AttachedCamera != null) me.Car.AttachedCamera.CamLookForward(true, me.Car.transform.forward);
    }
    static void EndRewind() { rewinding = false; int i = Mathf.Clamp(past.FindLastIndex(q => q.at <= backAt + 0.001f), 0, past.Count - 1); var s = past[i]; past.RemoveRange(i + 1, past.Count - i - 1); driven = s.at; nextMoment = driven + MomentEvery; if (part != Part.None && partStart != null && s.at < partStart.at) { partSide = partDone = false; } GoBack(s); }
    static void DropPast() { if (rewinding && past.Count > 0 && CanGoBack) { float time = Time.timeScale; EndRewind(); partWait = 0; Time.timeScale = time; rewinding = true; }   /* the menu opened in the middle of it: this is where the car is now, as a whole */ if (rewinding) { rewinding = false; if (!menuOpen && !GamePaused) Time.timeScale = 1; } past.Clear(); driven = nextMoment = 0; }

    class Stick { public string name, other; public float since = -1; public bool spoilt, acted; } static readonly Stick leftIn = new Stick { name = "LeftAnalogPress", other = "RightAnalogPress" }, rightIn = new Stick { name = "RightAnalogPress", other = "LeftAnalogPress" };
    // 1 when tapped, 2 once when held for some time, 0 otherwise. A stick held for a shortcut, or both together for the menu, never counts.
    static int StickDid(Rewired.Player p, Stick s, float hold) { bool was = ownRead; ownRead = true; try { return StickDid0(p, s, hold); } finally { ownRead = was; } }   // sees the buttons of a shortcut too, which the game does not
    static int StickDid0(Rewired.Player p, Stick s, float hold)
    {
        if (p.GetButton(s.name)) { if (s.since < 0) { s.since = Time.unscaledTime; s.spoilt = s.acted = false; } if (p.GetButton(s.other) || padButtons.Any(q => p.GetButtonDown(q))) s.spoilt = true; if (!s.spoilt && !s.acted && Time.unscaledTime - s.since > (quicks.Any(q => q.pad.StartsWith(s.name + "+")) ? hold + 0.6f : hold)) { s.acted = true; return 2; } return 0; }
        if (s.since < 0) return 0; bool tap = !s.spoilt && !s.acted && Time.unscaledTime - s.since < hold; s.since = -1; return tap ? 1 : 0;
    }
    static bool HeldForRewind(Rewired.Player p) { if (testRewind) return true; if (SectionStick.Value && p != null && rightIn.acted && p.GetButton(rightIn.name)) return true; var q = quicks.FirstOrDefault(z => z.id == "rewind"); if (q == null) return false; if (q.key != KeyCode.None && Input.GetKey(q.key)) return true; var v = q.pad.Split('+'); bool own = ownRead; ownRead = true;   /* the game no longer sees these buttons, but this has to */ try { return v.Length == 2 && p != null && p.GetButton(v[0]) && p.GetButton(v[1]); } finally { ownRead = own; } }
    static void WatchSection()
    {
        if (!CanGoBack && !swapping) { if (part == Part.Open) ForgetSection(false); secSeen = false; if (partWait > 0) { partWait = 0; if (!menuOpen && !GamePaused) Time.timeScale = 1; } if (rewinding || past.Count > 0) DropPast(); leftIn.since = rightIn.since = -1; return; } if (swapping) return; if (menuOpen || GamePaused) { leftIn.since = rightIn.since = -1; if (rewinding) DropPast(); return; }
        var p = Rewired.ReInput.isReady ? Rewired.ReInput.players.GetPlayer(0) : null; if (past.Count > 0 && past[past.Count - 1].who != RaceManager.CurrentRaceManager.PlayerCar1) past.Clear();   // another car: nothing to rewind to yet
        if (SectionStick.Value && p != null) { int l = StickDid(p, leftIn, 1f), r = StickDid(p, rightIn, 0.3f); if (l == 1) MarkSection(); else if (l == 2 && part != Part.None) ForgetSection(true); if (r == 1) BackToStart(); }
        bool held = RewindOn.Value && HeldForRewind(p); if (held && !rewinding) StartRewind(); if (rewinding) { if (held) RunRewind(); else EndRewind(); return; }
        if (partWait > 0) { partWait -= Time.unscaledDeltaTime; Time.timeScale = partWait > 0 ? 0 : 1; return; } if (Time.timeScale <= 0) return; Remember(); if (part == Part.None) return; if (!partDone) partTime += Time.deltaTime; if (part != Part.Closed || partDone) return;
        var at = RaceManager.CurrentRaceManager.PlayerCar1.Car.rigid.position - partEnd; float ahead = Vector3.Dot(at, partEndWay); if (ahead < -1f) partSide = true; if (partSide && partTime > 0.5f && ahead >= 0 && (at - partEndWay * ahead).magnitude < 60f) AtTheEnd();
    }
    // Falling off during a try goes back to the start of the section instead of the last checkpoint.
    static bool SectionCatches(CarObjectInteraction c) { var m = RaceManager.CurrentRaceManager; if (!CanGoBack || rewinding || part != Part.Closed || partDone || partStart == null || m == null || m.PlayerCar1 != c || partWait > 0) return false; News("OFF THE TRACK. TRY AGAIN"); GoBack(partStart); return true; }

    void DrawSection()
    {
        if ((part == Part.None || !secSeen) && !rewinding || menuOpen) return; if (slantL == null) { slantL = Slant(false); slantR = Slant(true); } float u = Screen.height / 1080f, h = 56 * u, w = 430 * u, x = (Screen.width - w) / 2f, y = (BarPlace.Value == 1 && BarShow.Value > 0 ? 122 : 24) * u; Color accent = Accent, dim = new Color(0.78f, 0.8f, 0.85f); Panel(x, y, w, h, new Color(0.05f, 0.06f, 0.08f, 0.72f), true);
        var font = rowStyle.font; bool own = LookFont.Value == "Default"; if (own) { var teko = FontOf(gameFonts[0, 0]); if (teko != null) rowStyle.font = teko; else own = false; } bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; float big = (own ? 27 : 19) * u, small = (own ? 16 : 12) * u; var inner = new Rect(x + h * 0.8f, y + 4 * u, w - h * 1.6f, 20 * u); var low = new Rect(inner.x, y + 22 * u, inner.width, 30 * u);
        if (rewinding) { Draw(inner, "<<  REWIND", accent, TextAnchor.MiddleCenter, small, true); Draw(low, "-" + Secs(driven - backAt, "0.0") + " s", Color.white, TextAnchor.MiddleCenter, big, true); float all = Mathf.Max(0.1f, driven - past[0].at); Fill(new Rect(x, y, w, 3 * u), new Color(1, 1, 1, 0.18f)); Fill(new Rect(x, y, w * (backAt - past[0].at) / all, 3 * u), accent); }
        else
        {
            bool news = Time.unscaledTime - partSaid < 2.5f; Draw(inner, news ? partNews : part == Part.Open ? SecNumber + "  -  IN PROGRESS" : partDone ? SecNumber + "  -  RIGHT STICK: RETRY" : SecNumber + "  -  TRY " + (partTries + 1), news && partNews.StartsWith("NEW BEST") ? new Color(0.45f, 1f, 0.55f) : accent, TextAnchor.MiddleCenter, small, true); Draw(low, partWait > 0 ? "READY" : Secs(partTime, "0.00"), Color.white, TextAnchor.MiddleCenter, big, true);
            if (partBest > 0) { Draw(low, "LAST " + Secs(partLast, "0.00"), dim, TextAnchor.MiddleLeft, small, true); Draw(low, "BEST " + Secs(partBest, "0.00"), dim, TextAnchor.MiddleRight, small, true); }
        }
        rowStyle.font = font; rowStyle.wordWrap = wrap;
    }
}
