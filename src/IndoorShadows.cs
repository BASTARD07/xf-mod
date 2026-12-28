using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Real shadows from the lamps closest to the player. The original game has none: only the sun casts shadows.
public partial class XFPerfFix
{
    internal static ConfigEntry<int> LampShadows;
    class Lamp { public LightShadows shadows; public LightRenderMode mode; public float bias, near, strength; public int size; public bool leaving; public List<Renderer> shade = new List<Renderer>(); }
    static readonly Dictionary<Light, Lamp> lit = new Dictionary<Light, Lamp>();
    static float nextLampCheck;

    static void UpdateLamps(bool now = false)
    {
        int want = On && !comparingLamps && QualitySettings.shadows != ShadowQuality.Disable ? LampShadows.Value : 0;
        if (want == 0 && lit.Count == 0) return;
        FadeLamps();
        if (!now && Time.unscaledTime < nextLampCheck) return;
        nextLampCheck = Time.unscaledTime + 0.4f;
        var pick = new List<Light>(); var cam = Camera.main;
        if (want > 0 && cam != null)
        {
            var p = cam.transform.position;
            // lamps already casting get a small head start, so two equally close ones do not swap back and forth
            pick = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.enabled && l.intensity > 0.01f && (l.type == LightType.Point || l.type == LightType.Spot) && (lit.ContainsKey(l) || l.shadows == LightShadows.None))
                .Select(l => new { l, d = Vector3.Distance(l.transform.position, p) }).Where(q => q.d < q.l.range * 2f).OrderBy(q => lit.ContainsKey(q.l) && !lit[q.l].leaving ? q.d * 0.6f : q.d).Take(want).Select(q => q.l).ToList();
        }
        foreach (var k in lit.Keys.ToList()) { lit[k].leaving = k == null || !pick.Contains(k); if (k == null || (now && lit[k].leaving)) GiveBack(k); }
        foreach (var l in pick)
        {
            if (lit.ContainsKey(l)) continue;
            lit[l] = new Lamp { shadows = l.shadows, mode = l.renderMode, bias = l.shadowBias, near = l.shadowNearPlane, strength = l.shadowStrength, size = l.shadowCustomResolution };
            // the light sits inside its own lamp model, which would block all of it
            var owner = l.transform.parent != null ? l.transform.parent : l.transform;
            foreach (var r in owner.GetComponentsInChildren<Renderer>()) if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On && r.bounds.size.magnitude < 4f) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lit[l].shade.Add(r); }
            l.shadows = LightShadows.Soft; l.renderMode = LightRenderMode.ForcePixel; l.shadowBias = 0.02f; l.shadowNearPlane = lampNear; l.shadowStrength = now ? LampStrength : 0f; l.shadowCustomResolution = 1024;
        }
    }
    const float LampStrength = 0.85f;
    // Shadows fade in and out over about a second instead of popping when the closest lamp changes.
    static void FadeLamps()
    {
        foreach (var k in lit.Keys.ToList())
        {
            if (k == null) { GiveBack(k); continue; }
            k.shadowStrength = Mathf.MoveTowards(k.shadowStrength, lit[k].leaving ? 0f : LampStrength, Time.unscaledDeltaTime * LampStrength);
            if (lit[k].leaving && k.shadowStrength <= 0.001f) GiveBack(k);
        }
    }
    static void GiveBack(Light l)
    {
        var o = lit[l]; lit.Remove(l); foreach (var r in o.shade) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        if (l == null) return;
        l.shadows = o.shadows; l.renderMode = o.mode; l.shadowBias = o.bias; l.shadowNearPlane = o.near; l.shadowStrength = o.strength; l.shadowCustomResolution = o.size;
    }
    static bool comparingLamps; static float lampNear = 0.8f;   // lamps hang so close to the ceiling that it would block them
}
