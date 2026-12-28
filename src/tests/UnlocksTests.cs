using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

// Tests for Unlocks.cs. Not part of the download.
public partial class XFPerfFix
{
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
