using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The graphics page sorted by what each option costs. The costs are measured right here, on this graphics card and at this place in the game: every option goes to its lowest level for a moment and back.
public partial class XFPerfFix
{
    // Until it has been measured: the usual order, from measurements on a track at 4K with nearly everything up. Options that change the size of the picture help instead.
    static readonly string[] helpers = { "Upscaling", "Upscaling quality", "Screen resolution", "3D resolution", "Render scale" }, usualCosts = { "Reflections", "Full-size reflections", "Shadows", "Bounced light", "Shadow sharpness", "Light haze", "Corner shading", "Texture filtering", "Indoor shadows", "Edge smoothing", "Bloom", "Motion blur", "Distant detail", "Sharpness", "Color fringes", "Dark screen edges" };
    class Cost { public float ms, frame; public string level; public bool rough, single; } static readonly Dictionary<string, Cost> costs = new Dictionary<string, Cost>(); static string costWhen; static bool costing; static int costAt, costOf; static string costName = ""; static float msLast; static int msSeen; static List<Row> topicOrder; static readonly Dictionary<Row, string> costSection = new Dictionary<Row, string>(); const string MeasureLabel = "Test graphics options";
    static bool InCosts(Row r) { return r.label == MeasureLabel || helpers.Contains(r.label) || usualCosts.Contains(r.label); }
    static string SectionOf(Row r) { string s; return page == 0 && filter == 1 && costSection.TryGetValue(r, out s) ? s : r.inFolder ? " " : r.section; }
    static bool Fresh(Row r, out Cost c) { return costs.TryGetValue(r.label, out c) && (r.value == null || c.level == r.value()); }   // another level since then: its cost is not known any more
    // What the graphics card would show more (or less) without it. Two pictures never take exactly the same time: what is smaller than that counts as nothing, and turning something down cannot make it slower.
    static float CostFps(Row r, Cost c) { float noise = c.single ? Mathf.Max(0.06f, c.frame * 0.015f) : Mathf.Max(0.1f, c.frame * 0.05f); if (Mathf.Abs(c.ms) < noise || c.ms < 0 && !helpers.Contains(r.label)) return 0; return 1000f / Mathf.Max(0.5f, c.frame - c.ms) - 1000f / Mathf.Max(0.5f, c.frame); }
    static bool AtLowest(Row r) { return r.lowest == null || r.at != null && r.at() == 0 || r.value != null && r.value() == r.lowestName; }
    static bool CanMeasure(Row r) { return InCosts(r) && r.label != MeasureLabel && !AtLowest(r); }
    // Always the change if the option were turned off or all the way down: plus is what that would gain, minus what it would lose.
    static string CostText(Row r) { Cost c; if (!CanMeasure(r)) return ""; if (costing && costName == r.label) return "..."; if (!Fresh(r, out c)) return costWhen != null || costs.ContainsKey(r.label) ? "?" : ""; int f = Mathf.RoundToInt(CostFps(r, c)); return f == 0 ? "NO CHANGE" : (c.rough ? "~" : "") + (f > 0 ? "+" : "-") + Mathf.Abs(f) + " FPS"; }
    // The same as a sentence, for the selected option.
    static string CostSentence(Row r)
    {
        Cost c; if (!InCosts(r) || r.label == MeasureLabel || r.lowest == null) return ""; if (costing && costName == r.label && costName != "") return "Measuring this option, round " + costAt + " of " + costOf + "...    B / Esc: stop"; if (AtLowest(r)) return "This is already the lowest setting: nothing more to gain here."; if (!Fresh(r, out c)) return costs.ContainsKey(r.label) ? "Changed since the last test, so its cost isn't known." : ""; int f = Mathf.RoundToInt(CostFps(r, c));
        return "At " + r.lowestName + ": " + (f == 0 ? "no measurable difference" : (c.rough ? "about " : "") + Mathf.RoundToInt(1000f / Mathf.Max(0.5f, c.frame - c.ms)) + " FPS instead of " + Mathf.RoundToInt(1000f / Mathf.Max(0.5f, c.frame)) + "  (" + (f > 0 ? "+" : "-") + Mathf.Abs(f) + ")" + (f > 0 && CpuHolds(c) ? ", but the processor only allows about " + Mathf.RoundToInt(1000f / costCpu) : ""));
    }
    // Every change is timed anyway. If the cost was known before it, the difference gives the new one without measuring again.
    static Row autoRow; static Cost autoFrom;
    static void NoteCost(Row r) { if (measuring) return; Cost c; autoRow = r; autoFrom = InCosts(r) && Fresh(r, out c) ? c : null; }
    static void AutoCost(float before, float after)
    {
        var r = autoRow; if (r == null || autoFrom == null || costing || selected < 0 || selected >= rows.Count || rows[selected] != r || r.value == null || r.value() == autoFrom.level) return; int cap = Application.targetFrameRate; if (cap > 0 && Time.unscaledDeltaTime > 0 && 1f / Time.unscaledDeltaTime > cap * 0.93f) return;   // at the limit the graphics card slows itself down: such times say nothing
        costs[r.label] = new Cost { ms = autoFrom.ms + after - before, frame = after, level = r.value(), rough = true };
    }

