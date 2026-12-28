using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Keeps a copy of the save from the start of every story day, so a player can later go back to a day exactly as it was.
public partial class XFPerfFix
{
    static string dayKept; static string DayFolder { get { return CampNow == "" || CampNow == "campaign-1" ? Path.Combine(BepInEx.Paths.BepInExRootPath, "StoryDays") : Path.Combine(CampDir(CampNow), "days"); } }   // each campaign has its own days; the first one keeps the old place
    static string DayOf(string save)
    {
        var p = JsonUtility.FromJson<GameProgress>(save); if (p == null || p.StoryFlags == null) return null; Func<string, int> n = k => { var i = p.StoryFlags.FirstOrDefault(q => q.name == k); return i == null ? -1 : Mathf.RoundToInt(i.ammount); };
        return n("Story_Started") <= 0 || n("Day") < 0 ? null : n("Year").ToString("0000") + "-" + n("Month").ToString("00") + "-" + n("Day").ToString("00");
    }
    // Whatever happened in practice is only in memory. Reading the real save again throws it away.
    static void LeavePractice()
    {
        bool was = practice; practice = practiceSolo = false; visiting = null; if (!was) return;
        try { if (StoryData.Instance != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("MENU")) StoryData.Instance.StoryMode = false; ProvingGrounds.Progress = ProvingGrounds.LoadChallenges(); /* the proving grounds had switched the story on, and their scores were still in memory */ SaveData.Data = SaveData.LoadProgress(); LapRecords.LoadRecords(); LoadingScreen.SaveOnLoadingScreen = true; I.W("practice over: real save loaded again, day " + DayOf(JsonUtility.ToJson(SaveData.Data))); } catch (Exception e) { I.Logger.LogError("Leaving practice: " + e.Message); practice = true; Toast("CAREFUL", "Your story could not be loaded again. Nothing is saved until you restart the game."); }
    }
    static void KeepDay(string path, string text)
    {
        if (Path.GetFileName(path) != "Save.gs" || CampNow == "" && campLost) return;   // not known whose day this would be
        try
        {
            string day = DayOf(text); if (day == null || day == dayKept) return; string to = Path.Combine(DayFolder, day + ".gs"); if (dayKept == null && File.Exists(to)) { dayKept = day; return; }   // the start of the day is already kept
            Directory.CreateDirectory(DayFolder); File.WriteAllText(to + ".tmp", text); if (File.ReadAllText(to + ".tmp") != text) throw new IOException("not written completely"); if (File.Exists(to)) File.Delete(to); File.Move(to + ".tmp", to); dayKept = day; string story = Path.Combine(Path.GetDirectoryName(path), "ChalProgressSTORY.gs"); string beside = Path.Combine(DayFolder, day + ".challenges.gs"); if (File.Exists(story)) File.Copy(story, beside, true); else if (File.Exists(beside)) File.Delete(beside); I.W("story day kept: " + day);
        }
        catch (Exception e) { I.Logger.LogError("Story day: " + e.Message); }   // must never get in the way of saving
    }
    IEnumerator DayTest()
    {
        string f = Path.Combine(Application.dataPath, "Save.gs"), t = File.ReadAllText(f); W("  DAY in the save: " + DayOf(t)); dayKept = null; KeepDay(f, t); yield return null;
        var kept = Directory.Exists(DayFolder) ? Directory.GetFiles(DayFolder).Select(Path.GetFileName).ToArray() : new string[0]; W("  DAY kept: " + string.Join(", ", kept) + " same as the save=" + (File.Exists(Path.Combine(DayFolder, DayOf(t) + ".gs")) && File.ReadAllText(Path.Combine(DayFolder, DayOf(t) + ".gs")) == t));
    }
}
