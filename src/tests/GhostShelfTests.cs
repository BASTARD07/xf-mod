using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for GhostShelf.cs. Not part of the download.
public partial class XFPerfFix
{
    // With made-up laps in a folder of its own, so none of the player's are touched.
    IEnumerator ShelfTest()
    {
        string mine = GhostFolder, aside = mine + " mine"; bool had = Directory.Exists(mine); if (had) Directory.Move(mine, aside); Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "shelf_" + n + ".png")); Directory.CreateDirectory(mine);
        Action<string, string, bool, float> make = (t, c, fly, lap) => { var d = new Drive { track = t, car = c, lap = lap }; for (int i = 0; i < 40; i++) d.way.Add(new Trace { t = i * 0.05f, rot = Quaternion.identity, speed = fly ? Vector3.forward * 90 : Vector3.zero }); File.WriteAllBytes(GhostFile(t, fly, c), d.ToBytes()); };
        string a = tracks[0], b = tracks[3]; for (int i = 0; i < 18; i++) { make(tracks[i % 9], (i % 3) + "," + (i % 4), false, 40 + i); if (i % 2 == 0) make(tracks[i % 9], (i % 3) + "," + (i % 4), true, 33 + i); }
        page = 3; PageChanged(); OpenMenu(true); OpenGrid(); yield return new WaitForSecondsRealtime(0.8f); shot("grid"); yield return new WaitForSecondsRealtime(0.4f); gridFoot = 3; PressFoot(); int rows0 = shelf.Count, files0 = LapsIn(mine).Count(); yield return new WaitForSecondsRealtime(0.3f); shot("list"); yield return new WaitForSecondsRealtime(0.4f);
        shelfAt = 0; var first = ShelfNow; ShelfDelete(0); int still = LapsIn(mine).Count(); yield return null; shot("ask"); yield return new WaitForSecondsRealtime(0.4f); ShelfDelete(0); W("  SHELF rows " + rows0 + " laps " + files0 + " | first press deletes nothing=" + (still == files0) + " | one: laps " + LapsIn(mine).Count() + ", can come back " + shelfGone);
        string tr = ShelfNow.track; ShelfDelete(1); ShelfDelete(1); W("  SHELF track " + TrackName(tr) + ": left there " + shelf.Count(q => q.track == tr) + ", laps " + LapsIn(mine).Count()); int before = LapsIn(mine).Count(); ShelfDelete(2); ShelfDelete(2); W("  SHELF all: laps " + LapsIn(mine).Count() + ", can come back " + shelfGone); yield return new WaitForSecondsRealtime(0.3f); shot("empty"); yield return new WaitForSecondsRealtime(0.4f);
        make(b, "0,0", false, 1f); shelfAt = 0; ReadShelves(); shelfAt = ShelfLines - 1; ShelfPress(); var kept = LapsIn(mine).FirstOrDefault(q => q.track == b && q.car == "0,0" && !q.fly); W("  SHELF brought back: laps " + LapsIn(mine).Count() + " of " + before + ", a faster new one stays=" + (kept != null && kept.lap == 1f) + ", next to come back " + shelfGone); ShelfDelete(0); shelfAt = 0; ShelfDelete(0); shelfAt = 1; yield return new WaitForSecondsRealtime(4.2f); int n0 = LapsIn(mine).Count(); ShelfDelete(0); W("  SHELF asks again after moving or 4 seconds=" + (LapsIn(mine).Count() == n0));
        { var g = shelf.First(q => q.stand != null); BoardSave(g.track, new List<BoardLap> { new BoardLap { car = g.car, time = 41.5f, day = "x" }, new BoardLap { car = g.car, fly = true, time = 33.25f, day = "x" }, new BoardLap { car = "9,9", time = 40f, day = "x" } }); int t0 = BoardOf(g.track).Count; DeleteLaps(q => q.track == g.track && q.car == g.car); int t1 = BoardOf(g.track).Count; BringBack(q => q.track == g.track && q.car == g.car); var l = BoardOf(g.track); W("  SHELF times in the lap list: " + t0 + ", after deleting this car's " + t1 + ", brought back " + l.Count + ": " + string.Join(" ", l.Select(BoardLine).ToArray())); BoardSave(g.track, new List<BoardLap>()); }
        OpenMenu(false); Directory.Delete(mine, true); if (had) Directory.Move(aside, mine); W("  SHELF own laps back: " + LapsIn(mine).Count() + " files"); ReadShelves();
    }
}
