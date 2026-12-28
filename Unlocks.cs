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
        rows.Add(new Row { page = 1, section = "UNLOCK", label = "Unlock all for now", help = "Opens every car, cup and track until you close the game. Your save does not change. What you win is still saved as usual.", value = () => tempAll ? "ON" : "OFF", change = d => TempAll(d > 0), press = () => TempAll(!tempAll), reset = () => TempAll(false) });
        rows.Add(new Row { page = 1, section = "UNLOCK", label = "Unlock all in this save", help = "Opens every car, cup and track in this campaign for good. The story stays as it is. A save point is made first, so you can go back.", value = () => { int n = LockedNow; return n < 0 ? "" : n == 0 ? "ALL OPEN" : InMainMenu ? n + " LOCKED" : "MAIN MENU ONLY"; }, press = UnlockForGood });
    }
    static void TempAll(bool on) { if (on == tempAll) return; if (on && HideSpoilers != null && HideSpoilers.Value && !Twice("tempall", "SHOW EVERYTHING?", "This can spoil cars and tracks you have not reached yet. Press again.")) return; tempAll = on; shownOpen.Clear(); planetTracks.Clear(); LoadPlanets(true); I.W("everything open for now: " + on); if (on) Bubble(Tell.Done, "ALL OPEN", "Until you close the game. Your save stays as it is.", 4f); }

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
        if (LockedNow == 0) { Bubble(Tell.Done, "ALL OPEN", "Everything is already open in this campaign.", 3f); return; }
        if (!RealGame() || !OnlyMenu()) return; if (SaveData.Data == null || LockedNow < 0 || saveLock || !SavingNow || !ArcadeNow) { Bubble(Tell.No, "NOT NOW", "The game cannot save at the moment.", 4f); return; }
        if (!Twice("unlockall", "UNLOCK FOR GOOD?", "Every car, cup and track in this campaign. This also shows spoilers. Press again.")) return;
        DoCamp("unlock", () =>
        {
            string file = Path.Combine(LiveFolder, "Save.gs"); if (!File.Exists(file)) { Bubble(Tell.No, "NO SAVE YET", "The game has not saved anything so far.", 4f); return; }
            StoreUnlocked(null); MakePoint("before everything was unlocked");   // no point, no unlock
            var opened = SaveData.Data.Arcade.Where(q => OnlyLock(q) && IsLock(q) && !q.unlocked).ToList(); foreach (var q in opened) q.unlocked = true;
            try { StoreUnlocked(opened); } catch { foreach (var q in opened) q.unlocked = false; throw; }
            seenTracks = null; planetTracks.Clear(); LoadPlanets(true); I.W("unlocked for good: " + opened.Count); Bubble(Tell.Done, "ALL OPEN", "Saved in this campaign. To undo it, go back to the save point from just now.", 7f);
        });
    }
    // Saves, and looks into the file whether it really is there.
    static void StoreUnlocked(List<ProgressIten> opened)
    {
        SaveData.SaveProgress(SaveData.Data); var now = JsonUtility.FromJson<GameProgress>(File.ReadAllText(Path.Combine(LiveFolder, "Save.gs")));
        if (now == null || now.Arcade == null || now.Arcade.Count != SaveData.Data.Arcade.Count || now.StoryFlags.Count != SaveData.Data.StoryFlags.Count || opened != null && opened.Any(q => !now.Arcade.Any(z => z.name == q.name && z.unlocked))) throw new IOException("The game could not save.");
    }

    // Every cup, car and track in the game's own three menus: how many still wear a lock?
    IEnumerator MenuLocks(bool on)
    {
        string say = "  UNLOCK the game's menus, unlock " + (on ? "ON" : "off") + ": ";
        yield return TravelNow("MENU - CUP SELECT", SingleRaceMenu.Type.Tournament); CupSelectMenu cups = null; yield return NetWait(15, () => (cups = FindFirstObjectByType<CupSelectMenu>()) != null && cups.Lock != null); yield return new WaitForSecondsRealtime(1.5f); if (cups == null) { W(say + "no cup menu"); yield break; }
        int shut = 0, seen = 0; for (int k = 0; k < 12 && seen < 8; k++) { testMove = 1; yield return new WaitForSecondsRealtime(0.25f); if (cups.ItenX < 1 || cups.ItenX > 8) continue; seen++; if (cups.Lock.activeSelf) shut++; } if (on) { ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "style_unlock_cups.png")); yield return new WaitForSecondsRealtime(0.4f); } string line = "cups locked " + shut + " of " + seen;
        yield return TravelNow("MENU - CAR SELECT", null); CarSelectMenu cars = null; yield return NetWait(15, () => (cars = FindFirstObjectByType<CarSelectMenu>()) != null && cars.LockedObj != null); yield return new WaitForSecondsRealtime(1.5f); if (cars != null) { var at = AccessTools.Field(typeof(CarSelectMenu), "ItenX"); shut = 0; var met = new HashSet<int>(); for (int k = 0; k < 18 && met.Count < carLocks.Length; k++) { testMove = 1; yield return new WaitForSecondsRealtime(0.25f); if (met.Add((int)at.GetValue(cars)) && cars.LockedObj.activeSelf) shut++; } line += ", cars locked " + shut + " of " + met.Count; if (on) { ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "style_unlock_cars.png")); yield return new WaitForSecondsRealtime(0.4f); } } else line += ", no car menu";
        yield return TravelNow("MENU - SINGLE RACE", SingleRaceMenu.Type.TimeTrial); SingleRaceMenu race = null; yield return NetWait(15, () => (race = FindFirstObjectByType<SingleRaceMenu>()) != null); yield return new WaitForSecondsRealtime(1.5f); if (race != null) { int all = 0; shut = 0; foreach (var f in typeof(SingleRaceMenu).GetFields().Where(q => q.Name.EndsWith("Stages") && q.FieldType.IsArray)) foreach (var o in (Array)f.GetValue(race)) { var l = AccessTools.Field(o.GetType(), "Objects").GetValue(o) as IList; if (l == null || l.Count == 0) continue; all++; if (((GameObject)l[0]).activeSelf) shut++; } line += ", tracks locked " + shut + " of " + all; } else line += ", no track menu";
        W(say + line); yield return TravelNow("MENU - MAIN MENU", null); yield return NetWait(10, () => InMainMenu); yield return new WaitForSecondsRealtime(0.6f);
    }

    IEnumerator UnlockTest()
    {
        while (!InMainMenu) yield return null; string file = Path.Combine(LiveFolder, "Save.gs"), was = File.ReadAllText(file); var d = SaveData.Data; int locked = LockedNow; Func<string> mem = () => JsonUtility.ToJson(SaveData.Data); bool spoil = HideSpoilers.Value; Config.SaveOnConfigSet = false; HideSpoilers.Value = false;
        W("  UNLOCK entries " + d.Arcade.Count + ", locked " + locked + ", kept out: " + string.Join(",", d.Arcade.Where(q => !OnlyLock(q)).Select(q => q.name)) + "; cars open " + Enumerable.Range(0, carLocks.Length).Count(CarOpen) + ", tracks " + NetTracks.Count);
        TempAll(true); var cup = d.Arcade.First(q => q.name == "Outer Cup"); bool cupWas = cup.unlocked; W("  UNLOCK for now: outside the menus the real entry=" + ReferenceEquals(d.FindIten(d.Arcade, "Outer Cup"), cup)); AskOpen(); var seen = d.FindIten(d.Arcade, "Outer Cup"); var chal = d.FindIten(d.Arcade, "PG_Chal1"); AskedOpen(); W("  UNLOCK for now: the menus see it open=" + seen.unlocked + ", the save's own entry unchanged=" + (cup.unlocked == cupWas) + ", the trials stay as they are=" + ReferenceEquals(chal, d.Arcade.First(q => q.name == "PG_Chal1")) + ", cars open " + Enumerable.Range(0, carLocks.Length).Count(CarOpen) + ", tracks " + NetTracks.Count);
        OpenMenu(true); page = 1; selected = rows.FindIndex(q => q.label == "Unlock all for now"); PageChanged(); ShowSelected(); yield return new WaitForSecondsRealtime(0.5f); yield return StyleShot("unlock_page"); OpenMenu(false);
        foreach (bool on in new[] { false, true }) { tempAll = on; yield return MenuLocks(on); }
        W("  UNLOCK nothing of it in memory=" + (SaveData.Data.Arcade.Count(q => q.unlocked) == d.Arcade.Count(q => q.unlocked) && LockedNow == locked)); SaveData.SaveProgress(SaveData.Data); W("  UNLOCK saved meanwhile, the file has as many locks as before=" + (JsonUtility.FromJson<GameProgress>(File.ReadAllText(file)).Arcade.Count(q => IsLock(q) && !q.unlocked) == JsonUtility.FromJson<GameProgress>(was).Arcade.Count(q => IsLock(q) && !q.unlocked))); TempAll(false); W("  UNLOCK off again: cars open " + Enumerable.Range(0, carLocks.Length).Count(CarOpen));
        // for good
        string m1 = mem();
        string story = JsonUtility.ToJson(new GameProgress { StoryFlags = SaveData.Data.StoryFlags, StoryItens = SaveData.Data.StoryItens, CarVariations = SaveData.Data.CarVariations }); int points = PointsOf(CampNow).Count; UnlockForGood(); W("  UNLOCK for good: the first press only asks=" + (LockedNow == locked && PointsOf(CampNow).Count == points)); UnlockForGood(); var now = JsonUtility.FromJson<GameProgress>(File.ReadAllText(file)); var made = PointsOf(CampNow);
        W("  UNLOCK for good: locked now " + LockedNow + ", in the file " + now.Arcade.Count(q => IsLock(q) && !q.unlocked && OnlyLock(q)) + ", the trials untouched=" + (now.Arcade.Where(q => !OnlyLock(q)).All(q => q.unlocked == JsonUtility.FromJson<GameProgress>(was).Arcade.First(z => z.name == q.name).unlocked)) + ", story the same=" + (JsonUtility.ToJson(new GameProgress { StoryFlags = now.StoryFlags, StoryItens = now.StoryItens, CarVariations = now.CarVariations }) == story) + ", save points " + points + " > " + made.Count); UnlockForGood(); W("  UNLOCK pressed again: no further point=" + (PointsOf(CampNow).Count == made.Count));
        LoadAgain(); yield return NetWait(10, () => InMainMenu && SaveData.Data != null); yield return new WaitForSecondsRealtime(1f); W("  UNLOCK read again by the game: locked " + LockedNow + ", cars open " + Enumerable.Range(0, carLocks.Length).Count(CarOpen) + ", tracks " + NetTracks.Count);
        PointFiles(made[0]); LoadAgain(); yield return NetWait(10, () => InMainMenu && SaveData.Data != null); yield return new WaitForSecondsRealtime(1f); W("  UNLOCK back to the save point: locked " + LockedNow + " as before=" + (LockedNow == locked) + ", all else the same=" + (mem() == m1)); HideSpoilers.Value = spoil; Config.SaveOnConfigSet = true;
    }
}
