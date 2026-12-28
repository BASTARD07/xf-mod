using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for Playlists.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator PlaylistTest()
    {
        string store = ListStore.Value, list = JukeList.Value; int now = ListNow.Value, src = JukeSource.Value; var before = songLists.Select(q => new SongList { name = q.name, keys = q.keys }).ToList(); Func<string> all = () => string.Join(", ", songLists.Select((q, i) => (i == ListNow.Value ? "*" : "") + q.name + "=" + (q == Current ? InPlaylist : q.Count))); W("  LISTS at first: " + all());
        page = MusicPage; OpenMenu(true); selected = rows.FindIndex(q => q.label == "New playlist"); rows[selected].press(); yield return null; bool typingNow = typing != null && typing.label == "Rename playlist"; string start = typed; typed = "Night drive"; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_name.png")); yield return new WaitForSecondsRealtime(0.4f); FinishTyping(); W("  LISTS new one, name asked=" + typingNow + " (suggested " + start + "): " + all()); ToggleSong(songs[3]); ToggleSong(pairs[0].Item); ToggleSong(songs[5]); W("  LISTS three added: " + all());
        UseList(0); W("  LISTS back to the first: " + all() + " same as before=" + (JukeList.Value == list || now != 0)); PickSource(3); W("  LISTS picked under Music source: " + rows.First(q => q.label == "Music source").value() + ", plays " + Queue.Count + " entries"); NewList(); RenameList("Night drive"); W("  LISTS same name twice: " + all()); string saved = ListStore.Value; songLists.Clear(); foreach (var part in saved.Split(ListCut)) { var p = part.Split(NameCut); songLists.Add(new SongList { name = p[0], keys = p[1] }); } W("  LISTS read back: " + all());
        JukeSource.Value = 0; bool playing = jukeOn, only = RaceOnly.Value; RaceOnly.Value = false; JukeSwitch(false); JukeSwitch(true); yield return null; while (songBusy) yield return null; string k1 = KeepText; int c1 = InPlaylist; KeepSong(); string t1 = toast; KeepSong(); W("  LISTS keeping the song that plays: " + k1 + " | " + t1 + " | again: " + toast + " | entries " + c1 + " > " + InPlaylist + ", " + KeepText); JukeSwitch(false); RaceOnly.Value = only; JukeSwitch(playing);
        songGrid = true; UseList(1); songX = 1; songY = 0; MoveSong(0, -1); bool up = songHead; UpdateHead(0, 0, true, false); yield return new WaitForSecondsRealtime(0.4f); bool open = popRow == headRow; ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_choose.png")); yield return new WaitForSecondsRealtime(0.4f); popAt = 0; TakeChoice(); W("  LISTS from the song list: up reaches the name=" + up + ", list opens=" + open + ", chose " + Current.name); OpenChoices(headRow); popAt = songLists.Count; TakeChoice(); typed = "Rain"; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_new.png")); yield return new WaitForSecondsRealtime(0.4f); FinishTyping(); W("  LISTS made one there: " + all()); UpdateHead(0, 1, false, false); W("  LISTS down goes back to the songs=" + !songHead); UseList(1); songX = 1; songY = 3; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "lists_songs.png")); yield return new WaitForSecondsRealtime(0.4f); songGrid = false; DeleteList(); W("  LISTS deleted one: " + all()); OpenMenu(false); songLists.Clear(); songLists.AddRange(before); ListNow.Value = now; UseList(now); ListStore.Value = store; JukeList.Value = list; JukeSource.Value = src; SortSongs(); W("  LISTS as before: " + all());
    }
}
