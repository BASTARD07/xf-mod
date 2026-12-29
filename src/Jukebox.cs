using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// A music player for every song in the game, independent of where the player is. The game's own music is silent while it plays.
public partial class XFPerfFix
{
    class Song { public string title, group, loop; public int scene; public float loud; public AudioClip a, b; public bool missing; public string path; public SongPair pr; public bool old; }   // path: only for the player's own files
    static Song S(string group, string title, int scene, string loop, float loud) { return new Song { group = group, title = title, scene = scene, loop = loop, loud = loud }; }   // loud: measured, in decibels
    // Each song lives inside one of the game's scenes. Titles avoid giving away the story.
    static Song[] songs =
    {
        S("RACES", "Aqua Twists", 44, "XTREME_FORMULA_-_Jupiter_Aqua_Twists_LOOP", -13.4f), S("RACES", "Brainfreeze Glacier Rally", 23, "XTREME_FORMULA_-_Brainfreeze_Glacier_Rally_LOOP", -13.2f), S("RACES", "Cloud Lacus", 30, "XTREME FORMULA - Venus (Cloud Lacus) LOOP", -11.7f), S("RACES", "Cosmic Turbine", 17, "XTREME_FORMULA_-_Mercury_3_Cosmic_Turbine_MAIN_LOOP", -12.1f),
        S("RACES", "First Stage", 20, "Xtreme Formula First Stage main loop", -10.2f), S("RACES", "Frigid Metropolis", 43, "XTREME FORMULA - Jupiter (Frigid Metropolis) LOOP", -12.1f), S("RACES", "Frozen Giant", 50, "XTREME FORMULA - Uranus (Frozen Giant) LOOP", -11.0f), S("RACES", "Galaxy Sprint", 26, "XTREME_FORMULA_-_Space_Infinitum_Galaxy_Sprint_LOOP", -13.8f),
        S("RACES", "Hawkland", 59, "XTREME_FORMULA_-_Neptune_Hawkland_LOOP", -11.1f), S("RACES", "Infinitum", 19, "InfinitumNew_Loop", -13.2f), S("RACES", "Kasei", 36, "tudd_kasei_8 main loop", -7.4f), S("RACES", "Krekenaria", 51, "XTREME_FORMULA_-_Saturn_Krekenaria_LOOP", -11.2f), S("RACES", "Luna Base", 27, "luna base xf main", -9.3f),
        S("RACES", "Mercury 2", 16, "mercury_2_main_loop_v2_-0dbwav", -11.0f), S("RACES", "Mercury 4", 18, "mercury_4_main_loop_v1_-0db", -10.3f), S("RACES", "Midnight Rally", 61, "XTREME FORMULA - Digiflow (Midnight Rally) NORMAL LAP", -10.8f), S("RACES", "Mobinaria", 54, "tudd_mobinaria_8_purged main loop", -10.9f), S("RACES", "Moon 4", 28, "moon_4_main_loop_v1.1_-0db", -8.6f),
        S("RACES", "Solar Hangar", 25, "XTREME_FORMULA_-_Moon_3_Solar_Hangar_LOOP", -12.2f), S("RACES", "Thunder Heights", 33, "XTREME_FORMULA_-_Uranus_Thunder_Heights_LOOP", -11.5f), S("RACES", "Tutorial Glide", 60, "XTREME_FORMULA_-_Tutorial_Glide_LOOP", -12.4f), S("RACES", "Twilight Cruise", 67, "XTREME FORMULA - Digiflow (Twilight Cruise) NORMAL LAP", -12.2f), S("RACES", "Venus 2", 21, "venus_2_main_loop_v2_-0db", -11.4f), S("RACES", "Zephyr Road", 22, "XTREME_FORMULA_-_Altitude_Zephyr_Road_LOOP", -13.2f),
        S("FINAL LAPS", "Aqua Twists", 44, "XTREME_FORMULA_-_Jupiter_Aqua_Twists_FINAL_LAP_LOOP", -10.9f), S("FINAL LAPS", "Brainfreeze Glacier Rally", 23, "XTREME_FORMULA_-_Brainfreeze_Glacier_Rally_FINAL_LAP", -13.4f), S("FINAL LAPS", "Cloud Lacus", 30, "XTREME FORMULA - Venus (Cloud Lacus) FINAL LAP LOOP", -10.6f), S("FINAL LAPS", "Cloud Lacus 2", 34, "xffinallap_loop_Full", -14.2f), S("FINAL LAPS", "Cosmic Turbine", 17, "XTREME_FORMULA_-_Mercury_3_FINAL_LAP_Cosmic_Turbine_MAIN_LOOP", -11.6f),
        S("FINAL LAPS", "First Stage", 20, "Xtreme Formula First Stage final lap loop", -12.2f), S("FINAL LAPS", "Frigid Metropolis", 43, "XTREME FORMULA - Jupiter (Frigid Metropolis) FINAL LAP LOOP", -10.3f), S("FINAL LAPS", "Frozen Giant", 50, "XTREME FORMULA - Uranus (Frozen Giant) FINAL LAP LOOP", -10.9f), S("FINAL LAPS", "Galaxy Sprint", 26, "XTREME_FORMULA_-_Space_Infinitum_Galaxy_Sprint_FINAL_LAP2", -13.3f),
        S("FINAL LAPS", "Hawkland", 59, "XTREME_FORMULA_-_Neptune_Hawkland_FINAL_LAP", -11.1f), S("FINAL LAPS", "Kasei", 36, "tudd_kasei_8 final lap loop", -8.0f), S("FINAL LAPS", "Krekenaria", 51, "XTREME_FORMULA_-_Saturn_Krekenaria_FINAL_LAP", -10.7f), S("FINAL LAPS", "Luna Base", 27, "luna base xf final lap", -9.6f), S("FINAL LAPS", "Mercury 2", 16, "mercury_2_final_lap_loop_v2_-0db", -9.7f), S("FINAL LAPS", "Mercury 4", 18, "mercury_4_final_lap_loop_v1_-0db", -9.6f),
        S("FINAL LAPS", "Midnight Rally", 61, "XTREME FORMULA - Digiflow (Midnight Rally) FINAL LAP", -10.4f), S("FINAL LAPS", "Mobinaria", 54, "tudd_mobinaria_8_purged final lap loop", -9.6f), S("FINAL LAPS", "Moon 4", 28, "moon_4_final_lap_loop_v1.1_-0db", -7.7f), S("FINAL LAPS", "Solar Hangar", 25, "XTREME_FORMULA_-_Moon_3_FINAL_LAP_Solar_Hangar_LOOP", -12.4f), S("FINAL LAPS", "Thunder Heights", 33, "XTREME_FORMULA_-_Uranus_Thunder_Heights_FINAL_LAP", -11.7f),
        S("FINAL LAPS", "Twilight Cruise", 67, "XTREME FORMULA - Digiflow (Twilight Cruise) FINAL LAP", -10.8f), S("FINAL LAPS", "Venus 2", 21, "venus_2_final_lap_loop_v2_-0db", -9.7f), S("FINAL LAPS", "Zephyr Road", 22, "XTREME_FORMULA_-_Altitude_Zephyr_Road_FINAL_LAP_", -12.7f),
        S("MENUS AND STORY", "Racer Select", 1, "racer_select_v1_loop", -12.3f), S("MENUS AND STORY", "Burn Day", 12, "XTREME FORMULA - Burn Day Theme LOOP", -12.6f), S("MENUS AND STORY", "Course Preview", 16, "XTREME FORMULA - Course Preview", -12.8f), S("MENUS AND STORY", "Results", 16, "XTREME_FORMULA_-_Results_R3_2.0_LOOP", -13.0f), S("MENUS AND STORY", "City Map", 11, "xf digiflow map early v8 loop", -15.9f), S("MENUS AND STORY", "City Map: Hollow", 7, "xf digiflow map hollow_6 - loop", -9.9f),
        S("MENUS AND STORY", "City Map: Intense", 7, "xf digiflow map intense v8 loop", -14.1f), S("MENUS AND STORY", "City Map: Tragic", 7, "xf digiflow map tragic_6 - loop", -8.1f), S("MENUS AND STORY", "Early Combat", 78, "xf earlycombat v_5 loop", -8.9f), S("MENUS AND STORY", "Overgrown", 81, "tudd_overgrown_v1_loop_-0db", -10.3f), S("MENUS AND STORY", "Factory", 84, "tudd-xf_factory_v1_loop_-0db", -10.5f), S("MENUS AND STORY", "Gravity", 92, "xf_gravity_loop_v1", -7.8f),
        S("MENUS AND STORY", "Wolfman's Cry", 90, "XTREME FORMULA - Wolfman's Cry LOOP", -10.8f), S("MENUS AND STORY", "Last Contact", 91, "XTREME FORMULA - Last Contact (The Survivor) LOOP", -12.7f), S("MENUS AND STORY", "Hidden Shadows", 102, "XTREME FORMULA - Tense (Plain Hidden Shadows) LOOP", -12.7f), S("MENUS AND STORY", "Confrontation", 97, "XTREME FORMULA - Confronting Cingul MAIN LOOP", -13.1f), S("MENUS AND STORY", "Singularity 1", 93, "XTREME FORMULA - Singularity (Final Boss Phase 1) LOOP", -13.9f),
        S("MENUS AND STORY", "Singularity 2", 94, "XTREME FORMULA - Singularity (Final Boss Phase 2) LOOP", -13.4f), S("MENUS AND STORY", "Singularity 3", 95, "XTREME FORMULA - Singularity (Final Boss Phase 3) LOOP", -12.2f), S("MENUS AND STORY", "Finale", 96, "xf_final_4_loop", -9.8f),
    };
    const int MusicPage = 4; static bool jukeOn, songGrid, songBusy; static int songX, songY; static int[] songTop = new int[4]; static Song nowSong, tail; static readonly AudioSource[] juke = new AudioSource[4]; static AudioSource jukeA { get { return juke[0]; } } static AudioSource jukeB { get { return juke[1]; } } static double songEnd, tailAt; static bool inTail, following; static double testLen;   // two decks: the song, and the final lap version that may follow it
    static readonly List<Song> played = new List<Song>(); static readonly System.Random dice = new System.Random();
    static ConfigEntry<int> JukeBlend, JukeMix, JukeVolume, JukeRepeats, JukeSource; static ConfigEntry<bool> JukeShuffle, JukeJoin, JukeFollow; static ConfigEntry<string> JukeList; static HashSet<string> mine = new HashSet<string>();
    static string[] songGroups; static List<List<Song>> songColumns;
    static string LogName(Song s) { return s != null && s.path != null ? "own song" : SongName(s); }   // what somebody listens to is nobody's business in a log that gets sent around
    static float wakeAt;
    static string SongName(Song s) { return s == null ? "" : s.title + (s.group == "FINAL LAPS" ? " (final lap)" : ""); }
    static Song Pair(Song s) { var p = s == null ? null : pairs.FirstOrDefault(q => q.a == s); return p == null || p.b.missing ? null : p.b; }
    static bool FollowNow { get { var m = RaceManager.CurrentRaceManager; return JukeFollow.Value && !practiceSolo && m != null && m.MusicMain != null; } }
    // Only in races: the player waits through the look at the track, plays from the moment the race music would start, and hands back when the results music starts.
    static ConfigEntry<bool> RaceOnly; static bool jukeResting; static float restAt = -99; static Song nextUp; static bool JukeLive { get { return jukeOn && !jukeResting; } }
    static bool RaceMusicTime { get { var m = RaceManager.CurrentRaceManager; return m != null && m.MusicMain != null && !m.CoursePreviewON && (m.MusicMain.activeSelf || m.MusicLastlap != null && m.MusicLastlap.activeSelf) && !(m.ResultsMusic != null && m.ResultsMusic.activeSelf) && !(m.PlayerCar1 != null && (m.PlayerCar1.Disqualified || m.PlayerCar1.RaceComplete)); } }
    static void WatchRest()
    { if (nmLive) return;
        if (!jukeOn) { jukeResting = false; nextUp = null; return; } bool here = !RaceOnly.Value || hearing || RaceMusicTime;
        if (!here && !jukeResting && !songBusy) { jukeResting = true; restAt = Time.unscaledTime; nextUp = null; MusicApply(); I.W("music player: waiting for a race"); }
        if (jukeResting && nowSong != null && Time.unscaledTime - restAt > RestFade) { StopJuke(); nowSong = nowItem = null; }
        if (here && jukeResting && !songBusy) { jukeResting = false; var s = nextUp ?? NextSong(true); nextUp = null; MusicApply(); I.StartCoroutine(I.JukePlay(s)); return; }
        var m = RaceManager.CurrentRaceManager; if (jukeResting && nextUp == null && !songBusy && nowSong == null && m != null && m.CoursePreviewON && Time.timeSinceLevelLoad > 4f) { nextUp = NextSong(true); if (nextUp != null) I.StartCoroutine(I.FetchAhead(nextUp)); }   // gets the first song ready while the track is being shown, so the start does not stutter
    }
    const float RestFade = 0.8f;
    static bool Loading { get { return travelling || SceneManager.GetActiveScene().name == "LOADING SCREEN"; } }
    IEnumerator FetchAhead(Song s) { songBusy = true; while (Loading) yield return null; yield return FetchSong(Track(s)); if (s.pr != null) yield return FetchSong(s.pr.b); songBusy = false; }
    static bool FinalLap { get { var m = RaceManager.CurrentRaceManager; return m != null && m.MusicLastlap != null && m.MusicLastlap.activeSelf; } }
    // What can be played next: single tracks, and pairs, which are one entry that plays both of its tracks.
    static List<Song> Queue
    {
        get
        {
            List<Song> l; bool both = JukeJoin.Value || FollowNow; var whole = pairs.Where(q => !q.a.missing && PairShown(q)).ToList(); if (JukeSource.Value == 1) l = whole.Where(q => mine.Contains(q.Item.loop)).Select(q => q.Item).Concat(songs.Where(q => !q.missing && SongShown(q) && mine.Contains(q.loop))).ToList();
            else { var from = songs.Where(q => !q.missing && SongShown(q) && (JukeSource.Value == 0 || q.path != null)).ToList(); if (!both) l = from; else { whole = whole.Where(q => from.Contains(q.a)).ToList(); var used = new HashSet<Song>(whole.SelectMany(q => new[] { q.a, q.b })); l = whole.Select(q => q.Item).Concat(from.Where(q => !used.Contains(q))).ToList(); } }
            if (FollowNow && RacePairs.Value && l.Any(q => q.pr != null)) l = l.Where(q => q.pr != null).ToList(); return l;   // a track that cannot change on the last lap is left out if the player wants that, unless there are no others
        }
    }
    static Song nowItem; static ConfigEntry<bool> ListKnowsPairs, RacePairs;
    static bool IsReady(Song q) { return q.pr == null ? q.b != null || q.path != null : IsReady(q.pr.a) && IsReady(q.pr.b); }
    // Playlists from before had only songs, and those with a final lap version played both: keep them sounding the same.
    static void UpgradePlaylist() { if (ListKnowsPairs.Value) return; ListKnowsPairs.Value = true; if (!JukeJoin.Value) return; foreach (var p in pairs) if (mine.Remove(p.a.loop)) mine.Add(p.Item.loop); SaveMine(); }

