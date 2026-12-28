using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Measurements for building features. Only reached through the test remote.
public partial class XFPerfFix
{
    static readonly string[] mixNames = { "MainVolume", "SfxVolume", "CarsVolume", "CarsParentVolume", "MusicVolume" };
    static AudioMixer Mix { get { return Resources.FindObjectsOfTypeAll<AudioMixer>().FirstOrDefault(m => { float f; return m.GetFloat("MusicVolume", out f); }); } }
    static string Db(double rms) { return rms < 1e-6 ? "silent" : (20 * Math.Log10(rms)).ToString("F1") + " dB"; }

    // How loud music and everything else really are at the listener: mute one side at a time.
    IEnumerator SoundProbe(string tag)
    {
        var mix = Mix; if (mix == null) { W("  SOUND no mixer"); yield break; }
        var now = mixNames.Select(n => { float f; return mix.GetFloat(n, out f) ? n + "=" + f.ToString("F1") : n + "=?"; }).ToArray(); W("  SOUND " + tag + " levels: " + string.Join(" ", now));
        foreach (var s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.isPlaying && q.clip != null && q.volume > 0.01f).OrderBy(q => q.spatialBlend).ThenByDescending(q => q.volume).Take(14))
            W("    SOURCE " + s.name + " clip=" + s.clip.name + " " + s.clip.length.ToString("F0") + "s vol=" + s.volume.ToString("F2") + " 3d=" + s.spatialBlend.ToString("F1") + " group=" + (s.outputAudioMixerGroup == null ? "-" : s.outputAudioMixerGroup.name));
        float music, sfx; mix.GetFloat("MusicVolume", out music); mix.GetFloat("SfxVolume", out sfx); var res = new List<string>();
        foreach (var part in new[] { "all", "music", "rest" })
        {
            double sum = 0; int n = 0; var buf = new float[1024]; float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 1.7f)
            {
                if (part == "music") { mix.SetFloat("SfxVolume", -80); mix.SetFloat("CarsVolume", -80); } else if (part == "rest") mix.SetFloat("MusicVolume", -80);
                yield return new WaitForEndOfFrame(); if (Time.unscaledTime - t0 < 0.5f) continue;
                for (int ch = 0; ch < 2; ch++) { AudioListener.GetOutputData(buf, ch); foreach (var v in buf) sum += v * v; n += buf.Length; }
            }
            res.Add(part + "=" + Db(Math.Sqrt(sum / Math.Max(1, n)))); mix.SetFloat("MusicVolume", music); mix.SetFloat("SfxVolume", sfx); mix.SetFloat("CarsVolume", OptionsMenu.CurrentSettings == null ? 0 : OptionsMenu.CurrentSettings.Volume_Cars);
        }
        W("  SOUND " + tag + " loudness: " + string.Join(", ", res));
    }
    IEnumerator SoundTest()
    {
        int others = PracticeRacers.Value; PracticeRacers.Value = 29; yield return SoundProbe("main menu");
        yield return TravelNow("NOMAD - ProvingGrounds Outside", null); yield return new WaitForSecondsRealtime(5f); yield return SoundProbe("proving grounds");
        foreach (var t in new[] { "Course_01 - Beach", "SaturnCity" })
        {
            yield return TravelNow(tracks.First(q => q.EndsWith(t)), null); testThrottle = true; float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 20f && (CarCamera.MainCamera == null || CarCamera.MainCamera.Car == null || CarCamera.MainCamera.Car.rigid.linearVelocity.magnitude < 20f)) yield return null;
            yield return new WaitForSecondsRealtime(1.5f); yield return SoundProbe(t); testThrottle = false;
        }
        PracticeRacers.Value = others;
    }

    // Reflex against off, each twice and in turns so a slow drift cannot decide it, with the menu closed and open.
    IEnumerator ReflexCheck()
    {
        int keep = LatencyMode.Value, up = UpscalerKind.Value; UpscalerKind.Value = 1; yield return new WaitForSecondsRealtime(1f);
        foreach (bool menu in new[] { false, true })
        {
            if (menu) { page = 0; selected = rows.FindIndex(q => q.label == "Low latency"); OpenMenu(true); }
            foreach (int m in new[] { 0, 2, 0, 2, 3, 1 })
            {
                LatencyMode.Value = m; yield return new WaitForSecondsRealtime(1.3f); ResetWindow(); double sum = 0; int n = 0; float t0 = Time.unscaledTime; float early = latencyMs;
                while (Time.unscaledTime - t0 < 1.2f) { yield return new WaitForSecondsRealtime(0.25f); sum += latencyMs; n++; }
                W("  DELAY menu " + (menu ? "open" : "closed") + " " + latencyNames[m] + ": " + (sum / n).ToString("F1") + " ms, fps=" + (1000f / frames.Average()).ToString("F0") + " queue=" + queueMs.ToString("F1") + " error=" + latencyError);
            }
        }
        OpenMenu(false); LatencyMode.Value = keep; UpscalerKind.Value = up;
    }

    // Every song in the game and where it lives. Scenes are opened beside the current one with everything switched off, then closed again.
    IEnumerator SongScan()
    {
        practice = true; hushAll = true; int n = SceneManager.sceneCountInBuildSettings; float t0 = Time.realtimeSinceStartup;
        for (int i = 0; i < n; i++)
        {
            string name = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)); if (name.StartsWith("LOADING") || SceneManager.GetActiveScene().buildIndex == i) continue; float s0 = Time.realtimeSinceStartup;
            var load = SceneManager.LoadSceneAsync(i, LoadSceneMode.Additive); while (load != null && !load.isDone) yield return null; var scene = SceneManager.GetSceneByBuildIndex(i); if (!scene.IsValid()) continue;
            var found = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<MusicPlayer>(true)).ToList(); var special = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<SpecialDaySettings>(true)).Where(q => q.AlternateMusic).ToList();
            W("  SONGS " + i + " " + name + " | " + string.Join(" ; ", found.Select(q => q.name + ": " + (q.Intro == null ? "-" : q.Intro.name) + " > " + (q.Loop == null ? "-" : q.Loop.name + " " + q.Loop.length.ToString("F0") + "s " + q.Loop.loadType) + " vol=" + q.MaxVolume.ToString("F2")).Concat(special.Select(q => "day: " + (q.NewIntro == null ? "-" : q.NewIntro.name) + " > " + (q.NewLoop == null ? "-" : q.NewLoop.name))).Distinct()) + " | " + (Time.realtimeSinceStartup - s0).ToString("F1") + " s");
            var gone = SceneManager.UnloadSceneAsync(scene); while (gone != null && !gone.isDone) yield return null; if (i % 12 == 0) { Flush(); yield return Resources.UnloadUnusedAssets(); }
        }
        hushAll = false; W("  SONGS scan took " + (Time.realtimeSinceStartup - t0).ToString("F0") + " s");
    }
    // How the game's race display is put together: its parts, sizes, anchors and fonts.
    IEnumerator HudScan()
    {
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(6f);
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.isRootCanvas))
        {
            var s = c.GetComponent<UnityEngine.UI.CanvasScaler>(); W("  HUD canvas " + c.name + " mode=" + c.renderMode + " order=" + c.sortingOrder + (s == null ? "" : " scaler=" + s.uiScaleMode + " ref=" + s.referenceResolution + " match=" + s.matchWidthOrHeight) + " fonts=" + string.Join(",", c.GetComponentsInChildren<UnityEngine.UI.Text>(true).Where(q => q.font != null).Select(q => q.font.name).Distinct()) + " animators=" + c.GetComponentsInChildren<Animator>(true).Length);
            foreach (Transform a in c.transform) { HudPart(a, 1); foreach (Transform b in a) HudPart(b, 2); }
        }
    }
    void HudPart(Transform t, int depth) { var r = t as RectTransform; if (r != null && t.gameObject.activeInHierarchy) W("    HUD " + new string('-', depth) + " " + t.name + " at=" + r.anchoredPosition.ToString("F0") + " size=" + r.rect.size.ToString("F0") + " anchors=" + r.anchorMin.ToString("F1") + r.anchorMax.ToString("F1") + " parts=" + t.childCount + " does=" + string.Join(",", t.GetComponents<MonoBehaviour>().Where(q => q != null).Select(q => q.GetType().Name))); }
    // Is the player's own car heard: as started, after changing the race music, and after swapping the car.
    IEnumerator CarSoundTest()
    {
        string keep = PracticeCar.Value; int racers = PracticeRacers.Value, music = RaceMusic.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; RaceMusic.Value = 100; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); testThrottle = true; float t0 = Time.unscaledTime;
        while (Time.unscaledTime - t0 < 20f && (MyCar == null || MyCar.Car.rigid.linearVelocity.magnitude < 15f)) yield return null; yield return new WaitForSecondsRealtime(0.8f);
        foreach (var step in new[] { "as started", "race music at 50%", "swapped to Never Centauri", "swapped to the story car" })
        {
            if (step.StartsWith("race")) { RaceMusic.Value = 50; MusicApply(); } if (step.StartsWith("swapped")) { PracticeCar.Value = step.Contains("Never") ? "9,0" : "0,5"; yield return SwapCar(); } yield return new WaitForSecondsRealtime(1f);
            var car = MyCar; var pa = car.GetComponentInChildren<PlayerAudio>(true); var mix = Mix; double sum = 0; int n = 0; var buf = new float[1024]; float s0 = Time.unscaledTime; mix.SetFloat("MusicVolume", -80);
            while (Time.unscaledTime - s0 < 1f) { yield return new WaitForEndOfFrame(); if (Time.unscaledTime - s0 < 0.25f) continue; for (int ch = 0; ch < 2; ch++) { AudioListener.GetOutputData(buf, ch); foreach (var v in buf) sum += v * v; n += buf.Length; } } MusicApply(); float cv, cp; mix.GetFloat("CarsVolume", out cv); mix.GetFloat("CarsParentVolume", out cp); var ear = FindAnyObjectByType<AudioListener>();
            Func<string, AudioSource, string> src = (name, a) => a == null ? name + "=none" : name + "=" + (a.isPlaying ? "on" : "OFF") + " vol " + a.volume.ToString("F2") + " pitch " + a.pitch.ToString("F2") + (a.isActiveAndEnabled ? "" : " DISABLED") + (a.clip == null ? " NO CLIP" : " " + a.clip.loadState);
            W("  CARSOUND " + step + ": without music heard=" + Db(Math.Sqrt(sum / Math.Max(1, n))) + ", speed=" + car.Car.rigid.linearVelocity.magnitude.ToString("F0") + ", cars=" + cv.ToString("F0") + "/" + cp.ToString("F0") + ", " + (pa == null ? "NO SOUND SCRIPT" : "script=" + pa.enabled + " knows its car=" + ((CarPhysics)HarmonyLib.AccessTools.Field(typeof(PlayerAudio), "Car").GetValue(pa) == car.Car) + " player=" + car.Car.IsPlayer + " | " + src("engine", pa.AccellSound) + " | " + src("coast", pa.DecellSound)) + " | ear is " + (ear == null ? "missing" : (ear.transform.position - car.Car.transform.position).magnitude.ToString("F0") + " away") + " | sources on car=" + car.GetComponentsInChildren<AudioSource>().Count(q => q.isPlaying));
        }
        testThrottle = false; PracticeCar.Value = keep; PracticeRacers.Value = racers; RaceMusic.Value = music; yield return TravelNow("MENU - MAIN MENU", null);
    }
    // How loud each song is by itself, a few at a time, so they can be evened out.
    IEnumerator SongLoudness()
    {
        var all = songs.Where(q => q.b != null).ToList(); var go = new GameObject("XF loudness"); var src = Enumerable.Range(0, 8).Select(i => { var a = go.AddComponent<AudioSource>(); a.spatialBlend = 0; a.volume = 0.1f; a.loop = true; return a; }).ToArray(); var buf = new float[2048]; var res = new List<string>();
        for (int at = 0; at < all.Count; at += src.Length)
        {
            var part = all.Skip(at).Take(src.Length).ToList(); var sum = new double[src.Length]; var cnt = new int[src.Length];
            foreach (float where in new[] { 0.3f, 0.65f }) { for (int i = 0; i < part.Count; i++) { src[i].clip = part[i].b; src[i].Play(); src[i].timeSamples = (int)(part[i].b.samples * where); } yield return new WaitForSecondsRealtime(0.45f); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 1f) { yield return null; for (int i = 0; i < part.Count; i++) for (int ch = 0; ch < 2; ch++) { src[i].GetOutputData(buf, ch); foreach (var v in buf) sum[i] += v * v; cnt[i] += buf.Length; } } }
            for (int i = 0; i < part.Count; i++) { src[i].Stop(); W("  LOUD " + (20 * Math.Log10(Math.Sqrt(sum[i] / Math.Max(1, cnt[i])) / 0.1 + 1e-9)).ToString("F1") + " | " + part[i].group + " | " + part[i].title + " | " + part[i].loop); }
        }
        Destroy(go);
    }
    static string CarFacts(GameObject p)
    {
        if (p == null) return "none"; var a = p.GetComponentInChildren<CarStatsApplier>(true); return p.name + (a == null ? " (no parts script)" : " parts=" + a.AllowCostumizationParts + "/" + a.Parts.Count + " load=" + a.AllowPartLoading + " paint=" + a.ApplySavedLivery + "/" + a.Liveries.Count + " meshes=" + a.LiveryMesh.Count + " id=" + a.VehicleID);
    }
    IEnumerator CarProbe()
    {
        practice = true; var all = Enumerable.Range(0, SceneManager.sceneCountInBuildSettings).Select(i => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i))).ToList();
        W("  SCENES " + string.Join(" | ", all.Where(q => !tracks.Contains(q))));
        SceneManager.LoadScene("MENU - CAR SELECT"); yield return null; yield return null; var m = FindAnyObjectByType<CarSelectMenu>();
        for (int x = 0; m != null && x < m.CarsList.Count; x++) for (int y = 0; y < m.CarsList[x].Cars.Count; y++) { var c = m.CarsList[x].Cars[y]; W("  CAR " + x + "," + y + " list=" + m.CarsList[x].Name + " car=" + (c.CarInfo == null ? "-" : c.CarInfo.CarName + " pilot=" + c.CarInfo.PilotName) + " | " + CarFacts(c.BasePrefabs)); }
        foreach (var s in all.Where(q => q.ToUpper().Contains("INTERLUDE") || q.StartsWith("MENU - STORY")).Take(8))
        {
            SceneManager.LoadScene(s); yield return null; yield return null; yield return null; foreach (var c in Resources.FindObjectsOfTypeAll<Callendar>()) { W("  CALENDAR in " + s + " " + c.name + ": " + c.Days.Count + " days"); for (int k = 0; k < c.Days.Count; k += 12) W("    DAYS " + k + ": " + string.Join(" ", c.Days.Skip(k).Take(12).Select(q => q == null || q.Day == null ? "null" : q.Day.year + "/" + q.Day.month + "(" + q.Day.MonthNumber + ")/" + q.Day.day + "/" + q.Day.dayweek + "/" + q.Day.Events.CurrentDayEvent))); }
            foreach (var i in Resources.FindObjectsOfTypeAll<InterludeMenu>()) W("  STORYCAR in " + s + ": " + CarFacts(i.PlayerCar));
        }
        yield return TravelNow("MENU - MAIN MENU", null);
    }
}
