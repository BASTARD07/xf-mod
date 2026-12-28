using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for KeyIcons.cs. Not part of the download.
public partial class XFPerfFix
{
    // Every kind of button on two pages and in the list, for both kinds of controller and for the keyboard.
    IEnumerator KeyIconTest()
    {
        var olds = quicks.Select(q => new { q, q.key, q.pad }).ToList(); string store = ShortStore.Value; Config.SaveOnConfigSet = false; string[] tries = { "Select+A", "Select+B", "L2+X", "LeftAnalogPress+Y", "RightAnalogPress+L1", "Select+R1", "L2+D_Up", "Select+D_Down", "LeftAnalogPress+D_Left", "Select+D_Right", "L2+Start" }; foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; }
        int n = 0; foreach (int p in new[] { 1, PracticePage }) { page = p; SetAll(p, true); foreach (var r in rows.Where(q => q.page == p && q.folder == null && q.label != "").Take(24).ToList()) { var q = QuickOf(r, true); if (q == null) continue; q.pad = tries[n % tries.Length]; q.key = n % 3 == 0 ? KeyCode.F + n % 7 : KeyCode.None; n++; } } W("  KEYICONS given " + n);
        foreach (string kind in new[] { "ps", "xbox", "keys" }) { testPad = kind != "keys"; testKind = kind == "xbox" ? 0 : 1; page = 1; PageChanged(); selected = FirstOn(1); OpenMenu(true); yield return StyleShot("icons_" + kind); page = ShortPage; SetAll(ShortPage, true); PageChanged(); selected = FirstOn(ShortPage); yield return StyleShot("icons_list_" + kind); }
        OpenMenu(false); testPad = null; testKind = -1; foreach (var q in quicks) { q.key = KeyCode.None; q.pad = ""; } foreach (var o in olds) { o.q.key = o.key; o.q.pad = o.pad; } ShortStore.Value = store; Config.SaveOnConfigSet = true; W("  KEYICONS shortcuts as before=" + quicks.Count(q => q.key != KeyCode.None || q.pad != ""));
    }
}
