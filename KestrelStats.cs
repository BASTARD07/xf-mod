using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// What the parts of a White Kestrel do, in the numbers of the story's garage: every part adds to or takes from the car's values, and the bars are fixed formulas of the sums. Read from the car itself, so a new version of the game brings its own numbers.
public partial class XFPerfFix
{
    static readonly string[] kesFields = { "CarWeight", "EnginePower", "AirDrag", "TurningPower", "StrafePower", "Grip", "MaxO2", "BoostPower", "O2_BoostConsumption", "RamIntakePower", "OverBoostingGain", "EnvironmentStability", "EnvironmentEffectsSpeed", "HeatAborption", "HeatRadiativeStrenght", "HullWeakness", "WallHitMultiplier", "FuelConsumtion" };
    class KesStat { public string name, help; public int good; public Func<float[], float> of; public bool used; public KesStat(string name, int good, Func<float[], float> of, string help) { this.name = name; this.good = good; this.of = of; this.help = help; } }
    // 0 to 100 is the length of the bar in the garage. The last three are not shown there, although some parts change nothing else.
    static readonly KesStat[] kesStats =
    {
        new KesStat("Engine", 1, v => v[1] * 50, "How hard the engine pushes. More means quicker acceleration and a higher top speed."),
        new KesStat("Aerodynamics", 1, v => 100 - v[2] * 50, "How easily the car cuts through the air. More means a higher top speed, most of all on long straights."),
        new KesStat("Boost", 1, v => v[7] * v[10] * 50, "How hard boosting pushes, and how quickly the boost builds up while you hold it."),
        new KesStat("Turning", 1, v => v[3] * v[4] * 50, "How quickly the car steers, and how fast it steps to the side."),
        new KesStat("Stability", 1, v => v[5] * 50, "How well the car holds its line. More means less sliding sideways in corners."),
        new KesStat("Off-road", 1, v => (Mathf.Lerp(0, 2, v[11] / 2.5f) - v[12] * 0.1f) * 50, "How well the car copes with sand, dirt, grass, snow and water. More means it slides less and loses less speed there."),
        new KesStat("Hull", 1, v => 100 - (v[15] + v[16]) * 25, "How well the car takes hits. More means less damage from walls and a softer bounce off them."),
        new KesStat("Weight", 0, v => v[0] * 50, "How heavy the car is. When two cars bump at about the same speed, the heavier one pushes the other away. It does not slow you down."),
        new KesStat("Ram intake", 1, v => v[9] * 50, "How quickly O2 refills while you drive fast. More means you can boost again sooner."),
        new KesStat("O2 tank", 1, v => v[6] * 50, "How much O2 fits in. More means one longer boost before it runs out."),
        new KesStat("O2 economy", 1, v => 100 - v[8] * 50, "How little O2 boosting uses. More means the same tank lasts longer."),
        new KesStat("Fuel economy", 1, v => 100 - v[17] * 40, "How little fuel the car burns. More means the tank lasts for more laps."),
        new KesStat("Cooling", 1, v => 50 + (v[14] - v[13]) * 25, "How well the car sheds heat. Above 50 \u00b0C the engine loses power, so more cooling keeps you quick on hot planets.")
    };
    static float[][] kesAdds; static bool kesReading; static int kesVs = -2, kesStatAt, kesPickAt = -1; static ulong kesBase, kesWas; static bool kesFocus;
    static void AskKesStats() { if (kesAdds == null && !kesReading) { kesReading = true; I.StartCoroutine(I.ReadKesStats()); } }
    IEnumerator ReadKesStats()
    {
        try
        {
            GameObject pre; while (kesWorking && (!netPrefabs.TryGetValue("0,5", out pre) || pre == null) || travelling || sceneBusy) yield return null; if (!netPrefabs.TryGetValue("0,5", out pre) || pre == null) yield return FetchPrefabs(new List<string> { "0,5" }); if (!netPrefabs.TryGetValue("0,5", out pre) || pre == null) yield break;
            var a = pre.GetComponentInChildren<CarStatsApplier>(true); if (a == null) yield break; var f = kesFields.Select(q => AccessTools.Field(typeof(CarStats), q)).ToArray(); if (f.Any(q => q == null)) { W("Kestrel stats: this version of the game calls them something else"); yield break; }
            var all = a.Parts.Select(p => f.Select(q => p == null || p.PartAttributes == null ? 0f : (float)q.GetValue(p.PartAttributes)).ToArray()).ToArray(); var one = Enumerable.Repeat(1f, f.Length).ToArray(); foreach (var s in kesStats) s.used = all.Any(p => Mathf.Abs(s.of(p.Select((q, i) => q + 1f).ToArray()) - s.of(one)) > 0.05f); kesAdds = all; W("Kestrel stats read: " + all.Length + " parts, " + kesStats.Count(q => q.used) + " kinds");
        }
        finally { kesReading = false; }
    }
    static float[] KesSum(ulong parts) { var v = Enumerable.Repeat(1f, kesFields.Length).ToArray(); if (kesAdds != null) for (int i = 0; i < kesAdds.Length && i < 64; i++) if ((parts >> i & 1) != 0) for (int k = 0; k < v.Length; k++) v[k] += kesAdds[i][k]; return v; }
    static ulong StoryParts() { ulong m = 0; try { var l = SaveData.Data.CarVariations[0].Parts; for (int i = 0; i < l.Count && i < 64; i++) if (l[i].Equiped) m |= 1UL << i; } catch { } return m == 0 ? KesStock : m; }   // only looked at, never changed
    static ulong KesNow { get { return kesOwn ? kesParts : StoryParts(); } }
    static ulong KesOther { get { return kesVs == -2 ? kesBase : kesVs == -1 ? KesStock : kesVs == 0 ? StoryParts() : kesBuilds[kesVs - 1].parts; } }
    static string KesOtherName { get { return kesVs == -2 ? "BEFORE THIS CHANGE" : kesVs == -1 ? "STANDARD KESTREL" : kesVs == 0 ? "MY STORY KESTREL" : kesBuilds[kesVs - 1].name; } }
    static void NextKesOther() { for (int i = 0; i < 9; i++) { kesVs = kesVs >= 6 ? -2 : kesVs + 1; if (kesVs != kesSlot || kesVs < 0) return; } }
    static void GoKesRow(int k) { if (kesPickAt >= 0) return; kesFocus = false; if (k == kesRow) return; kesRow = k; kesBase = KesNow; }
    static string Signed(float d) { return Mathf.Abs(d) < 0.95f ? d.ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture) : d.ToString("+0;-0"); }
    // The biggest differences in a few words.
    static string KesDiff(ulong now, ulong before, int most) { if (kesAdds == null) return ""; var a = KesSum(now); var b = KesSum(before); var l = kesStats.Where(q => q.used).Select(q => new { q, d = q.of(a) - q.of(b) }).Where(q => Mathf.Abs(q.d) >= 0.05f).OrderByDescending(q => Mathf.Abs(q.d)).ToList(); return l.Count == 0 ? "no difference" : string.Join(",  ", l.Take(most).Select(q => q.q.name + " " + Signed(q.d)).ToArray()) + (l.Count > most ? ",  ..." : ""); }
    static ulong WithPart(ulong parts, KesSlot s, int i) { ulong keep = kesParts; kesParts = parts; KesSet(s, i); parts = kesParts; kesParts = keep; return parts; }

    // The list of what fits into one place: moving through it shows every part on the car and in the bars, before anything is decided.
    static void OpenKesPick() { var s = kesSlots[kesRow - 2]; if (!kesOwn) { UseKestrel(1); PracticeCar.Value = "0,5"; KeepKestrel(); } kesWas = kesBase = kesParts; kesPickAt = KesAt(s); kesFocus = false; KesShow(); }
    static void MoveKesPick(int to) { var s = kesSlots[kesRow - 2]; int n = s.words.Length + (s.none ? 1 : 0); to = (to + n) % n; if (to == kesPickAt) return; kesPickAt = to; KesSet(s, to); KesShow(); }
    static void EndKesPick(bool keep) { if (kesPickAt < 0) return; kesPickAt = -1; if (keep) KeepKestrel(); else kesParts = kesWas; if (kesGrid) KesShow(); }
    static string KesPartWords(int part) { try { string s = (SaveData.Data.CarVariations[0].Parts[part].Lore ?? "").Replace("\r", "").Replace("\n", " ").Trim(); return s.StartsWith("<") ? "" : s; } catch { return ""; } }   // in this version of the game most of them only say <lore>

    void DrawKestrel(float u, Color accent, Color dim)
    {
        AskKesStats(); int n = kesSlots.Length + 2, half = 13; float w = Mathf.Min(Screen.width - 48 * u, 1600 * u), line = 40 * u, h = 740 * u, left = (Screen.width - w) / 2f, top = Mathf.Max(8 * u, (Screen.height - h) / 2f), pad = 24 * u, cw = Mathf.Min(430 * u, w * 0.29f); bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; Color good = new Color(0.42f, 0.9f, 0.5f), bad = new Color(1f, 0.42f, 0.36f), even = new Color(0.72f, 0.8f, 0.95f);
        Fill(new Rect(left, top, w, h), Back(0.96f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + pad, top + 14 * u, w, 34 * u), "MY KESTRELS", Color.white, TextAnchor.MiddleLeft, 24 * u, true); Draw(new Rect(left + pad, top + 48 * u, w - 2 * pad, 24 * u), "Only for online races. Everything is free and saved right away. Your story Kestrel does not change.", dim, TextAnchor.MiddleLeft, 15 * u);
        Rect picked = default(Rect); for (int i = 0; i < n; i++)
        {
            int k = i; bool me = i == kesRow; var r = new Rect(left + pad + i / half * (cw + 12 * u), top + 84 * u + i % half * line, cw, line - 5 * u); if (me) { tellBy = r; picked = r; } string label = i == 0 ? "Saved build" : i == 1 ? "Paint" : kesSlots[i - 2].name, value = i == 0 ? KesTitle : i == 1 ? kesPaint + 1 + " OF " + kesPaints : KesWord(kesSlots[i - 2]); bool on = i == 0 || kesOwn, set = i > 1 && kesOwn && value != "OFF" && value != "NONE" && value != "STANDARD", bright = me && !kesFocus;
            Fill(r, bright ? Chosen(0.36f) : new Color(1, 1, 1, me ? 0.16f : i == 0 ? 0.12f : 0.05f)); if (kesPickAt < 0) Hot(r, () => GoKesRow(k), () => { GoKesRow(k); KesPress(); }); Draw(new Rect(r.x + 12 * u, r.y, r.width, r.height), label, on ? Color.white : dim, TextAnchor.MiddleLeft, 16 * u, bright); Draw(new Rect(r.x, r.y, r.width - 12 * u, r.height), value, !on ? dim : set ? accent : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleRight, 15 * u, bright || set);
        }
        float px = left + pad + 2 * (cw + 12 * u) + 12 * u, pw = left + w - pad - px; var pic = kesOwn ? KesShot(kesParts, kesPaint, kesView) : null; if (pic != null) kesLast = pic; var box = new Rect(px, top + 84 * u, pw, 196 * u); Fill(box, new Color(1, 1, 1, 0.05f)); if (kesOwn && kesLast != null) DrawPicture(box, kesLast, pic == null ? 0.5f : 1f); else if (!kesOwn) DrawShot(box, 0, 5);
        float sy = box.yMax + 8 * u; Draw(new Rect(px, sy, pw, 26 * u), "STATS", accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(px, sy, pw, 26 * u), "COMPARED WITH:  " + KesOtherName, kesVs == -2 ? dim : Color.white, TextAnchor.MiddleRight, 14 * u, kesVs != -2); sy += 28 * u; string says = "";
        if (kesAdds == null) Draw(new Rect(px, sy, pw, 30 * u), kesReading ? "Reading the car..." : "The stats could not be read.", dim, TextAnchor.MiddleLeft, 15 * u);
        else
        {
            var now = KesSum(KesNow); var was = KesSum(KesOther); int at = 0, count = kesStats.Count(q => q.used); float sl = Mathf.Min(24 * u, (top + 84 * u + half * line - sy) / Mathf.Max(1, count)), bx = px + 138 * u, bw = pw - 138 * u - 112 * u; kesStatAt = Mathf.Clamp(kesStatAt, 0, Mathf.Max(0, count - 1));
            foreach (var s in kesStats) if (s.used)
            {
                int k = at++; bool me = kesFocus && k == kesStatAt; var r = new Rect(px - 6 * u, sy + k * sl, pw + 12 * u, sl); if (me) { Flat(r, Chosen(0.3f)); says = s.name + ": " + s.help; } if (kesPickAt < 0) Hot(r, () => { kesFocus = true; kesStatAt = k; }, null); float a = s.of(now), b = s.of(was), d = a - b; bool same = Mathf.Abs(d) < 0.05f; var tint = same ? Color.white : s.good == 0 ? even : d * s.good > 0 ? good : bad;
                Draw(new Rect(px, r.y, 136 * u, sl), s.name, me ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 15 * u, me); var bar = new Rect(bx, r.y + sl * 0.5f - 4 * u, bw, 8 * u); Flat(bar, new Color(1, 1, 1, 0.12f)); float fa = Mathf.Clamp01(a / 100f), fb = Mathf.Clamp01(b / 100f); Flat(new Rect(bar.x, bar.y, bw * Mathf.Min(fa, fb), bar.height), new Color(0.86f, 0.88f, 0.92f)); if (!same) { var t2 = tint; if (d < 0) t2.a = 0.55f; Flat(new Rect(bar.x + bw * Mathf.Min(fa, fb), bar.y, Mathf.Max(2 * u, bw * Mathf.Abs(fa - fb)), bar.height), t2); }
                Draw(new Rect(px, r.y, pw - 54 * u, sl), Mathf.RoundToInt(a).ToString(), Color.white, TextAnchor.MiddleRight, 15 * u, true); if (!same) Draw(new Rect(px, r.y, pw, sl), Signed(d), tint, TextAnchor.MiddleRight, 15 * u, true);
            }
        }
        // what is selected, in words
        float ty = top + 84 * u + half * line + 6 * u; Flat(new Rect(left + pad, ty, w - 2 * pad, 1 * u), new Color(1, 1, 1, 0.25f));
        if (says == "") { if (kesRow == 0) says = !kesOwn ? "Online you drive the Kestrel from your story, with the parts it has there. Left and right choose one of six Kestrels of your own instead." : "One of your six Kestrels. Left and right choose another one, and R2 or F compares this one with the others."; else if (kesRow == 1) says = "The paint only changes how the car looks. Others see it online."; else { var s = kesSlots[kesRow - 2]; int i = KesAt(s); ulong now = KesNow, plain = WithPart(now, s, 0); int part = s.none ? s.level ? s.parts[Mathf.Max(0, i - 1)] : i == 0 ? s.parts[0] : s.parts[i - 1] : s.parts[i]; string words = KesPartWords(part); bool off = s.none && i == 0; says = (words == "" ? "" : words + "  ") + (off ? s.words.Length == 1 ? "Would change: " + KesDiff(WithPart(now, s, 1), now, 5) + "." : "Nothing fitted here." : i == 0 ? "This is the standard part." : "Compared with " + (s.none ? "none" : "the standard part") + ": " + KesDiff(now, plain, 5) + "."); } }
        rowStyle.wordWrap = true; Draw(new Rect(left + pad, ty + 10 * u, w - 2 * pad, 62 * u), PadNames(says), Color.white, TextAnchor.UpperLeft, 16 * u); rowStyle.wordWrap = false;
        Keys(new Rect(left + pad, top + h - 36 * u, w - 2 * pad, 24 * u), kesPickAt >= 0 ? "A / Enter: fit this part    B / Esc: keep the old one" : kesFocus ? "L1 R1 / Q E: back to the parts    R2 / F: compare with    B / Esc: back" : (kesRow > 1 && kesSlots[kesRow - 2].words.Length > 1 ? "A / Enter: list    " : "") + "Left / Right: change    R2 / F: compare with    L1 R1 / Q E: stats    X / C: turn the car    Y / R: back to standard    L2 / G: rename    B / Esc: done", dim, TextAnchor.MiddleLeft, 14 * u);
        if (kesPickAt >= 0)
        {
            var s = kesSlots[kesRow - 2]; int m = s.words.Length + (s.none ? 1 : 0); float lw = Mathf.Min(640 * u, px - picked.x - 16 * u), lh = 40 * u + m * 36 * u; float lx = Mathf.Min(picked.x, px - 16 * u - lw), ly = Mathf.Min(picked.yMax + 4 * u, ty - lh - 4 * u); if (ly < picked.yMax) ly = Mathf.Max(top + 80 * u, picked.y - lh - 4 * u); var list = new Rect(lx, ly, lw, lh); Flat(new Rect(list.x - 2 * u, list.y - 2 * u, list.width + 4 * u, list.height + 4 * u), new Color(accent.r, accent.g, accent.b, 0.7f)); Flat(list, new Color(0.05f, 0.06f, 0.09f)); Draw(new Rect(lx + 14 * u, ly + 4 * u, lw, 28 * u), s.name.ToUpperInvariant(), accent, TextAnchor.MiddleLeft, 14 * u, true); int fitted = 0; { ulong keep = kesParts; kesParts = kesWas; fitted = KesAt(s); kesParts = keep; }
            for (int i = 0; i < m; i++) { int k = i; bool me = i == kesPickAt; var r = new Rect(lx + 8 * u, ly + 34 * u + i * 36 * u, lw - 16 * u, 33 * u); Fill(r, me ? Chosen(0.36f) : new Color(1, 1, 1, 0.05f)); Hot(r, () => MoveKesPick(k), () => { MoveKesPick(k); EndKesPick(true); }); Draw(new Rect(r.x + 14 * u, r.y, r.width, r.height), s.none ? i == 0 ? "NONE" : s.words[i - 1] : s.words[i], Color.white, TextAnchor.MiddleLeft, 16 * u, me); Draw(new Rect(r.x, r.y, r.width - 12 * u, r.height), i == fitted ? "FITTED NOW" : KesDiff(WithPart(kesWas, s, i), kesWas, 3), i == fitted ? accent : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleRight, 14 * u); }
        }
        rowStyle.wordWrap = wrap;
    }
    static void KesPress() { if (kesRow > 1 && kesSlots[kesRow - 2].words.Length > 1) OpenKesPick(); else KesChange(1); }

    // The sums against the game's own, for several builds; then the page in all its states.
    IEnumerator KesStatsTest()
    {
        string store = KestrelBuild.Value, car = PracticeCar.Value; Config.SaveOnConfigSet = false; OpenKestrel(); yield return NetWait(30, () => kesAdds != null); if (kesAdds == null) { W("  KESSTATS not read"); yield break; } int wrong = 0, checkedN = 0; { GameObject pre = netPrefabs["0,5"]; var o = Instantiate(pre, new Vector3(0, -5000, 0), Quaternion.identity); foreach (var b in o.GetComponentsInChildren<Behaviour>(true)) b.enabled = false; foreach (var r in o.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true; var a = o.GetComponentInChildren<CarStatsApplier>(true); a.AllowPartLoading = false; a.AllowCostumizationParts = true; a.ApplySavedLivery = false; var tour = AccessTools.Method(typeof(CarStatsApplier), "Update"); var rnd = new System.Random(5);
            for (int t = 0; t < 12; t++) { ulong m = KesStock; if (t > 0) foreach (var s in kesSlots) m = WithPart(m, s, rnd.Next(s.words.Length + (s.none ? 1 : 0))); PutParts(a, m); string err = null; try { a.ResetEverythingAndRedo(); tour.Invoke(a, null); } catch (Exception e) { err = (e.InnerException ?? e).Message; } var v = KesSum(m); if (err != null) { W("  KESSTATS the game's own sum failed: " + err); break; } checkedN++; for (int k = 0; k < kesFields.Length; k++) { float g = (float)AccessTools.Field(typeof(CarStats), kesFields[k]).GetValue(a.BuffedStats); if (Mathf.Abs(g - v[k]) > 0.001f) { wrong++; if (wrong < 5) W("  KESSTATS " + kesFields[k] + ": the game says " + g + ", the page " + v[k]); } } } Destroy(o); }
        W("  KESSTATS builds checked " + checkedN + ", values different from the game's " + wrong + ", shown: " + string.Join(", ", kesStats.Where(q => q.used).Select(q => q.name + " " + q.of(KesSum(KesStock)).ToString("F0")).ToArray()) + ", not shown: " + string.Join(", ", kesStats.Where(q => !q.used).Select(q => q.name).ToArray()));
        foreach (var s in kesSlots) for (int i = s.none ? 1 : 0; i < s.words.Length + (s.none ? 1 : 0); i++) { string d = KesDiff(WithPart(KesStock, s, i), KesStock, 9); if (!(i == 0 && !s.none)) W("  KESPART " + s.name + " " + (s.none ? s.words[i - 1] : s.words[i]) + ": " + d); }
        UseKestrel(1); kesParts = KesStock; KeepKestrel(); kesBuilds[1].parts = WithPart(WithPart(WithPart(KesStock, kesSlots[5], 3), kesSlots[0], 2), kesSlots[2], 1); kesRow = 0; kesBase = KesNow; yield return new WaitForSecondsRealtime(2f); yield return StyleShot("kes_plain"); GoKesRow(2); KesPress(); MoveKesPick(3); yield return new WaitForSecondsRealtime(1.2f); yield return StyleShot("kes_list"); ulong shown = kesParts; EndKesPick(false); W("  KESSTATS cancelled=" + (kesParts == kesWas) + ", the preview was another one=" + (shown != kesWas)); KesPress(); MoveKesPick(3); EndKesPick(true); W("  KESSTATS fitted=" + (kesParts == shown) + " and kept=" + (kesBuilds[0].parts == shown)); GoKesRow(7); KesChange(1); KesChange(1); yield return new WaitForSecondsRealtime(1.2f); yield return StyleShot("kes_change"); kesVs = 2; kesRow = 0; kesFocus = true; kesStatAt = 3; yield return StyleShot("kes_compare"); UpdateKestrel(0, 0, false, true, false, false, false, 0, false); W("  KESSTATS B leaves the stats first=" + (kesGrid && !kesFocus)); UpdateKestrel(0, 0, false, true, false, false, false, 0, false); W("  KESSTATS then the page=" + !kesGrid);
        page = OnlinePage; PageChanged(); selected = rows.FindIndex(q => q.page == OnlinePage && q.label == "Your car"); OpenCarAlone(); yield return null; bool list = gridOpen && carGrid; CloseCarGrid(); W("  KESSTATS car list alone: open=" + list + ", closed leaves no track page=" + (!gridOpen && !carGrid)); OpenCarAlone(); carX = 0; carY = 5; ChooseCar(); W("  KESSTATS car chosen: " + PracticeCar.Value + ", no track page=" + !gridOpen); OpenGrid(); OpenCarGrid(); CloseCarGrid(); W("  KESSTATS from the track page it still goes back there=" + gridOpen); gridOpen = false; OpenMenu(false);
        KestrelBuild.Value = store; LoadKestrel(); PracticeCar.Value = car; kesVs = -2; Config.SaveOnConfigSet = true;
    }
}
