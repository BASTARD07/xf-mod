using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Music in races only, on top of the game's own music volume.
public partial class XFPerfFix
{
    static ConfigEntry<int> RaceMusic; static AudioMixer musicMixer;
    static ConfigEntry<bool> EvenMusic;   // Measured: a race is 1.7 dB louder than the on-foot parts, music aside, so only the music and the extra volume of some stages need evening out.
     static string songOn; static float songMax = 1f; const float EvenLevel = -14f;   // the level every song is brought to, about the middle of what the game's songs come out at
    static bool InRace { get { return tracks.Contains(SceneManager.GetActiveScene().name); } }
    static float MusicBoost { get { return !On ? 0f : (RaceMusic.Value == 100 || !InRace ? 0f : 20f * Mathf.Log10(RaceMusic.Value / 100f)) + (EvenMusic.Value && !JukeLive ? EvenGain : 0f); } }
    // Songs are recorded at different loudness, and each track plays its song at its own volume. Both are known, so the difference can be taken out.
    static float EvenGain { get { var s = songOn == null ? null : Array.Find(songs, q => q.loop == songOn); return s == null ? 0f : Mathf.Clamp(EvenLevel - (s.loud + 20f * Mathf.Log10(Mathf.Max(0.05f, songMax))), -10f, 10f); } }
    static void SongStarts(AudioClip __1, float __4) { songOn = __1 == null ? null : __1.name; songMax = __4; MusicApply(); }
    static void SetupRaceMusic(ConfigFile cfg, Harmony h)
    {
        RaceMusic = cfg.Bind("Sound", "MusicInRaces", 100, new ConfigDescription("Loudness of the music in races, in percent of the original.", new AcceptableValueRange<int>(50, 400)));
        EvenMusic = cfg.Bind("Sound", "EvenRaceMusic", false, "Brings the music of every track to the same loudness."); I.Patch(h, typeof(Music), "PlayNextSong", null, nameof(SongStarts));
        I.Patch(h, typeof(RaceManager), "Start", null, nameof(OverallApply)); I.Patch(h, typeof(CharacterStageVolumeAdjustment), "Start", null, nameof(OverallApply));
        I.Patch(h, typeof(OptionsMenu), "SetSettings", null, nameof(MusicApply)); I.Patch(h, typeof(OptionsMenu), "Update", nameof(MusicPlain), nameof(MusicApply));
        // The game's own three volumes, so everything can be balanced by ear in one place. The game keeps them in decibels, from -80 to 0.
        Func<float, int> percent = db => Mathf.RoundToInt(100f * Mathf.Pow(10f, db / 20f)); Func<int, float> decibel = p => p <= 0 ? -80f : Mathf.Clamp(20f * Mathf.Log10(p / 100f), -80f, 0f);
        Action<string, string, Func<float>, Action<float>> vol = (label, help, get, set) =>
        {
            Action<int> put = p => { if (OptionsMenu.CurrentSettings == null) return; set(decibel(Mathf.Clamp(p, 0, 100))); GameVolumes(); volumesTouched = true; };
            rows.Insert(rows.FindIndex(q => q.section == "PERFORMANCE DISPLAY"), new Row { page = 2, section = "SOUND", label = label, help = help, value = () => OptionsMenu.CurrentSettings == null ? "-" : percent(get()) + "%", change = d => put(percent(get()) + d * 5), type = put, min = 0, max = 100, reset = () => put(100) });
        };
        vol("Cars", "Engines, boosts and crashes. Same as in the game's settings.", () => OptionsMenu.CurrentSettings.Volume_Cars, v => OptionsMenu.CurrentSettings.Volume_Cars = v); vol("Effects", "All other sounds. Same as in the game's settings.", () => OptionsMenu.CurrentSettings.Volume_Sfx, v => OptionsMenu.CurrentSettings.Volume_Sfx = v); vol("Music", "The volume of all music. Same as in the game's settings.", () => OptionsMenu.CurrentSettings.Volume_Music, v => OptionsMenu.CurrentSettings.Volume_Music = v);
        rows.Insert(rows.FindIndex(q => q.section == "PERFORMANCE DISPLAY"), new Row { page = 2, section = "SOUND", label = "Music in races", help = "The volume of the music in races only. 100% is the original.", value = () => RaceMusic.Value + "%", change = d => { RaceMusic.Value = Mathf.Clamp(RaceMusic.Value + d * 10, 50, 400); MusicApply(); }, reset = () => { RaceMusic.Value = 100; MusicApply(); } });
        rows.Insert(rows.FindIndex(q => q.section == "SOUND"), new Row { page = 2, section = "SOUND", label = "Even out volume", help = "Makes every song equally loud. In the original, some are three times as loud as others.", value = () => EvenMusic.Value ? "ON" : "OFF", change = d => { EvenMusic.Value = d > 0; OverallApply(); }, press = () => { EvenMusic.Value = !EvenMusic.Value; OverallApply(); }, reset = () => { EvenMusic.Value = false; OverallApply(); } });
        SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) OverallApply(); };   // a race's louder setting must not follow the player out of it
    }
    // The game's options menu reads the music volume back from the mixer, so it must never see the extra loudness, or it would save it as the player's own setting.
    // The game raises the overall volume in its on-foot stages and sets it to normal in races, which are quieter to begin with. Evened out: no raise on foot, and races lifted to the same loudness.
    static void OverallApply()
    {
        if (musicMixer == null) musicMixer = Mix; if (musicMixer == null) return; var stage = InRace ? null : FindAnyObjectByType<CharacterStageVolumeAdjustment>(); float plain = stage == null ? 0f : stage.VolumeAdd; musicMixer.SetFloat("MainVolume", !On || !EvenMusic.Value ? plain : 0f); MusicApply();
    }
    static bool volumesTouched;
    static void GameVolumes() { if (musicMixer == null) musicMixer = Mix; if (musicMixer == null || OptionsMenu.CurrentSettings == null) return; musicMixer.SetFloat("CarsVolume", OptionsMenu.CurrentSettings.Volume_Cars); musicMixer.SetFloat("SfxVolume", OptionsMenu.CurrentSettings.Volume_Sfx); MusicApply(); }
    static void SaveVolumes() { if (!volumesTouched) return; volumesTouched = false; if (I.manual) return; try { SafeWrite(System.IO.Path.Combine(Application.dataPath, "Settings.gs"), JsonUtility.ToJson(OptionsMenu.CurrentSettings, true)); } catch (Exception e) { I.Logger.LogError("Volumes: " + e.Message); } }
    static void MusicPlain() { SetMusic(0); if (ducked) Others(0f); }
    static void MusicApply() { SetMusic(JukeFront ? -999 : MusicBoost); if (JukeFront || ducked) { ducked = JukeFront; Others(ducked ? -14f : 0f); } }
    static bool ducked; static void Others(float less) { if (musicMixer == null || OptionsMenu.CurrentSettings == null) return; musicMixer.SetFloat("CarsVolume", Mathf.Max(-80f, OptionsMenu.CurrentSettings.Volume_Cars + less)); musicMixer.SetFloat("SfxVolume", Mathf.Max(-80f, OptionsMenu.CurrentSettings.Volume_Sfx + less)); }
    static void SetMusic(float extra)
    {
        if (OptionsMenu.CurrentSettings == null) return; if (musicMixer == null) musicMixer = Mix; if (musicMixer != null) musicMixer.SetFloat("MusicVolume", extra <= -900 ? -80f : Mathf.Min(20f, OptionsMenu.CurrentSettings.Volume_Music + 10f + extra));
    }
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
