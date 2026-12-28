using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Places.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator PlaceTest()
    {
        bool on0 = PlaceOn.Value; int was = UpNow, mode = UpscalerMode.Value, bad = 0; string p0 = PlaceStore.Value; placeTest = true; PlaceStore.Value = ""; places = null; PlaceOn.Value = false; UseUp(2); string foot = "NOMAD - ProvingGrounds Outside", a = tracks.First(q => q.EndsWith("Beach")), b = tracks.First(q => q.EndsWith("Mountain"));
        page = 0; selected = rows.FindIndex(q => q.label == "Upscaling by place"); OpenMenu(true); int hidden = rows.Count(q => Shown(q)); SwitchPlaces(true); W("  PLACE rows shown off/on=" + hidden + "/" + rows.Count(q => Shown(q)) + ", starts as foot=" + UpNames[PlaceChoice(Foot)] + " races=" + UpNames[PlaceChoice(Races)]); SetPlace(Foot, 1); SetPlace(Races, 5); SetPlace(b, 2); yield return new WaitForSecondsRealtime(0.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "places.png")); yield return new WaitForSecondsRealtime(0.4f); OpenUpGrid(); upX = 0; upY = 1; OpenUpChoices(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "upgrid.png")); yield return new WaitForSecondsRealtime(0.4f); popRow = null; OpenMenu(false);
        foreach (var t in new[] { Tuple.Create(foot, 1), Tuple.Create(a, 5), Tuple.Create(b, 2), Tuple.Create(foot, 1) }) { yield return TravelNow(t.Item1, null); yield return new WaitForSecondsRealtime(0.8f); bool ok = UpNow == t.Item2; if (!ok) bad++; W("  PLACE " + t.Item1 + ": " + UpNames[UpNow] + (ok ? " ok" : " WRONG, wanted " + UpNames[t.Item2])); }
        OpenMenu(true); UseUp(3); OpenMenu(false); W("  PLACE changed the normal option on foot: on foot=" + UpNames[PlaceChoice(Foot)] + " races=" + UpNames[PlaceChoice(Races)] + ", wrong=" + bad + " stored=" + PlaceStore.Value); placeTest = false; PlaceOn.Value = on0; PlaceStore.Value = p0; places = null; UpscalerMode.Value = mode; UseUp(was);
    }
}
