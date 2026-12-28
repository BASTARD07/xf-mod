using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

// Tests for OwnMusic.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator OwnTest()
    {
        string list = JukeList.Value, pairs0 = PairStore.Value; int src = JukeSource.Value; bool shuffle = JukeShuffle.Value, join = JukeJoin.Value, was = jukeOn; testFolder = Path.Combine(BepInEx.Paths.BepInExRootPath, "test music"); JukeSwitch(false); JukeShuffle.Value = false; ScanMusic(); var own = songs.Where(q => q.path != null).ToList(); W("  OWN decoder=" + Decoder + " found: " + string.Join(", ", own.Select(q => q.title + Path.GetExtension(q.path))) + " | not usable=" + ownIgnored);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; yield return new WaitForSecondsRealtime(8f);
        foreach (var s in own) { float t0 = Time.realtimeSinceStartup, worst = 0; int frames = 0; bool done = false; StartCoroutine(Then(FetchSong(s), () => done = true)); while (!done) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } for (int k = 0; k < 3; k++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } W("  OWN " + s.title + ": " + (s.b == null ? "NOT PLAYABLE" : s.b.length.ToString("F0") + " s, loudness " + s.loud.ToString("F1")) + ", ready after " + (Time.realtimeSinceStartup - t0).ToString("F2") + " s, slowest frame while driving " + (worst * 1000).ToString("F1") + " ms"); } W("  OWN kept in memory=" + own.Count(q => q.b != null)); testThrottle = false;
        JukeSource.Value = 2; W("  OWN queue of my own music=" + string.Join(", ", Queue.Select(q => q.title))); var a = own.First(q => q.title.StartsWith("Test")); var b = own.First(q => q.title.StartsWith("short")); JukeJoin.Value = true; SetPair(null, a, b); PlaySong(a); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1.5f); W("  OWN playing=" + SongName(nowSong) + " " + juke[1].isPlaying + " volume=" + juke[1].volume.ToString("F2") + " turns into=" + SongName(tail) + " after " + (tailAt - songStart).ToString("F0") + " s"); HearPair(pairs.First(q => q.a == a)); hearing = false; yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(7.5f); W("  OWN changed into " + SongName(tail) + "=" + inTail + ", playing=" + juke[3].isPlaying);
        songEnd = AudioSettings.dspTime + 0.2; juke[3].SetScheduledEndTime(songEnd); yield return new WaitForSecondsRealtime(3f); while (songBusy) yield return null; W("  OWN when it ends, next is " + SongName(nowSong)); page = MusicPage; OpenMenu(true); songGrid = true; ShowSong(own[0]); yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "own_list.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        JukeSwitch(false); testFolder = null; JukeList.Value = list; PairStore.Value = pairs0; JukeSource.Value = src; JukeShuffle.Value = shuffle; JukeJoin.Value = join; ScanMusic(); SortSongs(); JukeSwitch(was); W("  OWN back to normal: songs=" + songs.Length); yield return TravelNow("MENU - MAIN MENU", null);
    }
}
