using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Two big maps to drive around on freely: the training map with all its roads, and the desert. In the game both belong to something else, a menu of tasks and an event of the story.
// Both carry the race manager of an ordinary track, switched off. Here it is woken up instead of what normally runs there, so choosing and changing cars, the tools of practice and other players work as on any track.
public partial class XFPerfFix
{
    const string RoamTraining = "NOMAD - ProvingGrounds", RoamDesert = "STORY EVENT - Red Carnival World"; static readonly string[] roamMaps = { RoamTraining, RoamDesert };
    static bool IsRoam(string scene) { return scene == RoamTraining || scene == RoamDesert; }
    static bool IsPlace(string scene) { return tracks.Contains(scene) || IsRoam(scene); }
    static List<string> worldPlaces; static List<string> WorldPlaces { get { if (worldPlaces == null || worldPlaces.Count != tracks.Count + roamMaps.Length) worldPlaces = tracks.Concat(roamMaps).ToList(); return worldPlaces; } }   // tracks first: their numbers stay as they are
    static List<string> KnownRoam { get { return roamMaps.Where(q => !TrackSecret(q)).ToList(); } }
    const string RoamLock = "Reach 150 points in the trials of the Proving Grounds to drive here freely, as in the game.";
    static bool roamOn, roamProbe; static bool RoamHere { get { return roamOn && IsRoam(SceneManager.GetActiveScene().name); } }
    static readonly List<UnityEngine.UI.Image> roamDark = new List<UnityEngine.UI.Image>(); static Transform roamBack; static float roamNext, roamAir; static CarObjectInteraction roamCar; static Vector3 roamStart; static Quaternion roamFace;

