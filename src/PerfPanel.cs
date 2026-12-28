using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The on-screen numbers as a real panel of the game's own display system. Drawing them anew for every picture was the most expensive single script of all, and more than the other 30 cars together. This one is only touched when a number changes.
public partial class XFPerfFix
{
    class PerfPanel
    {
        readonly GameObject root; readonly Canvas canvas; readonly Image back; readonly RawImage graph; readonly Image middle; readonly List<Text> left = new List<Text>(), right = new List<Text>(); readonly Texture2D bars; readonly Color32[] dots; public const int Bars = 120, High = 58; string laid = ""; int used, version = -1, shadeNow = -1; Rect wasAt; float wasU; Font wasFont; bool wasGraph; Color accentNow; public int drawn = -9; public bool Shown { get { return canvas.enabled; } }
        // One corner is cut off, as on the other windows. Stretched in the middle, so the corner keeps its shape.
        static Sprite cutCorner; static Sprite CutCorner { get { if (cutCorner == null) { const int n = 64, c = 24; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(y - (x - (n - c)) + 0.5f))); t.Apply(); cutCorner = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(4, c + 2, c + 2, 4)); cutCorner.hideFlags = HideFlags.HideAndDontSave; } return cutCorner; } }
        public PerfPanel()
        {
            root = new GameObject("XF numbers") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(root); canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30000; canvas.pixelPerfect = false; back = Make<Image>("back"); graph = Make<RawImage>("graph"); middle = Make<Image>("middle"); middle.color = new Color(1, 1, 1, 0.35f);
            bars = new Texture2D(Bars, High, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; dots = new Color32[Bars * High]; graph.texture = bars;
        }
        T Make<T>(string name) where T : Graphic { var o = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave }; o.transform.SetParent(root.transform, false); var g = o.AddComponent<T>(); g.raycastTarget = false; var r = g.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); return g; }
        static void Put(Graphic g, float x, float y, float w, float h) { var r = g.rectTransform; r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); }
        Text Line(List<Text> all, int i) { while (all.Count <= i) { var t = Make<Text>("line"); t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = false; all.Add(t); } return all[i]; }
        static void Say(Text t, string s, Font f, int size, bool bold, Color c, TextAnchor a) { if (t.font != f) t.font = f; if (t.fontSize != size) t.fontSize = size; var st = bold ? FontStyle.Bold : FontStyle.Normal; if (t.fontStyle != st) t.fontStyle = st; if (t.color != c) t.color = c; if (t.alignment != a) t.alignment = a; if (t.text != s) t.text = s; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); }
        // Everything has its place once; it moves only when the number of lines, the size or the corner changes.
        public void Show(Rect at, float u, List<string[]> lines, Font font, bool withGraph, Func<float, int> px)
        {
            drawn = Time.frameCount; if (!canvas.enabled) canvas.enabled = true; if (version == linesVersion && at == wasAt && u == wasU && font == wasFont && withGraph == wasGraph && shadeNow == PerfOpacity.Value && accentNow == Accent) return; version = linesVersion; wasAt = at; wasU = u; wasFont = font; wasGraph = withGraph; shadeNow = PerfOpacity.Value; accentNow = Accent; var shade = new Color(0, 0, 0, PerfOpacity.Value / 100f); if (back.color != shade) back.color = shade; string want = at + "|" + u + "|" + lines.Count + "|" + withGraph + "|" + string.Concat(lines.ConvertAll(q => q[0] == "" ? "0" : "1").ToArray()); bool move = want != laid; laid = want; if (move) Put(back, at.x, at.y, at.width, at.height);
            var shape = styling ? CutCorner : null; if (back.sprite != shape) { back.sprite = shape; back.type = shape == null ? Image.Type.Simple : Image.Type.Sliced; } if (shape != null) back.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, 18f * u);
            float line = 21 * u, y = at.y + 7 * u; int n = 0; for (int k = 0; k < lines.Count; k++)
            {
                var l = lines[k]; if (l[0] == "") { y += line * 0.4f; continue; } var a = Line(left, n); var b = Line(right, n); n++; Say(a, l[0].TrimStart(), font, px(15 * u), false, new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft); Say(b, l[1], font, px((k == 0 ? 18 : 15) * u), true, k == 0 ? Accent : Color.white, TextAnchor.MiddleRight);
                if (move) { float inset = l[0].StartsWith(" ") ? 13 * u : 0; Put(a, at.x + 10 * u + inset, y, at.width - 20 * u - inset, line); Put(b, at.x + 10 * u, y, at.width - 20 * u, line); } y += line;
            }
            for (int k = n; k < used; k++) { left[k].gameObject.SetActive(false); right[k].gameObject.SetActive(false); } used = n;
            if (graph.enabled != withGraph) graph.enabled = middle.enabled = withGraph; if (withGraph && move) { float bottom = at.yMax - 8 * u, full = 58 * u; Put(graph, at.x + 10 * u, bottom - full, at.width - 20 * u, full); Put(middle, at.x + 10 * u, bottom - full * 0.5f, at.width - 20 * u, 1); }
        }
        public void Graph(float[] ms, float avg)
        {
            var none = new Color32(0, 0, 0, 0); for (int k = 0; k < Bars; k++) { float v = ms[k]; int up = v <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(High * Mathf.Clamp01(v / (avg * 4f)))); Color32 c = v > avg * 2f ? new Color(1f, 0.35f, 0.3f) : v > avg * 1.4f ? new Color(1f, 0.78f, 0.2f) : new Color(0.35f, 0.85f, 0.5f); int x = Bars - 1 - k; for (int y = 0; y < High; y++) dots[y * Bars + x] = y < up ? c : none; } bars.SetPixels32(dots); bars.Apply(false);
        }
        public void Hide() { if (canvas.enabled) canvas.enabled = false; }
    }
    static int linesVersion; static PerfPanel panel; static float graphNext; static bool oldNumbers;   // oldNumbers: for comparing in tests
    static void WatchPanel() { if (panel != null && panel.Shown && Time.frameCount - panel.drawn > 1) panel.Hide(); }
}
