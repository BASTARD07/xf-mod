using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for LapBoard.cs. Not part of the download.
public partial class XFPerfFix
{
    // A normal race with other cars: the game's list of racers has to be there exactly as always, whatever is chosen for the lap list. Then a time trial, where the new list belongs.
    IEnumerator BoardTest()
    {
        int racers = PracticeRacers.Value, list0 = LapList.Value; var type0 = SingleRaceMenu.MenuType; string scene = tracks.First(q => q.EndsWith("Beach")); foreach (bool trial in new[] { false, true }) foreach (int choice in trial ? new[] { 0, 1 } : new[] { 0, 2 })
        {
            LapList.Value = choice; PracticeRacers.Value = trial ? 0 : 7; yield return TravelNow(scene, trial ? SingleRaceMenu.Type.TimeTrial : SingleRaceMenu.Type.SingleRace); SingleRaceMenu.MenuType = trial ? SingleRaceMenu.Type.TimeTrial : SingleRaceMenu.Type.SingleRace; practice = false; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 16f) yield return null; var s = FindAnyObjectByType<SideBarInfoUI>();
            W("  BOARD " + (trial ? "time trial" : "normal race") + ", lap list " + lapLists[choice] + ": racers shown " + (s == null ? -1 : s.Itens.Count(q => q != null && q.gameObject.activeInHierarchy)) + ", first \"" + (s == null ? "" : s.Itens[0].Ui_text[0].text) + "\", game's lap list shown " + (s == null ? -1 : s.LapItens.Count(q => q != null && q.gameObject.activeInHierarchy)) + ", new list shown=" + (BoardOn && sideHidden && boardEnd > 0)); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "board_" + (trial ? "trial" : "race") + choice + ".png")); yield return new WaitForSecondsRealtime(0.4f); practice = true;
        }
        LapList.Value = list0; PracticeRacers.Value = racers; SingleRaceMenu.MenuType = type0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
