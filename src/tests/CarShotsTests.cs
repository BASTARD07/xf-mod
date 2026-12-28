using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for CarShots.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator CarShotTest()
    {
        testShots = true; string keep = ShotFolder + "_keep"; if (Directory.Exists(keep)) Directory.Delete(keep, true); if (Directory.Exists(ShotFolder)) Directory.Move(ShotFolder, keep); carShots.Clear(); shotsAsked = false; float t0 = Time.unscaledTime, worst = 0; OpenMenu(true); OpenCarAlone(); yield return null; yield return null; while ((shooting || shotsAll == 0 && Time.unscaledTime - t0 < 12f) && Time.unscaledTime - t0 < 80f) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
        Directory.CreateDirectory(ShotFolder); W("  CARSHOTS " + shotsDone + " of " + shotsAll + " in " + (Time.unscaledTime - t0).ToString("F1") + " s, longest picture " + (worst * 1000).ToString("F0") + " ms, size " + Directory.GetFiles(ShotFolder).Sum(q => new FileInfo(q).Length) / 1024 + " KB"); yield return new WaitForSecondsRealtime(1.5f); yield return StyleShot("carshots"); carGrid = carAlone = gridOpen = false; OpenMenu(false); if (Directory.Exists(keep)) Directory.Delete(keep, true); testShots = false;
    }
    IEnumerator ShootCars()
    {
        practice = true; string to = Path.Combine(BepInEx.Paths.BepInExRootPath, "carshots"); Directory.CreateDirectory(to); SceneManager.LoadScene("MENU - CAR SELECT"); yield return null; yield return null; var m = FindAnyObjectByType<CarSelectMenu>(); int n = 0; long size = 0; m.enabled = false;
        var first = m.CarsList[0].Cars[0]; W("  SHOTS menu model=" + (first.CarSelectObject == null ? "none" : first.CarSelectObject.name + " under " + (first.CarSelectObject.transform.parent == null ? "-" : first.CarSelectObject.transform.parent.name)) + " renderers=" + (first.CarSelectObject == null ? 0 : first.CarSelectObject.GetComponentsInChildren<Renderer>(true).Length));
        foreach (var g in m.CarsList) foreach (var c in g.Cars) if (c.CarSelectObject != null) c.CarSelectObject.SetActive(false);
        for (int x = 0; x < m.CarsList.Count; x++) for (int y = 0; y < m.CarsList[x].Cars.Count; y++)
        {
            var o = m.CarsList[x].Cars[y].CarSelectObject; if (o == null) { W("  SHOTS no model for " + x + "," + y); continue; } o.SetActive(true); yield return null; if (x == 0) { yield return null; yield return null; } for (int turn = 0; turn < 4; turn++) { byte[] png = null; try { png = Photograph(o, 640, 320, turn * 90); } catch (Exception e) { W("  SHOTS " + x + "," + y + ": " + e.Message); } if (png == null) continue; File.WriteAllBytes(Path.Combine(to, x + "_" + y + "_r" + turn + ".png"), png); n++; size += png.Length; } o.SetActive(false);   // the models are stored facing different ways, so all four sides, to pick the same one for every car
        }
        W("  SHOTS taken=" + n + " total=" + size / 1024 + " KB"); yield return TravelNow("MENU - MAIN MENU", null);
    }
}
