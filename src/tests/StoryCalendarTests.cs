using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for StoryCalendar.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator CalendarTest()
    {
        if (!File.Exists(Path.Combine(Application.dataPath, "ChalProgressSTORY.gs"))) { OpenMenu(true); page = 3; OpenCalendar(); yield return new WaitForSecondsRealtime(0.5f); W("  CALENDARPAGE the story has not begun: opened=" + dayGrid + ", days to go back to " + keptDays.Count()); OpenMenu(false); yield break; }
        string data = Application.dataPath, save = Path.Combine(data, "Save.gs"), chal = Path.Combine(data, "ChalProgressSTORY.gs"), before = File.ReadAllText(save), beforeChal = File.Exists(chal) ? File.ReadAllText(chal) : "", fake = Path.Combine(DayFolder, "3000-02-05.gs");
        page = 3; selected = rows.FindIndex(q => q.label == "Story calendar"); OpenMenu(true); OpenCalendar(); yield return new WaitForSecondsRealtime(0.3f); W("  CALENDARPAGE real day=" + realDay + " kept=" + string.Join(",", keptDays) + " days=" + monthDays.Sum()); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "calendar.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        foreach (var t in new[] { new[] { 0, 1 }, new[] { 1, 3 }, new[] { 3, 1 } })   // the first day, a plain day, and the first of a month
        {
            yield return VisitDay(t[0], t[1]); yield return new WaitForSecondsRealtime(2.5f); string first = SceneManager.GetActiveScene().name, day = DayOf(JsonUtility.ToJson(SaveData.Data)); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "visit_" + t[0] + "_" + t[1] + ".png")); float t0 = Time.unscaledTime; while (SceneManager.GetActiveScene().name == first && Time.unscaledTime - t0 < 9f) yield return null; yield return new WaitForSecondsRealtime(1f);
            W("  VISIT " + DateKey(t[0], t[1]) + ": " + first + " -> " + SceneManager.GetActiveScene().name + ", early=" + day + " now=" + DayOf(JsonUtility.ToJson(SaveData.Data)) + " practice=" + practice + " save untouched=" + (File.ReadAllText(save) == before));
        }
        // going back, with a made-up earlier day, then undoing it
        var p = JsonUtility.FromJson<GameProgress>(before); SetDate(p, 2, 5); var money = p.StoryItens.FirstOrDefault(q => q.name == "Money"); if (money != null) money.ammount = 123; File.WriteAllText(fake, JsonUtility.ToJson(p, true)); File.WriteAllText(fake.Replace(".gs", ".challenges.gs"), beforeChal + "\n"); string fakeWas = File.ReadAllText(fake);
        yield return GoBack(fake, true); var now = JsonUtility.FromJson<GameProgress>(File.ReadAllText(save)); W("  GOBACK day=" + RealDay + " money=" + now.StoryItens.First(q => q.name == "Money").ammount + " cups kept=" + (JsonUtility.ToJson(new GameProgress { Arcade = now.Arcade }) == JsonUtility.ToJson(new GameProgress { Arcade = JsonUtility.FromJson<GameProgress>(before).Arcade })) + " undo=" + UndoDay + " | " + toast);
        W("  GOBACK the kept day itself unchanged=" + (File.ReadAllText(fake) == fakeWas && File.ReadAllText(fake.Replace(".gs", ".challenges.gs")) == beforeChal + "\n")); yield return GoBack(UndoFile, false); string after = File.ReadAllText(save); W("  GOBACK undone: day=" + RealDay + " save exactly as before=" + (after == before) + " challenges=" + (File.ReadAllText(chal) == beforeChal) + " undo left=" + (UndoDay ?? "none"));
        // the same with the note that protects both files, and cut off exactly between them
        string camp0 = campNow, tmp = Path.Combine(BepInEx.Paths.CachePath, "caltest"); if (Directory.Exists(tmp)) Directory.Delete(tmp, true); testRoot = tmp; campNow = null; dayKept = null;
        yield return GoBack(fake, true); W("  GOBACK with the note: day=" + RealDay + ", note gone=" + !File.Exists(CampNote) + ", own copy of before=" + (CampNow != "" && File.ReadAllText(Path.Combine(CampGame(CampNow), "Save.gs")) == before)); yield return GoBack(UndoFile, false); W("  GOBACK with the note undone, as before=" + (File.ReadAllText(save) == before && File.ReadAllText(chal) == beforeChal) + ", note gone=" + !File.Exists(CampNote));
        try { StoreNow(); WriteSure(CampNote, CampNow + "\n" + CampNow); File.WriteAllText(save, File.ReadAllText(fake)); campNow = null; sayLater = null; FinishSwitch(); W("  GOBACK cut off between the two files, after the next start as before=" + (File.ReadAllText(save) == before && File.ReadAllText(chal) == beforeChal) + ", note gone=" + !File.Exists(CampNote) + ", locked=" + saveLock);
            WriteSure(CampNote, "damaged"); File.WriteAllText(save, File.ReadAllText(fake)); campNow = null; FinishSwitch(); W("  GOBACK damaged note: as before=" + (File.ReadAllText(save) == before) + ", what was there is a save point=" + PointsOf(CampNow).Any(q => File.ReadAllText(Path.Combine(q, "Save.gs")) == File.ReadAllText(fake)));
            string p2 = PointsOf(CampNow).First(); File.WriteAllText(Path.Combine(p2, "ChalProgress.gs"), "x"); string said = "nothing"; try { PointFiles(p2); } catch (Exception e) { said = e.Message; } W("  GOBACK damaged save point refused=" + said + ", save as before=" + (File.ReadAllText(save) == before)); foreach (string how in new[] { "gone", "without a save" }) { string p3 = Path.Combine(CampPoints(CampNow), "test missing"); if (how != "gone") Directory.CreateDirectory(p3); said = "nothing"; try { PointFiles(p3); } catch (Exception e) { said = e.Message; } W("  GOBACK save point " + how + " refused=" + said + ", save as before=" + (File.Exists(save) && File.ReadAllText(save) == before)); if (Directory.Exists(p3)) Directory.Delete(p3, true); } saveLock = true; said = "nothing"; try { StoreNow(); } catch (Exception e) { said = e.Message; } saveLock = false; W("  GOBACK locked: " + said); }
        finally { testRoot = null; campNow = camp0; sayLater = null; saveLock = false; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } after = File.ReadAllText(save);
        File.Delete(fake); File.Delete(fake.Replace(".gs", ".challenges.gs")); if (after != before) { File.WriteAllText(save, before); W("  GOBACK put the save back"); } if (File.ReadAllText(chal) != beforeChal) File.WriteAllText(chal, beforeChal); SaveData.Data = SaveData.LoadProgress();
    }
}
