using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for QuickMenu.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator SplitTest()
    {
        foreach (var t in tracks.Where(q => q.Contains("Course_02 - Mountain")).Concat(tracks.Where((q, i) => i % Mathf.Max(1, tracks.Count / 5) == 0)).Distinct().ToList())
        {
            yield return TravelNow(t, null); yield return new WaitForSecondsRealtime(6f);
            var m = RaceManager.CurrentRaceManager; W("  SPLIT " + t + ": now at " + SceneManager.GetActiveScene().name + " split screen=" + SplitScreenManager.SplitScreenOn + " cars=" + (m == null || m.CurrentCars == null ? -1 : m.CurrentCars.Count) + " player 2 cars=" + (m == null || m.CurrentCars == null ? -1 : m.CurrentCars.Count(q => q.PlayerID == 1)) + " cameras=" + Camera.allCameras.Count(q => q.GetComponent<CarCamera>() != null));
        }
        yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator TravelTest()
    {
        Func<string> at = () => SceneManager.GetActiveScene().name + " practice=" + practice + " story=" + (StoryData.Instance != null && StoryData.Instance.StoryMode) + " type=" + SingleRaceMenu.MenuType;
        foreach (var l in new[] { "Time trial", "Cups", "Proving grounds", "Restart", "Proving grounds", "Single race", "Quit to main menu" })
        {
            page = 3; selected = rows.FindIndex(q => q.page == 3 && q.label == l); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
            if (l == "Time trial") { ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "page_goto.png")); yield return new WaitForSecondsRealtime(0.4f); }
            string from = SceneManager.GetActiveScene().name; rows[selected].press(); bool asked = menuOpen; if (asked) { yield return new WaitForSecondsRealtime(0.2f); rows[selected].press(); }
            yield return new WaitForSecondsRealtime(4.5f); W("  TRAVEL " + from + " -> " + l + ": asked first=" + asked + ", now at " + at() + " speed=" + Time.timeScale);
        }
        SceneManager.LoadScene("LOADING SCREEN"); SceneController.LevelToLoad = null; yield return new WaitForSecondsRealtime(4f); W("  TRAVEL empty loading screen: now at " + at());
    }
}
