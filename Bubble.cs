using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Messages stand right beside the entry they are about. At the bottom of the menu they were easily missed.
public partial class XFPerfFix
{
    enum Tell { Done, Ask, No } static string tellTitle, tellText; static Tell tellKind; static float tellAt = -99, tellFor; static string tellPlace; static Rect tellBy;
    static string ChosenPlace { get { return page + "/" + selected + "/" + cupGrid + cupEdit + cupRow + "," + cupRace + "," + cupPick + cupRight + boxAt + (lobbyPop == null ? "" : lobbyPop.title + lobbyPop.at) + "/" + gridOpen + gridX + "," + gridY + "/" + kesGrid + kesRow + kesPickAt + kesFocus + "/" + netGrid + lobbyRow + "/" + campGrid + campPoints + campAt + "/" + shelfGrid + shelfAt + "/" + carGrid + carX + "," + carY + "/" + songGrid + songX + "," + songY + "/" + pairGrid + pairY + "/" + dayGrid + dayM + "," + dayD; } }
    static bool Telling { get { return tellText != null && Time.unscaledTime - tellAt < tellFor && tellPlace == ChosenPlace; } }   // gone as soon as another entry is chosen
    static void Bubble(Tell kind, string title, string text, float seconds) { tellKind = kind; tellTitle = title; tellText = text; tellAt = Time.unscaledTime; tellFor = seconds; tellPlace = ChosenPlace; }

    void DrawBubble(float u)
    {
        if (!Telling || tellBy.height <= 0 || searching) return; float age = Time.unscaledTime - tellAt, left = tellFor - age, a = Mathf.Clamp01(age / 0.12f) * Mathf.Clamp01(left / 0.3f); Color c = tellKind == Tell.Ask ? new Color(0.98f, 0.62f, 0.12f) : tellKind == Tell.No ? new Color(0.9f, 0.27f, 0.22f) : new Color(0.24f, 0.72f, 0.42f);
        bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; Face(false); rowStyle.fontSize = FontPx(16 * u); rowStyle.fontStyle = FontStyle.Bold; float most = 460 * u, one = rowStyle.CalcSize(new GUIContent(tellText)).x + 34 * u; rowStyle.wordWrap = true; float w = Mathf.Clamp(one, 230 * u, most), th = rowStyle.CalcHeight(new GUIContent(tellText), w - 28 * u) + 2 * u, h = Mathf.Max(34 * u + th + 12 * u, styling ? 68 * Screen.height / 1080f : 0); Face(true);
        // under the entry, or above it when there is no room; never outside the screen
        float x = Mathf.Clamp(tellBy.x + 6 * u, 8 * u, Screen.width - w - 8 * u), gap = 9 * u, y = tellBy.yMax + gap; bool under = y + h < Screen.height - 8 * u; if (!under) y = tellBy.y - gap - h; int side = 0;
        // in the list itself nothing may be covered: there it stands beside the menu, level with the entry
        if (netGrid && boxAt < 0 && !gridOpen && !kesGrid && !cupGrid && lobbyPop == null && tellBy.xMax + 18 * u + w < Screen.width) { side = 1; x = tellBy.xMax + 16 * u; y = Mathf.Clamp(tellBy.center.y - 26 * u, 8 * u, Screen.height - h - 8 * u); } else if (!AnyOverlay && menuPanel.width > 0) { if (menuPanel.xMax + 18 * u + w < Screen.width) { side = 1; x = menuPanel.xMax + 16 * u; } else if (menuPanel.x - 18 * u - w > 0) { side = -1; x = menuPanel.x - 16 * u - w; } if (side != 0) y = Mathf.Clamp(tellBy.center.y - 26 * u, menuPanel.y + 50 * u, Screen.height - h - 8 * u); } float slide = (1 - Mathf.Clamp01(age / 0.12f)) * 8 * u; if (side == 0) y += under ? -slide : slide; else x -= side * slide;
        var frame = c; frame.a = a * (tellKind == Tell.Ask ? 0.75f + 0.25f * Mathf.Sin(age * 7f) : 1f); var back = new Color(0.07f, 0.08f, 0.11f, 0.98f * a); float t = 3 * u; Fill(new Rect(x - t, y - t, w + 2 * t, h + 2 * t), frame); for (int i = 0; i < 6; i++) { float s = (6 - i) * 2.6f * u; if (side != 0) { float my = Mathf.Clamp(tellBy.center.y, y + 16 * u, y + h - 16 * u); Flat(new Rect(side > 0 ? x - t - (i + 1) * 1.5f * u : x + w + t + i * 1.5f * u, my - s, 1.6f * u, 2 * s), frame); continue; } Fill(new Rect(x + 26 * u - s, under ? y - t - (i + 1) * 1.5f * u : y + h + t + i * 1.5f * u, 2 * s, 1.6f * u), frame); } Fill(new Rect(x, y, w, h), back);
        var tc = Color.Lerp(c, Color.white, 0.35f); tc.a = a; Draw(new Rect(x + 14 * u, y + 7 * u, w - 28 * u, 22 * u), tellTitle, tc, TextAnchor.MiddleLeft, 14 * u, true); rowStyle.wordWrap = true; Draw(new Rect(x + 14 * u, y + 31 * u, w - 28 * u, th), tellText, new Color(1, 1, 1, a), TextAnchor.UpperLeft, 16 * u, true); if (tellKind == Tell.Ask) Fill(new Rect(x, y + h - 4 * u, w * Mathf.Clamp01(left / tellFor), 4 * u), frame);   // how long there is to answer
        rowStyle.wordWrap = wrap;
    }

    IEnumerator BubbleTest()
    {
        Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "tell_" + n + ".png")); string keep = ShortStore.Value; var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } Action<string> at = l => { var r = rows.First(q => q.label == l && q.page != ShortPage); page = r.page; selected = rows.IndexOf(r); PageChanged(); };
        OpenMenu(true); at("Infinite hull"); yield return null; tryPad = "Select+X"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); W("  TELL first: " + tellKind + " | " + tellTitle + " | " + tellText); shot("done"); yield return new WaitForSecondsRealtime(0.3f); at("Rewind"); yield return null; bool gone = !Telling; tryPad = "Select+X"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); W("  TELL taken already: " + tellKind + " | " + tellTitle + " | " + tellText + " | old message gone after moving=" + gone); shot("ask"); yield return new WaitForSecondsRealtime(0.3f);
        at("Infinite fuel"); yield return null; tryPad = "Select+X"; yield return null; yield return null; W("  TELL on a third entry it asks again=" + (tellKind == Tell.Ask) + ", nothing moved yet=" + (QuickOf(rows.First(q => q.label == "Infinite hull"), false).pad == "Select+X")); tryPad = "Select+X"; yield return null; yield return null; W("  TELL after the second press: " + tellKind + " | " + tellText); yield return TapKey(KeyCode.W); yield return new WaitForSecondsRealtime(0.3f); W("  TELL the game's own key: " + tellKind + " | " + tellTitle + " | " + tellText); shot("no"); yield return new WaitForSecondsRealtime(0.3f);
        page = 3; PageChanged(); OpenGrid(); OpenCarGrid(); carX = 0; carY = 5; yield return null; tryPad = "Select+Y"; yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); shot("car"); yield return new WaitForSecondsRealtime(0.3f); carGrid = false; gridX = 1; gridY = 0; Bubble(Tell.Ask, "ARE YOU SURE?", "Press again to leave this place.", 4f); yield return new WaitForSecondsRealtime(0.3f); shot("track"); yield return new WaitForSecondsRealtime(0.3f); gridOpen = false; OpenMenu(false); foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = keep;
    }
}
