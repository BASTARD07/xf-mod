using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class XFPerfFix
{
    // One picture of every special page, in the look that is set.
    IEnumerator StyleTest()
    {
        Func<string, IEnumerator> shot = n => StyleShot(n); LoadPlanets(true); yield return NetWait(10, () => tracks.Count > 0); OpenMenu(true); page = 3; selected = FirstOn(3); PageChanged(); Action clear = () => { gridOpen = carGrid = racerGrid = shelfGrid = songGrid = pairGrid = kesGrid = campGrid = dayGrid = upGrid = naming = searching = false; popRow = null; wheelOpen = false; page = 3; selected = FirstOn(3); };
        gridOpen = true; OpenGrid(); yield return shot("tracks"); OpenCarGrid(); yield return shot("cars"); carGrid = false; OpenRacers(); yield return shot("racers"); racerGrid = false; OpenShelf(); yield return shot("shelf"); clear();
        page = MusicPage; selected = rows.FindIndex(q => q.label == "Song list"); songGrid = true; yield return shot("songs"); songGrid = false; selected = rows.FindIndex(q => q.label == "Song pairs"); rows[selected].press(); yield return shot("pairs"); clear();
        OpenCalendar(); yield return shot("calendar"); clear(); page = SavesPage; selected = FirstOn(SavesPage); if (Directory.Exists(CampRoot)) { OpenCamps(); yield return shot("camps"); } clear(); OpenKestrel(); yield return new WaitForSecondsRealtime(1.5f); yield return shot("kestrel"); clear();
        page = LookPage; selected = rows.FindIndex(q => q.page == LookPage); PageChanged(); yield return shot("look"); selected = rows.FindIndex(q => q.page == LookPage && q.label == "Font"); OpenChoices(rows[selected]); yield return shot("list"); popRow = null; OpenWheel(); yield return shot("wheel"); clear();
        page = ShortPage; selected = rows.FindIndex(q => q.page == ShortPage); PageChanged(); yield return shot("shortcuts"); page = 1; selected = rows.FindIndex(q => q.label == "Autopilot"); PageChanged(); Bubble(Tell.Ask, "ARE YOU SURE?", "Press again to leave the room.", 6f); yield return shot("bubble"); OpenSearch(true); searchText = "blurry"; yield return shot("search"); clear(); StartName("My playlist", q => { }, 24, "NAME OF THE PLAYLIST"); yield return shot("name"); clear(); OpenMenu(false);
        Toast("NOT POSSIBLE", "Rewind is disabled while practicing together."); yield return shot("toast"); W("  STYLE done, look " + styleNames[LookStyle.Value]);
    }
    IEnumerator StyleShot(string n) { yield return new WaitForSecondsRealtime(0.45f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "style_" + n + ".png")); yield return new WaitForSecondsRealtime(0.4f); }
}
