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
    class Song { public string title, group, loop; public int scene; public float loud; public AudioClip a, b; public bool missing; public string path; public SongPair pr; }   // path: only for the player's own files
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
        add(new Row { section = "MUSIC PLAYER", label = "Play", help = "Plays the game's songs or your own, instead of the usual music.", value = () => jukeResting ? "WAITING FOR A RACE" : jukeOn ? "PLAYING" : "OFF", change = d => JukeSwitch(d > 0), press = () => JukeSwitch(!jukeOn), reset = () => JukeSwitch(false) });
        add(new Row { section = "MUSIC PLAYER", label = "Now playing", help = "The current song. Left and right skip to the previous or next one.", value = () => songBusy ? "LOADING..." : jukeOn && nowSong != null ? SongName(inTail && tail != null ? tail : nowSong).ToUpper() : "NOTHING", change = d => { if (jukeOn) JukeSkip(d > 0); }, press = () => { if (jukeOn) JukeSkip(true); } });
        add(new Row { section = "MUSIC PLAYER", label = "Game sounds", help = "How loud engines and effects are while the music player is on.", value = () => blendNames[JukeBlend.Value], change = d => SetBlend(1 - JukeBlend.Value), press = () => SetBlend(1 - JukeBlend.Value), reset = () => SetBlend(0) });
        add(new Row { section = "MUSIC PLAYER", label = "Volume", help = "How loud the music player is.", value = () => (JukeBlend.Value == 0 ? JukeMix : JukeVolume).Value + "%", change = d => { var e = JukeBlend.Value == 0 ? JukeMix : JukeVolume; e.Value = Mathf.Clamp(e.Value + d * 5, 0, JukeBlend.Value == 0 ? 150 : 100); }, reset = () => { if (JukeBlend.Value == 0) JukeMix.Value = 100; else JukeVolume.Value = 40; }, type = v => { if (JukeBlend.Value == 0) JukeMix.Value = v; else JukeVolume.Value = Mathf.Min(100, v); }, min = 0, max = 150 });
        RaceOnly = cfg.Bind("Music player", "OnlyInRaces", false, "Plays only during races, and leaves the game's own music alone everywhere else.");
        add(new Row { section = "MUSIC PLAYER", label = "Where it plays", help = "ONLY IN RACES: everywhere else you hear the game's own music.", value = () => whereNames[RaceOnly.Value ? 1 : 0], change = d => RaceOnly.Value = !RaceOnly.Value, press = () => RaceOnly.Value = !RaceOnly.Value, reset = () => RaceOnly.Value = false });
        add(new Row { section = "MUSIC PLAYER", label = "Shuffle", help = "Plays songs in random order. Every song plays once before any repeats.", value = () => JukeShuffle.Value ? "ON" : "OFF", change = d => JukeShuffle.Value = d > 0, press = () => JukeShuffle.Value = !JukeShuffle.Value, reset = () => JukeShuffle.Value = true });
        add(new Row { section = "MUSIC PLAYER", label = "Plays per song", help = "How often each song plays before the next one starts. Your own songs always play once.", value = () => JukeRepeats.Value + "x", change = d => { JukeRepeats.Value = Mathf.Clamp(JukeRepeats.Value + d, 1, 10); SetSongEnd(); }, reset = () => { JukeRepeats.Value = 2; SetSongEnd(); } });
        add(new Row { section = "FINAL LAPS", label = "Play pairs together", help = "Plays both songs of a pair one after the other. Does not affect playlists.", value = () => JukeJoin.Value ? "ON" : "OFF", change = d => JukeJoin.Value = d > 0, press = () => JukeJoin.Value = !JukeJoin.Value, reset = () => JukeJoin.Value = true });
        add(new Row { section = "FINAL LAPS", label = "Follow the race", help = "One song plays for the whole race and changes to its partner on the final lap, like in the original game.", value = () => JukeFollow.Value ? "ON" : "OFF", change = d => JukeFollow.Value = d > 0, press = () => JukeFollow.Value = !JukeFollow.Value, reset = () => JukeFollow.Value = false });
        add(new Row { section = "FINAL LAPS", label = "Song pairs", help = "Shows which song changes into which on the final lap. Change the pairs or make your own.", value = () => ShownPairs.Count + (PairStore.Value == "" ? " PAIRS" : " PAIRS (CHANGED)"), press = () => { pairGrid = true; pairY = pairX = pairTop = 0; pairSaid = null; } });
        RacePairs = cfg.Bind("Music player", "OnlyPairsInRaces", true, "With FollowTheRace on: only songs with a pair play in races.");
        add(new Row { section = "IN RACES", label = "Songs in races", hide = () => !JukeFollow.Value, help = "ONLY PAIRS: only songs that change on the final lap. PAIRS AND SINGLES: all songs, but single ones do not change.", value = () => raceNames[RacePairs.Value ? 0 : 1], change = d => RacePairs.Value = !RacePairs.Value, press = () => RacePairs.Value = !RacePairs.Value, reset = () => RacePairs.Value = true });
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
    static void QuietGameMusic() { var m = Music.Manager; if (m == null || m.intro_a == null || m.loop_a == null) return; bool quiet = JukeLive; if (m.loop_a.mute != quiet) m.loop_a.mute = quiet; if (m.intro_a.mute != quiet) m.intro_a.mute = quiet; }
    static bool NotWhileReading(Component __instance) { if (!hushAll && !hushScene) return true; var from = __instance.gameObject.scene; return !(hushScene && from.name == "MENU - CAR SELECT" || hushAll && (readScene < 0 || from.buildIndex == readScene)); }   // only in the scene that is just being read: a track the game loads at the same moment has to start up normally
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
        if (s == null || s.b != null || s.missing) yield break; if (s.path != null) { yield return FetchOwn(s); yield break; }
        bool read = false; yield return ReadScene(s.scene, scene => { read = true; var roots = scene.GetRootGameObjects(); foreach (var m in roots.SelectMany(q => q.GetComponentsInChildren<MusicPlayer>(true))) KeepSong(m.Intro, m.Loop); foreach (var m in roots.SelectMany(q => q.GetComponentsInChildren<SpecialDaySettings>(true))) KeepSong(m.NewIntro, m.NewLoop); });
        if (s.b == null && read) { s.missing = true; W("song not found: " + s.title + " in scene " + s.scene); }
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
        songStart = StartDeck(0, s, AudioSettings.dspTime + 0.25); SetSongEnd(); W("music player: " + SongName(s) + (tail == null ? "" : following ? " (following the race)" : " (with its final lap version)") + " after " + (Time.realtimeSinceStartup - from).ToString("F2") + " s"); MusicApply();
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
        WatchMusicFolder(); WatchSongSpoilers(); if (hearing && !songGrid && !pairGrid) EndHearing(); WatchRest(); QuietGameMusic(); if (!jukeOn || jukeB == null || nowSong == null) return; double now = AudioSettings.dspTime;
        if (!nmLive && !songBusy && !hearing && FollowNow != following) { if (FollowNow) { JukeSkip(true); return; } following = false; if (inTail) { double len = LoopOf(tail), first = tailAt + IntroOf(tail); songEnd = first + Math.Ceiling((now - first) / len) * len; } else SetSongEnd(); }   // a race begins with a fresh song, and afterwards things go on as usual
        if (following && !inTail && tail != null && FinalLap) { tailAt = now + 0.08; StartDeck(1, tail, tailAt); inTail = true; I.W("music player: final lap, changing to " + SongName(tail)); } else if (!following && tail != null && !inTail && now >= tailAt && songEnd != double.MaxValue) inTail = true;
        double left = songEnd - now; float fade = Mathf.Clamp01((float)(left + 3.0) / 3f), v = JukeBlend.Value == 0 ? Mathf.Sqrt(JukeMix.Value / 100f) : JukeVolume.Value / 100f, main = following && inTail ? Mathf.Clamp01(1f - (float)(now - tailAt) / 0.7f) : 1f;
        if (jukeResting) fade *= Mathf.Clamp01(1 - (Time.unscaledTime - restAt) / RestFade); juke[0].volume = juke[1].volume = SongLevel(nowSong, v) * (jukeResting ? fade : 1f) * main * (tail == null ? fade : 1f); if (tail != null) juke[2].volume = juke[3].volume = SongLevel(tail, v) * fade; if (following && inTail && main <= 0 && juke[1].isPlaying) { juke[0].Stop(); juke[1].Stop(); }
        if (left < (juke[inTail ? 3 : 1].loop ? -3.0 : -0.4) && !songBusy) JukeSkip(true);
    }

    static Song PickedSong { get { var c = songColumns[songX]; if (c.Count == 0) { songX = 1; songY = 0; c = songColumns[1]; } return c[Mathf.Min(songY, c.Count - 1)]; } }
    static void MoveSong(int dx, int dy) { if (dy == 0 && Input.mouseScrollDelta.y != 0) dy = Input.mouseScrollDelta.y > 0 ? -1 : 1; if (dx != 0) { int c0 = pairStep == 0 ? 0 : 1, cn = songColumns.Count - c0; for (int z = 0; z < cn; z++) { songX = c0 + (songX - c0 + dx + cn) % cn; if (songColumns[songX].Count > 0) break; } songY = Mathf.Min(songY, songColumns[songX].Count - 1); } if (dy != 0) { int n = songColumns[songX].Count; if (dy < 0 && pairStep == 0 && Mathf.Min(songY, n - 1) == 0) { songHead = true; songY = 0; return; } songY = (Mathf.Min(songY, n - 1) + dy + n) % n; } }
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
            float cx = left + 16 * u + x * col; Draw(new Rect(cx + 8 * u, top + 50 * u, col, 26 * u), x == 0 ? "PAIRS" : songGroups[x], x == songX ? Color.white : accent, TextAnchor.MiddleLeft, 15 * u, true); if (x == 1) Flat(new Rect(cx - 5 * u, top + 52 * u, 2 * u, 26 * u + fit * line), new Color(1, 1, 1, 0.3f)); int count = songColumns[x].Count, at = x == songX ? Mathf.Min(songY, count - 1) : songTop[x]; songTop[x] = Mathf.Clamp(songTop[x], Mathf.Max(0, at - fit + 1), Mathf.Min(at, Mathf.Max(0, count - fit))); int from = songTop[x]; if (count > fit) Draw(new Rect(cx, top + 50 * u, col - 14 * u, 26 * u), (from + 1) + " to " + (from + fit) + " of " + count, dim, TextAnchor.MiddleRight, 13 * u);
            for (int y = from; y < Mathf.Min(count, from + fit); y++)
            {
                var s = songColumns[x][y]; bool me = s == PickedSong && !songHead, inList = mine.Contains(s.loop), on = jukeOn && (s.pr != null ? nowItem == s || HeardPair(s.pr) : nowSong == s && (nowItem == null || nowItem.pr == null)); var r = new Rect(cx, top + 80 * u + (y - from) * line, col - 8 * u, line - 4 * u); Fill(r, me ? Chosen(0.34f) : on ? new Color(0.26f, 0.46f, 0.82f, 0.6f) : new Color(1, 1, 1, 0.05f));
                var box = new Rect(r.x + 6 * u, r.y + 5 * u, r.height - 10 * u, r.height - 10 * u); Flat(box, new Color(0.78f, 0.81f, 0.87f)); Flat(new Rect(box.x + 2 * u, box.y + 2 * u, box.width - 4 * u, box.height - 4 * u), new Color(0.05f, 0.06f, 0.09f)); if (inList) Fill(new Rect(box.x + 3 * u, box.y + 3 * u, box.width - 6 * u, box.height - 6 * u), accent);
                Draw(new Rect(r.x + r.height + 4 * u, r.y, r.width - r.height - 8 * u, r.height), s.pr == null ? s.title + (on ? "   PLAYING" : "") : PairTitle(s.pr) + (on ? "   PLAYING" : ""), s.missing ? new Color(0.5f, 0.5f, 0.55f) : me || on ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 15 * u, me);
                int hx = x, hy = y; Hot(r, () => { songX = hx; songY = hy; songHead = false; }, () => PressSong(s)); if (me) { var b = new Rect(r.xMax - 58 * u, r.y, 58 * u, r.height); Fill(b, new Color(1, 1, 1, 0.2f)); Draw(b, (s.pr != null ? HeardPair(s.pr) : Heard(s)) ? "STOP" : "LISTEN", Color.white, TextAnchor.MiddleCenter, 13 * u, true); Hot(b, null, () => { if (s.pr != null) HearPair(s.pr); else Hear(s); }); }
            }
        }
        float fy = top + h - 76 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); Draw(new Rect(left + 24 * u, fy + 8 * u, w - 48 * u, 26 * u), pairSaid != null && Time.unscaledTime - pairSaidAt < 5f ? pairSaid : typing != null ? "Type a name for this playlist, then press Enter. Esc keeps the old one." : songHead ? "The playlist you are filling. Choose another one, or make a new one." : pairStep != 0 ? "Pick any song. You can listen to the change in the list of pairs." : PickedSong.pr != null ? "A pair: plays " + SongName(PickedSong.pr.a) + ", then " + SongName(PickedSong.pr.b) + ". With \"Follow the race\" it changes on the final lap." : "A single song: plays by itself." + (Pair(PickedSong) != null ? " If you want it to change on the final lap, add its pair on the left instead." : ""), Color.white, TextAnchor.MiddleLeft, 15 * u);
        Keys(new Rect(left + 24 * u, fy + 42 * u, w - 48 * u, 24 * u), songHead ? "A / Enter: choose a playlist    Y / R: rename" + (songLists.Count > 1 ? "    L1 R1 / Q E: next" : "") + "    B / Esc: back" : pairStep != 0 ? "A / Enter: choose this song    X / C: listen    B / Esc: back" : "A / Enter: add to playlist or remove    X / C: listen    R2 / F: set its final lap song    Y / R: add or remove column" + (songLists.Count > 1 ? "    L1 R1 / Q E: playlist" : "") + "    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
        DrawChoices(headLeft - 8 * u, 0, u, accent, dim);
    }

    // A whole race as the game does it: look at the track, race, results.
    IEnumerator RaceOnlyTest()
    {
        bool ro = RaceOnly.Value, was = jukeOn, follow = JukeFollow.Value; int racers = PracticeRacers.Value; JukeSwitch(false); RaceOnly.Value = true; Func<string> now = () => "mine=" + juke.Any(q => q != null && q.isPlaying && q.volume > 0.02f) + " " + (nowSong == null ? "-" : SongName(nowSong)) + ", game's muted=" + Music.Manager.loop_a.mute + " (" + (Music.Manager.loop_a.isPlaying ? Music.Manager.loop_a.clip.name : Music.Manager.intro_a.isPlaying ? Music.Manager.intro_a.clip.name : "silent") + ")"; JukeSwitch(true); yield return new WaitForSecondsRealtime(1.5f); W("  RACEONLY main menu: " + now() + " | menu says " + rows.First(q => q.label == "Play" && q.page == MusicPage).value());
        var hurry = AccessTools.Field(typeof(RaceManager), "PreviewCounter"); PracticeRacers.Value = 3; showPreview = true; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); showPreview = false; float t0 = Time.unscaledTime; var m = RaceManager.CurrentRaceManager; while (Time.unscaledTime - t0 < 20f && ((m = RaceManager.CurrentRaceManager) == null || !m.CoursePreviewON)) yield return null; yield return new WaitForSecondsRealtime(3f); W("  RACEONLY looking at the track (really=" + m.CoursePreviewON + "): " + now()); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 40f && m.CoursePreviewON) { hurry.SetValue(m, (float)hurry.GetValue(m) + Time.deltaTime * 4); yield return null; } yield return new WaitForSecondsRealtime(2.5f); W("  RACEONLY race begins: " + now());
        yield return new WaitForSecondsRealtime(2f); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 15f && !m.Started) yield return null; yield return new WaitForSecondsRealtime(1f); m.PlayerCar1.Race_Lap = m.PlayerCar1.MaxLaps; yield return new WaitForSecondsRealtime(2.5f); W("  RACEONLY finished (results music=" + m.ResultsMusic.activeSelf + "): " + now()); yield return TravelNow("NOMAD - ProvingGrounds Outside", null); yield return new WaitForSecondsRealtime(3f); W("  RACEONLY proving grounds: " + now()); yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(1f); RaceOnly.Value = false; yield return new WaitForSecondsRealtime(2f); W("  RACEONLY switched to everywhere: " + now()); JukeSwitch(false); RaceOnly.Value = ro; JukeSwitch(was); PracticeRacers.Value = racers; JukeFollow.Value = follow;
    }
    IEnumerator ListTest()
    {
        string list = JukeList.Value, pairs0 = PairStore.Value; int src = JukeSource.Value; bool join = JukeJoin.Value, follow = JukeFollow.Value, only = RacePairs.Value, was = jukeOn; Func<string> names = () => { var q = Queue; return q.Count > 6 ? q.Count + " entries, " + q.Count(z => z.pr != null) + " pairs" : string.Join(", ", q.Select(z => z.pr != null ? "[" + PairTitle(z.pr) + "]" : SongName(z))); }; W("  LIST upgraded=" + ListKnowsPairs.Value + ", the player's list now: " + (list == "" ? "empty" : list));
        PairStore.Value = ""; LoadPairs(); ShowPairs(); JukeSource.Value = 0; JukeFollow.Value = false; JukeJoin.Value = true; W("  LIST all songs, full songs on: " + names()); JukeJoin.Value = false; W("  LIST all songs, full songs off: " + names()); JukeJoin.Value = true;
        mine.Clear(); var aqua = pairs.First(q => q.a.title == "Aqua Twists"); var kasei = songs.First(q => q.title == "Kasei" && q.group == "RACES"); JukeSource.Value = 1; ToggleSong(aqua.Item); ToggleSong(kasei); W("  LIST pair and single: " + names()); mine.Add(aqua.b.loop); W("  LIST and its final lap alone as well: " + names()); mine.Remove(aqua.b.loop);
        JukeSwitch(false); PlaySong(aqua.Item); yield return null; while (songBusy) yield return null; W("  LIST playing the pair: " + SongName(nowSong) + " then " + SongName(tail)); PlaySong(kasei); yield return null; while (songBusy) yield return null; W("  LIST playing the single: " + SongName(nowSong) + " then " + (tail == null ? "nothing" : SongName(tail))); JukeSwitch(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(1f); practiceSolo = false; JukeFollow.Value = true; RacePairs.Value = true; W("  LIST in a race, only pairs: " + names()); RacePairs.Value = false; W("  LIST in a race, pairs and singles: " + names()); mine.Clear(); mine.Add(kasei.loop); RacePairs.Value = true; W("  LIST in a race, only pairs, but there are none: " + names()); practiceSolo = true;
        mine.Clear(); mine.Add(aqua.Item.loop); SetPair(aqua, kasei, aqua.b); W("  LIST pair changed, playlist follows: " + names()); DropPair(aqua); W("  LIST pair removed, single stays: " + names()); PairStore.Value = ""; LoadPairs(); mine.Clear(); mine.Add(pairs[0].Item.loop); mine.Add(kasei.loop); ShowPairs(); page = MusicPage; OpenMenu(true); songGrid = true; songX = 0; songY = 0; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "list_pairs.png")); yield return new WaitForSecondsRealtime(0.4f); songX = 1; songY = 10; yield return new WaitForSecondsRealtime(0.2f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "list_single.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        JukeList.Value = list; PairStore.Value = pairs0; JukeSource.Value = src; JukeJoin.Value = join; JukeFollow.Value = follow; RacePairs.Value = only; SortSongs(); JukeSwitch(was); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator JoinTest()
    {
        string pairs0 = PairStore.Value; PairStore.Value = ""; LoadPairs();
        bool j0 = JukeJoin.Value, f0 = JukeFollow.Value; int rep = JukeRepeats.Value, racers = PracticeRacers.Value; JukeJoin.Value = true; JukeFollow.Value = false; JukeRepeats.Value = 1; testLen = 2.5; W("  JOIN pairs=" + songs.Count(q => Pair(q) != null) + ", race songs without a final lap version: " + string.Join(", ", songs.Where(q => q.group == "RACES" && Pair(q) == null).Select(q => q.title)) + ", in the queue=" + Queue.Count + " of " + songs.Length);
        PlaySong(songs[4]); while (songBusy || nowSong != songs[4]) yield return null; double end1 = tailAt, end2 = songEnd; string s = ""; float quiet = 0, t0 = Time.unscaledTime; bool saw = false; while (AudioSettings.dspTime < end2 - 0.3 && Time.unscaledTime - t0 < 15f) { yield return null; bool any = juke.Any(q => q.isPlaying && q.volume > 0.02f); if (!any && Time.unscaledTime - t0 > 0.4f) quiet += Time.unscaledDeltaTime; if (inTail && !saw) { saw = true; s = "changed " + (AudioSettings.dspTime - end1).ToString("F2") + " s from the planned moment"; } } W("  JOIN full song: " + s + ", now " + SongName(tail) + ", silence in between=" + quiet.ToString("F2") + " s");
        JukeFollow.Value = true; testLen = 0; PracticeRacers.Value = 0; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); practiceSolo = false; float w0 = Time.unscaledTime; while (Time.unscaledTime - w0 < 8f && !(following && !songBusy)) yield return null; yield return new WaitForSecondsRealtime(1f); string main = SongName(nowSong); bool endless = songEnd == double.MaxValue; var last = RaceManager.CurrentRaceManager.MusicLastlap; last.SetActive(true); yield return new WaitForSecondsRealtime(1.3f);
        W("  JOIN following a race: song=" + main + " stays until the last lap=" + endless + " | last lap: " + (inTail ? SongName(tail) : "NO CHANGE") + ", first version stopped=" + !juke[1].isPlaying + ", final playing=" + (juke[2].isPlaying || juke[3].isPlaying)); practiceSolo = true; yield return null; yield return null; W("  JOIN after the race: following=" + following + ", song ends in " + (songEnd - AudioSettings.dspTime).ToString("F0") + " s"); JukeSwitch(false); JukeJoin.Value = j0; JukeFollow.Value = f0; JukeRepeats.Value = rep; PracticeRacers.Value = racers; PairStore.Value = pairs0; LoadPairs(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator BlendTest()
    {
        int b0 = JukeBlend.Value, mix0 = JukeMix.Value, racers = PracticeRacers.Value; bool even = EvenMusic.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; JukeMix.Value = 100; EvenMusic.Value = true; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; var buf = new float[1024]; float cars, sfx;
        foreach (var k in new[] { "game music", "replaces the music", "in front", "off again" })
        {
            if (k == "replaces the music") { JukeBlend.Value = 0; PlaySong(songs[4]); } if (k == "in front") SetBlend(1); if (k == "off again") JukeSwitch(false); while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1.2f); string s = "";
            foreach (bool music in new[] { true, false }) { if (jukeA != null) foreach (var q in juke) q.mute = !music; if (!music) Mix.SetFloat("MusicVolume", -80); else MusicApply(); yield return new WaitForSecondsRealtime(0.15f); double sum = 0; int n = 0; float s0 = Time.unscaledTime; while (Time.unscaledTime - s0 < 1f) { yield return new WaitForEndOfFrame(); AudioListener.GetOutputData(buf, 0); foreach (var v in buf) sum += v * v; n += buf.Length; } s += (music ? "with music=" : ", engine and effects alone=") + Db(Math.Sqrt(sum / n)); } if (jukeA != null) foreach (var q in juke) q.mute = false; MusicApply();
            Mix.GetFloat("CarsVolume", out cars); Mix.GetFloat("SfxVolume", out sfx); W("  BLEND " + k + ": " + s + " | cars=" + cars.ToString("F0") + " effects=" + sfx.ToString("F0") + " | game's music muted=" + Music.Manager.loop_a.mute + " | game's options read cars as " + ReadPlain());
        }
        testThrottle = false; JukeBlend.Value = b0; JukeMix.Value = mix0; EvenMusic.Value = even; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
    static string ReadPlain() { MusicPlain(); float f; Mix.GetFloat("CarsVolume", out f); MusicApply(); return f.ToString("F0"); }
    IEnumerator JukeTest()
    {
        bool sh = JukeShuffle.Value; int src = JukeSource.Value, rep = JukeRepeats.Value; string list = JukeList.Value; var had = new HashSet<string>(mine); JukeShuffle.Value = false; JukeSource.Value = 0; float worst = 0; int bad = 0, n = 0; float t0 = Time.realtimeSinceStartup; string story = StoryData.Instance == null ? "-" : StoryData.Instance.StoryMode.ToString();
        foreach (var s in songs) { float s0 = Time.realtimeSinceStartup; bool was = s.b != null; yield return FetchSong(s); if (!was) { n++; worst = Mathf.Max(worst, Time.realtimeSinceStartup - s0); } if (s.b == null) bad++; }
        W("  JUKE songs=" + songs.Length + " found=" + (songs.Length - bad) + " in " + (Time.realtimeSinceStartup - t0).ToString("F0") + " s, slowest=" + worst.ToString("F2") + " s, scenes open=" + SceneManager.sceneCount + ", story mode before/after=" + story + "/" + (StoryData.Instance == null ? "-" : StoryData.Instance.StoryMode.ToString()));
        page = MusicPage; selected = rows.FindIndex(q => q.page == MusicPage); OpenMenu(true); JukeSwitch(true); yield return new WaitForSecondsRealtime(1.2f); float f; Mix.GetFloat("MusicVolume", out f); var buf = new float[1024]; Func<string> loud = () => { double sum = 0; AudioListener.GetOutputData(buf, 0); foreach (var q in buf) sum += q * q; return Db(Math.Sqrt(sum / buf.Length)); };
        W("  JUKE playing " + SongName(nowSong) + " intro=" + jukeA.isPlaying + " heard=" + loud() + " game music=" + f + " dB"); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "music.png")); yield return new WaitForSecondsRealtime(0.4f);
        JukeSkip(true); yield return new WaitForSecondsRealtime(0.6f); string second = SongName(nowSong); JukeSkip(false); yield return new WaitForSecondsRealtime(0.6f); W("  JUKE next=" + second + " back=" + SongName(nowSong)); songGrid = true; ToggleSong(songs[3]); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songs.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(1.5f); W("  JUKE after changing place: still playing=" + (jukeA.isPlaying || jukeB.isPlaying) + " " + SongName(nowSong) + " heard=" + loud()); songEnd = AudioSettings.dspTime - 2.5; yield return new WaitForSecondsRealtime(1.5f); W("  JUKE when a song ends: " + SongName(nowSong));
        JukeSwitch(false); yield return new WaitForSecondsRealtime(0.4f); Mix.GetFloat("MusicVolume", out f); W("  JUKE off: silent=" + !(jukeA.isPlaying || jukeB.isPlaying) + " game music back at=" + f); JukeShuffle.Value = sh; JukeSource.Value = src; JukeRepeats.Value = rep; mine = had; JukeList.Value = list;
    }
}