    static void SetupJukebox(ConfigFile cfg, Harmony h)
    {
        JukeVolume = cfg.Bind("Music player", "Volume", 40, new ConfigDescription("Volume of the music player, in percent.", new AcceptableValueRange<int>(0, 100))); JukeRepeats = cfg.Bind("Music player", "TimesThrough", 2, new ConfigDescription("How often a song goes round before the next one.", new AcceptableValueRange<int>(1, 10)));
        JukeBlend = cfg.Bind("Music player", "How", 0, new ConfigDescription("0 replaces the game's music and leaves all other sound alone, 1 puts the music in front of everything.", new AcceptableValueRange<int>(0, 1))); JukeMix = cfg.Bind("Music player", "MixVolume", 100, new ConfigDescription("Volume when it replaces the game's music. 100 is as loud as the game's own.", new AcceptableValueRange<int>(0, 150)));
        JukeJoin = cfg.Bind("Music player", "JoinFinalLaps", true, "Plays a race song and its final lap version after each other as one full song."); JukeFollow = cfg.Bind("Music player", "FollowTheRace", false, "In a race, stays on one song and changes to its final lap version on the last lap.");
        JukeShuffle = cfg.Bind("Music player", "Shuffle", true, "Plays songs in a random order."); JukeSource = cfg.Bind("Music player", "Plays", 0, new ConfigDescription("0 all songs, 1 only the playlist, 2 only your own music.", new AcceptableValueRange<int>(0, 2))); JukeList = cfg.Bind("Music player", "Playlist", "", "Written by the mod: the songs in your playlist.");
        SetupPairs(cfg); ListKnowsPairs = cfg.Bind("Music player", "PlaylistKnowsPairs", false, "Written by the mod."); gameSongs = songs; SetupPlaylists(cfg); SortSongs();
        // Opening a scene just to read its songs must not run the parts that touch saves or the story.
        foreach (var t in new[] { typeof(SaveData), typeof(StoryData), typeof(ForceStoryMode), typeof(RaceManager) }) I.Patch(h, t, "Awake", nameof(NotWhileReading), null);
        Action<Row> add = r => { r.page = MusicPage; rows.Add(r); };
        add(new Row { section = "MUSIC PLAYER", label = "Play", help = "Plays the game's songs or your own instead of the usual music.", value = () => jukeResting ? "WAITING FOR A RACE" : jukeOn ? "PLAYING" : "OFF", change = d => JukeSwitch(d > 0), press = () => JukeSwitch(!jukeOn), reset = () => JukeSwitch(false) });
        add(new Row { section = "MUSIC PLAYER", label = "Now playing", help = "The current song. Left and right skip to the previous or next one.", value = () => songBusy ? "LOADING..." : jukeOn && nowSong != null ? SongName(inTail && tail != null ? tail : nowSong).ToUpper() : "NOTHING", change = d => { if (jukeOn) JukeSkip(d > 0); }, press = () => { if (jukeOn) JukeSkip(true); } });
        add(new Row { section = "MUSIC PLAYER", label = "Game sounds", help = "The volume of engines and effects while the music player is on.", value = () => blendNames[JukeBlend.Value], change = d => SetBlend(1 - JukeBlend.Value), press = () => SetBlend(1 - JukeBlend.Value), reset = () => SetBlend(0) });
        add(new Row { section = "MUSIC PLAYER", label = "Volume", help = "The volume of the music player.", value = () => (JukeBlend.Value == 0 ? JukeMix : JukeVolume).Value + "%", change = d => { var e = JukeBlend.Value == 0 ? JukeMix : JukeVolume; e.Value = Mathf.Clamp(e.Value + d * 5, 0, JukeBlend.Value == 0 ? 150 : 100); }, reset = () => { if (JukeBlend.Value == 0) JukeMix.Value = 100; else JukeVolume.Value = 40; }, type = v => { if (JukeBlend.Value == 0) JukeMix.Value = v; else JukeVolume.Value = Mathf.Min(100, v); }, min = 0, max = 150 });
        RaceOnly = cfg.Bind("Music player", "OnlyInRaces", false, "Only plays during races. Everywhere else, you hear the game's own music.");
        add(new Row { section = "MUSIC PLAYER", label = "Where it plays", help = "ONLY IN RACES: everywhere else you hear the game's own music.", value = () => whereNames[RaceOnly.Value ? 1 : 0], change = d => RaceOnly.Value = !RaceOnly.Value, press = () => RaceOnly.Value = !RaceOnly.Value, reset = () => RaceOnly.Value = false });
        add(new Row { section = "MUSIC PLAYER", label = "Shuffle", help = "Plays songs in random order. Every song plays once before any repeats.", value = () => JukeShuffle.Value ? "ON" : "OFF", change = d => JukeShuffle.Value = d > 0, press = () => JukeShuffle.Value = !JukeShuffle.Value, reset = () => JukeShuffle.Value = true });
        add(new Row { section = "MUSIC PLAYER", label = "Plays per song", help = "How many times each song plays before the next one starts. Your own songs always play once.", value = () => JukeRepeats.Value + "x", change = d => { JukeRepeats.Value = Mathf.Clamp(JukeRepeats.Value + d, 1, 10); SetSongEnd(); }, reset = () => { JukeRepeats.Value = 2; SetSongEnd(); } });
        add(new Row { section = "FINAL LAPS", label = "Play pairs together", help = "Plays both songs of a pair back to back. Doesn't affect playlists.", value = () => JukeJoin.Value ? "ON" : "OFF", change = d => JukeJoin.Value = d > 0, press = () => JukeJoin.Value = !JukeJoin.Value, reset = () => JukeJoin.Value = true });
        add(new Row { section = "FINAL LAPS", label = "Follow the race", help = "One song plays for the whole race and switches to its partner on the final lap, like in the original game.", value = () => JukeFollow.Value ? "ON" : "OFF", change = d => JukeFollow.Value = d > 0, press = () => JukeFollow.Value = !JukeFollow.Value, reset = () => JukeFollow.Value = false });
        add(new Row { section = "FINAL LAPS", label = "Song pairs", help = "Shows which song each song switches to on the final lap. Change the pairs or create your own.", value = () => ShownPairs.Count + (PairStore.Value == "" ? " PAIRS" : " PAIRS (CHANGED)"), press = () => { pairGrid = true; pairY = pairX = pairTop = 0; pairSaid = null; } });
        RacePairs = cfg.Bind("Music player", "OnlyPairsInRaces", true, "With FollowTheRace on: only songs with a pair play in races.");
        add(new Row { section = "IN RACES", label = "Songs in races", hide = () => !JukeFollow.Value, help = "ONLY PAIRS: only songs that change on the final lap. PAIRS AND SINGLES: all songs, but single ones don't change.", value = () => raceNames[RacePairs.Value ? 0 : 1], change = d => RacePairs.Value = !RacePairs.Value, press = () => RacePairs.Value = !RacePairs.Value, reset = () => RacePairs.Value = true });
        PlaylistRows(add);
        add(new Row { section = "SONGS", label = "Song list", help = "Listen to every song and add the ones you like to a playlist.", value = () => songs.Count(SongShown) + " SONGS", press = () => songGrid = true }); SetupSongSpoilers(cfg);
    }
    static readonly string[] whereNames = { "EVERYWHERE", "ONLY IN RACES" };
    static readonly string[] raceNames = { "ONLY PAIRS", "PAIRS AND SINGLES" };
    static readonly string[] blendNames = { "AS USUAL", "TURNED DOWN" };
    static void SetBlend(int v) { JukeBlend.Value = v; RouteJuke(); MusicApply(); }
    static bool JukeFront { get { return JukeLive && JukeBlend.Value == 1; } }
    // Replacing the music goes through the game's own music channel, so its volumes, and the muffled sound in thin air, work on these songs too.
    static void RouteJuke() { if (jukeA == null) return; var game = Music.Manager == null || Music.Manager.loop_a == null ? null : Music.Manager.loop_a.outputAudioMixerGroup; foreach (var q in juke) q.outputAudioMixerGroup = JukeBlend.Value == 0 ? game : null; }
    static bool quietMade; static void QuietGameMusic() { var m = Music.Manager; if (m == null || m.intro_a == null || m.loop_a == null) return; bool quiet = JukeLive; if (!quiet && !quietMade) return; quietMade = quiet; if (m.loop_a.mute != quiet) m.loop_a.mute = quiet; if (m.intro_a.mute != quiet) m.intro_a.mute = quiet; }
    static bool NotWhileReading(Component __instance) { if (!hushAll && !hushScene) return true; var from = __instance.gameObject.scene; return !(hushScene && from.name == "MENU - CAR SELECT" || hushAll && (readScene < 0 || from.buildIndex == readScene && from != SceneManager.GetActiveScene())); }   // only in the scene that is just being read: a track the game loads at the same moment has to start up normally
    static void JukeSwitch(bool on) { if (nmLive) { NetListen.Value = false; nmWasOn = false; StopRoomMusic(); if (!on) { Toast("ONLINE", "Room music is off for you. Turn it on again on the room page."); return; } } if (on == jukeOn) return; if (on && Queue.Count == 0) { Toast("INFO", JukeSource.Value == 2 ? "Your music folder is empty. Add songs first." : "Your playlist is empty. Add songs first."); return; } jukeOn = on; jukeResting = false; if (on && RaceOnly.Value && !RaceMusicTime) { jukeResting = true; played.Clear(); } else if (on) { played.Clear(); I.StartCoroutine(I.JukePlay(NextSong(true))); } else { StopJuke(); nowSong = nowItem = null; } MusicApply(); }
    static void StopJuke() { foreach (var q in juke) if (q != null) q.Stop(); inTail = false; }
    static Song NextSong(bool forward)
    {
        var q = Queue; if (q.Count == 0) return null; if (!forward && played.Count > 1) { played.RemoveAt(played.Count - 1); var p = played[played.Count - 1]; played.RemoveAt(played.Count - 1); return p; }
        if (!forward && JukeShuffle.Value && nowItem != null) { played.Clear(); return nowItem; }   // nothing before it: from the start again
        if (!JukeShuffle.Value) { int i = q.IndexOf(nowItem); return q[((i < 0 ? (forward ? 0 : q.Count - 1) : i + (forward ? 1 : -1)) + q.Count) % q.Count]; }
        var left = q.Where(s => !played.Contains(s)).ToList(); if (left.Count == 0) { played.Clear(); left = q.Where(s => s != nowItem || q.Count == 1).ToList(); }
        // In a race, prefer a song that is already in memory: fetching one can make the picture hitch.
        var ready = left.Where(IsReady).ToList(); if (!CalmMoment && ready.Count > 0) left = ready; return left[dice.Next(left.Count)];
    }
    static bool CalmMoment { get { return menuOpen || SceneManager.GetActiveScene().name.StartsWith("MENU"); } }
    static void JukeSkip(bool forward) { if (nmLive) return; if (!songBusy && !jukeResting) I.StartCoroutine(I.JukePlay(NextSong(forward))); }

