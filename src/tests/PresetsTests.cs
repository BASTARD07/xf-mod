using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using GS = GraphicsEditor.GraphicsSettings;

// Tests for Presets.cs. Not part of the download.
public partial class XFPerfFix
{
    // How long does the picture stop when texture quality changes, and does loading them differently help?
    IEnumerator TextureTest()
    {
        var all = Resources.FindObjectsOfTypeAll<Texture2D>().Where(q => q.mipmapCount > 1).ToList(); W("  TEXTURES with sizes=" + all.Count + " able to stream=" + all.Count(q => q.streamingMipmaps) + " streaming on=" + QualitySettings.streamingMipmapsActive + " upload slice=" + QualitySettings.asyncUploadTimeSlice + " ms buffer=" + QualitySettings.asyncUploadBufferSize + " MB");
        int keep = QualitySettings.globalTextureMipmapLimit, slice = QualitySettings.asyncUploadTimeSlice, buffer = QualitySettings.asyncUploadBufferSize;
        foreach (bool big in new[] { false, true })
        {
            if (big) { QualitySettings.asyncUploadTimeSlice = 8; QualitySettings.asyncUploadBufferSize = 256; }
            foreach (int q in new[] { 1, 2, 0 })
            {
                yield return new WaitForSecondsRealtime(0.5f); QualitySettings.globalTextureMipmapLimit = q; float worst = 0, t0 = Time.unscaledTime; int slow = 0;
                while (Time.unscaledTime - t0 < 1.2f) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.03f) slow++; }
                W("  TEXTURES to limit " + q + (big ? " bigger upload" : " as it is") + ": longest stop=" + (worst * 1000).ToString("F0") + " ms, slow frames=" + slow);
            }
        }
        QualitySettings.globalTextureMipmapLimit = keep; QualitySettings.asyncUploadTimeSlice = slice; QualitySettings.asyncUploadBufferSize = buffer; yield return new WaitForSecondsRealtime(0.5f);
        // the menu row: four quick steps must load once
        page = 0; selected = rows.FindIndex(r => r.label == "Textures"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); int stops = 0; for (int k = 0; k < 4; k++) { rows[selected].change(-1); yield return null; if (Time.unscaledDeltaTime > 0.05f) stops++; } string shown = rows[selected].value(); int at1 = QualitySettings.globalTextureMipmapLimit;
        yield return new WaitForSecondsRealtime(1.5f); W("  TEXTURES menu: shows " + shown + ", stops while stepping=" + stops + ", limit during=" + at1 + " after=" + QualitySettings.globalTextureMipmapLimit); rows[selected].change(4); yield return new WaitForSecondsRealtime(1.2f); OpenMenu(false);
    }
    IEnumerator PresetTest()
    {
        string my = MyGraphics.Value; var before = ReadLook(GraphicsEditor.CurrentSettings); var row = rows.First(q => q.label == "Preset"); page = 0; selected = rows.IndexOf(row); OpenMenu(true); yield return new WaitForSecondsRealtime(0.5f); W("  PRESET start: " + row.value() + " | " + string.Join(" ", before));
        foreach (int p in new[] { 1, 2, 3, 4, 0 })
        {
            UsePreset(p); yield return new WaitForSecondsRealtime(1.6f); var now = ReadLook(GraphicsEditor.CurrentSettings); W("  PRESET " + presetNames[p] + ": shows " + row.value() + ", fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime * (livePage ? 1f / LiveSpeed : 1f))).ToString("F0") + " gpu=" + msNow.ToString("F1") + " ms | " + string.Join(" ", now) + (p == 0 ? " | same as at the start=" + SameLook(now, before) : ""));
            ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "preset" + p + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        OpenMenu(false); MyGraphics.Value = my;
    }
}
