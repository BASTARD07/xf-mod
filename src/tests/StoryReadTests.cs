using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for StoryRead.cs. Not part of the download.
public partial class XFPerfFix
{
    // For writing the notes of the calendar: what is said on every day, as the game keeps it. The text goes to a file outside the project and never into it.
    IEnumerator StoryRead(string file, int part, int parts)
    {
        var o = new StringBuilder(); Func<Transform, string> path = null; path = t => t == null ? "" : path(t.parent) + "/" + t.name; int change = SceneUtility.GetBuildIndexByScenePath("MENU - STORY DAY CHANGE"); string map = ""; var wanted = new List<string>();
        yield return ReadScene(change, scene =>
        {
            var s = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CallendarScreen>(true)).First(); map = s.WorldMap; var fw = HarmonyLib.AccessTools.Field(typeof(CallendarScreen), "WorldMap"); if (fw != null) map = (string)fw.GetValue(s); o.AppendLine("MAP " + map); wanted.Add(map);
            foreach (var q in s.Dates.Days) { var d = q == null ? null : q.Day; if (d == null) continue; var t = d.AttachedTourney == null ? null : d.AttachedTourney.CurrentTournament; o.AppendLine("DAY " + d.year + " " + d.month + " " + d.day + " | " + (d.Events == null ? "-" : d.Events.CurrentDayEvent + " | " + d.Events.Scene + " | id " + d.Events.SpecialID + " | " + d.Events.SpecialFloat) + " | event " + d.EventID + " | " + (t == null ? "" : t.Name + ": " + string.Join(", ", t.RaceTracks.ToArray())) + " | " + (d.description ?? "").Replace("\r", "").Replace("\n", " ")); if (d.Events != null && !string.IsNullOrEmpty(d.Events.Scene)) wanted.Add(d.Events.Scene); }
        });
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++) { string n = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)); o.AppendLine("SCENE " + i + " " + n + (wanted.Contains(n) ? " (a day)" : "")); }
        var list = Enumerable.Range(0, SceneManager.sceneCountInBuildSettings).Where(i => { string n = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)); return !tracks.Contains(n) && i != SceneManager.GetActiveScene().buildIndex && !n.StartsWith("TA ") && (wanted.Contains(n) || !n.StartsWith("MENU")); }).ToList(); int took = 0;
        foreach (int i in list.Where((q, k) => k % parts == part))
        {
            string n = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)); yield return ReadScene(i, scene =>
            {
                var roots = scene.GetRootGameObjects(); var convos = roots.SelectMany(q => q.GetComponentsInChildren<Conversation>(true)).ToList(); var repo = roots.SelectMany(q => q.GetComponentsInChildren<CutsceneRepo>(true)).FirstOrDefault(); o.AppendLine("=== " + i + " " + n + ", conversations " + convos.Count);
                Conversation[] order = repo == null ? new Conversation[0] : repo.Convos; if (repo != null) for (int k = 0; k < order.Length; k++) { var x = repo.CurrentSceneInfo != null && k < repo.CurrentSceneInfo.Length ? repo.CurrentSceneInfo[k] : null; o.AppendLine("ORDER " + k + " = " + (order[k] == null ? "-" : path(order[k].transform)) + (x == null ? "" : " then " + x.SceneToGoAfter + " / " + x.NextConvoID)); }
                foreach (var tr in roots.SelectMany(q => q.GetComponentsInChildren<TriggerEffect>(true)).Where(q => q.DialogObject != null)) { o.AppendLine("PLACE " + path(tr.transform) + " -> " + path(tr.DialogObject.transform)); }
                foreach (var c in convos) { o.AppendLine("--- " + path(c.transform)); foreach (var it in c.DiaItens) { if (it == null || it.dialog == null) continue; foreach (var s in it.dialog.Scripts) { if (it.dialog.Scripts.Count > 1) o.AppendLine("  [" + s.name + "]"); foreach (var l in s.Lines) o.AppendLine("  " + l.Speaker + ": " + (l.Text ?? "").Replace("\r", "").Replace("\n", " ")); foreach (var ch in s.Choices) o.AppendLine("  > " + (ch.Text ?? "").Replace("\n", " ")); } } }
                if (convos.Count == 0 && wanted.Contains(n)) foreach (var t in roots.SelectMany(q => q.GetComponentsInChildren<UnityEngine.UI.Text>(true)).Where(q => q.text != null && q.text.Trim().Length > 12)) o.AppendLine("  TEXT " + path(t.transform) + ": " + t.text.Replace("\r", "").Replace("\n", " "));
            }); took++; if (took % 5 == 0) File.WriteAllText(file + part + ".txt", o.ToString(), new UTF8Encoding(false));
        }
        File.WriteAllText(file + part + ".txt", o.ToString(), new UTF8Encoding(false)); W("  STORY part " + part + ": scenes read " + took + " of " + list.Count + ", letters " + o.Length);
    }
}
