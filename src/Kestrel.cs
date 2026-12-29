using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// The White Kestrel the way the player wants it, only for online races: paint and every part from the story's garage, free and separate from the story, in six saved builds. The story's own car, parts and money are never changed; its fitted parts are only looked at for comparing.
public partial class XFPerfFix
{
    static ConfigEntry<string> KestrelBuild; static bool kesGrid; static int kesRow, kesView; static ulong kesParts; static int kesPaint, kesPaints = 1; static bool kesOwn;
    class KesSlot { public string name; public int[] parts; public string[] words; public bool none, level; public KesSlot(string name, int first, string[] words, bool none, bool level = false) { this.name = name; this.words = words; this.none = none; this.level = level; parts = Enumerable.Range(first, words.Length).ToArray(); } }
    // The order of the parts in the game: the save file lists them in the same one.
    static readonly KesSlot[] kesSlots =
    {
        new KesSlot("Wings", 0, new[] { "STANDARD", "NO WINGS", "INWARD", "OUTER", "SHORT", "TECHY" }, false), new KesSlot("Intake", 6, new[] { "STANDARD", "OPEN", "SHOCK CONE", "SKINNY" }, false), new KesSlot("Canards", 10, new[] { "STANDARD", "HEATSINK", "VORTEX" }, true),
        new KesSlot("Afterburner", 13, new[] { "STANDARD", "STREAMLINE", "STANDARD PLUS", "HEAVY" }, false), new KesSlot("Spoiler", 17, new[] { "SKINNY", "FLAPS", "HEATSINK" }, true), new KesSlot("Engine power", 32, new[] { "LEVEL 1", "LEVEL 2", "LEVEL 3" }, true, true), new KesSlot("Booster", 35, new[] { "LEVEL 1", "LEVEL 2", "LEVEL 3" }, true, true), new KesSlot("Ram intake", 38, new[] { "LEVEL 1", "LEVEL 2", "LEVEL 3" }, true, true),
        new KesSlot("Hull heatsink", 20, new[] { "ON" }, true), new KesSlot("Hull reinforcements", 21, new[] { "ON" }, true), new KesSlot("Light engine", 22, new[] { "ON" }, true), new KesSlot("Tough engine", 23, new[] { "ON" }, true), new KesSlot("Memory engine", 24, new[] { "ON" }, true), new KesSlot("Composite drivebed", 25, new[] { "ON" }, true), new KesSlot("Airflow drivebed", 26, new[] { "ON" }, true), new KesSlot("Blowers", 27, new[] { "ON" }, true), new KesSlot("Nozzles", 28, new[] { "ON" }, true),
        new KesSlot("Bladder tanks", 29, new[] { "ON" }, true), new KesSlot("Memory tanks", 30, new[] { "ON" }, true), new KesSlot("Flow tanks", 31, new[] { "ON" }, true), new KesSlot("Better turning", 41, new[] { "ON" }, true), new KesSlot("More O2", 42, new[] { "ON" }, true), new KesSlot("Stronger hull", 43, new[] { "ON" }, true), new KesSlot("More fuel", 44, new[] { "ON" }, true)
    };
    const ulong KesStock = 1UL << 0 | 1UL << 6 | 1UL << 13;
    static void SetupKestrel(ConfigFile cfg, Harmony h)
    {
        KestrelBuild = cfg.Bind("Online", "Kestrels", "", "Written by the mod: your White Kestrels for online races. The one in your story is never touched."); LoadKestrel(); I.Patch(h, typeof(GarageMenu), "LoadPartsAndSet", nameof(OwnParts), null); I.Patch(h, typeof(CarStatsApplier), "ApplyPaint", nameof(OwnPaint), null);
        Func<Row> row = () => new Row { section = "CAR AND START", label = "My Kestrel", help = "Build up to six White Kestrels just for online races, with any paint and parts for free. Your story Kestrel isn't changed.", value = () => KesTitle, press = OpenKestrel }; int at = rows.FindIndex(q => q.label == "Your car" && q.page == OnlinePage); var r = row(); r.page = OnlinePage; r.section = "RACE"; rows.Insert(at < 0 ? rows.Count : at + 1, r); r.notice = "NOT SAVED"; r.noticeText = "Your story car is not changed.";
    }
    // Six places. 0 is the car from the story, as it is there.
    class KesBuild { public string name; public ulong parts = KesStock; public int paint; } static readonly KesBuild[] kesBuilds = Enumerable.Range(1, 6).Select(q => new KesBuild { name = "KESTREL " + q, paint = q - 1 }).ToArray(); static int kesSlot;
    static string KesTitle { get { return kesOwn ? kesBuilds[kesSlot - 1].name : "AS IN MY STORY"; } }
    static void LoadKestrel()
    {
        var v = KestrelBuild.Value.Split('|'); int at; if (v.Length == 7 && int.TryParse(v[0], out at)) { for (int i = 0; i < 6; i++) { var q = v[i + 1].Split(';'); ulong p; int c; if (q.Length == 3 && ulong.TryParse(q[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out p) && int.TryParse(q[2], out c)) { kesBuilds[i].name = q[0] == "" ? "KESTREL " + (i + 1) : q[0]; kesBuilds[i].parts = p; kesBuilds[i].paint = Mathf.Max(0, c); } } kesSlot = Mathf.Clamp(at, 0, 6); } UseKestrel(kesSlot);
    }
    static void UseKestrel(int slot) { kesSlot = slot; kesOwn = slot > 0; if (kesOwn) { kesParts = kesBuilds[slot - 1].parts; kesPaint = kesBuilds[slot - 1].paint; } }
    static void KeepKestrel() { if (kesOwn) { kesBuilds[kesSlot - 1].parts = kesParts; kesBuilds[kesSlot - 1].paint = kesPaint; } KestrelBuild.Value = kesSlot + "|" + string.Join("|", kesBuilds.Select(q => q.name.Replace("|", "").Replace(";", "") + ";" + q.parts.ToString("X") + ";" + q.paint).ToArray()); nextHello = 0; }
    // The game asks here what the story's garage has put on. Only in online races the answer is the player's build; practice and the story keep the story's car.
    static bool OwnParts(int __0, CarStatsApplier __1) { if (!practice || !netRace || !kesOwn || __0 != 0 || __1 == null) return true; PutParts(__1, kesParts); __1.ResetEverythingAndRedo(); return false; }
    static void OwnPaint(CarStatsApplier __instance, ref int __0) { if (__0 < 0 && practice && netRace && kesOwn && __instance.VehicleID == 0 && __instance.AllowPartLoading) __0 = Mathf.Clamp(kesPaint, 0, Mathf.Max(0, __instance.Liveries.Count - 1)); }
    static void PutParts(CarStatsApplier a, ulong parts) { for (int i = 0; i < a.Parts.Count && i < 64; i++) if (a.Parts[i] != null) a.Parts[i].gameObject.SetActive((parts >> i & 1) != 0); }

    static int KesAt(KesSlot s) { if (s.level) return s.parts.Count(q => (kesParts >> q & 1) != 0); int i = Array.FindIndex(s.parts, q => (kesParts >> q & 1) != 0); return s.none ? i + 1 : Mathf.Max(0, i); }
    static string KesWord(KesSlot s) { int i = KesAt(s); return s.none ? i == 0 ? s.words.Length == 1 ? "OFF" : "NONE" : s.words[i - 1] : s.words[i]; }
    static void KesSet(KesSlot s, int i) { foreach (int q in s.parts) kesParts &= ~(1UL << q); if (s.level) for (int k = 0; k < i; k++) kesParts |= 1UL << s.parts[k]; else if (!s.none) kesParts |= 1UL << s.parts[i]; else if (i > 0) kesParts |= 1UL << s.parts[i - 1]; }
    static void KesChange(int d)
    {
        if (kesRow == 0) { UseKestrel((kesSlot + d + 7) % 7); kesBase = KesNow; if (kesVs == kesSlot) NextKesOther(); if (kesOwn) PracticeCar.Value = "0,5"; } else { if (!kesOwn) { UseKestrel(1); PracticeCar.Value = "0,5"; kesBase = KesNow; } if (kesRow == 1 && kesPaints <= 1) return; if (kesRow == 1) kesPaint = (kesPaint + d + kesPaints) % kesPaints; else { var s = kesSlots[kesRow - 2]; int n = s.words.Length + (s.none ? 1 : 0); KesSet(s, (KesAt(s) + d + n) % n); } } KeepKestrel(); KesShow();
    }
    static void OpenKestrel() { if (!menuOpen) I.OpenMenu(true); kesGrid = true; kesRow = kesView = 0; kesFocus = false; kesPickAt = -1; kesBase = KesNow; AskKesStats(); KesShow(); }
    static void KesRename() { if (!kesOwn) return; var b = kesBuilds[kesSlot - 1]; StartName(b.name, q => { b.name = q; KeepKestrel(); }, 16, "NAME OF THIS KESTREL"); }
    static void UpdateKestrel(float x, float y, bool ok, bool back, bool turn, bool reset, bool name, int side, bool other)
    {
        if (kesPickAt >= 0) { int py = HoldStep(navY, y); float roll = Input.mouseScrollDelta.y; if (roll != 0) py = roll > 0 ? -1 : 1; if (back) EndKesPick(false); else if (ok) EndKesPick(true); else if (py != 0) MoveKesPick(kesPickAt + py); return; }
        if (other || Input.GetKeyDown(KeyCode.F)) { NextKesOther(); return; } if (side != 0) { kesFocus = !kesFocus && kesAdds != null; return; }
        if (kesFocus) { int c = kesStats.Count(q => q.used), fy = HoldStep(navY, y); if (back) { kesFocus = false; return; } if (fy != 0 && c > 0) kesStatAt = (kesStatAt + fy + c) % c; return; }
        int n = kesSlots.Length + 2, sy = HoldStep(navY, y), sx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x); float wheel = Input.mouseScrollDelta.y; if (wheel != 0) sy = wheel > 0 ? -1 : 1; if (sy != 0) GoKesRow((kesRow + sy + n) % n); if (back) { kesGrid = false; return; }
        if (turn || Input.GetKeyDown(KeyCode.C)) { kesView = (kesView + 1) % 4; KesShow(); } if (name || Input.GetKeyDown(KeyCode.G)) { KesRename(); return; } if (kesOwn && (reset || Input.GetKeyDown(KeyCode.R))) { if (!ShelfAsked("kesreset")) { shelfAsk = "kesreset"; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, "START THIS KESTREL OVER?", "This removes all its parts and its paint. Press again to confirm.", 4f); return; } shelfAsk = null; kesParts = KesStock; kesPaint = 0; KeepKestrel(); KesShow(); } if (sx != 0) KesChange(sx); else if (ok) KesPress();
    }

    // ------------------------------------------------------------ pictures of a build: the real car, set up far below the world and photographed
    static readonly Dictionary<string, Texture2D> kesShots = new Dictionary<string, Texture2D>(); static readonly List<string> kesQueue = new List<string>(); static bool kesWorking; static string kesDoing;
    static string KesKey(ulong parts, int paint, int view) { return parts.ToString("X") + ";" + paint + ";" + view; }
    static Texture2D KesShot(ulong parts, int paint, int view) { string k = KesKey(parts, paint, view); Texture2D t; if (kesShots.TryGetValue(k, out t)) return t; if (k != kesDoing && !kesQueue.Contains(k) && kesQueue.Count < 6) kesQueue.Add(k); if (!kesWorking) { kesWorking = true; I.StartCoroutine(I.KesWork()); } return null; }
    static void KesShow() { kesQueue.Clear(); if (kesOwn) KesShot(kesParts, kesPaint, kesView); }
    static Texture2D kesLast;
    IEnumerator KesWork()
    {
        GameObject o = null; CarStatsApplier a = null; try
        {
            while (true) {
            while (kesQueue.Count > 0)
            {
                if (travelling || sceneBusy) { yield return null; continue; } GameObject pre; if (!netPrefabs.TryGetValue("0,5", out pre) || pre == null) { yield return FetchPrefabs(new List<string> { "0,5" }); if (!netPrefabs.TryGetValue("0,5", out pre) || pre == null) { W("my Kestrel: the car could not be read"); kesQueue.Clear(); yield break; } if (kesQueue.Count == 0) continue;   /* something else was chosen meanwhile */ }
                string k = kesDoing = kesQueue[kesQueue.Count - 1]; kesQueue.Remove(k); var v = k.Split(';'); ulong parts = ulong.Parse(v[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture); int paint = int.Parse(v[1]), view = int.Parse(v[2]);
                if (o == null) { o = Instantiate(pre, new Vector3(0, -4000, 0), Quaternion.identity); o.name = "XF photo car"; foreach (var b in o.GetComponentsInChildren<Behaviour>(true)) if (b is MonoBehaviour || b is AudioSource || b is Animator || b is Light) b.enabled = false; foreach (var r in o.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true; foreach (var c in o.GetComponentsInChildren<Collider>(true)) c.enabled = false; a = o.GetComponentInChildren<CarStatsApplier>(true); kesPaints = a == null ? 1 : Mathf.Max(1, a.Liveries.Count); }
                if (a == null) { kesQueue.Clear(); yield break; } PutParts(a, parts); a.ApplyPaint(Mathf.Clamp(paint, 0, kesPaints - 1)); yield return null; yield return null; if (o == null) { a = null; kesQueue.Add(k); continue; }
                byte[] png = null; try { png = Photograph(o, 640, 320, view * 90); } catch (Exception e) { W("my Kestrel: no picture, " + e.Message); } var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; if (png != null) t.LoadImage(png, true); if (kesShots.Count > 40) { foreach (var q in kesShots.Values) if (q != null && q != kesLast) Destroy(q); kesShots.Clear(); } Texture2D before; if (kesShots.TryGetValue(k, out before) && before != null && before != kesLast) Destroy(before); kesShots[k] = t; kesDoing = null;
            }
            for (float w = Time.unscaledTime; Time.unscaledTime - w < 8f && kesQueue.Count == 0 && !travelling;) yield return null; if (kesQueue.Count == 0) break; }   // the car waits a moment for the next change
        }
        finally { if (o != null) Destroy(o); kesWorking = false; kesDoing = null; }
    }
    static void DrawPicture(Rect r, Texture2D t, float alpha = 1f) { if (t == null) return; float k = Mathf.Min(r.width / t.width, r.height / t.height), w = t.width * k, h = t.height * k; var old = GUI.color; GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(new Rect(r.center.x - w / 2, r.center.y - h / 2, w, h), t, ScaleMode.StretchToFill, true); GUI.color = old; }
}
