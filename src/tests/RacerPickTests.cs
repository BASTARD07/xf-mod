using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for RacerPick.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator RacerTest()
    {
        string keep = SlotStore.Value, car0 = PracticeCar.Value; int count = PracticeRacers.Value; PracticeCar.Value = "0,0"; Action<string> shot = q => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "racers_" + q + ".png")); SlotStore.Value = ""; LoadSlots(); SetRacerCount(6);
        page = 3; selected = rows.FindIndex(q => q.label == "Pick a track"); OpenMenu(true); OpenGrid(); gridY = 0; MoveGrid(0, -1); string foot = "up from the top track: button " + gridFoot; MoveGrid(1, 0); foot += ", right: " + gridFoot; gridFoot = 1; yield return new WaitForSecondsRealtime(0.3f); shot("button"); yield return new WaitForSecondsRealtime(0.4f); PressFoot(); W("  RACERS " + foot + ", pressing RACERS opens the menu=" + racerGrid); MoveGrid(0, 0);
        RacerPress(2, 0); carX = OpenCars.IndexOf(3); carY = 0; bool picking = carGrid; yield return new WaitForSecondsRealtime(0.3f); shot("pick"); yield return new WaitForSecondsRealtime(0.4f); ChooseCar(); RacerPress(3, 0); carX = 0; carY = 5; ChooseCar(); bool blocked = carGrid; carX = OpenCars.IndexOf(8); if (carX < 0) carX = 1; carY = 1; ChooseCar(); slots[0].level = 1; slots[1].level = 4; slots[2].level = 1; slots[3].level = 4; slots[4].level = 3; SaveSlots(); string text = SlotStore.Value; LoadSlots(); W("  RACERS picking opened=" + picking + ", story car refused=" + blocked + ", saved " + text + " and read back the same=" + (SlotText == text)); racerY = 3; racerX = 1; yield return new WaitForSecondsRealtime(0.3f); shot("menu"); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && (RaceManager.CurrentRaceManager == null || RaceManager.CurrentRaceManager.CurrentCars.Count < 7)) yield return null; yield return new WaitForSecondsRealtime(3f); var m = RaceManager.CurrentRaceManager; var ai = m.CurrentCars.Where(q => q.CarInput != null && q.CarInput.IsAi).ToList(); var from = ai.Select(q => q.Instance.transform.position).ToList(); var way = new float[ai.Count]; float s0 = Time.time; while (Time.time - s0 < 25f) { yield return new WaitForSeconds(0.25f); for (int i = 0; i < ai.Count; i++) if (ai[i].Instance != null) { var p = ai[i].Instance.transform.position; way[i] += (p - from[i]).magnitude; from[i] = p; } }
        for (int i = 0; i < ai.Count; i++) W("  RACERS " + (i + 1) + " " + ai[i].PilotName + " / " + ai[i].CarName + " wanted " + levelNames[slots[i].level] + ": skill=" + ai[i].CarInput.PilotSkill.ToString("F2") + " boost=" + ai[i].CarInteraction.BoosterMultiplier.ToString("F2") + " best line=" + ai[i].CarInput.Skilled + " drove " + way[i].ToString("F0") + " m in 25 s, checkpoint " + ai[i].CarInteraction.Race_CurrentCheckpoint);
        shot("race"); yield return new WaitForSecondsRealtime(0.4f); RandomRacers(); RemoveSlot(0); W("  RACERS random then one removed: " + PracticeRacers.Value + ", all chosen=" + slots.Take(5).All(q => q.x >= 0)); SlotStore.Value = keep; LoadSlots(); PracticeRacers.Value = count; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
