using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Aura2API;
using UnityEngine;

// Light haze is worked out in a box of small cells in front of the camera, always the same number, however small the picture is. That made it the most expensive single option on a handheld.
// FAST uses fewer cells: a third of the work, and in a standing picture the difference is smaller than the haze's own noise.
public partial class XFPerfFix
{
    static BepInEx.Configuration.ConfigEntry<bool> HazeFull; static readonly Vector3Int hazeCells = new Vector3Int(96, 54, 64);
    static readonly Dictionary<AuraCamera, AuraQualitySettings> hazeOwn = new Dictionary<AuraCamera, AuraQualitySettings>(); static readonly Dictionary<AuraQualitySettings, AuraQualitySettings> hazeLight = new Dictionary<AuraQualitySettings, AuraQualitySettings>();
    static int HazeLevel(GraphicsEditor.GraphicsSettings s) { return s.VOLUME_Quality == 0 ? 0 : HazeFull.Value ? 2 : 1; }
    static void SetHaze(ref GraphicsEditor.GraphicsSettings s, float v) { s.VOLUME_Quality = v > 0 ? 1 : 0; if (v > 0) HazeFull.Value = v > 1; }
    static void ApplyHaze()
    {
        foreach (var dead in hazeOwn.Keys.Where(q => q == null).ToList()) hazeOwn.Remove(dead); foreach (var old in hazeLight.Keys.Where(q => q == null).ToList()) { if (hazeLight[old] != null) Destroy(hazeLight[old]); hazeLight.Remove(old); }
        foreach (var a in FindObjectsByType<AuraCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a.frustumSettings == null) continue; AuraQualitySettings own; if (!hazeOwn.TryGetValue(a, out own)) hazeOwn[a] = own = a.frustumSettings.QualitySettings; if (own == null) continue; var want = own;
            if (On && !HazeFull.Value)
            {
                AuraQualitySettings light; if (!hazeLight.TryGetValue(own, out light) || light == null) { light = Instantiate(own); light.name = own.name + " (fast)"; light.hideFlags = HideFlags.DontSave; var g = own.frustumGridResolution; light.frustumGridResolution = new Vector3Int(Mathf.Min(g.x, hazeCells.x), Mathf.Min(g.y, hazeCells.y), Mathf.Min(g.z, hazeCells.z)); hazeLight[own] = light; }   // the file itself is shared by all tracks and stays as it is
                want = light;
            }
            if (a.frustumSettings.qualitySettings != want) a.frustumSettings.QualitySettings = want;
        }
    }

    // hazelook <tracks>: the same short camera move on several tracks with full haze, fast haze, full again and none. Flicker or trails show up as a larger difference than between the two full ones.
    IEnumerator HazeLook(string v)
    {
        int many = v == "" ? 5 : int.Parse(v), racers = PracticeRacers.Value, perf = PerfLevel.Value; string car0 = PracticeCar.Value; bool full0 = HazeFull.Value, saves = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; PerfLevel.Value = 0; var gs = GraphicsEditor.CurrentSettings; int step = Mathf.Max(1, tracks.Count / many);
        for (int k = 0; k < many && k * step < tracks.Count; k++)
        {
            testSettings = null; yield return TravelNow(tracks[k * step], null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; yield return new WaitForSecondsRealtime(1.5f); var cam = upCam != null ? upCam : Camera.main; var aura = cam == null ? null : cam.GetComponent<AuraCamera>(); int no = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex; if (aura == null) { W("  HAZELOOK " + no + ": no haze here"); continue; }
            Time.timeScale = 0; var cc = cam.GetComponent<CarCamera>(); if (cc != null) cc.enabled = false; var p0 = cam.transform.position; var r0 = cam.transform.rotation; var shots = new List<Color32[]>[4];
            for (int kind = 0; kind < 4; kind++)
            {
                HazeFull.Value = kind != 1; testSettings = gs; GraphicsEditor.CurrentSettings.VOLUME_Quality = kind == 3 ? 0 : 1; Reapply(); cam.transform.SetPositionAndRotation(p0, r0); yield return new WaitForSecondsRealtime(1.2f); shots[kind] = new List<Color32[]>();
                for (int i = 0; i <= 60; i++)
                {
                    cam.transform.SetPositionAndRotation(p0 + r0 * Vector3.forward * (i * 0.6f), r0 * Quaternion.Euler(0, i * 0.4f, 0)); yield return new WaitForEndOfFrame(); if (i % 20 != 0) continue;
                    var pic = ScreenCapture.CaptureScreenshotAsTexture(); shots[kind].Add(pic.GetPixels32()); if (i == 40) System.IO.File.WriteAllBytes(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "haze_" + no + "_" + new[] { "full", "fast", "full_again", "off" }[kind] + ".png"), pic.EncodeToPNG()); Destroy(pic);
                }
            }
            Func<int, int, string> apart = (a, b) => string.Join("/", shots[a].Select((q, i) => { double sum = 0; int n = 0; var z = shots[b][i]; for (int x = 0; x < Math.Min(q.Length, z.Length); x += 31, n++) sum += Math.Abs(q[x].r - z[x].r) + Math.Abs(q[x].g - z[x].g) + Math.Abs(q[x].b - z[x].b); return N2(sum / Math.Max(1, n) / 3); }).ToArray());
            W("  HAZELOOK " + no + ": density " + aura.frustumSettings.BaseSettings.density + ", cells full " + hazeOwn[aura].frustumGridResolution + " | standing and three times while moving, of 255: full against full " + apart(0, 2) + ", full against fast " + apart(0, 1) + ", full against none " + apart(0, 3));
            cam.transform.SetPositionAndRotation(p0, r0); if (cc != null) cc.enabled = true; Time.timeScale = 1;
        }
        Time.timeScale = 1; testSettings = null; GraphicsEditor.CurrentSettings = gs; HazeFull.Value = full0; Config.SaveOnConfigSet = saves; Reapply(); PracticeRacers.Value = racers; PracticeCar.Value = car0; PerfLevel.Value = perf; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
