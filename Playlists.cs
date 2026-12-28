using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// As many playlists as the player likes, each with a name. One of them is the current one: it is what the song list shows and changes.
public partial class XFPerfFix
{
    class SongList { public string name = ""; public string keys = ""; public int Count { get { var k = new HashSet<string>(keys.Split('|')); return songs.Count(q => k.Contains(q.loop) && SongShown(q)) + pairs.Count(q => k.Contains(q.Item.loop) && PairShown(q)); } } }
    static readonly List<SongList> songLists = new List<SongList>(); static ConfigEntry<string> ListStore; static ConfigEntry<int> ListNow; static float deleteSure = -10; static SongList deleteFor; const char ListCut = '\u00a6', NameCut = '\u00a7';
    static SongList Current { get { if (songLists.Count == 0) songLists.Add(new SongList { name = "My playlist" }); ListNow.Value = Mathf.Clamp(ListNow.Value, 0, songLists.Count - 1); return songLists[ListNow.Value]; } }
    static void SetupPlaylists(ConfigFile cfg)
    {
        ListStore = cfg.Bind("Music player", "Playlists", "", "Written by the mod: all your playlists."); ListNow = cfg.Bind("Music player", "PlaylistNumber", 0, "Written by the mod: the playlist in use.");
        foreach (var part in ListStore.Value.Split(ListCut)) { var p = part.Split(NameCut); if (p.Length == 2 && p[0].Trim() != "") songLists.Add(new SongList { name = p[0].Trim(), keys = p[1].Replace("%A7", "\u00a7").Replace("%A6", "\u00a6").Replace("%25", "%") }); } if (songLists.Count == 0) songLists.Add(new SongList { name = "My playlist", keys = JukeList.Value }); else JukeList.Value = Current.keys;   // the one playlist from before becomes the first
    }
    static void SaveMine() { JukeList.Value = Current.keys = string.Join("|", mine); StoreLists(); }
    // A changed pair stays in every playlist it was in.
    static void SwapKey(string from, string to) { foreach (var l in songLists) { var k = l.keys.Split('|').ToList(); if (!k.Remove(from)) continue; if (!k.Contains(to)) k.Add(to); l.keys = string.Join("|", k.Where(q => q != "")); } if (mine.Remove(from)) mine.Add(to); SaveMine(); }
    static void StoreLists() { ListStore.Value = string.Join(ListCut.ToString(), songLists.Select(q => q.name + NameCut + q.keys.Replace("%", "%25").Replace("\u00a6", "%A6").Replace("\u00a7", "%A7"))); }
    static void UseList(int i) { if (songLists.Count == 0) return; ListNow.Value = (i % songLists.Count + songLists.Count) % songLists.Count; JukeList.Value = Current.keys; mine = new HashSet<string>(Current.keys.Split('|').Where(q => q != "")); }
    static string CleanName(string s) { s = new string((s ?? "").Where(c => c != ListCut && c != NameCut && !char.IsControl(c)).ToArray()).Trim(); return Whole(s.Length > 24 ? s.Substring(0, 24).Trim() : s); }
    static string FreeName() { for (int n = songLists.Count + 1; ; n++) if (!songLists.Any(q => q.name == "Playlist " + n)) return "Playlist " + n; }
    static void NewList() { SaveMine(); songLists.Add(new SongList { name = FreeName() }); UseList(songLists.Count - 1); StoreLists(); }
    static void RenameList(string to) { to = CleanName(to); if (to == "") return; string free = to; for (int n = 2; songLists.Any(q => q != Current && q.name == free); n++) free = to + " " + n; Current.name = free; StoreLists(); }
    static void DeleteList() { int i = ListNow.Value; if (songLists.Count <= 1) { Current.keys = ""; Current.name = "My playlist"; } else songLists.RemoveAt(i); UseList(Mathf.Min(i, songLists.Count - 1)); StoreLists(); if (JukeSource.Value == 1 && mine.Count == 0) JukeSource.Value = 0; }
    static string ListName(SongList l) { return l.name.ToUpper() + " (" + (l == Current ? InPlaylist : l.Count) + ")"; }
    // One row for everything that can be played from: all songs, the player's own files, or one of the playlists.
    static string[] SourceNames { get { return new[] { "ALL SONGS", "MY OWN MUSIC" }.Concat(songLists.Select(ListName)).ToArray(); } } static int SourceNow { get { return JukeSource.Value == 0 ? 0 : JukeSource.Value == 2 ? 1 : 2 + Mathf.Clamp(ListNow.Value, 0, Mathf.Max(0, songLists.Count - 1)); } }
    static void PickSource(int k) { if (k < 2) JukeSource.Value = k == 0 ? 0 : 2; else { UseList(k - 2); JukeSource.Value = 1; } }
    // Keeps the song that is playing right now: as a pair when it plays as one, otherwise as a single track.
    static void KeepSong()
    {
        if (!JukeLive || nowItem == null) { Toast("INFO", "Nothing is playing right now."); return; } string name = nowItem.pr != null ? PairTitle(nowItem.pr) : SongName(nowItem); if (mine.Contains(nowItem.loop)) { Toast("INFO", name + " is already in " + Current.name + "."); return; } mine.Add(nowItem.loop); SaveMine(); Toast("INFO", name + " added to " + Current.name + ".");
    }
    static string KeepText { get { return !JukeLive || nowItem == null ? "NOTHING PLAYING" : mine.Contains(nowItem.loop) ? "IN " + Current.name.ToUpper() : "TO " + Current.name.ToUpper(); } }
    // The playlist name above the song list: it can be reached by going up from the first song.
    static bool songHead; static Row renameRow; static float headLeft;
    static readonly Row headRow = new Row { label = "Playlist", page = -1, list = () => songLists.Select(ListName).Concat(new[] { "+ NEW PLAYLIST" }).ToArray(), now = () => ListNow.Value, pick = k => { if (k < songLists.Count) UseList(k); else { NewList(); NameList(); } } };
    static void NameList() { StartName(Current.name, RenameList, 24, "NAME OF THE PLAYLIST"); }   // with letters on the screen, for a controller
    static bool UpdateHead(int dx, int dy, bool ok, bool rename)
    {
        if (dy != 0) { songHead = false; songY = dy > 0 ? 0 : songColumns[songX].Count - 1; return true; } if (dx != 0 && songLists.Count > 1) UseList(ListNow.Value + dx); if (ok) OpenChoices(headRow); else if (rename) NameList(); return true;
    }
    static void PlaylistRows(Action<Row> add)
    {
        add(new Row { section = "MUSIC PLAYER", label = "Add to playlist", help = "Adds the current song to a playlist. Left and right choose which one. Set a shortcut to do this while racing.", value = () => KeepText, change = d => { if (songLists.Count > 1) UseList(ListNow.Value + d); }, press = KeepSong });
        add(new Row { section = "SONGS", label = "Music source", help = "Choose all songs, only your own music, or one of your playlists.", value = () => SourceNames[Mathf.Min(SourceNow, SourceNames.Length - 1)], change = d => PickSource((SourceNow + d + SourceNames.Length) % SourceNames.Length), list = () => SourceNames, now = () => SourceNow, pick = PickSource, reset = () => JukeSource.Value = 0 });
        Row ren = null; ren = renameRow = new Row { section = "PLAYLISTS", label = "Rename playlist", help = "Changes the name of this playlist. Type it, then press Enter.", value = () => Current.name.ToUpper(), press = NameList };
        add(new Row { section = "PLAYLISTS", label = "New playlist", help = "Makes a new playlist. Give it a name, then add songs from the song list.", value = () => songLists.Count == 1 ? "1 PLAYLIST" : songLists.Count + " PLAYLISTS", press = () => { NewList(); selected = rows.IndexOf(ren); followRow = true; NameList(); } }); add(ren);
        add(new Row { section = "PLAYLISTS", label = "Delete playlist", help = "Deletes this playlist. The songs stay.", value = () => Time.unscaledTime - deleteSure < 4f && deleteFor == Current ? "PRESS AGAIN TO DELETE" : Current.name.ToUpper(), change = d => UseList(ListNow.Value + d), press = () => { if (Time.unscaledTime - deleteSure < 4f && deleteFor == Current) { deleteSure = -10; DeleteList(); } else { deleteSure = Time.unscaledTime; deleteFor = Current; } } });
    }

