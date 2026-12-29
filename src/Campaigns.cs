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

// Several campaigns next to each other. The game itself only knows one: three files in its own folder. Each campaign here keeps a complete copy of those three; the one being played is always the game's own.
// Rules: a copy only counts after it has been read back and is the same. The files of the game are only changed in the main menu, after the running campaign has been stored. A note on the disk says what is being changed, so that a power cut in the middle is finished at the next start.
public partial class XFPerfFix
{
    static readonly string[] campFiles = { "Save.gs", "ChalProgress.gs", "ChalProgressSTORY.gs" }; static string testLive, testRoot;
    static string LiveFolder { get { return testLive ?? Application.dataPath; } } static string CampRoot { get { return testRoot ?? Path.Combine(BepInEx.Paths.BepInExRootPath, "Campaigns"); } } static string CampDir(string id) { return Path.Combine(CampRoot, id); } static string CampGame(string id) { return Path.Combine(CampDir(id), "game"); } static string CampPoints(string id) { return Path.Combine(CampDir(id), "points"); } static string CampNote { get { return Path.Combine(CampRoot, "switching.txt"); } } static string CampGone { get { return Path.Combine(CampRoot, "Removed"); } }
    static bool CampId(string id) { int i; return id != null && id.StartsWith("campaign-") && id.Length < 17 && int.TryParse(id.Substring(9), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out i) && i > 0; }   // whatever else stands in such a file is damage, and must never lead to another folder
    class Camp { public string id = "", name = "", driver = "1", played = ""; public string day; public int open, all; public bool fresh; }
    static string campNow; static bool campUnread, campLost; static string CampNow { get { if (campNow == null) { string f = Path.Combine(CampRoot, "current.txt"); try { Again(() => campNow = File.Exists(f) ? File.ReadAllText(f).Trim().Trim('\0') : ""); if (campNow != "" && !CampId(campNow)) { I.Logger.LogError("Campaigns: current.txt is damaged"); campNow = ""; campLost = true; } campUnread = false; } catch { campUnread = true; return ""; } } return campNow; } }
    // Another program may hold a file for a moment: try for half a second. What matters is written through to the disk itself, not only into the memory of Windows.
    static void Again(Action go) { for (int k = 0; ; k++) try { go(); return; } catch (Exception e) when (k < 10 && (e is IOException || e is UnauthorizedAccessException)) { System.Threading.Thread.Sleep(50); } }
    static void ToDisk(string f) { Again(() => { using (var z = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite)) z.Flush(true); }); }
    static void SwapIn(string next, string to) { Again(() => { if (File.Exists(to)) File.Replace(next, to, null); else File.Move(next, to); }); }
    static void DropNote() { Again(() => File.Delete(CampNote)); }
    static void NoteGone() { if (saveLock) throw new IOException("Nothing is saved right now, to protect your save. Please restart the game first."); if (File.Exists(CampNote)) throw new IOException("An earlier switch couldn't be finished. Please restart the game first."); }
    static void WriteSure(string f, string text) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f + ".tmp", text); if (File.ReadAllText(f + ".tmp") != text) throw new IOException("could not be written: " + Path.GetFileName(f)); ToDisk(f + ".tmp"); SwapIn(f + ".tmp", f); }
    static bool SameFile(string a, string b) { var x = File.ReadAllBytes(a); var y = File.ReadAllBytes(b); return x.Length == y.Length && x.SequenceEqual(y); }
    static void CopySure(string from, string to) { Directory.CreateDirectory(Path.GetDirectoryName(to)); Again(() => File.Copy(from, to + ".tmp", true)); if (!SameFile(from, to + ".tmp")) throw new IOException("not copied completely: " + Path.GetFileName(from)); ToDisk(to + ".tmp"); SwapIn(to + ".tmp", to); }
    // The power went away exactly between putting the old set aside and the new one in its place: the old one is complete, so it goes back.
    static void Heal(string dir) { if (!Directory.Exists(dir) && Directory.Exists(dir + ".old")) { Again(() => Directory.Move(dir + ".old", dir)); I.Logger.LogWarning("Campaigns: put back " + Path.GetFileName(Path.GetDirectoryName(dir)) + "/" + Path.GetFileName(dir)); } }
    static void HealAll() { try { foreach (var id in CampIds()) Heal(CampGame(id)); } catch (Exception e) { I.Logger.LogError("Campaigns, putting back: " + e.Message); } }
    // A whole set of the three files into a folder: all of them or none.
    static void CopySet(string from, string to)
    {
        Heal(to); string half = to + ".half", old = to + ".old"; if (Directory.Exists(half)) Directory.Delete(half, true); Directory.CreateDirectory(half); foreach (var f in campFiles) if (File.Exists(Path.Combine(from, f))) CopySure(Path.Combine(from, f), Path.Combine(half, f));
        string save = Path.Combine(half, "Save.gs"); if (File.Exists(save) && !GoodFile(save)) throw new IOException("the save itself is damaged"); foreach (var f in campFiles.Skip(1)) { string z = Path.Combine(half, f), had = Path.Combine(to, f); if (!File.Exists(z) || GoodFile(z)) continue; File.Delete(z); if (File.Exists(had) && GoodFile(had)) CopySure(had, z); I.Logger.LogWarning("Campaigns: " + f + " is damaged, " + (File.Exists(z) ? "the previous copy is kept" : "it is left out")); } if (Directory.Exists(old)) Directory.Delete(old, true); if (Directory.Exists(to)) Again(() => Directory.Move(to, old)); Again(() => Directory.Move(half, to)); if (Directory.Exists(old)) Directory.Delete(old, true);
    }
    // The other way: a stored set becomes the game's files. Spares of the campaign before must not come back later, so they go.
    static void PlaceSet(string from)
    {
        foreach (var f in campFiles) if (File.Exists(Path.Combine(LiveFolder, f + ".camp"))) File.Delete(Path.Combine(LiveFolder, f + ".camp"));   // left over from a try that failed: must not get into this one
        foreach (var f in campFiles) if (File.Exists(Path.Combine(from, f))) { string next = Path.Combine(LiveFolder, f + ".camp"); File.Copy(Path.Combine(from, f), next, true); if (!SameFile(Path.Combine(from, f), next)) throw new IOException("not copied completely: " + f); ToDisk(next); }   // everything is ready beside the old files before the first one is replaced
        foreach (var f in campFiles) { string live = Path.Combine(LiveFolder, f), next = live + ".camp"; if (File.Exists(next)) SwapIn(next, live); else if (File.Exists(live)) Again(() => File.Delete(live)); foreach (var x in new[] { live + ".spare", live + ".new" }) if (File.Exists(x)) Again(() => File.Delete(x)); }
    }
    static Camp ReadCamp(string id)
    {
        var c = new Camp { id = id, name = id }; string f = Path.Combine(CampDir(id), "info.txt"); try { if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) { int i = l.IndexOf('='); if (i < 1) continue; string k = l.Substring(0, i), v = l.Substring(i + 1); if (k == "name") c.name = v; else if (k == "driver") c.driver = v; else if (k == "played") c.played = v; } } catch { }
        try { string save = Path.Combine(id == CampNow ? LiveFolder : CampGame(id), "Save.gs"); if (!File.Exists(save)) c.fresh = true; else { string t = File.ReadAllText(save); c.day = DayOf(t); var g = JsonUtility.FromJson<GameProgress>(t); if (g != null && g.Arcade != null) { c.all = g.Arcade.Count; c.open = g.Arcade.Count(q => q.unlocked); } } } catch { }
        return c;
    }
    static void WriteCamp(Camp c) { WriteSure(Path.Combine(CampDir(c.id), "info.txt"), "name=" + c.name + "\ndriver=" + c.driver + "\nplayed=" + c.played + "\n"); }
    static string NewCampId() { for (int i = CampNow == "" ? 1 : 2; ; i++) { string id = "campaign-" + i; if (!Directory.Exists(CampDir(id)) && !(Directory.Exists(CampGone) && Directory.GetDirectories(CampGone).Any(q => q.EndsWith("-" + id) || q.EndsWith("_" + id)))) return id; } }
    // A new campaign is there completely or not at all: a half one would later pass for a real one.
    static void Whole(string id, Action make) { bool there = Directory.Exists(CampDir(id)); try { make(); } catch { if (!there) try { Directory.Delete(CampDir(id), true); } catch { } throw; } }
    // What is played already becomes the first campaign. Nothing of the game changes by that.
    static void FirstCampaign() { if (CampNow != "" && Directory.Exists(CampDir(CampNow))) return; if (campUnread) throw new IOException("The list of your campaigns could not be read. Please restart the game."); string id = NewCampId(); Whole(id, () => { Directory.CreateDirectory(CampDir(id)); CopySet(LiveFolder, CampGame(id)); WriteCamp(new Camp { id = id, name = "MY FIRST CAMPAIGN", played = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) }); WriteSure(Path.Combine(CampRoot, "current.txt"), id); }); campNow = id; I.W("campaigns: the present game is now " + id); }
    static void LiveThere() { if (!File.Exists(Path.Combine(LiveFolder, "Save.gs")) && CampNow != "" && File.Exists(Path.Combine(CampGame(CampNow), "Save.gs"))) throw new IOException("The game's save is missing right now. Please restart the game first."); }   // storing "nothing" would throw away the last copy there is
    static void SureOther() { if (!otherLost) return; KeepOther(); if (otherLost) throw new IOException("The previous state of this campaign couldn't be kept, so it isn't replaced. Is the disk full?"); }
    static void StoreNow() { NoteGone(); SureOther(); FirstCampaign(); LiveThere(); CopySet(LiveFolder, CampGame(CampNow)); if (!File.Exists(Path.Combine(LiveFolder, "Save.gs"))) return; var c = ReadCamp(CampNow); c.played = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); WriteCamp(c); }
    // The game deletes a save from another version of itself as soon as it reads it. So it is never put there in the first place.
    static void SameVersion(string dir) { string f = Path.Combine(dir, "Save.gs"); var s = Resources.FindObjectsOfTypeAll<SaveData>().FirstOrDefault(); if (s == null || string.IsNullOrEmpty(s.GameVersion) || !File.Exists(f)) return; var p = JsonUtility.FromJson<GameProgress>(File.ReadAllText(f)); if (p != null && !string.IsNullOrEmpty(p.GameVersion) && p.GameVersion != s.GameVersion) throw new IOException("It is from another version of the game (" + p.GameVersion + "), and this one would delete it."); }
    static bool Complete(string id) { string z = Path.Combine(CampGame(id), "Save.gs"); return File.Exists(z) ? GoodFile(z) : ReadCamp(id).played == ""; }
    // The switch itself. from: the folder with the files that are to become the game's.
    static void SwitchFiles(string to)
    {
        StoreNow(); string was = CampNow; if (!Directory.Exists(CampGame(to))) throw new IOException("the files of that campaign are missing"); if (!Complete(to)) throw new IOException("the save of that campaign is missing or damaged"); if (campFiles.Any(f => File.Exists(Path.Combine(CampGame(to), f)) && !GoodFile(Path.Combine(CampGame(to), f)))) throw new IOException("that campaign is damaged"); SameVersion(CampGame(to)); WriteSure(CampNote, was + "\n" + to);
        try { PlaceSet(CampGame(to)); WriteSure(Path.Combine(CampRoot, "current.txt"), to); campNow = to; DropNote(); }
        catch { campNow = was; try { try { WriteSure(CampNote, to + "\n" + was); } catch { } PlaceSet(CampGame(was)); WriteSure(Path.Combine(CampRoot, "current.txt"), was); DropNote(); } catch (Exception again) { I.Logger.LogError("Campaigns, putting back: " + again.Message); Halfway(); } throw; }
    }
    // Neither here nor there: nothing may be saved until the next start has put it right.
    static void Halfway() { saveLock = true; }
    // At the start of the game, before anything is loaded: a switch that was cut off is finished. Both campaigns are complete in their folders, so nothing can be lost.
    static void FinishSwitch()
    {
        try
        {
            if (!File.Exists(CampNote)) return; string[] l = null; Again(() => l = File.ReadAllLines(CampNote)); var ids = l.Select(q => q.Trim().Trim('\0')).Where(q => CampId(q) && Directory.Exists(CampGame(q))).ToList();
            // played on although the note was still there: the game's files are newer than any copy, so they become a save point first
            bool newer = !campFiles.All(f => { string live = Path.Combine(LiveFolder, f); return !File.Exists(live) || ids.Any(q => File.Exists(Path.Combine(CampGame(q), f)) && SameFile(live, Path.Combine(CampGame(q), f))); }); if (newer && ids.Remove(CampNow)) ids.Add(CampNow);
            if (!ids.Any(Complete) && CampId(CampNow) && Directory.Exists(CampGame(CampNow))) { ids.Add(CampNow); newer = true; }   // the note itself is damaged: the campaign that was played last is complete in its folder
            string to = Enumerable.Reverse(ids).FirstOrDefault(Complete);
            if (to != null) { if (newer) KeepLive(to); PlaceSet(CampGame(to)); WriteSure(Path.Combine(CampRoot, "current.txt"), to); campNow = to; I.Logger.LogWarning("Campaigns: finished an interrupted switch to " + to); if (newer) sayLater = "The last campaign switch was interrupted. What you've played since then is kept as a save point in " + ReadCamp(to).name + "."; }
            if (to == null && !KeepCopy("unfinished campaign switch")) throw new IOException("no copy could be made"); DropNote(); if (to == null) FinishSaves();   // a save that was cut off as well
        }
        catch (Exception e) { I.Logger.LogError("Campaigns: " + e.Message); if (File.Exists(CampNote)) { Halfway(); sayLater = "The campaign switch couldn't be finished, so nothing is saved for now. Close other programs that use the game's files and restart the game."; } }
    }
    static void KeepLive(string id) { string dir = Path.Combine(CampPoints(id), DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture)); foreach (var f in campFiles) if (File.Exists(Path.Combine(LiveFolder, f))) CopySure(Path.Combine(LiveFolder, f), Path.Combine(dir, f)); WriteSure(Path.Combine(dir, "note.txt"), "found after an interrupted switch"); }
    // Steam keeps the game's own files the same on all devices of a player, but knows nothing of the campaigns. If the save was changed from outside, what was here before is kept as a save point, so that no campaign is ever written over by another one.
    static bool otherLost;   // what was here before could not be kept: nothing may be stored over it
    static void KeepOther()
    {
        try { if (CampNow == "" || File.Exists(CampNote) || !Directory.Exists(CampGame(CampNow))) return; string g = CampGame(CampNow), a = Path.Combine(g, "Save.gs"), b = Path.Combine(LiveFolder, "Save.gs"); otherLost = true; if (!File.Exists(a) || !GoodFile(a) || campFiles.All(f => { string x = Path.Combine(g, f), y = Path.Combine(LiveFolder, f); return File.Exists(x) == File.Exists(y) && (!File.Exists(x) || SameFile(x, y)); })) { otherLost = false; return; } string dir = Path.Combine(CampPoints(CampNow), DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture)); Directory.CreateDirectory(CampPoints(CampNow)); CopySet(g, dir); WriteSure(Path.Combine(dir, "note.txt"), OutsideNote); otherLost = false; I.Logger.LogWarning("Campaigns: the save was changed from outside, the former one is kept as a save point"); foreach (var old in PointsOf(CampNow).Where(OwnPoint).Skip(5).Where(q => Directory.GetCreationTimeUtc(q) < DateTime.UtcNow.AddDays(-30)).ToList()) Directory.Delete(old, true); otherLost = false; } catch (Exception e) { I.Logger.LogError("Campaigns, other save: " + e.Message); }
    }
    // New game plus: cups, cars and tracks stay, the story and everything earned in it begin again. The game fills in the first day by itself.
    static string PlusText(string text) { var g = JsonUtility.FromJson<GameProgress>(text); if (g == null || g.Arcade == null) throw new IOException("the current game could not be read"); g.StoryFlags = new List<ProgressIten>(); g.StoryItens = new List<ProgressIten>(); g.CarVariations = new List<CarPartsData>(); foreach (var q in g.Arcade) if (q.name == "PG_Chal1" || q.name == "PG_Chal2") q.unlocked = false; return JsonUtility.ToJson(g, true); }   // these two hand out something in the story when they are reached, so they have to be reached again
    static string MakeCampaign(bool plus)
    {
        StoreNow(); string id = NewCampId(); Whole(id, () => { Directory.CreateDirectory(CampGame(id)); if (plus) { WriteSure(Path.Combine(CampGame(id), "Save.gs"), PlusText(File.ReadAllText(Path.Combine(CampGame(CampNow), "Save.gs")))); string chal = Path.Combine(CampGame(CampNow), "ChalProgress.gs"); if (File.Exists(chal)) CopySure(chal, Path.Combine(CampGame(id), "ChalProgress.gs")); }
        int n = CampIds().Count; WriteCamp(new Camp { id = id, name = (plus ? "NEW GAME PLUS " : "CAMPAIGN ") + n }); }); return id;
    }
    static List<string> CampIds() { return Directory.Exists(CampRoot) ? Directory.GetDirectories(CampRoot).Select(Path.GetFileName).Where(CampId).OrderBy(q => { int i; return int.TryParse(q.Substring(9), out i) ? i : 999; }).ToList() : new List<string>(); }
    static string CopyCampaign(string id) { if (id == CampNow) StoreNow(); string to = NewCampId(); Whole(to, () => { Directory.CreateDirectory(CampDir(to)); CopySet(CampGame(id), CampGame(to)); var c = ReadCamp(id); WriteCamp(new Camp { id = to, name = (c.name.Length > 20 ? c.name.Substring(0, 20) : c.name) + " (COPY)", driver = c.driver, played = c.played }); }); return to; }
    static void DeleteCampaign(string id) { if (id == CampNow) throw new IOException("this campaign is being played"); Directory.CreateDirectory(CampGone); Directory.Move(CampDir(id), Path.Combine(CampGone, DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + "_" + id)); }
    static string LastGone { get { return Directory.Exists(CampGone) ? Directory.GetDirectories(CampGone).OrderByDescending(q => Path.GetFileName(q), StringComparer.Ordinal).FirstOrDefault() : null; } }
    static string RestoreCampaign() { string g = LastGone; if (g == null) return null; string id = Path.GetFileName(g); id = id.Substring(id.IndexOf('_') + 1); if (!CampId(id) || Directory.Exists(CampDir(id))) id = NewCampId(); Directory.Move(g, CampDir(id)); return id; }

    // ------------------------------------------------------------ save points inside a campaign
    const int MostPoints = 30; static List<string> PointsOf(string id) { return Directory.Exists(CampPoints(id)) ? Directory.GetDirectories(CampPoints(id)).Where(q => !q.EndsWith(".half") && !q.EndsWith(".old") && File.Exists(Path.Combine(q, "Save.gs"))).OrderByDescending(q => Path.GetFileName(q), StringComparer.Ordinal).ToList() : new List<string>(); }
    const string OutsideNote = "as it was here before the save was changed from outside"; static bool OwnPoint(string dir) { try { return File.ReadAllText(Path.Combine(dir, "note.txt")) == OutsideNote; } catch { return false; } }   // made by the mod itself: only the last five stay, and they take no place from the player's own
    static string MakePoint(string note) { NoteGone(); FirstCampaign(); LiveThere(); string dir = Path.Combine(CampPoints(CampNow), DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture)); Directory.CreateDirectory(CampPoints(CampNow)); CopySet(LiveFolder, dir); WriteSure(Path.Combine(dir, "note.txt"), note); return dir; }
    static void PointFiles(string dir)
    {
        if (!File.Exists(Path.Combine(dir, "Save.gs"))) throw new IOException("That save point is no longer there."); SureOther(); if (campFiles.Any(f => File.Exists(Path.Combine(dir, f)) && !GoodFile(Path.Combine(dir, f)))) throw new IOException("A file of that save point is damaged."); SameVersion(dir); string was = MakePoint("before going back"), g = CampGame(CampNow); CopySet(dir, g); WriteSure(CampNote, CampNow + "\n" + CampNow);
        try { PlaceSet(g); DropNote(); } catch { try { CopySet(was, g); PlaceSet(g); DropNote(); } catch (Exception again) { I.Logger.LogError("Campaigns, putting back: " + again.Message); Halfway(); } throw; }
    }

    // ------------------------------------------------------------ in the running game
    static bool SavingNow { get { return LoadingScreen.SaveOnLoadingScreen && SceneManager.GetActiveScene().name != "MENU - STORY DAY CHANGE"; } }   // while the page turns, the new day is already in memory, but it does not count yet
    static bool InMainMenu { get { return SceneManager.GetActiveScene().name == "MENU - MAIN MENU" && !travelling && !sceneBusy; } }
    // Lets the game load its files again, the way it does at its own start, and draws the main menu anew.
    static void LoadAgain()
    {
        dayKept = null; reachedDay = null; seenTracks = null; visited = null; SaveData.Data = null; var keepers = Resources.FindObjectsOfTypeAll<SaveData>().Where(q => q.gameObject.scene.IsValid()).ToList(); var awake = AccessTools.Method(typeof(SaveData), "Awake"); if (keepers.Count > 0 && awake != null) awake.Invoke(keepers[0], null); else { SaveData.Data = SaveData.LoadProgress(); ProvingGrounds.Progress = ProvingGrounds.LoadChallenges(); } if (StoryData.Instance != null) { StoryData.Instance.StoryMode = false; StoryData.InitiateStoryData(); } LoadingScreen.SaveOnLoadingScreen = true; SaveData.SaveProgress(SaveData.Data); SceneManager.LoadScene("MENU - MAIN MENU");
    }
    static void DoCamp(string what, Action go) {
#if !RELEASE
        if (monkeyOn) return;
#endif
        try { go(); } catch (Exception e) { I.Logger.LogError("Campaigns, " + what + ": " + e); Bubble(Tell.No, "NOT DONE", (saveLock ? "Please restart the game now. Nothing is saved until then, and your campaigns are safe in their folders. " : "Your campaigns haven't changed. ") + e.Message, saveLock ? 12f : 7f); } ReadCamps(); }
    static bool campGrid, campPoints; static int campAt, campTop; static List<Camp> camps = new List<Camp>(); static List<string> campDirs = new List<string>(); static bool campGone; static readonly string[] campNew = { "NEW CAMPAIGN: NEW GAME PLUS", "NEW CAMPAIGN: FROM ZERO" };
    static void ReadCamps() { try { FirstCampaign(); camps = CampIds().Select(ReadCamp).OrderBy(q => q.id == CampNow ? 0 : 1).ThenByDescending(q => q.played, StringComparer.Ordinal).ToList(); campGone = LastGone != null; campDirs = PointsOf(CampNow); } catch (Exception e) { I.Logger.LogError("Campaigns: " + e.Message); } campAt = Mathf.Clamp(campAt, 0, Mathf.Max(0, CampLines - 1)); }
    static int CampLines { get { return campPoints ? 1 + campDirs.Count : camps.Count + 2 + (campGone ? 1 : 0); } } static Camp CampAt { get { return !campPoints && campAt < camps.Count ? camps[campAt] : null; } }
    static bool RealGame() { if (!practice && visiting == null) return true; Bubble(Tell.No, "NOT HERE", "Go back to the main menu first.", 4f); return false; }
    static void OpenCamps() { if (!RealGame()) return; campPoints = false; campAt = campTop = 0; shelfAsk = null; ReadCamps(); campGrid = true; }
    static bool OnlyMenu() { if (InMainMenu) return true; Bubble(Tell.No, "ONLY IN THE MAIN MENU", "Go to the main menu first, so your game is saved before another one loads.", 5f); return false; }
    static bool Twice(string key, string title, string text) { if (ShelfAsked(key)) { shelfAsk = null; return true; } shelfAsk = key; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, title, text, 4f); return false; }
    static void GoTo(string id, string said) { DoCamp("switch", () => { SwitchFiles(id); I.OpenMenu(false); LoadSure(said); }); }
    // The files are in place by now. If the game cannot read them again while it runs, a restart does it.
    static void LoadSure(string said) { try { LoadAgain(); Toast("SAVED", said); } catch (Exception e) { I.Logger.LogError("Campaigns, loading again: " + e); saveLock = true; Toast("CAREFUL", "The change was saved, but the game could not load it. Please restart the game now."); toastUntil = Time.unscaledTime + 20f; } }
    static void PointNow() { DoCamp("save point", () => { if (!File.Exists(Path.Combine(LiveFolder, "Save.gs"))) { Bubble(Tell.No, "NO SAVE YET", "The game hasn't saved anything yet.", 4f); return; } if (PointsOf(CampNow).Count(q => !OwnPoint(q)) >= MostPoints) { Bubble(Tell.No, "LIMIT REACHED", MostPoints + " save points is the limit for a campaign. Delete one first.", 5f); return; } bool now = SavingNow; int before = savesDone; if (now && SaveData.Data != null) { SaveData.SaveProgress(SaveData.Data); if (SafeSaves.Value && savesDone == before) throw new IOException("The game could not save."); } MakePoint(now ? "" : "from the last time the game saved"); Bubble(Tell.Done, "SAVED", now ? "This point is kept until you delete it." : "The game doesn't save in the middle of a race or scene, so this is how it was " + SavedAgo + ".", 6f); }); }
    static void CampPress()
    {
        if (campPoints)
        {
            if (campAt == 0) { PointNow(); return; }
            string dir = campDirs[campAt - 1]; if (!OnlyMenu() || !Twice("point" + dir, "GO BACK TO THIS POINT?", "Your current progress is kept as its own save point. Press again to load.")) return; DoCamp("load point", () => { PointFiles(dir); I.OpenMenu(false); LoadSure("Loaded. Choose the story to continue from there."); }); return;
        }
        var c = CampAt; if (c != null) { if (c.id == CampNow) { campPoints = true; campAt = campTop = 0; return; } if (!OnlyMenu() || !Twice("camp" + c.id, "PLAY THIS ONE?", "Your current campaign is saved first. Press again to load " + c.name + ".")) return; GoTo(c.id, "Loaded: " + c.name + "."); return; }
        int k = campAt - camps.Count; if (k < 2) { if (!OnlyMenu() || !Twice("new" + k, "START A NEW CAMPAIGN?", (k == 0 ? "The story starts over. Your cars, tracks and cups stay." : "Everything starts over, as on the first day. Cars and tracks have to be unlocked again.") + " Your current campaign is saved. Press again to start.")) return; DoCamp("new", () => { string id = MakeCampaign(k == 0); SwitchFiles(id); I.OpenMenu(false); LoadSure("Your new campaign is ready. Choose the story to begin."); }); return; }
        DoCamp("restore", () => { string id = RestoreCampaign(); if (id != null) Bubble(Tell.Done, "RESTORED", ReadCamp(id).name + " is back in the list.", 4f); });
    }
    static void CampDelete()
    {
        if (campPoints) { if (campAt == 0) return; string dir = campDirs[campAt - 1]; if (!Twice("dp" + dir, "DELETE THIS POINT?", "Press again to delete it. This cannot be undone.")) return; DoCamp("delete point", () => { Directory.Delete(dir, true); Bubble(Tell.Done, "DELETED", "The save point was deleted.", 3f); }); return; }
        var c = CampAt; if (c == null) return; if (c.id == CampNow) { Bubble(Tell.No, "BEING PLAYED", "Switch to another campaign first, then you can delete this one.", 5f); return; } if (!Twice("del" + c.id, "DELETE THIS CAMPAIGN?", c.name + " with all its save points. Press again to delete.")) return; DoCamp("delete", () => { DeleteCampaign(c.id); Bubble(Tell.Done, "DELETED", "You can restore it at the end of the list.", 4f); });
    }
    static void CampFolder() { DoCamp("folder", () => { StoreNow(); string d = campPoints ? CampPoints(CampNow) : CampAt != null ? CampDir(CampAt.id) : CampRoot; Directory.CreateDirectory(d); ShowFolder(d); }); }
    static void ShowFolder(string d) {
#if !RELEASE
        if (monkeyOn) return;
#endif
        Process.Start("explorer.exe", "\"" + d + "\""); Bubble(Tell.Done, "FOLDER OPENED", "The folder is open behind the game. It contains a copy of all your campaigns.", 6f); }
    static void UpdateCamps(float x, float y, bool ok, bool back, bool name, bool copy, bool del, bool folder)
    {
        if (naming) { UpdateName(x, y, ok, back, name); return; } if (back) { if (campPoints) { campPoints = false; campAt = 0; } else campGrid = false; shelfAsk = null; return; }
        int n = CampLines, dy = HoldStep(navY, y); float wheel = Input.mouseScrollDelta.y; if (wheel != 0) dy = wheel > 0 ? -1 : 1; if (dy != 0 && n > 0) { campAt = wheel != 0 ? Mathf.Clamp(campAt + dy, 0, n - 1) : (campAt + dy + n) % n; shelfAsk = null; }
        if (ok) CampPress(); else if (del || Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.F)) CampDelete(); else if (folder || Input.GetKeyDown(KeyCode.G)) CampFolder(); else if ((name || Input.GetKeyDown(KeyCode.C)) && CampAt != null) { var c = CampAt; StartName(c.name, s => DoCamp("name", () => { c.name = s; WriteCamp(c); })); } else if ((copy || Input.GetKeyDown(KeyCode.R)) && CampAt != null) { var c = CampAt; DoCamp("copy", () => { CopyCampaign(c.id); Bubble(Tell.Done, "COPIED", "The copy is in the list.", 3f); }); }
    }

    // ------------------------------------------------------------ typing a name, on a keyboard or with the letters on the screen
    static bool naming, namePad; static string nameText = ""; static Action<string> nameDone;
    static int nameMost = 26; static string nameTitle = ""; static void StartName(string was, Action<string> done, int most = 26, string title = "NAME OF THE CAMPAIGN") { nameMost = most; nameTitle = title; naming = true; nameCode = false; codeWrong = -99; namePad = padNow; nameText = was; nameDone = done; keyAt = PadAt('G'); keyMid = padKeys[keyAt].Mid; }
    static void NameType(char c) { if (nameCode && c != '\b') { c = CodeSign(c); if (c == '\0') return; } if (c == '\b') nameText = nameText.Length > 0 ? nameText.Substring(0, nameText.Length - 1) : ""; else if (!char.IsControl(c) && nameText.Length < nameMost && (nameMost > 3 || char.IsLetterOrDigit(c)) && c != '=' && (c != ' ' || nameText.Length > 0)) nameText += char.ToUpperInvariant(c); }
    static void NameOver(bool keep) { naming = false; if (keep && nameText.Trim() != "") nameDone(nameText.Trim()); }
    static void UpdateName(float x, float y, bool ok, bool back, bool erase)
    {
        string keys = Input.inputString; if (nameCode && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) { if (Input.GetKeyDown(KeyCode.V)) { namePad = false; PasteCode(GUIUtility.systemCopyBuffer); } keys = ""; } if (keys.Length > 0) { namePad = false; foreach (char c in keys) if (c != '\r' && c != '\n') NameType(c); } if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { NameOver(true); return; } if (Input.GetKeyDown(KeyCode.Escape) || back && !Input.GetKeyDown(KeyCode.Backspace)) { NameOver(false); return; }
        if (!namePad) { if (ok || padNow && (Mathf.Abs(x) > 0.5f || Mathf.Abs(y) > 0.5f)) namePad = true; return; } if (erase) NameType('\b'); int sy = HoldStep(navY, y), sx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x); if (sx != 0) PadSide(sx); if (sy != 0) PadUpDown(sy); if (ok) { char c = padKeys[keyAt].c; NameType(c == '<' ? '\b' : c == '_' ? ' ' : c); } if (Rewired.ReInput.isReady) { ownRead = true; try { if (Rewired.ReInput.players.GetPlayer(0).GetButtonDown("Start")) NameOver(true); else if (Rewired.ReInput.players.GetPlayer(0).GetButtonDown("Y")) NameOver(true); } finally { ownRead = false; } }
    }
    static readonly Color DeleteBack = new Color(0.42f, 0.12f, 0.12f, 0.55f), DeleteEdge = new Color(0.88f, 0.3f, 0.25f);   // what deletes something looks like it
    void DrawName(float u, Color accent, Color dim)
    {
        float w = 560 * u, h = (namePad ? 300 : 140) * u, x = (Screen.width - w) / 2f, y = (Screen.height - h) / 2f, cell = (w - 20 * u) / 10f, ch = 40 * u; Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.55f)); Fill(new Rect(x, y, w, h), new Color(0.05f, 0.06f, 0.09f, 0.98f)); Fill(new Rect(x, y, w, 4 * u), accent); Draw(new Rect(x + 16 * u, y + 12 * u, w, 26 * u), nameTitle, accent, TextAnchor.MiddleLeft, 15 * u, true); if (nameCode) Draw(new Rect(x + 16 * u, y + 12 * u, w - 32 * u, 26 * u), Time.unscaledTime - codeWrong < 6f ? "This isn't a room code. Please enter it again." : nameText.Length + " of " + CodeLong + " letters", Time.unscaledTime - codeWrong < 6f ? new Color(1f, 0.6f, 0.5f) : dim, TextAnchor.MiddleRight, 15 * u); { var f = new Rect(x + 16 * u, y + 42 * u, w - 32 * u, 42 * u); Flat(f, new Color(accent.r, accent.g, accent.b, 0.8f)); Flat(new Rect(f.x + 1.5f * u, f.y + 1.5f * u, f.width - 3 * u, f.height - 3 * u), new Color(0.09f, 0.1f, 0.14f)); } Draw(new Rect(x + 28 * u, y + 44 * u, w - 56 * u, 40 * u), (nameCode ? CodeText(new string('*', nameText.Length)) : nameText) + (Time.unscaledTime % 1f < 0.5f ? "|" : " "), Color.white, TextAnchor.MiddleLeft, 24 * u, true);
        if (namePad) for (int i = 0; i < padKeys.Length; i++) { var q = padKeys[i]; var r = new Rect(x + 12 * u + q.x * cell, y + 92 * u + q.row * ch, q.w * cell - 4 * u, ch - 4 * u); bool me = i == keyAt; Fill(r, me ? Chosen(0.85f) : new Color(1, 1, 1, 0.08f)); Draw(r, q.c == '<' ? "DELETE" : q.c == '_' ? "SPACE" : q.c.ToString(), me ? new Color(0.05f, 0.05f, 0.07f) : Color.white, TextAnchor.MiddleCenter, (q.c == '<' || q.c == '_' ? 12 : 18) * u, true); }
        Keys(new Rect(x + 16 * u, y + h - 34 * u, w - 32 * u, 24 * u), namePad ? "A / Enter: type    X / C: delete    Y / R: done    B / Esc: cancel" : nameCode ? "Enter: join    Ctrl+V: paste    Esc: cancel" : "Enter: done    Esc: cancel", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    // ------------------------------------------------------------ the screen
    static string UsDate(string s) { DateTime t; return DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out t) ? t.ToString("MMM d, yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture) : s; }
    static string DayWords(string key) { return key == null ? "NOT STARTED" : KeyText(key); }
    void DrawCamps(float u, Color accent, Color dim)
    {
        int n = CampLines, fit = Mathf.Clamp(n, 4, Mathf.Clamp((int)((Screen.height / u - 330) / 47), 5, 12)); campTop = Mathf.Clamp(campTop, Mathf.Max(0, campAt - fit + 1), Mathf.Max(0, Mathf.Min(campAt, n - fit))); float w = Mathf.Min(Screen.width - 48 * u, 1240 * u), left = (Screen.width - w) / 2f, line = 47 * u, h = 292 * u + fit * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f), x0 = left + 16 * u, full = w - 32 * u; float[] at = { 14 * u, full * 0.40f, full * 0.62f, full * 0.80f }; var now = camps.FirstOrDefault(q => q.id == CampNow);
        Fill(new Rect(left, top, w, h), Back(0.96f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 34 * u), campPoints ? "SAVE POINTS:  " + (now == null ? "" : now.name) : "MY CAMPAIGNS", Color.white, TextAnchor.MiddleLeft, 22 * u, true); if (n > fit) Draw(new Rect(left, top + 12 * u, w - 24 * u, 34 * u), (campTop + 1) + " to " + (campTop + fit) + " of " + n, dim, TextAnchor.MiddleRight, 15 * u); Draw(new Rect(left + 24 * u, top + 44 * u, w - 48 * u, 24 * u), "The game last saved " + SavedAgo + (SavingNow ? "." : ". It doesn't save where you are now, only after this race or scene."), SavingNow ? dim : new Color(1f, 0.72f, 0.35f), TextAnchor.MiddleLeft, 15 * u);
        var heads = campPoints ? new[] { "WHEN", "DAY IN THE STORY", "", "" } : new[] { "NAME", "DAY IN THE STORY", "UNLOCKED", "LAST PLAYED" }; for (int i = 0; i < 4; i++) Draw(new Rect(x0 + at[i], top + 74 * u, full * 0.3f, 24 * u), heads[i], accent, TextAnchor.MiddleLeft, 13 * u, true); bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false;
        for (int k = 0; k < fit && campTop + k < n; k++)
        {
            int i = campTop + k; bool me = i == campAt; var row = new Rect(x0, top + 100 * u + k * line, full, line - 5 * u); if (me) tellBy = row; Hot(row, () => { if (campAt != i) { campAt = i; shelfAsk = null; } }, CampPress); var c = me ? Color.white : new Color(0.84f, 0.86f, 0.9f); Action<int, string, Color, bool> cell = (z, t, col, bold) => Draw(new Rect(x0 + at[z], row.y, (z < 3 ? at[z + 1] : full) - at[z] - 8 * u, row.height), t, col, TextAnchor.MiddleLeft, 17 * u, bold);
            if (campPoints) { Fill(row, me ? Chosen(0.34f) : new Color(1, 1, 1, i == 0 ? 0.1f : 0.05f)); if (i == 0) { cell(0, "SAVE NOW", me ? Color.white : accent, true); continue; } var p = PointInfo(campDirs[i - 1]); cell(0, p[0], c, me); cell(1, p[1], c, false); Draw(new Rect(x0 + at[2], row.y, full - at[2], row.height), p[2], dim, TextAnchor.MiddleLeft, 15 * u); continue; }
            if (i >= camps.Count) { Fill(row, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.1f)); int z = i - camps.Count; Draw(new Rect(x0 + 14 * u, row.y, full, row.height), z < 2 ? campNew[z] : "RESTORE LAST DELETED CAMPAIGN", me ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true); if (z < 2) Draw(new Rect(x0 + at[1], row.y, full - at[1] - 12 * u, row.height), z == 0 ? "the story starts over, you keep your cars, tracks and cups" : "everything starts over, as on the first day", dim, TextAnchor.MiddleRight, 15 * u); continue; }
            var q = camps[i]; bool playing = q.id == CampNow; Fill(row, me ? Chosen(0.34f) : playing ? new Color(0.26f, 0.46f, 0.82f, 0.3f) : new Color(1, 1, 1, 0.05f)); cell(0, q.name, c, me || playing); cell(1, q.fresh ? "NOT STARTED" : DayWords(q.day), c, false); cell(2, q.all == 0 ? "-" : q.open + (HideSpoilers.Value ? "" : " of " + q.all), c, false); cell(3, playing ? "PLAYING NOW" : q.played == "" ? "-" : UsDate(q.played), playing ? new Color(0.6f, 0.8f, 1f) : dim, playing);
        }
        float fy = top + h - 178 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); Draw(new Rect(left + 24 * u, fy + 6 * u, w - 48 * u, 42 * u), campPoints ? "Save points stay until you delete them. When you go back to one, your current progress is kept as a new point." : "Each campaign has its own story. Settings, lap records, ghosts and music are shared.", Color.white, TextAnchor.UpperLeft, 15 * u);
        var keys = campPoints ? new[] { "R2 / F", "L2 / G" } : new[] { "X / C", "Y / R", "R2 / F", "L2 / G" }; var names = campPoints ? new[] { "DELETE", "OPEN FOLDER" } : new[] { "RENAME", "COPY", "DELETE", "OPEN FOLDER" }; float bw = (w - 48 * u - (keys.Length - 1) * 8 * u) / keys.Length; for (int k = 0; k < keys.Length; k++) { bool can = names[k] == "OPEN FOLDER" || (campPoints ? campAt > 0 : CampAt != null); var r = new Rect(left + 24 * u + k * (bw + 8 * u), fy + 56 * u, bw, 42 * u); Fill(r, names[k] == "DELETE" && can ? DeleteBack : new Color(1, 1, 1, can ? 0.12f : 0.05f)); if (names[k] == "DELETE") Fill(new Rect(r.x, r.y, 4 * u, r.height), DeleteEdge); Keys(new Rect(r.x + EdgeRoom * u, r.y, bw, r.height), keys[k], accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(r.x + 78 * u, r.y, bw - 82 * u, r.height), names[k], can ? Color.white : dim, TextAnchor.MiddleLeft, 16 * u, true); string what = names[k]; if (can) Hot(r, null, () => { if (what == "DELETE") CampDelete(); else if (what == "OPEN FOLDER") CampFolder(); else if (what == "COPY") { var z = CampAt; DoCamp("copy", () => { CopyCampaign(z.id); }); } else { var z = CampAt; StartName(z.name, s => DoCamp("name", () => { z.name = s; WriteCamp(z); })); } }); }
        rowStyle.wordWrap = wrap; Keys(new Rect(left + 24 * u, fy + 116 * u, w - 48 * u, 24 * u), (campPoints ? campAt == 0 ? "A / Enter: save now" : "A / Enter: go back to this point" : CampAt == null ? "A / Enter: choose" : CampAt.id == CampNow ? "A / Enter: save points" : "A / Enter: play this one") + "    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u); if (naming) DrawName(u, accent, dim);
    }
    static readonly Dictionary<string, string[]> pointInfo = new Dictionary<string, string[]>();
    static string[] PointInfo(string dir) { string[] r; if (pointInfo.TryGetValue(dir, out r)) return r; string n = Path.GetFileName(dir), when = n; DateTime t; if (n.Length >= 15 && DateTime.TryParseExact(n.Substring(0, 15), "yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out t)) when = t.ToString("MMM d, yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture); string day = null, note = ""; try { day = DayOf(File.ReadAllText(Path.Combine(dir, "Save.gs"))); note = File.ReadAllText(Path.Combine(dir, "note.txt")); } catch { } return pointInfo[dir] = new[] { when, DayWords(day), note }; }

    // ------------------------------------------------------------ when the game saves
    static ConfigEntry<bool> ShowSaves; static float savedAt = -99; static string SavedAgo { get { try { var t = File.GetLastWriteTime(Path.Combine(Application.dataPath, "Save.gs")); double m = (DateTime.Now - t).TotalMinutes; return m < 1 ? "just now" : m < 60 ? (int)m + ((int)m == 1 ? " minute ago" : " minutes ago") : m < 1440 ? "at " + t.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture) : "on " + t.ToString("MMMM d", System.Globalization.CultureInfo.InvariantCulture); } catch { return "never"; } } }
    static string savedShort = ""; static float savedShortAt = -9; static string SavedShort { get { if (Time.unscaledTime - savedShortAt > 1f) { savedShortAt = Time.unscaledTime; savedShort = SavedAgo.ToUpperInvariant(); } return savedShort; } }   // asks the disk once a second, not with every picture
    static bool SaveShown { get { return ShowSaves != null && ShowSaves.Value && Time.unscaledTime - savedAt < 2.6f; } }
    void DrawSaved(float u) { if (!SaveShown) return; float age = Time.unscaledTime - savedAt, a = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((2.6f - age) / 0.5f); bool race = CarUI.Player1_UI != null && CarUI.Player1_UI.isActiveAndEnabled; var r = new Rect(Screen.width - (race ? 502 : 150) * u, Screen.height - (InMainMenu ? 96 : 46) * u, 126 * u, 28 * u); Fill(r, new Color(0.05f, 0.06f, 0.09f, 0.75f * a)); Fill(new Rect(r.x, r.y, 4 * u, r.height), new Color(0.35f, 0.8f, 0.5f, a)); Draw(r, "GAME SAVED", new Color(1, 1, 1, a), TextAnchor.MiddleCenter, 13 * u, true); }
    static void SetupCampaigns(ConfigFile cfg)
    {
        HealAll(); FinishSwitch(); KeepOther(); Application.quitting += () => { if (CampNow != "" && !I.manual) try { StoreNow(); } catch (Exception e) { I.Logger.LogError("Campaigns, closing: " + e.Message); } EndForSure(45000); }; ShowSaves = cfg.Bind("Story", "ShowWhenSaved", true, "Shows a short message whenever the game saves your progress."); Action<string, string, Func<string>, Action> add = (label, help, value, press) => rows.Add(new Row { page = SavesPage, section = "MY GAME", label = label, help = help, value = value, press = press });
        add("My campaigns", "Keep multiple playthroughs. Start, switch, copy, rename or delete them here.", () => CampNow == "" ? "" : ReadName(), OpenCamps);
        add("Save now", "Creates a save point you can always go back to. The game still saves on its own too.", () => "SAVED " + SavedShort, () => { if (RealGame()) PointNow(); });
        add("Save points", "The save points of this campaign. You can go back to one from the main menu.", () => "", () => { OpenCamps(); if (campGrid) campPoints = true; });
        rows.Add(new Row { page = SavesPage, section = "SAVING", label = "Save messages", help = "Shows a short message each time the game saves your progress.", value = () => ShowSaves.Value ? "ON" : "OFF", change = d => ShowSaves.Value = d > 0, press = () => ShowSaves.Value = !ShowSaves.Value, reset = () => ShowSaves.Value = true });
        rows.Add(new Row { page = SavesPage, section = "SAVING", label = "Open save folder", help = "Opens the folder with all your campaigns and save points.", value = () => "", press = () => { if (RealGame()) DoCamp("folder", () => { StoreNow(); ShowFolder(CampRoot); }); } });
    }
    static string nameOfNow, nameOfId; static string ReadName() { if (nameOfId != CampNow || campGrid) { nameOfId = CampNow; nameOfNow = ReadCamp(CampNow).name; } return nameOfNow; }
}
