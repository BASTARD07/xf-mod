using System;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Music in races only, on top of the game's own music volume.
public partial class XFPerfFix
{
    // The game's own volume control.
    static AudioMixer Mix { get { return Resources.FindObjectsOfTypeAll<AudioMixer>().FirstOrDefault(m => { float f; return m.GetFloat("MusicVolume", out f); }); } }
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
}
