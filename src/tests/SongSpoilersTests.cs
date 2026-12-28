using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for SongSpoilers.cs. Not part of the download.
public partial class XFPerfFix
{
    System.Collections.IEnumerator SongSpoilerTest()
    {
        bool h0 = HideSongs.Value, was = jukeOn; int src = JukeSource.Value; testSongs = true; HideSongs.Value = true; float t0 = Time.unscaledTime; page = MusicPage; OpenMenu(true); PageChanged(); EnsureDays(); while (dayInfos == null && Time.unscaledTime - t0 < 20f) yield return null; FindReached(); knownSongs = null; FindKnownSongs(); JukeSource.Value = 0;
        Action<string> say = what => { var l = songColumns.Skip(1).SelectMany(q => q).ToList(); var queue = Queue; W("  SONGS " + what + ": list and queue without unknown ones=" + (l.All(SongShown) && queue.All(SongShown)) + ", some left out=" + (l.Count < songs.Length) + ", no empty column=" + songColumns.Skip(1).All(q => q.Count > 0) + ", queue not empty=" + (queue.Count > 0) + ", menu says \"" + rows.First(q => q.label == "Song list").value() + "\", pairs \"" + rows.First(q => q.label == "Song pairs").value() + "\""); }; say("now");
        string r0 = reachedDay; reachedDay = "2999-12-01"; testLocked = true; visited = new HashSet<string>(); seenTracks = null; heardSongs = new HashSet<string>(); knownSongs = null; reachedDay = "2999-12-01"; FindKnownSongs(); say("on the first day"); songGrid = true; songX = 1; songY = 0; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songs_first.png")); yield return new WaitForSecondsRealtime(0.4f); for (int k = 0; k < 60; k++) { MoveSong(k % 7 == 0 ? 1 : 0, 1); if (!SongShown(PickedSong)) { W("  SONGS moved onto an unknown one"); break; } } songGrid = false; pairGrid = true; yield return new WaitForSecondsRealtime(0.4f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songs_pairs.png")); yield return new WaitForSecondsRealtime(0.4f); pairGrid = false;
        reachedDay = "3000-10-31"; testLocked = false; seenTracks = null; heardSongs = new HashSet<string>(); knownSongs = null; FindKnownSongs(); W("  SONGS at the end of the story still unknown: " + songs.Count(q => !SongShown(q)) + " (" + string.Join(", ", songs.Where(q => !SongShown(q)).Select(SongName).ToArray()) + ")");
        HideSongs.Value = false; ShowKnownSongs(); W("  SONGS turned off, all there=" + (songColumns.Skip(1).Sum(q => q.Count) == songs.Length)); HideSongs.Value = h0; JukeSource.Value = src; testSongs = false; reachedDay = null; visited = null; seenTracks = null; heardSongs = null; heardFolder = null; knownSongs = null; ShowKnownSongs(); OpenMenu(false);
    }
}
