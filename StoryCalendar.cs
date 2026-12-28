using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The story's calendar. Visit any day without saving, or go back to a kept day exactly as it was. Dates only: nothing here tells what happens on a day.
public partial class XFPerfFix
{
    static bool dayGrid; static int dayM, dayD; static string visiting;
    static readonly string[] monthNames = { "December", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October" };
    static readonly int[] monthDays = { 31, 31, 28, 31, 30, 31, 30, 31, 31, 30, 31 };
    static int YearOf(int m) { return m == 0 ? 2999 : 3000; }
    static int MonthNumber(int m) { return m == 0 ? 12 : m; }
    static string DateText(int m, int d) { return monthNames[m] + " " + d + ", " + YearOf(m); }
    static string DateKey(int m, int d) { return YearOf(m).ToString("0000") + "-" + MonthNumber(m).ToString("00") + "-" + d.ToString("00"); }
    static bool ReadKey(string key, out int m, out int d) { m = d = 0; var p = (key ?? "").Split('-'); int y, n; if (p.Length != 3 || !int.TryParse(p[0], out y) || !int.TryParse(p[1], out n) || !int.TryParse(p[2], out d)) return false; m = y == 2999 && n == 12 ? 0 : y == 3000 && n >= 1 && n <= 10 ? n : -1; return m >= 0 && d >= 1 && d <= monthDays[m]; }
    static string KeyText(string key) { int m, d; return ReadKey(key, out m, out d) ? DateText(m, d) : key; }
    static string RealDay { get { try { return DayOf(File.ReadAllText(Path.Combine(Application.dataPath, "Save.gs"))); } catch { return null; } } }
    static HashSet<string> keptDays = new HashSet<string>(); static string realDay;
    static string UndoFile { get { return Path.Combine(DayFolder, "undo.gs"); } }

    static void SetupCalendar()
    {
        var a = new Row { page = 3, section = "STORY", label = "Story calendar", help = "Visit any day just to look, or move your story back to a day you have played.", value = () => "", press = OpenCalendar, notice = "SAFE", noticeText = "Opening this changes nothing. Visiting a day is never saved." };
        var b = new Row { page = 3, section = "STORY", label = "Restore my story", help = "Puts your story back to where it was before you went to an earlier day.", value = () => { string u = UndoDay; return u == null ? "NOTHING TO UNDO" : sure == "undo" && Time.unscaledTime - sureAt < 4f ? "PRESS AGAIN" : KeyText(u); }, press = () => { if (UndoDay == null) return; if (sure != "undo" || Time.unscaledTime - sureAt > 4f) { sure = "undo"; sureAt = Time.unscaledTime; return; } sure = null; I.OpenMenu(false); I.StartCoroutine(I.GoBack(UndoFile, false)); }, notice = "CAREFUL", noticeText = "Puts your story back to where it was before you went to an earlier day." };
        int at = rows.FindIndex(q => q.section == "CURRENT GAME"); rows.Insert(at, b); rows.Insert(at, a);
    }
    static string undoSeen; static DateTime undoStamp;
    static string UndoDay { get { try { if (!File.Exists(UndoFile)) return null; var t = File.GetLastWriteTimeUtc(UndoFile); if (t != undoStamp) { undoStamp = t; undoSeen = DayOf(File.ReadAllText(UndoFile)); } return undoSeen; } catch { return null; } } }
    static void OpenCalendar()
    {
        keptDays = Directory.Exists(DayFolder) ? new HashSet<string>(Directory.GetFiles(DayFolder, "*-*-*.gs").Select(Path.GetFileNameWithoutExtension).Where(q => !q.Contains("."))) : new HashSet<string>();
        realDay = RealDay; FindReached(); EnsureDays(); int m, d; if (ReadKey(realDay, out m, out d)) { dayM = m; dayD = d; } else { dayM = 0; dayD = 1; } dayGrid = true; sure = null;
    }
    // How far the calendar goes. With spoilers hidden it ends where the story has come to: not even the number of days and months ahead is shown.
    static void LastDay(out int m, out int d) { if (!HideSpoilers.Value || reachedDay != null && !ReadKey(reachedDay, out m, out d)) { m = monthDays.Length - 1; d = monthDays[m]; } else if (reachedDay == null) { m = 0; d = 1; } else ReadKey(reachedDay, out m, out d); }
    static int DaysShown(int m) { int lm, ld; LastDay(out lm, out ld); return m < lm ? monthDays[m] : m == lm ? ld : 0; }
    static int MonthsShown { get { int lm, ld; LastDay(out lm, out ld); return lm + 1; } }
    static void KeepDayShown() { int lm, ld; LastDay(out lm, out ld); if (dayM > lm) { dayM = lm; dayD = ld; sure = null; } dayD = Mathf.Clamp(dayD, 1, DaysShown(dayM)); }
    static void MoveDay(int dx, int dy) { KeepDayShown(); int n = MonthsShown; if (dx != 0) { dayM = (dayM + dx + n) % n; dayD = Mathf.Min(dayD, DaysShown(dayM)); sure = null; } n = DaysShown(dayM); if (dy != 0) { dayD = (dayD - 1 + dy + n) % n + 1; sure = null; } }
    static bool Asked(string what) { if (sure == what && Time.unscaledTime - sureAt < 4f) { sure = null; return true; } sure = what; sureAt = Time.unscaledTime; Bubble(Tell.Ask, "ARE YOU SURE?", what == "visit" ? "Press again to leave this place and visit that day." : "Press again to move your story back to this day.", 4f); return false; }
    static void DayVisit() { if (realDay == null || travelling) return; if (DaySecret(DateKey(dayM, dayD))) { Bubble(Tell.No, "NOT REACHED YET", "You have not reached this day yet. Turn off Hide spoilers to visit it anyway.", 4f); return; } if (SkipBurn()) return; string now = SceneManager.GetActiveScene().name; if ((!now.StartsWith("MENU") || now.Contains("STORY")) && !Asked("visit")) return; int m = dayM, d = dayD; I.OpenMenu(false); I.StartCoroutine(I.VisitDay(m, d)); }
    static void DayBack() { string key = DateKey(dayM, dayD); if (realDay == null || travelling || !keptDays.Contains(key) || !Asked("back")) return; I.OpenMenu(false); I.StartCoroutine(I.GoBack(Path.Combine(DayFolder, key + ".gs"), true)); }

    static void SetDate(GameProgress p, int m, int d)
    {
        Func<string, ProgressIten> f = n => p.StoryFlags.FirstOrDefault(q => q.name == n); var day = f("Day"); var mon = f("Month"); var yr = f("Year"); if (day == null || mon == null || yr == null) return;
        day.ammount = d; mon.ammount = MonthNumber(m); mon.FlavorText = monthNames[m]; yr.ammount = YearOf(m); yr.FlavorText = YearOf(m).ToString(); if (StoryData.Instance != null) StoryData.Instance.Day = d;
    }
    // The game's calendar screen moves on one day and then starts that day, so begin on the day before.
    IEnumerator VisitDay(int m, int d)
    {
        if (!SavesHeld) { Toast("NOT POSSIBLE", "Visiting is off to protect your story. The game is newer than this mod."); yield break; }
        yield return TravelNow("MENU - MAIN MENU", null); yield return null; yield return null; if (!InMainMenu) yield break; practice = true; visiting = DateText(m, d); W("visiting " + DateKey(m, d));
        int pm = m, pd = d - 1; if (pd < 1) { pm = m - 1; pd = pm < 0 ? 1 : monthDays[pm]; }
        SetDate(SaveData.Data, Mathf.Max(0, pm), pd); CallendarScreen.DontChangeDay = pm < 0; Toast("NOT SAVED", "Visiting " + visiting + ": nothing here is saved."); toastUntil = Time.unscaledTime + 9f; SceneController.LoadStageLoading("MENU - STORY DAY CHANGE");
    }
    // An earlier day with such a file means that this one is only missing it: then what is there stays.
    static bool EarlierChallenges(string file) { try { return Directory.GetFiles(Path.GetDirectoryName(file), "*.challenges.gs").Any(q => char.IsDigit(Path.GetFileName(q)[0]) && string.CompareOrdinal(Path.GetFileName(q), Path.GetFileName(file)) < 0); } catch { return true; } }
    static string StoryText(GameProgress g) { return g == null ? "" : JsonUtility.ToJson(new GameProgress { StoryFlags = g.StoryFlags, StoryItens = g.StoryItens, CarVariations = g.CarVariations, Arcade = new List<ProgressIten>() }); }
    static void DropFile(string f) { foreach (var x in new[] { f, f + ".spare", f + ".new" }) if (File.Exists(x)) File.Delete(x); }   // a forgotten ".new" would come back at the next start
    // Only the story parts of the save are put back. Cars, cups and tracks unlocked outside the story stay.
    IEnumerator GoBack(string file, bool keepUndo)
    {
        yield return TravelNow("MENU - MAIN MENU", null); yield return null; yield return null; if (!InMainMenu) { Toast("NOT POSSIBLE", "Go to the main menu first."); yield break; } if (saveLock) { Toast("NOT POSSIBLE", "Saving is paused to protect a damaged save. Restart the game first."); yield break; } string data = Application.dataPath, save = Path.Combine(data, "Save.gs"), chal = Path.Combine(data, "ChalProgressSTORY.gs"), text = null, saveWas = null, chalWas = null, keptWas = dayKept; bool chalNone = false;
        try
        {
            text = File.ReadAllText(file); var old = JsonUtility.FromJson<GameProgress>(text); if (DayOf(text) == null || old.StoryItens == null || old.CarVariations == null) throw new Exception("the kept copy is not complete");
            string oldChal = file.Substring(0, file.Length - 3) + ".challenges.gs", chalText = File.Exists(oldChal) ? File.ReadAllText(oldChal) : null, undoChal = UndoFile.Substring(0, UndoFile.Length - 3) + ".challenges.gs"; chalNone = !File.Exists(chal); chalWas = chalNone ? null : File.ReadAllText(chal); saveWas = File.ReadAllText(save); if (chalText != null && !Looks(chalText)) throw new Exception("the kept challenge scores are damaged");
            if (!testRun && (CampNow != "" || File.Exists(UndoFile))) MakePoint(keepUndo ? "before going back to an earlier day" : "before undoing the way back");   // the undo only holds one state, so what would be lost goes to the save points
            if (keepUndo) { Directory.CreateDirectory(DayFolder); File.Copy(save, UndoFile, true); File.SetLastWriteTimeUtc(UndoFile, DateTime.UtcNow); if (chalWas != null) File.Copy(chal, undoChal, true); else if (File.Exists(undoChal)) File.Delete(undoChal); if (File.ReadAllText(UndoFile) != saveWas) throw new Exception("no complete copy for undoing it could be made"); }
            dayKept = DayOf(text);   // this day is already kept: saving now must not write over that copy
            SaveData.Data = SaveData.LoadProgress(); SaveData.Data.StoryFlags = old.StoryFlags; SaveData.Data.StoryItens = old.StoryItens; SaveData.Data.CarVariations = old.CarVariations; SaveData.SaveProgress(SaveData.Data); string want = StoryText(SaveData.Data);   /* before the story starts and changes it in memory */ if (chalText != null && Looks(chalText)) SafeWrite(chal, chalText); else if (chalText == null && File.Exists(chal) && !EarlierChallenges(file)) { DropFile(chal); }   // that day there was no such progress yet
            ProvingGrounds.Progress = ProvingGrounds.LoadChallenges(); if (StoryData.Instance != null) StoryData.InitiateStoryData();
            // Only what can be read back from the disk counts as done. Before that no copy is deleted.
            var now = JsonUtility.FromJson<GameProgress>(File.ReadAllText(save)); if (now == null || StoryText(now) != want || chalText != null && Looks(chalText) && File.ReadAllText(chal) != chalText) throw new Exception("the save could not be written");
            if (!keepUndo) { File.Delete(UndoFile); if (File.Exists(undoChal)) File.Delete(undoChal); }
            W("went back to " + DayOf(text) + ", save now says " + RealDay); Toast("SAVED", "Your story is at " + KeyText(DayOf(text)) + ". Open the story to continue."); toastUntil = Time.unscaledTime + 9f;
        }
        catch (Exception e)
        {
            Logger.LogError("Going back: " + e); dayKept = keptWas; try { if (saveWas != null && (!File.Exists(save) || File.ReadAllText(save) != saveWas)) SafeWrite(save, saveWas); if (chalWas != null && (!File.Exists(chal) || File.ReadAllText(chal) != chalWas)) SafeWrite(chal, chalWas); if (chalNone && saveWas != null) DropFile(chal);   /* only if there really was none before */ SaveData.Data = SaveData.LoadProgress(); ProvingGrounds.Progress = ProvingGrounds.LoadChallenges(); } catch (Exception again) { Logger.LogError("Putting the story back: " + again.Message); }
            Toast("CAREFUL", "Could not go back: " + e.Message + ". Your story was not changed.");
        }
    }

    void DrawCalendar(float u, Color accent, Color dim)
    {
        KeepDayShown(); int months = MonthsShown; float w = Mathf.Min(Screen.width - 48 * u, 1700 * u), left = (Screen.width - w) / 2f, line = 23 * u, col = Mathf.Min((w - 32 * u) / months, 240 * u), h = 292 * u + 31 * line, top = Mathf.Max(8 * u, Mathf.Min((Screen.height - h) / 2f, Screen.height - h - (InMainMenu ? 66 : 0) * u));
        Fill(new Rect(left, top, w, h), Back(0.96f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 30 * u), "STORY CALENDAR", Color.white, TextAnchor.MiddleLeft, 21 * u, true); { float lx = left + w - 24 * u; foreach (int kind in KindsShown()) { float tw = TextWidth(dayKinds[kind], 14 * u, false); lx -= tw; if (lx < left + 260 * u) break; Draw(new Rect(lx, top + 14 * u, tw + 8 * u, 26 * u), dayKinds[kind], dim, TextAnchor.MiddleLeft, 14 * u); lx -= 24 * u; DrawDayPic(new Rect(lx, top + 18 * u, 18 * u, 18 * u), kind, 1f); lx -= 22 * u; } }
        for (int m = 0; m < months; m++)
        {
            float cx = left + 16 * u + m * col; Draw(new Rect(cx + 6 * u, top + 48 * u, col, 26 * u), monthNames[m].ToUpper(), m == dayM ? Color.white : accent, TextAnchor.MiddleLeft, 14 * u, true);
            for (int d = 1, last = DaysShown(m); d <= last; d++)
            {
                string key = DateKey(m, d); bool me = m == dayM && d == dayD, kept = keptDays.Contains(key), here = key == realDay; var r = new Rect(cx, top + 76 * u + (d - 1) * line, col - 6 * u, line - 3 * u); if (me) tellBy = r;
                Fill(r, me ? Chosen(0.42f) : here ? new Color(0.26f, 0.46f, 0.82f, 0.7f) : kept ? new Color(0.2f, 0.62f, 0.36f, 0.55f) : new Color(1, 1, 1, 0.05f));
                Draw(new Rect(r.x + 8 * u, r.y, r.width - 10 * u, r.height), d + (here ? "   TODAY" : ""), me || here || kept ? Color.white : new Color(0.88f, 0.9f, 0.94f), TextAnchor.MiddleLeft, (FaceIsNarrow ? 15.5f : 13) * u, me); DayInfo di; if (dayInfos != null && !DaySecret(key) && dayInfos.TryGetValue(key, out di)) DrawDayPic(new Rect(r.xMax - 25 * u, r.y + 0.5f * u, r.height - 1 * u, r.height - 1 * u), di.kind, di.kind == 4 ? 0.45f : 0.95f); int hm = m, hd = d; Hot(r, null, () => { if (dayM != hm || dayD != hd) { dayM = hm; dayD = hd; sure = null; } });
            }
        }
        float fy = top + h - 206 * u, fx = left + 24 * u, fw = w - 48 * u; bool can = keptDays.Contains(DateKey(dayM, dayD)), ask = Time.unscaledTime - sureAt < 4f; Fill(new Rect(fx, fy, fw, 1 * u), new Color(1, 1, 1, 0.25f));
        Keys(new Rect(fx, fy + 6 * u, fw, 26 * u), realDay == null ? "Start the story first. Then you can choose a day here." : ask && sure == "visit" ? "Press A / Enter again to leave this place and visit " + DateText(dayM, dayD) + "." : ask && sure == "back" ? "Press Y / R again to go back to " + DateText(dayM, dayD) + "." : DateText(dayM, dayD), ask && sure != null ? accent : Color.white, TextAnchor.MiddleLeft, 18 * u, true);
        {   // what the day is about, in the game's own words, as far as the story has come
            DayInfo di; bool secret = DaySecret(DateKey(dayM, dayD)); var line1 = new Rect(fx, fy + 34 * u, fw, 24 * u); var line2 = new Rect(fx, fy + 58 * u, fw, 42 * u); if (secret) Keys(line1, "Not reached yet, so it stays a surprise.    R2 / F: show all days", dim, TextAnchor.MiddleLeft, 16 * u); else if (dayInfos == null) Draw(line1, "Reading the story's notes...", dim, TextAnchor.MiddleLeft, 16 * u); else if (dayInfos.TryGetValue(DateKey(dayM, dayD), out di)) { DrawDayPic(new Rect(fx, fy + 36 * u, 20 * u, 20 * u), di.kind, 1f); Draw(new Rect(fx + 28 * u, line1.y, fw, 24 * u), (di.week == "" ? "" : di.week.ToUpper() + "   ") + dayKinds[di.kind] + (di.title == "" ? "" : ":  " + di.title), dayColours[di.kind], TextAnchor.MiddleLeft, 16 * u, true); Draw(line2, DayNote(dayM, dayD, di), Color.white, TextAnchor.UpperLeft, 16 * u); }
            fy += 66 * u;
        }
        if (realDay != null)
        {
            DrawNotice(fx, fy + 36 * u, fw, "NOT SAVED", "A / Enter: visit this day. Nothing is saved. Some scenes may behave strangely, because you did not get there by playing.", u);
            Hot(new Rect(fx, fy + 36 * u, fw, 26 * u), null, DayVisit); if (can) Hot(new Rect(fx, fy + 64 * u, fw, 26 * u), null, DayBack);
            if (can) DrawNotice(fx, fy + 64 * u, fw, "CAREFUL", "Y / R: move your story back to this day and continue from there. You can undo this on the GO TO page.", u); else Draw(new Rect(fx, fy + 64 * u, fw, 23 * u), "You can only go back to green days. The mod has a copy of those.", dim, TextAnchor.MiddleLeft, 15 * u);
        }
        Keys(new Rect(fx, fy + 104 * u, fw, 24 * u), "B / Esc: back    R2 / F: " + (HideSpoilers.Value ? "show all days" : "hide spoilers"), dim, TextAnchor.MiddleLeft, 14 * u);
    }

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
        File.Delete(fake); File.Delete(fake.Replace(".gs", ".challenges.gs")); if (after != before) { File.WriteAllText(save, before); W("  GOBACK put the save back"); } if (File.ReadAllText(chal) != beforeChal) File.WriteAllText(chal, beforeChal); SaveData.Data = SaveData.LoadProgress();
    }
}
