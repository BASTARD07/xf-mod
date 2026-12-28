using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Tests for RaceMusic.cs. Not part of the download.
public partial class XFPerfFix
{
    // The same loudness reading on foot and in a race, with the player's own volumes: running and fighting against driving flat out.
    System.Collections.IEnumerator FootRaceTest()
    {
        int racers = PracticeRacers.Value; bool keep = EvenMusic.Value; string car = PracticeCar.Value; PracticeRacers.Value = 5; PracticeCar.Value = "0,0"; EvenMusic.Value = false; var buf = new float[1024]; double[] rms = new double[8]; float[] peak = new float[8]; string[] names = { "on foot", "on foot, no music", "in a race", "in a race, no music", "in a race, evened out" };
        for (int k = 0; k < 5; k++)
        {
            if (k == 0) { yield return TravelNow("NOMAD - ProvingGrounds Outside", null); yield return new WaitForSecondsRealtime(4f); testForward = true; testPress = "X"; }
            if (k == 2) { testForward = false; testPress = null; yield return TravelNow(tracks.Find(q => q.EndsWith("Beach")), null); testThrottle = true; float w0 = Time.unscaledTime; while (Time.unscaledTime - w0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; }
            if (k == 4) { EvenMusic.Value = true; OverallApply(); } if (k % 2 == 1) Mix.SetFloat("MusicVolume", -80); else MusicApply(); yield return new WaitForSecondsRealtime(0.4f); double sum = 0; int n = 0; float s0 = Time.unscaledTime, main; Mix.GetFloat("MainVolume", out main);
            while (Time.unscaledTime - s0 < 2.2f) { yield return new WaitForEndOfFrame(); for (int ch = 0; ch < 2; ch++) { AudioListener.GetOutputData(buf, ch); foreach (var v in buf) { sum += v * v; peak[k] = Mathf.Max(peak[k], Mathf.Abs(v)); } n += buf.Length; } } rms[k] = Math.Sqrt(sum / n);
            W("  FOOTRACE " + names[k] + ": " + Db(rms[k]) + ", highest " + Db(peak[k]) + ", overall volume=" + main.ToString("F1") + (MyCar == null ? "" : ", speed=" + MyCar.Car.rigid.linearVelocity.magnitude.ToString("F0")));
        }
        testThrottle = false; W("  FOOTRACE race is " + (20 * Math.Log10(rms[2] / rms[0])).ToString("F1") + " dB against on foot, without music " + (20 * Math.Log10(rms[3] / rms[1])).ToString("F1") + " dB"); EvenMusic.Value = keep; OverallApply(); PracticeRacers.Value = racers; PracticeCar.Value = car; MusicApply(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    System.Collections.IEnumerator EvenTest()
    {
        bool keep = EvenMusic.Value; int racers = PracticeRacers.Value, vol = RaceMusic.Value; PracticeRacers.Value = 0; RaceMusic.Value = 100; var buf = new float[1024]; string[] all = { "", "" };
        foreach (var t in new[] { "Sky", "Forest", "Beach" })
        {
            yield return TravelNow(tracks.Find(q => q.EndsWith(t)), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !Array.Exists(FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), a => a.isPlaying && a.outputAudioMixerGroup != null && a.outputAudioMixerGroup.name == "Music" && a.volume > 0.35f)) yield return null; yield return new WaitForSecondsRealtime(1.2f);
            for (int k = 0; k < 2; k++) { EvenMusic.Value = k == 1; MusicApply(); Mix.SetFloat("CarsVolume", -80); Mix.SetFloat("SfxVolume", -80); var man = Music.Manager; man.intro_a.Stop(); man.loop_a.Play(); man.loop_a.timeSamples = (int)(man.loop_a.clip.samples * 0.3f); man.loop_a.volume = songMax; double sum = 0; int n = 0; float s0 = Time.unscaledTime; while (Time.unscaledTime - s0 < 1.6f) { yield return new WaitForEndOfFrame(); if (Time.unscaledTime - s0 < 0.3f) continue; AudioListener.GetOutputData(buf, 0); foreach (var v in buf) sum += v * v; n += buf.Length; } all[k] += t + " " + Db(Math.Sqrt(sum / n)) + "; "; } W("  EVEN " + t + ": song=" + songOn + " track volume=" + songMax + " correction=" + EvenGain.ToString("F1") + " dB");
        }
        W("  EVEN as in the game: " + all[0] + " | evened out: " + all[1]); EvenMusic.Value = keep; PracticeRacers.Value = racers; RaceMusic.Value = vol; GameVolumes(); yield return TravelNow("MENU - MAIN MENU", null);
    }
    System.Collections.IEnumerator MusicTest()
    {
        Func<string> playing = () => { var l = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); string t = ""; foreach (var a in l) if (a.isPlaying && a.volume > 0.01f && a.clip != null && a.outputAudioMixerGroup != null && a.outputAudioMixerGroup.name == "Music") t += a.clip.name + " " + a.volume.ToString("F2") + "; "; return t == "" ? "nothing" : t; };
        yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(2.5f); W("  MUSIC playing in the main menu: " + playing()); yield return TravelNow("NOMAD - ProvingGrounds Outside", null); yield return new WaitForSecondsRealtime(4f); W("  MUSIC playing in the proving grounds: " + playing());
        yield return TravelNow(tracks.Find(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(9f); W("  MUSIC playing in practice: " + playing());
        int keep = RaceMusic.Value; float own = OptionsMenu.CurrentSettings.Volume_Music; Func<string> level = () => { float f; Mix.GetFloat("MusicVolume", out f); return f.ToString("F1"); }; RaceMusic.Value = 200; yield return TravelNow(tracks.Find(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(1.5f);
        W("  MUSIC own setting=" + own + ": in a race at 200%=" + level()); RaceMusic.Value = 100; MusicApply(); W("  MUSIC in a race at 100%=" + level()); RaceMusic.Value = 200; MusicApply(); MusicPlain(); W("  MUSIC what the options menu reads=" + level()); MusicApply();
        yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(0.5f); W("  MUSIC in the main menu=" + level() + ", own setting after=" + OptionsMenu.CurrentSettings.Volume_Music); RaceMusic.Value = keep; MusicApply();
    }
}
