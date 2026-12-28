using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

public partial class XFPerfFix
{
    // The button that deletes the story is held while the mod's menu is open and stays down when it closes: nothing may happen, not even the question. Let go and held again, the question comes, and only that.
    IEnumerator HoldTest()
    {
        yield return NetWait(10, () => InMainMenu); int flags = SaveData.Data.StoryFlags.Count; Func<string> now = () => "asked=" + deleteArmed + ", story parts " + SaveData.Data.StoryFlags.Count + " of " + flags; OpenMenu(true); testDelete = true; yield return new WaitForSecondsRealtime(2.5f); W("  HOLD with the menu open for 2.5 s: " + now()); OpenMenu(false); yield return new WaitForSecondsRealtime(3f); W("  HOLD still down for 3 s after it closed: " + now() + (deleteArmed ? " WRONG" : " ok")); testDelete = false; yield return new WaitForSecondsRealtime(0.4f); testDelete = true; yield return new WaitForSecondsRealtime(1.8f); W("  HOLD let go and held again: " + now() + (deleteArmed && SaveData.Data.StoryFlags.Count == flags ? " ok" : " WRONG")); testDelete = false; OpenMenu(true); yield return new WaitForSecondsRealtime(0.3f); OpenMenu(false); testDelete = null; W("  HOLD opening the menu takes the question back: " + now() + (deleteArmed ? " WRONG" : " ok"));
    }
    IEnumerator GameFaultsTest()
    {
        var bin = new GameObject("XF fault bin"); bin.SetActive(false); Action<bool, string> say = (ok, t) => W("  REPAIR " + (ok ? "ok    " : "WRONG ") + t); Func<float, ProgressIten> it = v => new ProgressIten { ammount = v };
        var g = bin.AddComponent<GarageMenu>(); g.MainMenu = new GameObject("main"); g.MainMenu.transform.SetParent(bin.transform); g.MainMenu.SetActive(false); gaMoney(g) = it(1000); gaHull(g) = it(0.5f); gaFuel(g) = it(0.4f); gaPrice(g) = 120; Bill b; GarageBefore(g, out b); gaMoney(g).ammount -= 300 + 120; gaHull(g).ammount = gaFuel(g).ammount = 1; GarageAfter(g, b); say(gaMoney(g).ammount == 700 && gaHull(g).ammount == 0.5f && gaFuel(g).ammount == 0.4f, "a part is paid, the repair is not: money " + gaMoney(g).ammount);
        g.MainMenu.SetActive(true); gaMoney(g).ammount = 1000; GarageBefore(g, out b); gaMoney(g).ammount -= 120; gaHull(g).ammount = gaFuel(g).ammount = 1; GarageAfter(g, b); say(gaMoney(g).ammount == 880 && gaHull(g).ammount == 1, "a repair on the main page still counts: money " + gaMoney(g).ammount);
        var m = bin.AddComponent<InterludeMenu>(); m.Index = 0; inMoney(m) = it(500); inHull(m) = it(1); inFuel(m) = it(1); RepairBefore(m, out b); inMoney(m).ammount -= 10; RepairAfter(m, b); say(inMoney(m).ammount == 500, "a whole car costs nothing: money " + inMoney(m).ammount); inHull(m).ammount = 0.5f; RepairBefore(m, out b); inMoney(m).ammount -= 50; inHull(m).ammount = 1; RepairAfter(m, b); say(inMoney(m).ammount == 450, "a broken one does: money " + inMoney(m).ammount);
        var n = bin.AddComponent<NogoMenu>(); noMoney(n) = it(5000); noShown(n) = 4000; for (int i = 0; i < 400; i++) { noShown(n) = (int)Mathf.Lerp(noShown(n), 5000, 0.004f * 20f); CounterArrives(n); } say(noShown(n) == 5000, "the counter gets there: " + noShown(n));
        Func<Type, string, string, int> diff = (t, name, with) => { var o = PatchProcessor.GetOriginalInstructions(AccessTools.Method(t, name)); var a = o.Select(q => q.opcode.ToString() + q.operand).ToList(); var c = ((IEnumerable<CodeInstruction>)AccessTools.Method(typeof(XFPerfFix), with).Invoke(null, new object[] { PatchProcessor.GetOriginalInstructions(AccessTools.Method(t, name)).AsEnumerable() })).Select(q => q.opcode.ToString() + q.operand).ToList(); return Enumerable.Range(0, Mathf.Min(a.Count, c.Count)).Count(i => a[i] != c[i]); };
        say(diff(typeof(CallendarScreen), "Update", nameof(NotPastTheEnd)) == 1, "calendar: places changed " + diff(typeof(CallendarScreen), "Update", nameof(NotPastTheEnd))); say(diff(typeof(LocalParticle), "OnTriggerEnter", nameof(SecondIsOne)) == 1 && diff(typeof(LocalParticle), "OnTriggerExit", nameof(SecondIsOne)) == 1, "weather for player two"); say(diff(typeof(CarWeatherEffects), "FixedUpdate", nameof(KeptTags)) > 5, "tags asked for once: places changed " + diff(typeof(CarWeatherEffects), "FixedUpdate", nameof(KeptTags)));
        var cam = bin.AddComponent<CharacterCamera>(); cam.CamX_Sensitivity = 10; cam.CamY_Sensitivity = 5; if (OptionsMenu.CurrentSettings != null) { bool x0 = OptionsMenu.CurrentSettings.InvertX; OptionsMenu.CurrentSettings.InvertX = true; Vector2 s; InvertBefore(cam, out s); bool turned = cam.CamX_Sensitivity == -10; InvertAfter(cam, s); OptionsMenu.CurrentSettings.InvertX = x0; say(turned && cam.CamX_Sensitivity == 10, "camera on foot can be inverted"); } else W("  REPAIR no settings here");
        var up = AccessTools.GetDeclaredMethods(typeof(NogoMenu)).FirstOrDefault(q => q.Name.Contains("g__SetUpgradeValue")); say(up != null, "price of the last upgrade: found " + (up == null ? "nothing" : up.Name + ", own part=" + !up.IsStatic)); Destroy(bin); yield return null;
    }
}
