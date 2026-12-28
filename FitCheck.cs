using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// For tests: the mod measures its own pages. Every text is held against the box it stands in and against the other texts of the same picture, on whatever page is open.
public partial class XFPerfFix
{
    static bool fitOn; struct FitText { public Rect at; public string text; public int no; public Rect given; public bool wrap; public float needs; } struct FitBox { public Rect at; public float alpha; public int no; }
    static readonly List<FitText> fitTexts = new List<FitText>(); static readonly List<FitBox> fitBoxes = new List<FitBox>(); static readonly Dictionary<string, string> fitFound = new Dictionary<string, string>(); static int fitNo, fitPictures;
    static void FitFill(Rect r, float a) { if (fitOn && a > 0.02f && r.width > 1 && r.height > 1) fitBoxes.Add(new FitBox { at = r, alpha = a, no = fitNo++ }); }
    void FitDraw(Rect r, string text)
    {
        var c = new GUIContent(text); bool wrap = rowStyle.wordWrap; Vector2 one; rowStyle.wordWrap = false; one = rowStyle.CalcSize(c); rowStyle.wordWrap = wrap; bool broken = wrap && one.x > r.width + 0.5f; float w = broken ? r.width : one.x, h = broken ? rowStyle.CalcHeight(c, r.width) : one.y; var a = rowStyle.alignment; int col = (int)a % 3, row = (int)a / 3;
        float x = col == 0 ? r.x : col == 1 ? r.center.x - w / 2 : r.xMax - w, y = row == 0 ? r.y : row == 1 ? r.center.y - h / 2 : r.yMax - h; fitTexts.Add(new FitText { at = new Rect(x, y, w, h), text = text, no = fitNo++, given = r, wrap = broken, needs = h });
    }
    static string FitPlace { get { return (campGrid ? "campaigns" : cupGrid ? "cups" : kesGrid ? "kestrel" : netGrid ? "room page" : dayGrid ? "calendar" : songGrid ? "songs" : pairGrid ? "pairs" : upGrid ? "upscaling by track" : gridOpen ? "tracks" : carGrid ? "cars" : racerGrid ? "racers" : shelfGrid ? "shelf" : !menuOpen ? "display" : "page " + page + (selected >= 0 && selected < rows.Count ? ", " + rows[selected].label : "")) + (naming ? ", typing" : popRow != null || lobbyPop != null ? ", list" : searching ? ", search" : ""); } }
    static void FitSay(string kind, FitText t, float by, string more = "") { string key = kind + "|" + t.text; if (fitFound.Count < 400 && !fitFound.ContainsKey(key)) fitFound[key] = by.ToString("F0").PadLeft(4) + " px  " + kind + "  [" + FitPlace + "]  \"" + t.text.Replace("\n", " / ") + "\"" + more; }
    // At the beginning of a picture, about the one before.
    static void FitLook()
    {
        if (!fitOn) return; fitPictures++; float one = Mathf.Max(1f, Screen.height / 1080f);
        foreach (var t in fitTexts)
        {
            if (string.IsNullOrEmpty(t.text) || t.text.Trim() == "") continue; if (t.at.x < -one || t.at.xMax > Screen.width + one || t.at.y < -3 * one || t.at.yMax > Screen.height + 3 * one) { FitSay("OFF THE SCREEN", t, Mathf.Max(-t.at.x, t.at.xMax - Screen.width, -t.at.y, t.at.yMax - Screen.height)); continue; }
            FitBox? home = null; foreach (var b in fitBoxes) if (b.no < t.no && b.at.height > t.at.height * 0.6f && b.at.width > 12 * one && b.at.Contains(new Vector2(Mathf.Max(t.at.x, t.given.x) + 1, t.at.center.y)) && (home == null || b.at.width * b.at.height <= home.Value.at.width * home.Value.at.height)) home = b;
            if (home != null) { var b = home.Value.at; float right = t.at.xMax - b.xMax, left = b.x - t.at.x; if (Mathf.Max(right, left) > 1.5f * one) FitSay("WIDER THAN ITS BOX", t, Mathf.Max(right, left)); if (t.wrap && t.at.yMax - b.yMax > 4 * one) FitSay("LONGER THAN ITS BOX", t, t.at.yMax - b.yMax); }
            if (t.wrap && t.needs > t.given.height + 6 * one) FitSay("MORE LINES THAN PLANNED", t, t.needs - t.given.height);
        }
        for (int i = 0; i < fitTexts.Count; i++) for (int j = i + 1; j < fitTexts.Count; j++)
        {
            var a = fitTexts[i]; var b = fitTexts[j]; if (a.text == b.text || a.text.Trim() == "" || b.text.Trim() == "") continue; float w = Mathf.Min(a.at.xMax, b.at.xMax) - Mathf.Max(a.at.x, b.at.x), h = Mathf.Min(a.at.yMax, b.at.yMax) - Mathf.Max(a.at.y, b.at.y); if (w < 2 * one || h < Mathf.Min(a.at.height, b.at.height) * (a.wrap || b.wrap ? 0.45f : 0.62f)) continue;   // letters fill only the middle of their line
            if (fitBoxes.Any(q => q.no > a.no && q.no < b.no && q.alpha > 0.8f && q.at.Contains(a.at.center))) continue; FitSay("OVER ANOTHER TEXT", b, w, "  on  \"" + a.text.Replace("\n", " / ") + "\"");
        }
        fitTexts.Clear(); fitBoxes.Clear(); fitNo = 0;
    }
    // Every option of every page, opened out.
    IEnumerator FitTest()
    {
        string keep = OpenStore.Value; fitOn = true; OpenMenu(true); filter = 0; foreach (int p in tabs.Concat(new[] { FixPage, LookPage, ShortPage })) { page = p; selected = FirstOn(p); PageChanged(); SetAll(p, true); int first = selected; for (int i = 0; i < 200; i++) { yield return null; yield return null; MoveSelected(1); if (selected == first) break; } }
        foreach (int p in tabs) SetAll(p, false); foreach (var q in keep.Split('|')) if (q != "") openCats.Add(q); CatsChanged(); OpenMenu(false); yield return null;
    }
    static void FitReport() { fitOn = false; I.W("  FIT pictures looked at " + fitPictures + " at " + Screen.width + "x" + Screen.height + ", found " + fitFound.Count); foreach (var q in fitFound.Values.OrderByDescending(z => z)) I.W("  FIT " + q); fitFound.Clear(); fitTexts.Clear(); fitBoxes.Clear(); fitPictures = fitNo = 0; }
}
