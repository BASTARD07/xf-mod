using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Tests for KestrelStats.cs. Not part of the download.
public partial class XFPerfFix
{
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
