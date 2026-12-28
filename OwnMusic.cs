using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

// The player's own music: a "My Music" folder next to the game. Its songs join the game's songs in the player, the playlist and the pairs.
public partial class XFPerfFix
{
    [StructLayout(LayoutKind.Sequential)] struct MusicInfo { public int state, channels, rate, frames; public float loud, peak; }
    [DllImport("xfmusic", CharSet = CharSet.Unicode)] static extern int XF_MusicOpen(string path, int maxSeconds);
    [DllImport("xfmusic")] static extern void XF_MusicState(int id, out MusicInfo info);
    [DllImport("xfmusic")] static extern int XF_MusicRead(int id, int frame, int frames, [Out] float[] to);
    [DllImport("xfmusic")] static extern void XF_MusicClose(int id);
    const string OwnGroup = "MY MUSIC"; const int LongestSong = 1200, OwnKept = 4; static readonly string[] ownTypes = { ".mp3", ".m4a", ".aac", ".flac", ".wma", ".wav", ".ogg" }, gameTypes = { ".mp3", ".wav", ".ogg" };
    static Song[] gameSongs; static readonly List<Song> ownReady = new List<Song>(); static int decoder, ownIgnored; static string testFolder, ownSeen; static bool focusWas = true; static readonly float[] ownChunk = new float[65536 * 2];
    static string OwnFolder { get { return testFolder ?? Path.Combine(BepInEx.Paths.GameRootPath, "My Music"); } }
    static bool Decoder { get { if (decoder == 0) { decoder = -1; try { string dll = Path.Combine(Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location), "xfmusic.dll"); if (File.Exists(dll) && LoadLibraryW(dll) != IntPtr.Zero) decoder = 1; else I.W("own music: the decoder could not be loaded, only MP3, WAV and OGG work"); } catch (Exception e) { I.Logger.LogError("Own music: " + e.Message); } } return decoder == 1; } }

    static void SetupOwnMusic()
    {
        gameSongs = songs; try { Directory.CreateDirectory(OwnFolder); } catch (Exception e) { I.Logger.LogError("My Music folder: " + e.Message); } ScanMusic();
        rows.Insert(rows.FindIndex(q => q.label == "Music source"), new Row { page = MusicPage, section = "SONGS", label = "My music folder", help = "Put your own music in this folder and it appears in the song list. MP3, M4A, FLAC, WMA, WAV or OGG, up to 20 minutes each.", value = () => { int n = songs.Length - gameSongs.Length; return (n == 0 ? "EMPTY" : n == 1 ? "1 SONG" : n + " SONGS") + (ownIgnored > 0 ? ", " + ownIgnored + " NOT USABLE" : ""); }, press = () => { try { Directory.CreateDirectory(OwnFolder); System.Diagnostics.Process.Start("explorer.exe", "\"" + OwnFolder + "\""); } catch (Exception e) { I.Logger.LogError("My Music folder: " + e.Message); } } });
    }
    // Looks at the folder again. Songs that are still there stay the same, so nothing that is playing is disturbed.
    static readonly Dictionary<string, string> ownStamp = new Dictionary<string, string>();
    static void ScanMusic()
    {
        var files = new List<string>(); int ignored = 0; try { if (Directory.Exists(OwnFolder)) foreach (var f in Directory.GetFiles(OwnFolder, "*", SearchOption.AllDirectories)) { string e = Path.GetExtension(f).ToLowerInvariant(); if (ownTypes.Contains(e) && (Decoder || gameTypes.Contains(e))) files.Add(f); else if (e != ".txt" && e != ".jpg" && e != ".png" && e != ".ini" && e != ".db" && e != ".m3u") ignored++; } } catch (Exception e) { I.W("own music: " + e.Message); }
        files.Sort(StringComparer.CurrentCultureIgnoreCase); var stamp = new Dictionary<string, string>(); foreach (var f in files) { var i = new FileInfo(f); try { stamp[f] = i.Length + "," + i.LastWriteTimeUtc.Ticks; } catch { stamp[f] = ""; } } string seen = string.Join("|", files.Select(f => f + "," + stamp[f])); ownIgnored = ignored; if (seen == ownSeen) return; ownSeen = seen; int root = OwnFolder.Length + 1;
        var list = files.Select(f => songs.FirstOrDefault(q => q.path == f) ?? new Song { group = OwnGroup, title = Path.GetFileNameWithoutExtension(f), loop = "my music/" + f.Substring(root).Replace('\\', '/'), scene = -1, loud = -12f, path = f }).ToList();
        foreach (var q in list) { string was; if (q.missing && ownStamp.TryGetValue(q.path, out was) && was != stamp[q.path]) q.missing = false; ownStamp[q.path] = stamp[q.path]; }   // a file that was damaged or still being copied gets another chance once it has changed
        songs = gameSongs.Concat(list).ToArray(); if (songGroups != null) SortSongs(); if (list.Count > 0) I.W("own music: " + list.Count + " SONGS");
    }
    // The lists are made again, and playlist and pairs are read again so that returned files are back in them.
    static void SortSongs()
    {
        LoadPairs(); mine = new HashSet<string>(JukeList.Value.Split('|').Where(q => q != "" && (q.StartsWith("pair:") || q.StartsWith("my music/") || songs.Any(s => s.loop == q)))); songGroups = new[] { "PAIRS" }.Concat(songs.Select(q => q.group).Distinct()).ToArray(); songColumns = songGroups.Select(g => songs.Where(q => q.group == g && SongShown(q)).ToList()).ToList(); ShowPairs(); if (songColumns[0].Count == 0) songColumns[0] = new List<Song>(); songTop = new int[songGroups.Length]; songX = Mathf.Min(songX, songColumns.Count - 1); UpgradePlaylist(); Current.keys = JukeList.Value;
    }
    static void WatchMusicFolder() { bool now = Application.isFocused; if (now && !focusWas && gameSongs != null) ScanMusic(); focusWas = now; }
    static int InPlaylist { get { return songs.Count(q => mine.Contains(q.loop) && SongShown(q)) + pairs.Count(q => mine.Contains(q.Item.loop) && PairShown(q)); } }
    static int Rounds(Song s) { return s.path != null ? 1 : JukeRepeats.Value; }   // the game's songs are short loops; a whole song plays once

    IEnumerator FetchOwn(Song s)
    {
        if (!File.Exists(s.path)) { s.missing = true; yield break; } AudioClip clip = null; float loud = -12f; string why = "could not be read";
        if (Decoder && Path.GetExtension(s.path).ToLowerInvariant() != ".ogg")
        {
            int id = XF_MusicOpen(s.path, LongestSong); MusicInfo m; XF_MusicState(id, out m); while (m.state == 0) { yield return null; XF_MusicState(id, out m); }
            if (m.state == 1 && (long)m.frames * m.channels > 240000000L) { why = "is too large to keep in memory"; XF_MusicClose(id); }
            else if (m.state == 1)
            {
                clip = AudioClip.Create(s.title, m.frames, m.channels, m.rate, false); loud = m.loud; int step = ownChunk.Length / m.channels;   // handed over in small pieces, one per picture, so nothing stutters
                for (int at = 0; at < m.frames; at += step) { int n = Mathf.Min(step, m.frames - at); XF_MusicRead(id, at, step, ownChunk); if (n == step) clip.SetData(ownChunk, at); else { var rest = new float[n * m.channels]; Array.Copy(ownChunk, rest, rest.Length); clip.SetData(rest, at); } yield return null; }
            }
            else if (m.state == -2) why = "is longer than 20 minutes"; XF_MusicClose(id);
        }
        else
        {
            var type = s.path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) ? AudioType.OGGVORBIS : s.path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? AudioType.WAV : AudioType.MPEG;
            using (var r = UnityWebRequestMultimedia.GetAudioClip(new Uri(s.path).AbsoluteUri, type))
            {
                ((DownloadHandlerAudioClip)r.downloadHandler).compressed = true; yield return r.SendWebRequest(); if (r.result == UnityWebRequest.Result.Success) try { clip = DownloadHandlerAudioClip.GetContent(r); if (clip != null && clip.samples < 1000) clip = null; else if (clip != null && clip.length > LongestSong) { Destroy(clip); clip = null; why = "is longer than 20 minutes"; } } catch (Exception e) { why = e.Message; }
            }
        }
        if (clip == null) { s.missing = true; W("own music: " + s.title + " " + why); yield break; } clip.hideFlags = HideFlags.DontUnloadUnusedAsset; s.b = clip; s.a = null; s.loud = Mathf.Clamp(loud, -40f, 0f); ownReady.Remove(s); ownReady.Add(s);
        // A whole song takes a lot of memory, so only the last few stay.
        for (int i = 0; i < ownReady.Count && ownReady.Count > OwnKept; i++) { var o = ownReady[i]; if (o == s || o == nowSong || o == tail || juke.Any(q => q != null && q.clip == o.b && q.isPlaying)) continue; foreach (var q in juke) if (q != null && q.clip == o.b) q.clip = null; Destroy(o.b); o.b = null; ownReady.RemoveAt(i--); }
    }

    IEnumerator OwnTest()
    {
        string list = JukeList.Value, pairs0 = PairStore.Value; int src = JukeSource.Value; bool shuffle = JukeShuffle.Value, join = JukeJoin.Value, was = jukeOn; testFolder = Path.Combine(BepInEx.Paths.BepInExRootPath, "test music"); JukeSwitch(false); JukeShuffle.Value = false; ScanMusic(); var own = songs.Where(q => q.path != null).ToList(); W("  OWN decoder=" + Decoder + " found: " + string.Join(", ", own.Select(q => q.title + Path.GetExtension(q.path))) + " | not usable=" + ownIgnored);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; yield return new WaitForSecondsRealtime(8f);
        foreach (var s in own) { float t0 = Time.realtimeSinceStartup, worst = 0; int frames = 0; bool done = false; StartCoroutine(Then(FetchSong(s), () => done = true)); while (!done) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } for (int k = 0; k < 3; k++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } W("  OWN " + s.title + ": " + (s.b == null ? "NOT PLAYABLE" : s.b.length.ToString("F0") + " s, loudness " + s.loud.ToString("F1")) + ", ready after " + (Time.realtimeSinceStartup - t0).ToString("F2") + " s, slowest frame while driving " + (worst * 1000).ToString("F1") + " ms"); } W("  OWN kept in memory=" + own.Count(q => q.b != null)); testThrottle = false;
        JukeSource.Value = 2; W("  OWN queue of my own music=" + string.Join(", ", Queue.Select(q => q.title))); var a = own.First(q => q.title.StartsWith("Test")); var b = own.First(q => q.title.StartsWith("short")); JukeJoin.Value = true; SetPair(null, a, b); PlaySong(a); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1.5f); W("  OWN playing=" + SongName(nowSong) + " " + juke[1].isPlaying + " volume=" + juke[1].volume.ToString("F2") + " turns into=" + SongName(tail) + " after " + (tailAt - songStart).ToString("F0") + " s"); HearPair(pairs.First(q => q.a == a)); hearing = false; yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(7.5f); W("  OWN changed into " + SongName(tail) + "=" + inTail + ", playing=" + juke[3].isPlaying);
        songEnd = AudioSettings.dspTime + 0.2; juke[3].SetScheduledEndTime(songEnd); yield return new WaitForSecondsRealtime(3f); while (songBusy) yield return null; W("  OWN when it ends, next is " + SongName(nowSong)); page = MusicPage; OpenMenu(true); songGrid = true; ShowSong(own[0]); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "own_list.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        JukeSwitch(false); testFolder = null; JukeList.Value = list; PairStore.Value = pairs0; JukeSource.Value = src; JukeShuffle.Value = shuffle; JukeJoin.Value = join; ScanMusic(); SortSongs(); JukeSwitch(was); W("  OWN back to normal: songs=" + songs.Length); yield return TravelNow("MENU - MAIN MENU", null);
    }
    static IEnumerator Then(IEnumerator what, Action after) { yield return what; after(); }
}
