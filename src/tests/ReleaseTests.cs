using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tests for Release.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator ReportTest()
    {
        namesSeen.Add("Some Friend"); Remember("online: Some Friend joined from 203.0.113.77, room 109775241904810161, C:\\Users\\" + Environment.UserName + "\\thing"); string f = MakeReport(), t = File.ReadAllText(f); W("  REPORT written, " + t.Length + " letters, lines " + t.Split('\n').Length); Func<string, bool> has = q => t.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        W("  REPORT holds the user's name=" + has(Environment.UserName) + ", machine=" + has(Environment.MachineName) + ", a friend=" + has("Some Friend") + ", a room=" + has("109775241904810161") + ", an address=" + has("203.0.113.77") + ", user folder=" + has("\\Users\\") + ", Steam name=" + (steamReady && has(Steamworks.SteamFriends.GetPersonaName()))); File.Copy(f, Path.Combine(BepInEx.Paths.BepInExRootPath, "report_test.txt"), true); File.Delete(f); if (!Directory.EnumerateFileSystemEntries(ReportFolder).Any()) Directory.Delete(ReportFolder); yield return null;
    }
}
