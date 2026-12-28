using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Songs from places the player has not reached yet stay a surprise: not in the lists, not counted and never played. A song is known once the game has played it, or once its place has been reached in this campaign.
public partial class XFPerfFix
{
    static ConfigEntry<bool> HideSongs; static bool testSongs, thoughtDays; static HashSet<string> heardSongs, knownSongs; static string heardFolder; static float songLook, songThink = -99;
    static string HeardFile { get { return Path.Combine(DayFolder, "songs.txt"); } }
    // Which scenes play which song, read from the game's files. 0 stands for the menus, which everyone has seen.
    static readonly Dictionary<string, int[]> songPlaces = new Dictionary<string, int[]>
    {
        { "XTREME_FORMULA_-_Jupiter_Aqua_Twists_LOOP", new[] { 44, 45, 48 } },
        { "XTREME_FORMULA_-_Brainfreeze_Glacier_Rally_LOOP", new[] { 23, 37 } },
        { "XTREME FORMULA - Venus (Cloud Lacus) LOOP", new[] { 30 } },
        { "XTREME_FORMULA_-_Mercury_3_Cosmic_Turbine_MAIN_LOOP", new[] { 17, 58 } },
        { "Xtreme Formula First Stage main loop", new[] { 15, 20, 30, 32 } },
        { "XTREME FORMULA - Jupiter (Frigid Metropolis) LOOP", new[] { 43, 47, 49 } },
        { "XTREME FORMULA - Uranus (Frozen Giant) LOOP", new[] { 50, 52, 55, 57 } },
        { "XTREME_FORMULA_-_Space_Infinitum_Galaxy_Sprint_LOOP", new[] { 26 } },
        { "XTREME_FORMULA_-_Neptune_Hawkland_LOOP", new[] { 59 } },
        { "InfinitumNew_Loop", new[] { 19, 39 } },
        { "tudd_kasei_8 main loop", new[] { 36, 38 } },
        { "XTREME_FORMULA_-_Saturn_Krekenaria_LOOP", new[] { 51, 53 } },
        { "luna base xf main", new[] { 27 } },
        { "mercury_2_main_loop_v2_-0dbwav", new[] { 16 } },
        { "mercury_4_main_loop_v1_-0db", new[] { 18, 40, 41, 42, 111 } },
        { "XTREME FORMULA - Digiflow (Midnight Rally) NORMAL LAP", new[] { 61, 62, 63, 64, 65, 66, 74, 110 } },
        { "tudd_mobinaria_8_purged main loop", new[] { 54 } },
        { "moon_4_main_loop_v1.1_-0db", new[] { 28 } },
        { "XTREME_FORMULA_-_Moon_3_Solar_Hangar_LOOP", new[] { 25, 35, 60, 111, 112, 113 } },
        { "XTREME_FORMULA_-_Uranus_Thunder_Heights_LOOP", new[] { 33, 56 } },
        { "XTREME_FORMULA_-_Tutorial_Glide_LOOP", new[] { 60 } },
        { "XTREME FORMULA - Digiflow (Twilight Cruise) NORMAL LAP", new[] { 67, 68, 69, 70, 71, 72, 73, 75 } },
        { "venus_2_main_loop_v2_-0db", new[] { 21, 46 } },
        { "XTREME_FORMULA_-_Altitude_Zephyr_Road_LOOP", new[] { 22 } },
        { "XTREME_FORMULA_-_Jupiter_Aqua_Twists_FINAL_LAP_LOOP", new[] { 44, 45, 48 } },
        { "XTREME_FORMULA_-_Brainfreeze_Glacier_Rally_FINAL_LAP", new[] { 23, 37 } },
        { "XTREME FORMULA - Venus (Cloud Lacus) FINAL LAP LOOP", new[] { 30 } },
        { "xffinallap_loop_Full", new[] { 34 } },
        { "XTREME_FORMULA_-_Mercury_3_FINAL_LAP_Cosmic_Turbine_MAIN_LOOP", new[] { 17, 58 } },
        { "Xtreme Formula First Stage final lap loop", new[] { 15, 20, 30, 32 } },
        { "XTREME FORMULA - Jupiter (Frigid Metropolis) FINAL LAP LOOP", new[] { 43, 47, 49 } },
        { "XTREME FORMULA - Uranus (Frozen Giant) FINAL LAP LOOP", new[] { 50, 52, 55, 57 } },
        { "XTREME_FORMULA_-_Space_Infinitum_Galaxy_Sprint_FINAL_LAP2", new[] { 19, 24, 26, 29, 34, 39 } },
        { "XTREME_FORMULA_-_Neptune_Hawkland_FINAL_LAP", new[] { 59 } },
        { "tudd_kasei_8 final lap loop", new[] { 36, 38 } },
        { "XTREME_FORMULA_-_Saturn_Krekenaria_FINAL_LAP", new[] { 51, 53 } },
        { "luna base xf final lap", new[] { 27 } },
        { "mercury_2_final_lap_loop_v2_-0db", new[] { 16, 24 } },
        { "mercury_4_final_lap_loop_v1_-0db", new[] { 18, 29, 40, 41, 42 } },
        { "XTREME FORMULA - Digiflow (Midnight Rally) FINAL LAP", new[] { 61, 62, 63, 64, 65, 66, 74, 110 } },
        { "tudd_mobinaria_8_purged final lap loop", new[] { 54 } },
        { "moon_4_final_lap_loop_v1.1_-0db", new[] { 28, 31 } },
        { "XTREME_FORMULA_-_Moon_3_FINAL_LAP_Solar_Hangar_LOOP", new[] { 25, 35, 60, 111, 112, 113 } },
        { "XTREME_FORMULA_-_Uranus_Thunder_Heights_FINAL_LAP", new[] { 33, 56 } },
        { "XTREME FORMULA - Digiflow (Twilight Cruise) FINAL LAP", new[] { 67, 68, 69, 70, 71, 72, 73, 75 } },
        { "venus_2_final_lap_loop_v2_-0db", new[] { 21, 46 } },
        { "XTREME_FORMULA_-_Altitude_Zephyr_Road_FINAL_LAP_", new[] { 22 } },
        { "racer_select_v1_loop", new[] { 0 } },
        { "XTREME FORMULA - Burn Day Theme LOOP", new[] { 12 } },
        { "XTREME FORMULA - Course Preview", new[] { 0 } },
        { "XTREME_FORMULA_-_Results_R3_2.0_LOOP", new[] { 0 } },
        { "xf digiflow map early v8 loop", new[] { 11 } },
        { "xf digiflow map hollow_6 - loop", new int[0] },
        { "xf digiflow map intense v8 loop", new int[0] },
        { "xf digiflow map tragic_6 - loop", new[] { 106 } },
        { "xf earlycombat v_5 loop", new[] { 78, 79, 80, 89 } },
        { "tudd_overgrown_v1_loop_-0db", new[] { 81, 82, 83, 87 } },
        { "tudd-xf_factory_v1_loop_-0db", new[] { 84, 85, 86, 88 } },
        { "xf_gravity_loop_v1", new[] { 92 } },
        { "XTREME FORMULA - Wolfman's Cry LOOP", new[] { 90, 137 } },
        { "XTREME FORMULA - Last Contact (The Survivor) LOOP", new[] { 91, 143, 146, 149, 151 } },
        { "XTREME FORMULA - Tense (Plain Hidden Shadows) LOOP", new[] { 102, 104, 106, 112 } },
        { "XTREME FORMULA - Confronting Cingul MAIN LOOP", new[] { 97, 102, 103, 104, 105, 106 } },
        { "XTREME FORMULA - Singularity (Final Boss Phase 1) LOOP", new[] { 93, 106 } },
        { "XTREME FORMULA - Singularity (Final Boss Phase 2) LOOP", new[] { 94, 106 } },
        { "XTREME FORMULA - Singularity (Final Boss Phase 3) LOOP", new[] { 95, 148 } },
        { "xf_final_4_loop", new[] { 96, 113, 150 } }
    };
    static bool SongShown(Song s) { if (s == null) return false; if (HideSongs == null || !HideSongs.Value || testRun && !testSongs) return true; if (s.pr != null) return PairShown(s.pr); if (s.path != null) return true; if (knownSongs == null) FindKnownSongs(); return knownSongs.Contains(s.loop); }
    static bool PairShown(SongPair p) { return SongShown(p.a) && SongShown(p.b); }
    static List<SongPair> ShownPairs { get { return HideSongs == null || !HideSongs.Value ? pairs : pairs.Where(PairShown).ToList(); } }

