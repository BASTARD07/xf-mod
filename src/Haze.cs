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
}