    IEnumerator PlaylistTest()
    {
        string store = ListStore.Value, list = JukeList.Value; int now = ListNow.Value, src = JukeSource.Value; var before = songLists.Select(q => new SongList { name = q.name, keys = q.keys }).ToList(); Func<string> all = () => string.Join(", ", songLists.Select((q, i) => (i == ListNow.Value ? "*" : "") + q.name + "=" + (q == Current ? InPlaylist : q.Count))); W("  LISTS at first: " + all());
        page = MusicPage; OpenMenu(true); selected = rows.FindIndex(q => q.label == "New playlist"); rows[selected].press(); yield return null; bool typingNow = typing != null && typing.label == "Rename playlist"; string start = typed; typed = "Night drive"; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_name.png")); yield return new WaitForSecondsRealtime(0.4f); FinishTyping(); W("  LISTS new one, name asked=" + typingNow + " (suggested " + start + "): " + all()); ToggleSong(songs[3]); ToggleSong(pairs[0].Item); ToggleSong(songs[5]); W("  LISTS three added: " + all());
        UseList(0); W("  LISTS back to the first: " + all() + " same as before=" + (JukeList.Value == list || now != 0)); PickSource(3); W("  LISTS picked under Music source: " + rows.First(q => q.label == "Music source").value() + ", plays " + Queue.Count + " entries"); NewList(); RenameList("Night drive"); W("  LISTS same name twice: " + all()); string saved = ListStore.Value; songLists.Clear(); foreach (var part in saved.Split(ListCut)) { var p = part.Split(NameCut); songLists.Add(new SongList { name = p[0], keys = p[1] }); } W("  LISTS read back: " + all());
        JukeSource.Value = 0; bool playing = jukeOn, only = RaceOnly.Value; RaceOnly.Value = false; JukeSwitch(false); JukeSwitch(true); yield return null; while (songBusy) yield return null; string k1 = KeepText; int c1 = InPlaylist; KeepSong(); string t1 = toast; KeepSong(); W("  LISTS keeping the song that plays: " + k1 + " | " + t1 + " | again: " + toast + " | entries " + c1 + " > " + InPlaylist + ", " + KeepText); JukeSwitch(false); RaceOnly.Value = only; JukeSwitch(playing);
        songGrid = true; UseList(1); songX = 1; songY = 0; MoveSong(0, -1); bool up = songHead; UpdateHead(0, 0, true, false); yield return new WaitForSecondsRealtime(0.4f); bool open = popRow == headRow; ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_choose.png")); yield return new WaitForSecondsRealtime(0.4f); popAt = 0; TakeChoice(); W("  LISTS from the song list: up reaches the name=" + up + ", list opens=" + open + ", chose " + Current.name); OpenChoices(headRow); popAt = songLists.Count; TakeChoice(); typed = "Rain"; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_new.png")); yield return new WaitForSecondsRealtime(0.4f); FinishTyping(); W("  LISTS made one there: " + all()); UpdateHead(0, 1, false, false); W("  LISTS down goes back to the songs=" + !songHead); UseList(1); songX = 1; songY = 3; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_songs.png")); yield return new WaitForSecondsRealtime(0.4f); songGrid = false; DeleteList(); W("  LISTS deleted one: " + all()); OpenMenu(false); songLists.Clear(); songLists.AddRange(before); ListNow.Value = now; UseList(now); ListStore.Value = store; JukeList.Value = list; JukeSource.Value = src; SortSongs(); W("  LISTS as before: " + all());
    }
}
