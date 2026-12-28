using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Notices.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator NoticeTest()
    {
        W("  NOTICE none on: " + string.Join(", ", rows.Where(q => q.page != 0 && q.notice == null).Select(q => q.label)));
        foreach (var l in new[] { "Infinite hull", "Pick a track", "Restart", "Safe saves" })
        {
            var r = rows.First(q => q.label == l); page = r.page; selected = rows.IndexOf(r); OpenMenu(true); if (l == "Pick a track") OpenGrid(); yield return new WaitForSecondsRealtime(0.3f); W("  NOTICE " + l + ": " + r.notice + " - " + r.noticeText);
            ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "notice_" + l.Replace(" ", "") + ".png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        }
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(2f); W("  NOTICE in practice: " + toastKind + " - " + toast); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "notice_toast.png")); yield return new WaitForSecondsRealtime(0.4f);
        practice = false; toast = null; OpenMenu(true); infHull = true; OpenMenu(false); W("  NOTICE car option turned on in a real race: " + toastKind + " - " + toast); infHull = false; practice = true; yield return TravelNow("MENU - MAIN MENU", null); yield return null; yield return null; W("  NOTICE in the main menu: " + (toast ?? "none"));
    }
}
