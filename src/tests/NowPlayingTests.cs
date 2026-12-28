using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for NowPlaying.cs. Not part of the download.
public partial class XFPerfFix
{
    // Looks at both kinds of change: the full song, and following a race.
    IEnumerator CardTest()
    {
        int show = BarShow.Value, place = BarPlace.Value, racers = PracticeRacers.Value; bool f0 = JukeFollow.Value, j0 = JukeJoin.Value, was = jukeOn; string pairs0 = PairStore.Value; PairStore.Value = ""; LoadPairs(); BarShow.Value = 2; BarPlace.Value = 0; PracticeRacers.Value = 0; JukeJoin.Value = true; JukeFollow.Value = false; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "card_" + n + ".png")); JukeSwitch(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(3f); var a = songs[3]; var b = songs.First(q => q.title == "Kasei" && q.group == "RACES"); jukeOn = true; yield return PlayChange(a, b); yield return new WaitForSecondsRealtime(2f); shot("1peek"); while (!inTail) yield return null; yield return new WaitForSecondsRealtime(0.22f); shot("2slide"); yield return new WaitForSecondsRealtime(0.2f); shot("3slide"); yield return new WaitForSecondsRealtime(1f); shot("4after"); yield return new WaitForSecondsRealtime(0.3f); W("  CARD change seen: now " + SongName(tail) + ", bar shown=" + (barIn > 0.99f));
        JukeFollow.Value = true; practiceSolo = false; yield return null; yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1.5f); shot("5endless"); yield return new WaitForSecondsRealtime(0.3f); W("  CARD following: " + SongName(nowSong) + " endless=" + (songEnd > 1e300)); BarPlace.Value = 1; yield return new WaitForSecondsRealtime(0.4f); shot("6top"); yield return new WaitForSecondsRealtime(0.3f); BarPlace.Value = 0; BarShow.Value = 1; barSince = -99; yield return new WaitForSecondsRealtime(0.8f); bool hidden = barIn <= 0; RaceManager.CurrentRaceManager.MusicLastlap.SetActive(true); yield return new WaitForSecondsRealtime(0.45f); shot("7lastlap"); yield return new WaitForSecondsRealtime(1.6f); shot("8lastlap"); yield return new WaitForSecondsRealtime(0.4f); W("  CARD hidden before the last lap=" + hidden + ", back for the change=" + (barIn > 0.99f));
        practiceSolo = true; JukeSwitch(was); BarShow.Value = show; BarPlace.Value = place; PracticeRacers.Value = racers; JukeFollow.Value = f0; JukeJoin.Value = j0; PairStore.Value = pairs0; LoadPairs(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    IEnumerator NowTest()
    {
        int show = BarShow.Value, place = BarPlace.Value, size = BarSize.Value, racers = PracticeRacers.Value; bool was = jukeOn; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; BarShow.Value = 1; BarPlace.Value = 0; BarSize.Value = 100; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "now_" + n + ".png")); Func<string, WaitForSecondsRealtime> wait = q => new WaitForSecondsRealtime(float.Parse(q, System.Globalization.CultureInfo.InvariantCulture));
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 10f && !CanSwap) yield return null; JukeSwitch(false); yield return wait("0.5"); PlaySong(songs[1]); while (songBusy) yield return null; yield return wait("2.5"); string bands = string.Join(" ", barBand.Select(q => q.ToString("F1"))); shot("race"); yield return wait("0.4"); bool seen = barIn > 0.99f; yield return wait("6"); W("  NOW in a race: shown=" + seen + ", gone after a moment=" + (barIn <= 0) + ", moving bars=" + bands);
        BarShow.Value = 2; BarPlace.Value = 1; yield return wait("1"); shot("top"); yield return wait("0.4"); BarPlace.Value = 0; page = MusicPage; selected = rows.FindIndex(q => q.label == "Next song"); OpenMenu(true); yield return wait("0.8"); shot("menu"); yield return wait("0.4"); string a = SongName(nowSong); rows[selected].press(); yield return null; while (songBusy) yield return null; yield return null; string b = SongName(nowSong); rows[selected + 1].press(); yield return null; while (songBusy) yield return null; yield return null; W("  NOW next and previous: " + a + " > " + b + " > " + SongName(nowSong)); OpenMenu(false);
        yield return TravelNow("NOMAD - ProvingGrounds Outside", null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && FootMe == null) yield return null; yield return wait("1.5"); shot("foot"); yield return wait("0.4"); W("  NOW on foot: shown=" + (barIn > 0.99f) + ", talking=" + Talking); yield return TravelNow("MENU - MAIN MENU", null); yield return wait("2"); W("  NOW in the game's menu: shown=" + (barIn > 0)); JukeSwitch(was); BarShow.Value = show; BarPlace.Value = place; BarSize.Value = size; PracticeRacers.Value = racers; PracticeCar.Value = car0;
    }
}