    IEnumerator FetchSong(Song s)
    {
        if (s != null && s.old && s != nowSong && s != tail) { s.old = false; if (s.b != null) Destroy(s.b); s.a = s.b = null; }   // the file has been replaced
        if (s == null || s.b != null || s.missing) yield break; if (s.path != null) { yield return FetchOwn(s); yield break; }
        bool read = false; yield return ReadScene(s.scene, scene => { read = true; var roots = scene.GetRootGameObjects(); foreach (var m in roots.SelectMany(q => q.GetComponentsInChildren<MusicPlayer>(true))) KeepSong(m.Intro, m.Loop); foreach (var m in roots.SelectMany(q => q.GetComponentsInChildren<SpecialDaySettings>(true))) KeepSong(m.NewIntro, m.NewLoop); });
        if (s.b == null && read) { s.missing = true; W("song not found: " + (s.path != null ? "own song" : s.title) + " in scene " + s.scene); }
    }
    static void KeepSong(AudioClip intro, AudioClip loop) { if (loop == null) return; foreach (var s in songs) if (s.loop == loop.name && s.b == null) { s.b = loop; s.a = intro == loop ? null : intro; } }
    static double LoopOf(Song s) { return testLen > 0 ? testLen : (double)s.b.samples / s.b.frequency; }
    static double IntroOf(Song s) { return s.a == null ? 0 : testLen > 0 ? Math.Min(1, (double)s.a.samples / s.a.frequency) : (double)s.a.samples / s.a.frequency; }
    static void Ready(AudioClip c) { if (c != null && c.loadState != AudioDataLoadState.Loaded) { Lately("song opened"); c.LoadAudioData(); } }
    // Starts a song on one of the two decks at an exact moment, so one can follow the other without a gap.
    static double StartDeck(int deck, Song s, double at) { var a = juke[deck * 2]; var b = juke[deck * 2 + 1]; a.Stop(); b.Stop(); a.clip = s.a; b.clip = s.b; double loopAt = at + IntroOf(s); if (s.a != null) { a.PlayScheduled(at); if (testLen > 0) a.SetScheduledEndTime(loopAt); } b.loop = s.path == null || following; b.PlayScheduled(loopAt); return loopAt; }
    static void MakeDecks()
    {
        if (jukeA == null) { var go = new GameObject("XF music player") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go); for (int i = 0; i < juke.Length; i++) { var q = juke[i] = go.AddComponent<AudioSource>(); q.playOnAwake = false; q.spatialBlend = 0; q.ignoreListenerPause = true; q.priority = 0; q.loop = i % 2 == 1; } }
    }
    IEnumerator JukePlay(Song item)
    {
        if (item == null && jukeOn && !songBusy && !nmLive && Queue.Count == 0) { JukeSwitch(false); Toast("INFO", "No songs left to play, so the music player is off."); } if (item == null || songBusy || nmLive) yield break; var s = item.pr == null ? item : item.pr.a; songBusy = true; while (Loading) yield return null; float from = Time.realtimeSinceStartup;
        MakeDecks();
        yield return FetchSong(s); var final = item.pr != null && !hearing ? item.pr.b : null; if (final != null) yield return FetchSong(final); songBusy = false; if (!JukeLive) yield break; if (s.b == null) { JukeSkip(true); yield break; }
        StopJuke(); RouteJuke(); Ready(s.a); Ready(s.b); tail = final != null && final.b != null ? final : null; if (tail != null) { Ready(tail.a); Ready(tail.b); } nowSong = s; nowItem = item; played.Add(item); if (played.Count > 200) played.RemoveAt(0); following = FollowNow && !hearing;
        songStart = StartDeck(0, s, AudioSettings.dspTime + 0.25); SetSongEnd(); W("music player: " + LogName(s) + (tail == null ? "" : following ? " (following the race)" : " (with its final lap version)") + " after " + (Time.realtimeSinceStartup - from).ToString("F2") + " s"); MusicApply();
    }
    static float busyFrom; static double songStart;
    static void SetSongEnd()
    {
        if (nmLive || nowSong == null || nowSong.b == null || inTail) return; double end = songStart + LoopOf(nowSong) * Rounds(nowSong), now = AudioSettings.dspTime; while (end < now + 0.3) end += LoopOf(nowSong);
        if (following && tail != null) { songEnd = double.MaxValue; juke[2].Stop(); juke[3].Stop(); juke[1].SetScheduledEndTime(now + 1e7); return; }   // the race decides
        if (tail == null) { songEnd = end; return; } tailAt = end; juke[1].SetScheduledEndTime(end); songEnd = StartDeck(1, tail, end) + LoopOf(tail) * Rounds(tail);
    }
    static float SongLevel(Song s, float v) { return Mathf.Min(1, v * v * Mathf.Pow(10f, (EvenLevel - s.loud) / 20f)); }
    static void UpdateJukebox()
    {
        if (!songBusy) busyFrom = Time.unscaledTime; else if (Time.unscaledTime - busyFrom > 90f) { songBusy = false; W0("music player: getting a song took too long, going on"); }   // whatever went wrong there, the player must not stay stuck
        WatchMusicFolder(); WatchSongSpoilers(); if (hearing && !songGrid && !pairGrid) EndHearing(); WatchRest(); QuietGameMusic(); if (JukeLive && !nmLive && !songBusy && !hearing && !Loading && nowSong == null && Time.unscaledTime > wakeAt) { wakeAt = Time.unscaledTime + 3f; JukeSkip(true); }   /* switched on while a song was still being fetched */ if (!jukeOn || jukeB == null || nowSong == null) return; double now = AudioSettings.dspTime;
        if (!nmLive && !songBusy && !hearing && FollowNow != following) { if (FollowNow) { JukeSkip(true); return; } following = false; if (inTail) { double len = LoopOf(tail), first = tailAt + IntroOf(tail); songEnd = first + Math.Ceiling((now - first) / len) * len; } else SetSongEnd(); }   // a race begins with a fresh song, and afterwards things go on as usual
        if (following && !inTail && tail != null && FinalLap) { tailAt = now + 0.08; StartDeck(1, tail, tailAt); inTail = true; I.W("music player: final lap, changing to " + LogName(tail)); } else if (!following && tail != null && !inTail && now >= tailAt && songEnd != double.MaxValue) inTail = true;
        double left = songEnd - now; float fade = Mathf.Clamp01((float)(left + 3.0) / 3f), v = JukeBlend.Value == 0 ? Mathf.Sqrt(JukeMix.Value / 100f) : JukeVolume.Value / 100f, main = following && inTail ? Mathf.Clamp01(1f - (float)(now - tailAt) / 0.7f) : 1f;
        if (jukeResting) fade *= Mathf.Clamp01(1 - (Time.unscaledTime - restAt) / RestFade); juke[0].volume = juke[1].volume = SongLevel(nowSong, v) * (jukeResting ? fade : 1f) * main * (tail == null ? fade : 1f); if (tail != null) juke[2].volume = juke[3].volume = SongLevel(tail, v) * fade; if (following && inTail && main <= 0 && juke[1].isPlaying) { juke[0].Stop(); juke[1].Stop(); }
        if (left < (juke[inTail ? 3 : 1].loop ? -3.0 : -0.4) && !songBusy) JukeSkip(true);
    }

    static Song PickedSong { get { var c = songColumns[songX]; if (c.Count == 0) { songX = 1; songY = 0; c = songColumns[1]; } return c[Mathf.Min(songY, c.Count - 1)]; } }
    static void MoveSong(int dx, int dy) { if (dy == 0 && Input.mouseScrollDelta.y != 0) dy = Input.mouseScrollDelta.y > 0 ? -1 : 1; if (dx != 0) { int c0 = pairStep == 0 ? 0 : 1, cn = songColumns.Count - c0; for (int z = 0; z < cn; z++) { songX = c0 + (songX - c0 + dx + cn) % cn; if (songColumns[songX].Count > 0) break; } songY = Mathf.Min(songY, songColumns[songX].Count - 1); } if (dy != 0) { int n = songColumns[songX].Count; if (n == 0) { var filled = PickedSong; n = songColumns[songX].Count; } if (dy < 0 && pairStep == 0 && Mathf.Min(songY, n - 1) == 0) { songHead = true; songY = 0; return; } songY = (Mathf.Min(songY, n - 1) + dy + n) % n; } }
    static Song Track(Song q) { return q == null || q.pr == null ? q : q.pr.a; }
    static void ToggleSong(Song s) { if (!mine.Remove(s.loop)) mine.Add(s.loop); SaveMine(); }
    static void PlaySong(Song s) { if (songBusy) return; jukeOn = true; jukeResting = false; I.StartCoroutine(I.JukePlay(s)); }
    static void PressSong(Song s) { if (pairStep != 0) ChoosePick(s); else ToggleSong(s); }
    static bool UpdateSongs(float x, float y, bool ok, bool back, bool hear, bool all, bool pair)
    {
        if (!songGrid) return false; if (back) { if (pairStep != 0) EndPick(); else songGrid = songHead = false; return true; } if (songHead) return UpdateHead(HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), HoldStep(navY, y), ok, all); MoveSong(HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), HoldStep(navY, y)); if (hear) { if (PickedSong.pr != null) HearPair(PickedSong.pr); else Hear(PickedSong); } if (ok) { PressSong(PickedSong); return true; } if (pairStep != 0) return true; if (pair) { PairFromList(PickedSong); return true; }
        if (all) { var c = songColumns[songX]; bool every = c.All(q => mine.Contains(q.loop)); foreach (var s in c) if (every) mine.Remove(s.loop); else mine.Add(s.loop); SaveMine(); } return true;
    }
    void DrawSongs(float u, Color accent, Color dim)
    {
        int fit = Mathf.Clamp((int)((Screen.height / u - 192) / 31), 6, songColumns.Max(q => q.Count)); float w = Mathf.Min(Screen.width - 48 * u, (songColumns.Count > 4 ? 1840 : 1640) * u), left = (Screen.width - w) / 2f, line = 31 * u, col = (w - 32 * u) / songColumns.Count, h = 176 * u + fit * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f);
        Fill(new Rect(left, top, w, h), Back(0.95f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 32 * u), pairStep == 1 ? "PICK A SONG" : pairStep == 2 ? "WHAT DOES " + SongName(pairFirst).ToUpper() + " TURN INTO?" : "SONGS", Color.white, TextAnchor.MiddleLeft, 21 * u, true); Draw(new Rect(left, top + 12 * u, w - 24 * u, 32 * u), "", dim, TextAnchor.MiddleRight, 16 * u);
        if (pairStep == 0)
        {
            var name = new Rect(left + w - 420 * u, top + 12 * u, 396 * u, 32 * u); Fill(name, songHead ? Chosen(0.4f) : new Color(1, 1, 1, 0.1f)); bool naming = typing != null && typing == renameRow; Draw(name, naming ? typed == "" ? "TYPE A NAME..." : typed + (Time.unscaledTime % 1f < 0.5f ? "|" : " ") : ListName(Current), naming ? accent : Color.white, TextAnchor.MiddleCenter, 17 * u, true); headRow.valueAt = new Rect(name.x, name.yMax + 46 * u, name.width, name.height); headLeft = name.x; Hot(name, () => songHead = true, () => OpenChoices(headRow)); Draw(new Rect(name.x - 212 * u, name.y, 200 * u, name.height), "PLAYLIST", dim, TextAnchor.MiddleRight, 15 * u);
            foreach (int side in new[] { -1, 1 }) { int d = side; var a = new Rect(d < 0 ? name.x : name.xMax - 38 * u, name.y, 38 * u, name.height); if (songLists.Count > 1) { Fill(a, new Color(1, 1, 1, 0.14f)); Draw(a, d < 0 ? "<" : ">", Color.white, TextAnchor.MiddleCenter, 18 * u, true); Hot(a, null, () => UseList(ListNow.Value + d)); } }
        }
        for (int x = pairStep == 0 ? 0 : 1; x < songColumns.Count; x++)
        {
            float cx = left + 16 * u + x * col; Draw(new Rect(cx + 8 * u, top + 50 * u, col, 26 * u), x == 0 ? "PAIRS" : songGroups[x], x == songX ? Color.white : accent, TextAnchor.MiddleLeft, 15 * u, true); if (x == 1) Flat(new Rect(cx - 5 * u, top + 52 * u, 2 * u, 26 * u + fit * line), new Color(1, 1, 1, 0.3f)); int count = songColumns[x].Count, at = Mathf.Max(0, x == songX ? Mathf.Min(songY, count - 1) : songTop[x]); songTop[x] = Mathf.Clamp(songTop[x], Mathf.Max(0, at - fit + 1), Mathf.Min(at, Mathf.Max(0, count - fit))); int from = songTop[x]; if (count > fit) Draw(new Rect(cx, top + 50 * u, col - 14 * u, 26 * u), (from + 1) + " to " + (from + fit) + " of " + count, dim, TextAnchor.MiddleRight, 13 * u);
            for (int y = from; y < Mathf.Min(count, from + fit); y++)
            {
                var s = songColumns[x][y]; bool me = s == PickedSong && !songHead, inList = mine.Contains(s.loop), on = jukeOn && (s.pr != null ? nowItem == s || HeardPair(s.pr) : nowSong == s && (nowItem == null || nowItem.pr == null)); var r = new Rect(cx, top + 80 * u + (y - from) * line, col - 8 * u, line - 4 * u); Fill(r, me ? Chosen(0.34f) : on ? new Color(0.26f, 0.46f, 0.82f, 0.6f) : new Color(1, 1, 1, 0.05f));
                var box = new Rect(r.x + 6 * u, r.y + 5 * u, r.height - 10 * u, r.height - 10 * u); Flat(box, new Color(0.78f, 0.81f, 0.87f)); Flat(new Rect(box.x + 2 * u, box.y + 2 * u, box.width - 4 * u, box.height - 4 * u), new Color(0.05f, 0.06f, 0.09f)); if (inList) Fill(new Rect(box.x + 3 * u, box.y + 3 * u, box.width - 6 * u, box.height - 6 * u), accent);
                Draw(new Rect(r.x + r.height + 4 * u, r.y, r.width - r.height - 8 * u, r.height), s.pr == null ? s.title + (on ? "   PLAYING" : "") : PairTitle(s.pr) + (on ? "   PLAYING" : ""), s.missing ? new Color(0.5f, 0.5f, 0.55f) : me || on ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 15 * u, me);
                int hx = x, hy = y; Hot(r, () => { songX = hx; songY = hy; songHead = false; }, () => PressSong(s)); if (me) { var b = new Rect(r.xMax - 58 * u, r.y, 58 * u, r.height); Fill(b, new Color(1, 1, 1, 0.2f)); Draw(b, (s.pr != null ? HeardPair(s.pr) : Heard(s)) ? "STOP" : "LISTEN", Color.white, TextAnchor.MiddleCenter, 13 * u, true); Hot(b, null, () => { if (s.pr != null) HearPair(s.pr); else Hear(s); }); }
            }
        }
        float fy = top + h - 76 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); Draw(new Rect(left + 24 * u, fy + 8 * u, w - 48 * u, 26 * u), pairSaid != null && Time.unscaledTime - pairSaidAt < 5f ? pairSaid : typing != null ? "Type a name for this playlist, then press Enter. Esc keeps the old one." : songHead ? "The playlist you're adding to. Choose another one or create a new one." : pairStep != 0 ? "Pick any song. You can listen to the change in the list of pairs." : PickedSong.pr != null ? "A pair: plays " + SongName(PickedSong.pr.a) + ", then " + SongName(PickedSong.pr.b) + ". With \"Follow the race\" it changes on the final lap." : "A single song: plays by itself." + (Pair(PickedSong) != null ? " If you want it to change on the final lap, add its pair on the left instead." : ""), Color.white, TextAnchor.MiddleLeft, 15 * u);
        Keys(new Rect(left + 24 * u, fy + 42 * u, w - 48 * u, 24 * u), songHead ? "A / Enter: choose a playlist    Y / R: rename" + (songLists.Count > 1 ? "    L1 R1 / Q E: next" : "") + "    B / Esc: back" : pairStep != 0 ? "A / Enter: choose this song    X / C: listen    B / Esc: back" : "A / Enter: add to playlist or remove    X / C: listen    R2 / F: set its final lap song    Y / R: add or remove column" + (songLists.Count > 1 ? "    L1 R1 / Q E: playlist" : "") + "    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
        DrawChoices(headLeft - 8 * u, 0, u, accent, dim);
    }
}
