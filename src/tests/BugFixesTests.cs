using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Tests for BugFixes.cs. Not part of the download.
public partial class XFPerfFix
{
    System.Collections.IEnumerator ClothTest()
    {
        var me = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.Inp != null && q.Inp.Player); var mine = me.transform.root.GetComponentsInChildren<DynamicBone>();
        W("  CLOTH parts=" + mine.Length + " " + string.Join("; ", mine.Take(6).Select(q => q.name + " mode was " + cloth[q] + " rate=" + q.m_UpdateRate)) + " | body interpolation=" + me.rigid.interpolation + " animator=" + (me.anim == null ? "-" : me.anim.updateMode.ToString()));
        var tips = new List<Transform>(); foreach (var d in mine) { var t = d.m_Root != null ? d.m_Root : d.m_Roots != null && d.m_Roots.Count > 0 ? d.m_Roots[0] : null; while (t != null && t.childCount > 0) t = t.GetChild(0); if (t != null) tips.Add(t); }
        bool keep = SmoothCloth.Value; int cap = Application.targetFrameRate, uk = UpscalerKind.Value; UpscalerKind.Value = 1;
        foreach (int fps in new[] { 60, 1000 }) foreach (bool smooth in new[] { false, true })
        {
            SmoothCloth.Value = smooth; ApplyCloth(); Application.targetFrameRate = fps; yield return new WaitForSecondsRealtime(1f);
            foreach (bool run in new[] { false, true })
            {
                testForward = run; yield return new WaitForSecondsRealtime(0.5f); var a = new Vector3[tips.Count]; var b = new Vector3[tips.Count]; double shake = 0; int n = 0; float t0 = Time.unscaledTime;
                while (Time.unscaledTime - t0 < 1.2f) { yield return new WaitForEndOfFrame(); for (int i = 0; i < tips.Count; i++) { var p = me.Skin.InverseTransformPoint(tips[i].position); if (n > 1) { var v1 = b[i] - a[i]; var v2 = p - b[i]; if (Vector3.Dot(v1, v2) < 0) shake += Mathf.Min(v1.magnitude, v2.magnitude); } a[i] = b[i]; b[i] = p; } n++; }
                W("  CLOTH cap " + fps + " " + (smooth ? "smooth" : "original") + (run ? " running" : " standing") + ": " + (n / 1.2f).ToString("F0") + " fps, back-and-forth shake per second=" + (shake / 1.2 * 1000 / Math.Max(1, tips.Count)).ToString("F2"));
            }
            testForward = false;
        }
        SmoothCloth.Value = keep; ApplyCloth(); Application.targetFrameRate = cap; UpscalerKind.Value = uk;
    }
    static string SaveTest()
    {
        string p = Path.Combine(BepInEx.Paths.CachePath, "savetest.gs"); foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        SafeWrite(p, "{\"a\":1}"); SafeWrite(p, "{\"a\":2}"); bool two = File.ReadAllText(p) == "{\"a\":2}" && File.ReadAllText(p + ".spare") == "{\"a\":1}";
        SafeWrite(p, ""); SafeWrite(p, "null"); bool refused = File.ReadAllText(p) == "{\"a\":2}"; File.WriteAllText(p, ""); bool restored = SafeRead(p) == "{\"a\":1}"; File.WriteAllText(p, "{\"a\":3,"); bool half = SafeRead(p) == "{\"a\":1}";
        SafeWrite(p, "{\"a\":4}"); bool spareKept = File.ReadAllText(p + ".spare") == "{\"a\":1}" && File.ReadAllText(p) == "{\"a\":4}"; foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        SafeWrite(p, "{\"a\":5}"); Directory.CreateDirectory(p + ".new"); SafeWrite(p, "{\"a\":6}"); bool stays = File.ReadAllText(p) == "{\"a\":5}"; Directory.Delete(p + ".new"); Directory.CreateDirectory(p + ".spare"); SafeWrite(p, "{\"a\":7}"); bool staysToo = File.ReadAllText(p) == "{\"a\":7}"; Directory.Delete(p + ".spare"); SafeWrite(p, "{\"a\":8}"); bool goesOn = File.ReadAllText(p) == "{\"a\":8}"; File.Delete(p); bool gone = SafeRead(p) == "{\"a\":7}"; toast = null; foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        return "disk trouble keeps the old save, a blocked spare does not stop saving=" + (stays && staysToo) + " and later ones work=" + goesOn + " missing file comes from the spare=" + gone + " normal save+spare=" + two + " empty refused=" + refused + " empty file restored=" + restored + " half file restored=" + half + " damaged file never becomes the spare=" + spareKept + " | places=" + swapped + " | input loop=" + Rewired.ReInput.configuration.updateLoop;
    }
}