    static void ReadHeard() { if (heardSongs != null && heardFolder == DayFolder) return; heardFolder = DayFolder; try { heardSongs = File.Exists(HeardFile) ? new HashSet<string>(File.ReadAllLines(HeardFile)) : new HashSet<string>(); } catch { heardSongs = new HashSet<string>(); } }
    static void KeepHeard(IEnumerable<string> loops) { ReadHeard(); var more = loops.Where(q => songPlaces.ContainsKey(q) && heardSongs.Add(q)).ToList(); if (more.Count == 0 || testRun) return; try { Directory.CreateDirectory(DayFolder); File.AppendAllLines(HeardFile, more.ToArray()); } catch (Exception e) { I.Logger.LogError("Songs: " + e.Message); } }
    static bool SongPlaceKnown(int scene, string loop)
    {
        if (scene == 0) return true; string n = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(scene)); if (tracks.Contains(n)) return TrackSeen(n); if (scene == 11) return reachedDay != null; if (dayInfos == null) return false; if (scene == 12) return dayInfos.Any(q => q.Value.kind == 5 && Reached(q.Key));
        var days = dayInfos.Where(q => q.Value.scene == n || q.Value.where.Contains(n)).Select(q => q.Key).OrderBy(q => q, StringComparer.Ordinal).ToList(); return days.Count > 0 && Reached(n.StartsWith("CUTSCENE") ? days[days.Count - 1] : days[0]);   // the conversations share a few scenes with several songs each, so there only the last one counts
    }
    static void FindKnownSongs()
    {
        ReadHeard(); if (reachedDay == null) FindReached(); var s = new HashSet<string>(heardSongs); foreach (var q in songPlaces) if (!s.Contains(q.Key) && q.Value.Any(z => SongPlaceKnown(z, q.Key))) s.Add(q.Key); if (dayInfos != null) foreach (var d in dayInfos) if (d.Value.song != null && Reached(d.Key)) s.Add(d.Value.song); bool same = knownSongs != null && knownSongs.SetEquals(s); knownSongs = s; if (same) return; ShowKnownSongs();
    }
    // The lists are made anew. The songs themselves stay the same, so whatever is playing goes on.
    static void ShowKnownSongs()
    {
        if (songGroups == null) return; var was = songGrid && songX < songColumns.Count && songColumns[songX].Count > 0 ? PickedSong : null; songColumns = songGroups.Select(g => g == "PAIRS" ? ShownPairs.Select(q => q.Item).ToList() : songs.Where(q => q.group == g && SongShown(q)).ToList()).ToList();
        songX = Mathf.Clamp(songX, 0, songColumns.Count - 1); if (songColumns[songX].Count == 0) songX = 1; if (was != null && SongShown(was)) ShowSong(was); else songY = 0; pairY = 0;
    }
    static void ToggleSongSpoilers() { HideSongs.Value = !HideSongs.Value; knownSongs = null; songThink = -99; played.Clear(); if (HideSongs.Value) FindKnownSongs(); ShowKnownSongs(); }
    static void WatchSongSpoilers()
    {
        if (Time.unscaledTime < songLook) return; songLook = Time.unscaledTime + 1f; var m = Music.Manager; if (!testRun && !readingDays && !hushAll && m != null && m.loop_a != null && m.loop_a.clip != null && (m.loop_a.isPlaying || m.intro_a != null && m.intro_a.isPlaying)) { string n = m.loop_a.clip.name; bool first = heardSongs == null || !heardSongs.Contains(n); if (first && songPlaces.ContainsKey(n)) { KeepHeard(new[] { n }); if (knownSongs != null && knownSongs.Add(n)) ShowKnownSongs(); } }
        if (!HideSongs.Value || !CalmMoment) return; bool moved = heardFolder != null && heardFolder != DayFolder; if (moved) { heardSongs = knownSongs = null; visited = null; seenTracks = null; reachedDay = null; } bool used = jukeOn || songGrid || pairGrid || menuOpen && page == MusicPage; if (!used && !moved || !moved && Time.unscaledTime < songThink && (dayInfos == null || thoughtDays)) return;   // never while driving: it reads the save
        songThink = Time.unscaledTime + 15f; thoughtDays = dayInfos != null; if (dayInfos == null) EnsureDays(); FindReached(); FindKnownSongs(); if (dayInfos != null) KeepHeard(knownSongs);
    }
    static void SetupSongSpoilers(ConfigFile cfg)
    {
        HideSongs = cfg.Bind("Music player", "HideSongSpoilers", true, "Leaves out songs from places the player has not reached yet.");
        rows.Add(new Row { page = MusicPage, section = "SONGS", label = "Hide song spoilers", help = "Only shows and plays songs you have already heard in this campaign. Your own music is always there.", value = () => HideSongs.Value ? "ON" : "OFF", change = d => { if (HideSongs.Value != d > 0) ToggleSongSpoilers(); }, press = ToggleSongSpoilers, reset = () => { if (!HideSongs.Value) ToggleSongSpoilers(); } });
    }
    System.Collections.IEnumerator SongSpoilerTest()
    {
        bool h0 = HideSongs.Value, was = jukeOn; int src = JukeSource.Value; testSongs = true; HideSongs.Value = true; float t0 = Time.unscaledTime; page = MusicPage; OpenMenu(true); PageChanged(); EnsureDays(); while (dayInfos == null && Time.unscaledTime - t0 < 20f) yield return null; FindReached(); knownSongs = null; FindKnownSongs(); JukeSource.Value = 0;
        Action<string> say = what => { var l = songColumns.Skip(1).SelectMany(q => q).ToList(); var queue = Queue; W("  SONGS " + what + ": list and queue without unknown ones=" + (l.All(SongShown) && queue.All(SongShown)) + ", some left out=" + (l.Count < songs.Length) + ", no empty column=" + songColumns.Skip(1).All(q => q.Count > 0) + ", queue not empty=" + (queue.Count > 0) + ", menu says \"" + rows.First(q => q.label == "Song list").value() + "\", pairs \"" + rows.First(q => q.label == "Song pairs").value() + "\""); }; say("now");
        string r0 = reachedDay; reachedDay = "2999-12-01"; testLocked = true; visited = new HashSet<string>(); seenTracks = null; heardSongs = new HashSet<string>(); knownSongs = null; reachedDay = "2999-12-01"; FindKnownSongs(); say("on the first day"); songGrid = true; songX = 1; songY = 0; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songs_first.png")); yield return new WaitForSecondsRealtime(0.4f); for (int k = 0; k < 60; k++) { MoveSong(k % 7 == 0 ? 1 : 0, 1); if (!SongShown(PickedSong)) { W("  SONGS moved onto an unknown one"); break; } } songGrid = false; pairGrid = true; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songs_pairs.png")); yield return new WaitForSecondsRealtime(0.4f); pairGrid = false;
        reachedDay = "3000-10-31"; testLocked = false; seenTracks = null; heardSongs = new HashSet<string>(); knownSongs = null; FindKnownSongs(); W("  SONGS at the end of the story still unknown: " + songs.Count(q => !SongShown(q)) + " (" + string.Join(", ", songs.Where(q => !SongShown(q)).Select(SongName).ToArray()) + ")");
        HideSongs.Value = false; ShowKnownSongs(); W("  SONGS turned off, all there=" + (songColumns.Skip(1).Sum(q => q.Count) == songs.Length)); HideSongs.Value = h0; JukeSource.Value = src; testSongs = false; reachedDay = null; visited = null; seenTracks = null; heardSongs = null; heardFolder = null; knownSongs = null; ShowKnownSongs(); OpenMenu(false);
    }
}
