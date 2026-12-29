using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Campaigns.cs. Not part of the download.
public partial class XFPerfFix
{
    // Everything with copies in a folder of its own: the player's files are only read. Then, if asked for, one real round trip in the running game.
    IEnumerator CampaignTest(bool real)
    {
        string tmp = Path.Combine(BepInEx.Paths.CachePath, "camptest"), live = Path.Combine(tmp, "live"), now0 = campNow, line = ""; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(live); foreach (var f in campFiles) if (File.Exists(Path.Combine(Application.dataPath, f))) File.Copy(Path.Combine(Application.dataPath, f), Path.Combine(live, f)); File.WriteAllText(Path.Combine(live, "Save.gs.spare"), "{old}"); testLive = live; testRoot = Path.Combine(tmp, "camps"); campNow = null; Func<string, string, bool> same = (a, b) => campFiles.All(f => File.Exists(Path.Combine(a, f)) == File.Exists(Path.Combine(b, f)) && (!File.Exists(Path.Combine(a, f)) || SameFile(Path.Combine(a, f), Path.Combine(b, f)))); Action<string, bool> say = (t, ok) => line += (line == "" ? "" : ", ") + t + "=" + ok;
        string orig = Path.Combine(tmp, "orig"); CopySet(live, orig); try
        {
            FirstCampaign(); string first = CampNow; say("first campaign stored", same(live, CampGame(first)) && same(live, orig)); var g0 = JsonUtility.FromJson<GameProgress>(File.ReadAllText(Path.Combine(orig, "Save.gs"))); string plus = MakeCampaign(true), zero = MakeCampaign(false); say("making new ones changes nothing", same(live, orig) && CampNow == first);
            SwitchFiles(plus); var g1 = JsonUtility.FromJson<GameProgress>(File.ReadAllText(Path.Combine(live, "Save.gs"))); say("plus keeps unlocks", g1.Arcade.Count == g0.Arcade.Count && g1.Arcade.Where(q => !q.name.StartsWith("PG_Chal")).Count(q => q.unlocked) == g0.Arcade.Where(q => !q.name.StartsWith("PG_Chal")).Count(q => q.unlocked)); say("plus has a new story", g1.StoryFlags.Count == 0 && g1.StoryItens.Count == 0 && !File.Exists(Path.Combine(live, "ChalProgressSTORY.gs"))); say("old spare gone", !File.Exists(Path.Combine(live, "Save.gs.spare"))); say("first one safe", same(CampGame(first), orig)); SwitchFiles(zero); say("zero is empty", campFiles.All(f => !File.Exists(Path.Combine(live, f)))); SwitchFiles(first); say("back exactly", same(live, orig) && CampNow == first); W("  CAMP " + line); line = "";
            // cut off in the middle: one file is already the new one, two are still the old ones
            SwitchFiles(first); WriteSure(CampNote, first + "\n" + plus); File.Copy(Path.Combine(CampGame(plus), "Save.gs"), Path.Combine(live, "Save.gs"), true); campNow = null; FinishSwitch(); say("power cut finished", same(live, CampGame(plus)) && CampNow == plus && !File.Exists(CampNote) && same(CampGame(first), orig)); SwitchFiles(first); say("and back", same(live, orig));
            File.WriteAllText(Path.Combine(CampGame(plus), "Save.gs"), "{\"broken"); bool refused = false; try { SwitchFiles(plus); } catch { refused = true; } say("damaged one refused", refused && same(live, orig) && CampNow == first);
            string z2 = Path.Combine(CampGame(zero), "Save.gs"); File.Copy(Path.Combine(orig, "Save.gs"), z2); Directory.CreateDirectory(Path.Combine(live, "ChalProgress.gs.spare")); bool threw = false; try { using (File.Open(Path.Combine(live, "Save.gs"), FileMode.Open, FileAccess.Read, FileShare.Read)) SwitchFiles(zero); } catch { threw = true; } if (Directory.Exists(Path.Combine(live, "ChalProgress.gs.spare"))) Directory.Delete(Path.Combine(live, "ChalProgress.gs.spare")); saveLock = false;   /* as after a restart */ if (File.Exists(CampNote)) FinishSwitch(); say("locked file: stopped", threw); say("nothing lost by it", same(CampGame(first), orig) && (CampNow == first ? same(live, orig) : same(live, CampGame(CampNow)))); if (CampNow != first) SwitchFiles(first); W("  CAMP " + line); line = "";
            string copy = CopyCampaign(first); say("copy", same(CampGame(copy), orig)); DeleteCampaign(copy); bool goneNow = !CampIds().Contains(copy); string back = RestoreCampaign(); say("delete and restore", goneNow && back != null && same(CampGame(back), orig)); bool kept = false; try { DeleteCampaign(first); } catch { kept = true; } say("the one being played cannot be deleted", kept);
            string p = MakePoint("test"); File.WriteAllText(Path.Combine(live, "ChalProgress.gs"), "{\"later\":1}"); PointFiles(p); say("save point loaded", same(live, orig) && same(CampGame(first), orig)); say("what was there became a point", PointsOf(first).Any(q => File.ReadAllText(Path.Combine(q, "ChalProgress.gs")) == "{\"later\":1}")); W("  CAMP " + line); line = "";
            string cg = CampGame(first), chal = Path.Combine(live, "ChalProgress.gs"); Directory.Move(cg, cg + ".old"); HealAll(); say("a replacement cut off is put back", same(cg, orig) && !Directory.Exists(cg + ".old")); if (File.Exists(chal)) { File.WriteAllText(chal, "{\"cut"); CopySet(live, cg); say("a damaged second file does not replace the good one", same(cg, orig)); File.Copy(Path.Combine(orig, "ChalProgress.gs"), chal, true); File.WriteAllText(chal, "{\"outside\":2}"); int pn = PointsOf(first).Count; KeepOther(); say("only a second file changed from outside: kept", PointsOf(first).Count == pn + 1 && !otherLost && same(PointsOf(first)[0], orig)); File.Copy(Path.Combine(orig, "ChalProgress.gs"), chal, true); } W("  CAMP " + line);
        }
        finally { testLive = testRoot = null; campNow = now0; }
        if (real)
        {
            StoreNow(); string mine = CampNow; WriteSure(CampNote, mine + "\n" + mine); testRoot = Path.Combine(tmp, "real"); campNow = null; string before = JsonUtility.ToJson(SaveData.Data); int open0 = SaveData.Data.Arcade.Count(q => q.unlocked); string day0 = RealDay; try
            {
                FirstCampaign(); string first = CampNow, zero = MakeCampaign(false), plus = MakeCampaign(true); foreach (var id in new[] { zero, plus, first }) { SwitchFiles(id); LoadAgain(); yield return new WaitForSecondsRealtime(2.5f); var d = SaveData.Data; W("  CAMP in the game, " + (id == first ? "back to the first" : id == zero ? "from zero" : "new game plus") + ": unlocked " + (d == null ? -1 : d.Arcade.Count(q => q.unlocked)) + " of " + (d == null ? -1 : d.Arcade.Count) + ", day " + (RealDay ?? "none") + ", at " + SceneManager.GetActiveScene().name + (id == first ? ", all as before=" + (JsonUtility.ToJson(d) == before) + " (unlocked " + open0 + ", day " + day0 + ")" : "")); }
                page = SavesPage; PageChanged(); OpenMenu(true); OpenCamps(); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "camp_list.png")); yield return new WaitForSecondsRealtime(0.4f); campAt = 0; CampPress(); CampPress(); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "camp_points.png")); yield return new WaitForSecondsRealtime(0.4f); campGrid = false; int p0 = PointsOf(CampNow).Count; rows.First(q => q.label == "Save now").press(); int p1 = PointsOf(CampNow).Count; rows.First(q => q.label == "Save points").press(); W("  CAMP page: Save now makes a point=" + (p1 == p0 + 1) + ", Save points opens them=" + (campGrid && campPoints && campDirs.Count == p1)); campPoints = false; campAt = 1; StartName("NEW GAME PLUS 2", s => { }); namePad = true; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "camp_name.png")); yield return new WaitForSecondsRealtime(0.4f); naming = false; W("  CAMP screen: " + camps.Count + " campaigns, save points " + campDirs.Count + ", saved " + SavedAgo); OpenMenu(false);
            }
            finally { testRoot = null; campNow = mine; try { if (!same(Application.dataPath, CampGame(mine))) { PlaceSet(CampGame(mine)); SaveData.Data = SaveData.LoadProgress(); if (StoryData.Instance != null) StoryData.InitiateStoryData(); } DropNote(); } catch (Exception e) { Logger.LogError("Campaign test: " + e.Message); } }
        }
        Directory.Delete(tmp, true);
    }
}
