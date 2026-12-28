using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Tests for SongPairs.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator PairTest()
    {
        string keep = PairStore.Value; bool j0 = JukeJoin.Value, was = jukeOn; JukeJoin.Value = true; PairStore.Value = ""; LoadPairs(); var sky = songs.First(q => q.title == "Kasei"); var menu = songs.First(q => q.title == "Racer Select"); var cloud2 = songs.First(q => q.title == "Cloud Lacus 2"); Func<string> last = () => pairs.Count + " pairs, last is " + SongName(pairs[pairs.Count - 1].a) + " > " + SongName(pairs[pairs.Count - 1].b);
        W("  PAIRS game's own=" + pairs.Count + ", kept as default=" + (PairStore.Value == "") + ", without one: " + string.Join(", ", songs.Where(q => q.group == "RACES" && Pair(q) == null).Select(q => q.title))); SetPair(null, menu, cloud2); W("  PAIRS added: " + last()); bool no1 = SetPair(null, menu, sky), no2 = SetPair(null, cloud2, cloud2); SetPair(pairs[pairs.Count - 1], menu, sky); W("  PAIRS a second one for the same song allowed=" + no1 + ", into itself allowed=" + no2 + ", changed: " + last());
        SwapPair(pairs[pairs.Count - 1]); W("  PAIRS swap into a song that has a pair: " + last() + " (" + pairSaid + ")"); SetPair(pairs[pairs.Count - 1], menu, cloud2); SwapPair(pairs[pairs.Count - 1]); W("  PAIRS swapped: " + last() + ", queue has it first=" + Queue.Contains(cloud2) + ", second by itself=" + Queue.Contains(menu)); string text = PairText(pairs); LoadPairs(); W("  PAIRS saved and read back the same=" + (PairText(pairs) == text)); DropPair(pairs[0]); W("  PAIRS removed one: " + pairs.Count);
        page = MusicPage; selected = rows.FindIndex(q => q.label == "Song pairs"); OpenMenu(true); rows[selected].press(); pairY = 3; pairX = 1; yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "pairs.png")); yield return new WaitForSecondsRealtime(0.4f); PairPress(3, 1); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "pairpick.png")); yield return new WaitForSecondsRealtime(0.4f); W("  PAIRS choosing: list open=" + songGrid + ", on " + SongName(PickedSong)); ChoosePick(menu); W("  PAIRS chosen: " + SongName(pairs[3].a) + " > " + SongName(pairs[3].b) + ", back on the pairs=" + (pairGrid && !songGrid));
        JukeSwitch(false); HearPair(pairs[3]); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1f); double left = LoopOf(nowSong) - juke[1].time; W("  PAIRS hearing the change: first song playing=" + juke[1].isPlaying + ", " + left.ToString("F1") + " s before its end, volume=" + juke[1].volume.ToString("F2")); float t0 = Time.unscaledTime; while (!inTail && Time.unscaledTime - t0 < 8f) yield return null; yield return new WaitForSecondsRealtime(0.5f); W("  PAIRS changed after " + (Time.unscaledTime - t0).ToString("F1") + " s: second playing=" + (juke[2].isPlaying || juke[3].isPlaying) + ", first stopped=" + !juke[1].isPlaying);
        Hear(sky); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(3f); W("  PAIRS hearing one song: " + SongName(nowSong) + " still playing=" + (juke[0].isPlaying || juke[1].isPlaying)); OpenMenu(false); yield return null; yield return null; W("  PAIRS lists closed: player on=" + jukeOn + " (was off)"); OpenMenu(true); songGrid = true; ShowSong(sky); JukeSwitch(true); while (songBusy) yield return null; yield return null; Hear(sky); yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(0.5f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "songlist.png")); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false); yield return null; while (songBusy) yield return null; yield return null; W("  PAIRS same with the player on: on=" + jukeOn + " " + SongName(nowSong) + ", will turn into " + SongName(tail));
        JukeSwitch(was); PairStore.Value = keep; LoadPairs(); JukeJoin.Value = j0;
    }
}
