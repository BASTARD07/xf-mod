using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

// Everything open. For now: only the menus are shown it, and nothing of it ever gets into the save. For good: in the campaign that is being played, after a save point.
public partial class XFPerfFix
{
    static bool tempAll; static int askFrame = -1; static readonly Dictionary<ProgressIten, ProgressIten> shownOpen = new Dictionary<ProgressIten, ProgressIten>();
    // Two entries are more than a lock: reaching them in the proving grounds also hands out something in the story. They stay to be reached.
    static bool OnlyLock(ProgressIten q) { return q != null && q.name != null && !q.name.StartsWith("PG_Chal"); }
    static bool ArcadeNow { get { return StoryData.Instance == null || !StoryData.Instance.StoryMode; } }
    static int LockedNow { get { var d = SaveData.Data; if (d == null || d.Arcade == null) return -1; int n = 0; for (int i = 0; i < d.Arcade.Count; i++) if (OnlyLock(d.Arcade[i]) && !d.Arcade[i].unlocked && IsLock(d.Arcade[i])) n++; return n; } }
    // The same list also keeps medals and the points of the gallery. Only what has words for how to open it is a lock.
    static bool IsLock(ProgressIten q) { return !string.IsNullOrEmpty(q.UnlockCriteriaText) || !string.IsNullOrEmpty(q.UnlockMessage); }

    static void SetupUnlocks(Harmony h)
    {
        foreach (var t in new[] { typeof(CarSelectMenu), typeof(CupSelectMenu), typeof(SingleRaceMenu) }) foreach (var m in new[] { "Start", "Update" }) I.Patch(h, t, m, nameof(AskOpen), nameof(AskedOpen));
        I.Patch(h, typeof(GameProgress), "FindIten", null, nameof(ShowOpen));
        rows.Add(new Row { page = 1, section = "UNLOCK", label = "Unlock all for now", help = "Unlocks every car, cup and track until you close the game. Your save isn't changed. Anything you win is still saved as usual.", value = () => tempAll ? "ON" : "OFF", change = d => TempAll(d > 0), press = () => TempAll(!tempAll), reset = () => TempAll(false) });
        rows.Add(new Row { page = 1, section = "UNLOCK", label = "Unlock all in this save", help = "Permanently unlocks every car, cup and track in this campaign. Your story isn't changed. A save point is created first, so you can undo it.", value = () => { int n = LockedNow; return n < 0 ? "" : n == 0 ? "ALL OPEN" : InMainMenu ? n + " LOCKED" : "MAIN MENU ONLY"; }, press = UnlockForGood });
    }
    static void TempAll(bool on) { if (on == tempAll) return; if (on && HideSpoilers != null && HideSpoilers.Value && !Twice("tempall", "SHOW EVERYTHING?", "This can spoil cars and tracks you haven't reached yet. Press again.")) return; tempAll = on; shownOpen.Clear(); planetTracks.Clear(); LoadPlanets(true); I.W("everything open for now: " + on); if (on) Bubble(Tell.Done, "ALL OPEN", "Until you close the game. Your save isn't changed.", 4f); }

    // While one of the three menus looks something up, and in that moment only, it gets a copy that says "open". Everything else, such as the results of a cup, keeps getting the real entry: what is won there has to reach the save.
    static void AskOpen() { askFrame = tempAll && ArcadeNow ? Time.frameCount : -1; }
    static void AskedOpen() { askFrame = -1; }
    static void ShowOpen(List<ProgressIten> p, ref ProgressIten __result)
    {
        if (askFrame < 0 || __result == null || __result.unlocked || askFrame != Time.frameCount || SaveData.Data == null || !ReferenceEquals(p, SaveData.Data.Arcade) || !OnlyLock(__result) || !IsLock(__result)) return;
        ProgressIten c; if (!shownOpen.TryGetValue(__result, out c)) shownOpen[__result] = c = JsonUtility.FromJson<ProgressIten>(JsonUtility.ToJson(__result)); c.ammount = __result.ammount; c.unlocked = true; __result = c;
    }

    // For good. In the main menu only, where the game has the right progress in memory and saves it.
    static void UnlockForGood()
    {
        if (LockedNow == 0) { Bubble(Tell.Done, "ALL OPEN", "Everything is already unlocked in this campaign.", 3f); return; }
        if (!RealGame() || !OnlyMenu()) return; if (SaveData.Data == null || LockedNow < 0 || saveLock || !SavingNow || !ArcadeNow) { Bubble(Tell.No, "NOT NOW", "The game can't save at the moment.", 4f); return; }
        if (!Twice("unlockall", "UNLOCK FOR GOOD?", "This unlocks every car, cup and track in this campaign and can contain spoilers. Press again.")) return;
        DoCamp("unlock", () =>
        {
            string file = Path.Combine(LiveFolder, "Save.gs"); if (!File.Exists(file)) { Bubble(Tell.No, "NO SAVE YET", "The game hasn't saved anything yet.", 4f); return; }
            StoreUnlocked(null); MakePoint("before everything was unlocked");   // no point, no unlock
            var opened = SaveData.Data.Arcade.Where(q => OnlyLock(q) && IsLock(q) && !q.unlocked).ToList(); foreach (var q in opened) q.unlocked = true;
            try { StoreUnlocked(opened); } catch { foreach (var q in opened) q.unlocked = false; throw; }
            seenTracks = null; planetTracks.Clear(); LoadPlanets(true); I.W("unlocked for good: " + opened.Count); Bubble(Tell.Done, "ALL OPEN", "Saved in this campaign. To undo it, load the save point that was just created.", 7f);
        });
    }
    // Saves, and looks into the file whether it really is there.
    static void StoreUnlocked(List<ProgressIten> opened)
    {
        int before = savesDone; SaveData.SaveProgress(SaveData.Data); if (SafeSaves.Value && savesDone == before) throw new IOException("The game could not save."); var now = JsonUtility.FromJson<GameProgress>(File.ReadAllText(Path.Combine(LiveFolder, "Save.gs")));
        if (now == null || now.Arcade == null || now.Arcade.Count != SaveData.Data.Arcade.Count || now.StoryFlags.Count != SaveData.Data.StoryFlags.Count || opened != null && opened.Any(q => !now.Arcade.Any(z => z.name == q.name && z.unlocked))) throw new IOException("The game could not save.");
    }
}