    static void SetFilter(int f)
    {
        var on = selected >= 0 && selected < rows.Count ? rows[selected] : null; filter = f; if (topicOrder == null) topicOrder = rows.Where(q => q.page == 0).ToList(); IEnumerable<Row> order = topicOrder; costSection.Clear();
        if (f == 1)
        {
            Func<Row, float> size = r => { Cost c; if (costWhen != null && Fresh(r, out c)) return Mathf.Abs(c.ms); int i = Array.IndexOf(usualCosts, r.label); return costWhen != null ? 0.001f - i * 0.00001f : i < 0 ? 0 : 100 - i; };
            foreach (var r in topicOrder) { Cost c; if (r.label == MeasureLabel) costSection[r] = "WHAT COSTS THE MOST"; else if (helpers.Contains(r.label)) costSection[r] = "PICTURE SIZE"; else if (!InCosts(r)) continue; else if (costWhen == null) costSection[r] = Array.IndexOf(usualCosts, r.label) < 4 ? "USUALLY COSTS THE MOST" : Array.IndexOf(usualCosts, r.label) < 9 ? "USUALLY COSTS SOME" : "USUALLY COSTS LITTLE"; else costSection[r] = !Fresh(r, out c) ? "OFF, OR CHANGED SINCE THEN" : c.ms > c.frame * 0.08f ? "COSTS THE MOST" : c.ms > c.frame * 0.025f ? "COSTS SOME" : "COSTS LITTLE OR NOTHING"; }
            var rank = new[] { "WHAT COSTS THE MOST", "PICTURE SIZE", "USUALLY COSTS THE MOST", "USUALLY COSTS SOME", "USUALLY COSTS LITTLE", "COSTS THE MOST", "COSTS SOME", "COSTS LITTLE OR NOTHING", "OFF, OR CHANGED SINCE THEN" };
            order = topicOrder.Where(q => costSection.ContainsKey(q)).OrderBy(q => Array.IndexOf(rank, costSection[q])).ThenBy(q => helpers.Contains(q.label) ? Array.IndexOf(helpers, q.label) : -size(q)).Concat(topicOrder.Where(q => !costSection.ContainsKey(q)));
        }
        var l = order.ToList(); int at = rows.FindIndex(q => q.page == 0); rows.RemoveAll(q => q.page == 0); rows.InsertRange(Mathf.Max(0, at), l); if (on != null) selected = rows.IndexOf(on); followRow = true;
    }

