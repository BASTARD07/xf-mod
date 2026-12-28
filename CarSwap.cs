using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Another car in the middle of a practice run: same place, same speed, same lap.
public partial class XFPerfFix
{
    static Action swapBack; static bool swapMode, swapping, hushScene, hushAll;
    static bool CanSwap { get { var m = RaceManager.CurrentRaceManager; return practice && practiceSolo && !RealRace && !swapping && !rewinding && m != null && m.CurrentCars != null && IsPlace(SceneManager.GetActiveScene().name) && m.CurrentCars.Any(q => Drives(q.CarInput)); } }
    static void SetupSwap()
    {
        int at = rows.FindIndex(q => q.section == "IN THE CAR"); rows.Insert(at, new Row { section = "IN THE CAR", label = "Change car", help = "Changes your car right away, without restarting. Practice only.", value = () => CanSwap ? PickedCarText : "IN PRACTICE ONLY", press = () => { if (!CanSwap) return; OpenGrid(); OpenCarGrid(); swapMode = true; } });
        SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Additive && (hushAll || hushScene && s.name == "MENU - CAR SELECT")) { foreach (var o in s.GetRootGameObjects()) o.SetActive(false); lastPutBack = PutSharedBack(); } };   // only its car list is wanted, so stop it before any of its scripts start
    }
    // Reads the car from the game's car menu without leaving the track.
    IEnumerator FetchCarHere()
    {
        int x, y; PickedCar(out x, out y); string key = x + "," + y; if (carPrefabKey == key && carPrefab != null) yield break; carPrefab = null; carPrefabKey = null;
        yield return ReadScene(SceneUtility.GetBuildIndexByScenePath("MENU - CAR SELECT") >= 0 ? SceneUtility.GetBuildIndexByScenePath("MENU - CAR SELECT") : 2, scene =>
        {
            var m = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CarSelectMenu>(true)).FirstOrDefault(); if (m == null || x >= m.CarsList.Count || y >= m.CarsList[x].Cars.Count) return;
            var c = m.CarsList[x].Cars[y]; carPrefab = c.BasePrefabs; carPrefabKey = key; carNameNow = c.CarInfo == null ? "" : c.CarInfo.CarName.Trim(); carPilotNow = c.CarInfo == null ? "" : c.CarInfo.PilotName;
        });
    }
    IEnumerator SwapCar()
    {
        if (!CanSwap) yield break; if (partWait > 0) { partWait = 0; if (menuOpen) savedTime = 1f; Time.timeScale = menuOpen ? Time.timeScale : 1f; } swapping = true; float began = Time.realtimeSinceStartup; yield return FetchCarHere(); var m = RaceManager.CurrentRaceManager;
        if (carPrefab == null || m == null) { swapping = false; Logger.LogError("Change car: the car could not be loaded"); yield break; }
        yield return new WaitForFixedUpdate(); GameObject made = null; Vector3 speed = Vector3.zero, spin = Vector3.zero; bool ok = false;
        try
        {
            var e = m.CurrentCars.First(q => Drives(q.CarInput)); var old = e.CarInteraction; var oldInput = e.CarInput; var oldBody = e.CarScript.rigid; speed = oldBody.linearVelocity; spin = oldBody.angularVelocity; var pos = oldBody.position; var rot = oldBody.rotation; bool inputOn = oldInput.enabled, carOn = e.CarScript.enabled, held = oldBody.isKinematic;
            var i0 = e.Instance; var n0 = e.CarName; var pl0 = e.PilotName; var pf0 = e.ReferencePrefab; var r0 = e.RacerReference; var rp0 = r0.CarPrefab; var rn0 = r0.CarName; var rl0 = r0.PilotName; var cam0 = CarCamera.MainCamera; swapBack = () => { e.Instance = i0; e.CarScript = old.Car; e.CarInput = oldInput; e.CarInteraction = old; e.CarName = n0; e.PilotName = pl0; e.ReferencePrefab = pf0; r0.CarPrefab = rp0; r0.CarName = rn0; r0.PilotName = rl0; m.Player1 = old; m.PlayerCar1 = old; i0.SetActive(true); if (cam0 != null) cam0.Car = old.Car; if (oldBody != null && !oldBody.isKinematic) { oldBody.linearVelocity = speed; oldBody.angularVelocity = spin; } };   // until the new car is complete
            e.Instance.SetActive(false); made = Instantiate(carPrefab, pos, rot); var inp = made.GetComponent<CarInput>(); var obj = made.GetComponent<CarObjectInteraction>(); var car = made.GetComponent<CarPhysics>(); var racer = e.RacerReference; racer.CarPrefab = carPrefab; racer.CarName = carNameNow; racer.PilotName = carPilotNow;
            // what the game itself sets on a player's car at the start of a race
            inp.IsAi = false; inp.Path = m.ProSpline; inp.PathLow = m.ProSpline2; inp.enabled = inputOn; car.enabled = carOn; inp.Player = 0; inp.RaceManagerModifier = m.RaceTime > 12f ? 1f : oldInput.RaceManagerModifier; inp.AttackEnabled = oldInput.AttackEnabled; inp.OverdriveEnabled = oldInput.OverdriveEnabled;
            obj.Race_MaxCheckpoints = m.MaxCheckpoints; obj.MaxLaps = old.MaxLaps; obj.CarName = carNameNow; obj.PilotName = carPilotNow; obj.DisqualifyOnOutOfBounds = old.DisqualifyOnOutOfBounds; obj.PosWarning = old.PosWarning;
            // where the player was in the run
            obj.Race_CurrentCheckpoint = old.Race_CurrentCheckpoint; obj.Race_Lap = old.Race_Lap; obj.GridPosition = old.GridPosition; obj.MaxRacers = old.MaxRacers; obj.LapTimes = old.LapTimes; obj.TotalRaceTime = old.TotalRaceTime; obj.FastestLap = old.FastestLap; obj.LapProgress = old.LapProgress; obj.ResetPos = old.ResetPos;
            var gone = e.Instance; e.Instance = made; e.CarScript = car; e.CarInput = inp; e.CarInteraction = obj; e.CarName = carNameNow; e.PilotName = carPilotNow; e.ReferencePrefab = carPrefab; m.Player1 = obj; m.PlayerCar1 = obj; carCheated = true;
            var cam = AccessTools.Field(typeof(RaceManager), "CarCam").GetValue(m) as CarCamera; var film = cam == null ? null : cam.GetComponent<CinematicCamera>(); if (film != null) { film.CarInp = inp; film.Car = car; }
            m.StartCoroutine((IEnumerator)AccessTools.Method(typeof(RaceManager), "SetSpeedStats").Invoke(m, new object[] { inp, obj, racer, m.Racecontainer.Race, m.ApplyStatsTime })); Destroy(gone); if (car.rigid != null) { car.rigid.isKinematic = held; car.rigid.linearVelocity = speed; car.rigid.angularVelocity = spin; } ok = true;
        }
        catch (Exception ex) { Logger.LogError("Change car: " + ex); if (swapBack != null) try { swapBack(); if (made != null) Destroy(made); made = null; Toast("NOT POSSIBLE", "The car could not be changed."); } catch (Exception e2) { Logger.LogError("Change car, going back: " + e2); } } swapBack = null;
        yield return null; yield return new WaitForFixedUpdate(); if (ok && made != null) { var b = made.GetComponent<CarPhysics>().rigid; if (b.linearVelocity.magnitude < speed.magnitude * 0.8f) { b.linearVelocity = speed; b.angularVelocity = spin; } W("car changed to " + carNameNow + " in " + (Time.realtimeSinceStartup - began).ToString("F2") + " s"); }
        swapping = false;
    }

    IEnumerator SwapTest()
    {
        string keep = PracticeCar.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 3; PracticeCar.Value = "0,0"; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; testThrottle = true;
        while (Time.unscaledTime - t0 < 20f && (CarCamera.MainCamera == null || CarCamera.MainCamera.Car == null || CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude < 20f)) yield return null;
        foreach (var k in new[] { "2,0", "0,5" })
        {
            var a = CarCamera.MainCamera.Car; var p = a.rigid.position; float v = a.rigid.linearVelocity.magnitude; int lap = RaceManager.CurrentRaceManager.Player1.Race_Lap; PracticeCar.Value = k; yield return SwapCar(); var m = RaceManager.CurrentRaceManager; yield return null;
            var c = CarCamera.MainCamera.Car; W("  SWAP to " + k + ": driving " + (c == null ? "nothing" : c.name) + ", moved " + (c == null ? -1 : (c.rigid.position - p).magnitude).ToString("F1") + ", speed " + v.ToString("F0") + " -> " + (c == null ? 0 : c.rigid.linearVelocity.magnitude).ToString("F0") + ", lap " + lap + " -> " + m.Player1.Race_Lap + ", cars=" + m.CurrentCars.Count + " camera follows it=" + (c != null && c.gameObject == m.PlayerCar1.gameObject) + " speed display=" + (FindAnyObjectByType<CarUI>() != null && FindAnyObjectByType<CarUI>().Car == c) + " scenes=" + SceneManager.sceneCount);
            yield return new WaitForSecondsRealtime(1.2f); W("  SWAP after 1.2 s: speed=" + (CarCamera.MainCamera.Car == null ? 0 : CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude).ToString("F0")); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "swap_" + k.Replace(",", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        testThrottle = false; PracticeCar.Value = keep; PracticeRacers.Value = racers; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