    static void SetupRoam(HarmonyLib.Harmony h)
    {
        SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) { roamOn = false; roamCar = null; roamBack = null; if (IsRoam(s.name) && !roamProbe && (practice || netRace) && (StoryData.Instance == null || !StoryData.Instance.StoryMode)) try { OpenRoam(s); } catch (Exception e) { I.Logger.LogError("Free roam: " + e); } } };
        foreach (var k in new[] { "Start", "Update", "OnDestroy" }) I.Patch(h, typeof(ProvingGrounds), k, nameof(NotInRoam), null);   // the menu of tasks, and what it saves
        I.Patch(h, typeof(CarObjectInteraction), "OnPitAction", null, nameof(RoamPutBack));
    }
    static bool NotInRoam() { return !roamOn; }
    static void RoamPutBack(CarObjectInteraction __instance, bool __runOriginal) { if (__runOriginal && roamOn && roamBack != null && __instance == roamCar && __instance.Car != null) { __instance.Car.rigid.linearVelocity = roamBack.forward * 8f; __instance.Car.rigid.angularVelocity = Vector3.zero; } }   // the game keeps half the old speed in the old direction, straight over the edge again

    static void OpenRoam(Scene s)
    {
        var roots = s.GetRootGameObjects().ToList(); Func<string, GameObject> root = n => roots.FirstOrDefault(q => q.name.Trim() == n); var rm = roots.Select(q => q.GetComponentInChildren<RaceManager>(true)).FirstOrDefault(q => q != null); var own = roots.Where(q => q.activeSelf).Select(q => q.GetComponent<CarInput>()).FirstOrDefault(q => q != null && !q.IsAi); var pg = roots.Select(q => q.GetComponentInChildren<ProvingGrounds>(true)).FirstOrDefault(q => q != null); if (own == null && pg != null && pg.ArcadeCar != null) own = pg.ArcadeCar.GetComponent<CarInput>();   /* the training map switches its car on only later */ if (rm == null || own == null) { I.W("free roam: nothing to wake up, race manager " + (rm != null) + ", car " + (own != null)); return; }
        roamOn = true; roamStart = own.transform.position; roamFace = own.transform.rotation; var cam = roots.Select(q => q.GetComponentInChildren<CarCamera>(true)).FirstOrDefault(q => q != null);
        roamDark.Clear(); var party = roots.Select(q => q.GetComponentInChildren<RedCarnivalWorld>(true)).FirstOrDefault(q => q != null); if (party != null && party.Fade != null) roamDark.Add(party.Fade); if (pg != null && pg.Fade != null) roamDark.Add(pg.Fade); if (rm.StartBlackFade != null) roamDark.Add(rm.StartBlackFade);   // each of them starts as a black screen and was cleared by what no longer runs
        foreach (var q in roots) if (q.GetComponent<CarInput>() != null || q.name == "PG_UI" || q.name == "RedCarnivalObject" || q.name == "MusicObject" || q.name.StartsWith("RaceStartAura")) q.SetActive(false);
        foreach (var q in new[] { rm.CenterSpline, rm.ProSpline, rm.ProSpline2, rm.LowSpline }) if (q != null) q.gameObject.SetActive(true);
        // The cars stand beside each other where the map's own car stands, in rows of four.
        var right = roamFace * Vector3.right; var back = roamFace * Vector3.back; for (int i = 0; i < rm.StartPoints.Count; i++) if (rm.StartPoints[i] != null) { rm.StartPoints[i].transform.position = roamStart + right * ((i % 4 - 1.5f) * 6f + 3f) + back * (i / 4 * 12f); }
        foreach (var q in rm.GetComponentsInChildren<Collider>(true)) if (q.isTrigger) q.enabled = false; foreach (var q in rm.GetComponentsInChildren<MeshRenderer>(true)) q.enabled = false;   // its lines and signs belong to another track
        rm.HasCoursePreview = false; RaceManager.BypassCoursePreview = false; if (rm.Car == null) rm.Car = own.gameObject; if (cam != null) { cam.Car = null; cam.enabled = true; }
        rm.gameObject.SetActive(true); for (var t = rm.transform.parent; t != null; t = t.parent) t.gameObject.SetActive(true); I.W("free roam: " + s.name + ", start points " + rm.StartPoints.Count + ", at " + roamStart.ToString("F0") + ", facing " + roamFace.eulerAngles.ToString("F0") + ", stored cars " + (rm.Racecontainer == null || rm.Racecontainer.Race == null ? -1 : rm.Racecontainer.Race.Racers.Count));
    }

    // Every frame on such a map: enough fuel, a whole car, and a safe place to come back to.
    static float roamClock; static void Roam0() { if (!roamOn) return; if (Time.timeScale > 0) roamClock += Time.deltaTime; else if (roamCar != null) return; RunRoam(roamClock); }   // its own clock: a pause in the air is no fall
    static void RunRoam(float t)
    {
        if (!RoamHere) return; var me = MyCar; if (me != null && roamCar != null) for (int i = roamDark.Count - 1; i >= 0; i--) { var q = roamDark[i]; if (q == null) { roamDark.RemoveAt(i); continue; } var k = q.color; k.a = Mathf.MoveTowards(k.a, 0, Time.unscaledDeltaTime * 1.5f); q.color = k; if (k.a <= 0 && RaceManager.CurrentRaceManager != null && RaceManager.CurrentRaceManager.Started) { q.enabled = false; roamDark.RemoveAt(i); } } var m = RaceManager.CurrentRaceManager; if (me == null || me.Car == null || me.Car.rigid == null || m == null) return; var c = me.Car;
        if (roamCar != me) { roamCar = me; bool first = roamBack == null; if (first) roamBack = new GameObject("XF back").transform; if (!m.Started) { c.transform.rotation = roamFace; c.rigid.rotation = roamFace; } if (first || !m.Started) roamBack.SetPositionAndRotation(c.transform.position + c.transform.up * 0.4f, c.transform.rotation); me.ResetPos = roamBack; me.DisqualifyOnOutOfBounds = false; roamAir = t; }
        RoamDisplay(t); if (!m.Started) { c.transform.rotation = roamFace; c.rigid.angularVelocity = Vector3.zero; roamAir = t; return; }
        if (c.FuelAmmount < 0.98f) c.FuelAmmount = 1f; if (c.Hull < 0.35f) { c.Hull = 1f; Toast("FREE ROAM", "Your car is repaired."); } me.Inp.AttackEnabled = me.Inp.OverdriveEnabled = true; me.Race_Lap = 0; if (me.ResetPos != roamBack) me.ResetPos = roamBack;
        if (c.Grounded) roamAir = t; if (t - roamAir > 1.5f && (t - roamAir > 12f || !Physics.Raycast(c.transform.position + Vector3.up, Vector3.down, 3000f, c.CollisionLayer, QueryTriggerInteraction.Ignore))) { roamAir = t; me.OnPitAction(); return; }   // falling into nothing
        if (t < roamNext) return; roamNext = t + 0.5f; if (c.Grounded && Vector3.Angle(c.transform.up, Vector3.up) < 25f && RoadAround(c)) roamBack.SetPositionAndRotation(c.transform.position + c.transform.up * 0.4f, Quaternion.LookRotation(Vector3.ProjectOnPlane(c.transform.forward, Vector3.up), Vector3.up));
    }
    // Place, laps and lap times mean nothing here: the lower corners and the list on the left stay empty.
    static float roamHud; static void RoamDisplay(float t)
    {
        if (t < roamHud) return; roamHud = t + 1f; var ui = CarUI.Player1_UI; if (ui != null) foreach (var q in new[] { ui.RacePosition, ui.Lap }) { var at = q == null ? null : q.transform; while (at != null && !at.name.StartsWith("Bottom")) at = at.parent; if (at != null && at.gameObject.activeSelf) at.gameObject.SetActive(false); }
        foreach (var q in FindObjectsByType<SideBarInfoUI>(FindObjectsSortMode.None)) q.gameObject.SetActive(false);
    }
    // Ground on all sides, so nobody is put back onto an edge.
    static bool RoadAround(CarPhysics c) { var p = c.transform.position + Vector3.up * 1.5f; foreach (var d in new[] { c.transform.forward * 12f, -c.transform.forward * 6f, c.transform.right * 5f, -c.transform.right * 5f }) if (!Physics.Raycast(p + d, Vector3.down, 6f, c.CollisionLayer, QueryTriggerInteraction.Ignore)) return false; return true; }
}
