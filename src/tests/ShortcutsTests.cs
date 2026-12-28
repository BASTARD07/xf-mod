using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Shortcuts.cs. Not part of the download.
public partial class XFPerfFix
{
    // the game must not also react to a button pressed for a shortcut

    IEnumerator ShortcutTest()
    {
        string keep = ShortStore.Value; var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; Func<KeyCode, IEnumerator> tap = k => TapKey(k);
        page = ShortPage; selected = rows.FindIndex(q => q.page == ShortPage); OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); rows[selected].press(); yield return null; yield return tap(KeyCode.F1); string refused = bindSaid; yield return tap(KeyCode.K); W("  SHORT set Change car to K: " + ShortText(quicks[0]) + " (" + bindSaid + ") | F1 while setting: menu open=" + menuOpen + ", " + refused); selected++; rows[selected].press(); yield return null; yield return tap(KeyCode.K); W("  SHORT K given to Pick a track: car=" + ShortText(quicks[0]) + " track=" + ShortText(quicks[1]) + " (" + bindSaid + ")");
        rows[selected].reset(); selected--; rows[selected].press(); yield return null; yield return tap(KeyCode.K); selected += 2; rows[selected].press(); yield return null; yield return tap(KeyCode.J); yield return new WaitForSecondsRealtime(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "shortcuts.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        yield return tap(KeyCode.K); W("  SHORT K in the main menu: menu open=" + menuOpen + " message=" + toast); yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 10f && !CanSwap) yield return null; yield return new WaitForSecondsRealtime(1f);
        yield return tap(KeyCode.K); W("  SHORT K in practice: car list open=" + (menuOpen && carGrid)); yield return tap(KeyCode.K); W("  SHORT K again: menu open=" + menuOpen); yield return tap(KeyCode.K); carX = 2; carY = 0; ChooseCar(); while (swapping) yield return null; yield return new WaitForSecondsRealtime(0.5f); W("  SHORT car chosen from it: " + (MyCar == null ? "none" : MyCar.CarName) + ", menu open=" + menuOpen); yield return tap(KeyCode.J); W("  SHORT J: song list open=" + songGrid); songGrid = false; yield return null; yield return null; W("  SHORT back from the list: menu open=" + menuOpen);
        foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = keep; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    static IEnumerator TapKey(KeyCode k) { testKey = k; yield return null; testKey = KeyCode.None; yield return null; yield return null; }
}