    // ------------------------------------------------------------ measuring
    // What is turned down right now is put back by whatever comes first: the next step, closing the menu, or quitting the game. While it lasts nothing is written to the disk.
    static Action costUndo; static void CostBack() { var u = costUndo; costUndo = null; if (u != null) try { u(); } catch (Exception e) { I.Logger.LogError("Costs: " + e.Message); } }
    static void MeasureOne(Row r) { if (costing || !InCosts(r) || r.label == MeasureLabel) return; if (AtLowest(r)) { Bubble(Tell.No, "NOTHING TO MEASURE", "This option is already at its lowest.", 4f); return; } StartMeasure(r); }
    static void StartMeasure() { StartMeasure(null); }
    static void StartMeasure(Row only)
    {
        if (costing) return; if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("MENU")) { Bubble(Tell.No, "NOT HERE", "Go to a track or walk around first. There's too little to test in menus.", 5f); return; } if (msLast <= 0) { Bubble(Tell.No, "NOT POSSIBLE", "Your graphics card doesn't provide the times needed for this.", 5f); return; } I.StartCoroutine(I.MeasureCosts(only));
    }
    IEnumerator Sample(List<float> into, float wait, float take) { yield return Uncapped(wait); into.Clear(); int seen = msSeen; float t = Time.unscaledTime; while (costing && livePage && (Time.unscaledTime - t < take || into.Count < 8 && Time.unscaledTime - t < 1.2f)) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; TrackCost(); if (msSeen != seen) { seen = msSeen; into.Add(msLast); cpuSeen.Add(cpuLast); } } }
    static IEnumerator Uncapped(float s) { float t = Time.unscaledTime; while (costing && livePage && Time.unscaledTime - t < s) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return null; } }   // at a limit the graphics card slows itself down, and everything would look more expensive than it is
    static readonly List<float> cpuSeen = new List<float>(); static float costCpu;   // what the processor needs for a picture: below that, less work for the graphics card brings nothing
    static bool CpuHolds(Cost c) { return costCpu > c.frame * 1.03f; }
    static float MiddleOf(List<float> l) { if (l.Count == 0) return 0; var s = l.OrderBy(q => q).ToList(); return s[s.Count / 2]; }
    IEnumerator MeasureCosts(Row only)
    {
        EndCompare(); costing = true; cpuSeen.Clear(); int cap = Application.targetFrameRate; bool saves = Config.SaveOnConfigSet; Config.SaveOnConfigSet = false; if (topicOrder == null) topicOrder = rows.Where(q => q.page == 0).ToList(); var list = only != null ? new List<Row> { only, only, only, only, only } : topicOrder.Where(q => InCosts(q) && q.lowest != null && (q.hide == null || !q.hide())).ToList(); var tries = new List<Cost>(); float take = only != null ? 0.65f : 0.3f;   // a single option gets five longer rounds, about 10 seconds: small costs need that, and there is nothing else to wait for
         costOf = list.Count; costAt = 0; var got = new Dictionary<string, Cost>(); var s = new List<float>(); try
        {
            yield return Sample(s, 0.6f, 0.4f); float before = MiddleOf(s); foreach (var r in list)
            {
                costAt++; costName = r.label; string level = r.value == null ? "" : r.value(); costUndo = r.lowest(); if (costUndo == null) continue; yield return Sample(s, 0.28f, take); float low = MiddleOf(s); CostBack(); yield return Sample(s, 0.28f, take); float after = MiddleOf(s);
                if (!costing || !livePage) yield break; if (before > 0 && low > 0 && after > 0) { got[r.label] = new Cost { ms = (before + after) / 2f - low, frame = (before + after) / 2f, level = level }; if (only != null) tries.Add(got[r.label]); } before = after;
            }
            costCpu = MiddleOf(cpuSeen); if (got.Count == 0) { Bubble(Tell.No, "NOT POSSIBLE", "The graphics card didn't provide any times.", 5f); yield break; }
            if (only != null) { got[only.label] = tries.OrderBy(q => q.ms).ElementAt(tries.Count / 2); got[only.label].single = true; costs[only.label] = got[only.label]; costName = ""; W("COST of one: " + only.label + " " + got[only.label].level + " " + string.Join(", ", tries.Select(q => q.ms.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray()) + " ms: " + CostSentence(only)); yield break; }   // the middle one of the rounds counts
            costs.Clear(); foreach (var q in got) costs[q.Key] = q.Value; costWhen = DateTime.Now.ToString("HH:mm"); W("COSTS processor " + costCpu.ToString("F2") + " ms"); W("COSTS at " + Screen.width + "x" + Screen.height + ": " + string.Join(", ", got.OrderByDescending(q => q.Value.ms).Select(q => q.Key + " " + q.Value.level + " " + q.Value.ms.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " of " + q.Value.frame.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray()));
        }
        finally { CostBack(); costing = false; Config.SaveOnConfigSet = saves; Application.targetFrameRate = cap; ApplyState(); samples.Clear(); measuring = false; costText = ""; costName = ""; }
        if (menuOpen && page == 0 && filter == 1) { SetFilter(1); selected = rows.FindIndex(q => q.label == MeasureLabel); Bubble(Tell.Done, "MEASURED", costs.Values.Any(CpuHolds) ? "The processor is the limit here, at about " + Mathf.RoundToInt(1000f / costCpu) + " FPS. Lower graphics settings help little here. Fewer other cars help more." : "The numbers show how your FPS changes if you turn that option off or all the way down.", 7f); }
    }
    static void SetupCosts()
    {
        Application.quitting += CostBack;
        rows.Add(new Row { page = 0, section = "SCREEN", label = MeasureLabel, wholeNote = true, tag = "NEW", origin = "Added by this mod.", defaultName = () => "-", help = "Tests every option where you are now and shows how much performance each one costs. Takes about 20 seconds.", value = () => costing ? costAt + " OF " + costOf : costWhen == null ? "START" : "AGAIN", note = () => costing ? "Measuring " + costName + "... B / Esc: stop" : costWhen == null ? "Until then, the options are in their usual order." : "Measured at " + costWhen + (costCpu > 0 && costs.Values.Any(CpuHolds) ? ". Your processor is the limit here: about " + Mathf.RoundToInt(1000f / costCpu) + " FPS." : ", for the graphics card alone. Other places will differ."), press = StartMeasure, hide = () => filter != 1 });
    }
}
