using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Tests for ModMenu.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator FilterTest()
    {
        page = 0; selected = rows.FindIndex(q => q.label == "Shadow sharpness"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.6f);
        for (int k = 0; k < 4; k++)
        {
            W("  FILTER " + filterNames[filter] + ": " + rows.Count(q => Shown(q)) + " settings, on: " + rows[selected].label + " | " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label)));
            if (k < 1) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "filter" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); NextFilter(); yield return new WaitForSecondsRealtime(0.4f); }
        }
        NextFilter(); OpenMenu(false); OpenMenu(true); W("  FILTER after reopening: " + filterNames[filter]); OpenMenu(false);
    }
    IEnumerator FixPageTest()
    {
        page = 2; selected = rows.FindIndex(q => q.label == "See every change"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); W("  FIXPAGE mod page: " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label + "=" + q.value())));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mod.png")); yield return new WaitForSecondsRealtime(0.4f);
        rows[selected].press(); yield return new WaitForSecondsRealtime(0.4f); W("  FIXPAGE fixes: " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label + "=" + q.value())));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "fixes.png")); yield return new WaitForSecondsRealtime(0.4f); LeaveSubPage(); W("  FIXPAGE back on: " + rows[selected].label); OpenMenu(false);
    }
    // ------------------------------------------------------------ self test, used by the test remote
    IEnumerator MenuTest()
    {
        var c = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.Inp != null && q.Inp.Player);
        page = 1; selected = rows.FindIndex(q => q.page == 1); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
        var p = Rewired.ReInput.players.GetPlayer(0);
        W("  MENU open: timescale=" + Time.timeScale + " game sees stick=" + p.GetAxis("LeftAnalogY") + " sees A=" + p.GetButton("A") + " rows=" + rows.Count);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "menu1.png")); yield return new WaitForSecondsRealtime(0.5f);
        testInput = navY; yield return new WaitForSecondsRealtime(1.6f); testInput = null; W("  MENU held down 1.6s, now on: " + rows[selected].label);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "menu2.png")); yield return new WaitForSecondsRealtime(0.5f);
        OpenMenu(false); yield return null; W("  MENU closed: timescale=" + Time.timeScale);
        if (c == null) { W("  MENU no character here"); yield break; }
        var home = c.transform.position; var rot = c.transform.rotation;
        foreach (var t in new[] { new[] { 100, 100 }, new[] { 200, 100 }, new[] { 200, 200 }, new[] { 50, 100 }, new[] { 100, 100 } })
        {
            tune[0] = t[0]; tune[1] = t[1]; tuneVersion++;
            c.rigid.position = home; c.rigid.linearVelocity = Vector3.zero; yield return new WaitForSeconds(0.4f);
            testForward = true; float s0 = Time.time, best = 0, half = -1; while (Time.time - s0 < 1.8f) { best = Mathf.Max(best, c.Char.SpeedMagnitude); if (half < 0 && c.Char.SpeedMagnitude > 5f) half = Time.time - s0; yield return null; }
            testForward = false; W("  MENU run speed " + t[0] + "% accel " + t[1] + "%: top speed reached " + best.ToString("F1") + ", time to speed 5 = " + half.ToString("F2") + "s (TopSpeed=" + c.TopSpeed + " Max=" + c.MaxSpeed + " Accel=" + c.MoveAccell + ")");
        }
        c.rigid.position = home; c.rigid.linearVelocity = Vector3.zero;
    }
}
