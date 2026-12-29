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

// What a mod for everybody needs: it stays out of the way after an update of the game or when the game does not start, and it can say what is wrong without giving anything private away.
public partial class XFPerfFix
{
    internal static string GameId { get { return XFGate.GameId; } }
    const string VersionText = "XF MOD " + Version + " BETA";
    internal static void StartedWell() { XFGate.StartedWell(); }

    // ------------------------------------------------------------ the last lines of the log, always kept in memory, for a report
    static readonly Queue<string> lastLines = new Queue<string>(); static readonly HashSet<string> namesSeen = new HashSet<string>();
    static void Remember(string s) { lock (lastLines) { lastLines.Enqueue(Time.realtimeSinceStartup.ToString("F1") + "  " + (s.Length > 400 ? s.Substring(0, 400) : s)); while (lastLines.Count > 300) lastLines.Dequeue(); } }
    static string ReportFolder { get { return Path.Combine(BepInEx.Paths.GameRootPath, "XF mod reports"); } }
    // Nothing that says who somebody is: no names, no folders of theirs, no numbers of accounts or rooms, no addresses.
    internal static string Scrub(string s, IEnumerable<string> names)
    {
        foreach (var n in names.Where(q => !string.IsNullOrEmpty(q) && q.Trim().Length > 1).Distinct().OrderByDescending(q => q.Length)) s = Regex.Replace(s, "(?<![A-Za-z0-9])" + Regex.Escape(n) + "(?![A-Za-z0-9])", "[name]", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"(?i)([\\/]users[\\/])[^\\/\r\n""'<>|:*?]+", "$1[name]"); s = Regex.Replace(s, @"(?i)(?<![\w:])(?=[0-9a-f:]*::|(?:[0-9a-f]{1,4}:){7})[0-9a-f:]{6,39}(?![\w:])", "[address]"); s = Regex.Replace(s, @"(?i)(?<![a-z])[a-z]:[\\/](?:[^\\/\r\n""'<>|:*?]+[\\/])*", "[folder]\\"); s = Regex.Replace(s, @"\\\\[^\\\s]+\\(?:[^\\\r\n""'<>|:*?]+\\)*", "[folder]\\"); s = Regex.Replace(s, @"\b\d{14,20}\b", "[number]"); s = Regex.Replace(s, @"(?i)[\\/]home[\\/][^\\/\s]+", "[home]"); s = Regex.Replace(s, @"(?i)(?<!BepInEx |version |driver |v)\b\d{1,3}(\.\d{1,3}){3}\b(?!\.)", m => m.Value.Split('.').All(q => int.Parse(q) < 256) && !m.Value.StartsWith("0.") ? "[address]" : m.Value); return Regex.Replace(s, @"[\w.+-]+@[\w-]+\.[\w.]+", "[mail]");
    }
    static string Tail(string file, int lines) { try { if (!File.Exists(file)) return "(none)"; using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(f)) { const int most = 200000; if (f.Length > most) f.Seek(-most, SeekOrigin.End);   /* only the end is wanted, and other mods may write a lot */ var l = r.ReadToEnd().Split('\n').Select(q => q.TrimEnd('\r')).ToArray(); return string.Join("\r\n", l.Skip(Math.Max(0, l.Length - lines)).ToArray()); } } catch (Exception e) { return "(not readable: " + e.GetType().Name + ")"; } }
    static string ReportText()
    {
        var b = new StringBuilder(); Action<string> l = q => b.Append(q).Append("\r\n"); l("XF mod " + Version + ", problem report"); l("Names, folders, account numbers and addresses have been removed. Please read through this file before you send it to anyone."); l(""); l("WHAT HAPPENED: (please write it here: what you did, what you expected, what happened instead)"); l("");
        l("game " + Application.version + ", id " + GameId + (XFGate.Known ? "" : " (NOT KNOWN)") + ", Unity " + Application.unityVersion); l("windows: " + SystemInfo.operatingSystem); l("processor: " + SystemInfo.processorType + ", memory " + SystemInfo.systemMemorySize + " MB"); l("graphics: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsDeviceVersion + ", " + SystemInfo.graphicsMemorySize + " MB"); l("screen: " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode + ", " + Screen.currentResolution.refreshRateRatio.value.ToString("F0") + " Hz"); l("now: " + SceneManager.GetActiveScene().name + ", FPS " + avgFps.ToString("F0") + ", upscaler " + (UpscalerOn ? UpName + " " + UpscalerStatus() : "off")); l("other mods: " + string.Join(", ", BepInEx.Bootstrap.Chainloader.PluginInfos.Values.Where(q => !q.Metadata.GUID.StartsWith("local.xf.")).Select(q => q.Metadata.Name + " " + q.Metadata.Version).DefaultIfEmpty("none").ToArray()));
        l(""); l("SETTINGS THAT DIFFER FROM THE DEFAULTS (only numbers and switches, never text)"); foreach (var d in I.Config.Keys.OrderBy(q => q.Section).ThenBy(q => q.Key)) { var e = I.Config[d]; if (e.SettingType == typeof(string) || Equals(e.BoxedValue, e.DefaultValue)) continue; l("  " + d.Section + " / " + d.Key + " = " + e.BoxedValue); }
        l(""); l("LAST LINES OF THE MOD"); lock (lastLines) foreach (var q in lastLines) l(q); l(""); l("LOG OF BEPINEX"); l(Tail(Path.Combine(BepInEx.Paths.BepInExRootPath, "LogOutput.log"), 160)); l(""); l("FRAME GENERATION"); l(Tail(Path.Combine(BepInEx.Paths.BepInExRootPath, "xf_frames.log"), 60));
        var names = new List<string>(namesSeen) { Environment.UserName, Environment.MachineName }; try { if (steamReady) names.Add(Steamworks.SteamFriends.GetPersonaName()); } catch { } names.Add(MyTagOrNull); return Scrub(b.ToString(), names);
    }
    static string MyTagOrNull { get { try { return NetTag != null && NetTag.Value.Length > 2 ? NetTag.Value : null; } catch { return null; } } }
    static string MakeReport() { Directory.CreateDirectory(ReportFolder); string f = Path.Combine(ReportFolder, "XF report " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture) + ".txt"); File.WriteAllText(f, ReportText(), new UTF8Encoding(true)); return f; }
    static void PressReport() { try { MakeReport(); Bubble(Tell.Done, "REPORT WRITTEN", "The file is in the folder that opens now. Nothing was sent. Describe what happened in it, and send it only if you want to.", 8f); if (!testRun) ShowFolder(ReportFolder); } catch (Exception e) { I.Logger.LogError("Report: " + e); Bubble(Tell.No, "NOT POSSIBLE", "The report couldn't be created: " + e.GetType().Name + ".", 6f); } }
    static void SetupRelease() { rows.Add(new Row { page = 2, section = "HELP", label = "Report a problem", help = "Creates a text file with your settings, hardware and the mod's latest messages. Names and folders are left out, and nothing is sent.", value = () => "", press = PressReport }); }
}

// Decides before anything else whether the mod may run at all. It stands alone on purpose: after an update of the game the rest may not even load any more, and then this part still has to work.
[BepInEx.BepInPlugin("local.xf.gate", "XF mod, check of the game", XFPerfFix.Version)]
public class XFGate : BepInEx.BaseUnityPlugin
{
    // The versions of the game this mod was made and tested with. Another one may have other insides, and the mod touches saves: so it asks first.
    static readonly HashSet<string> knownGames = new HashSet<string> { "35de11e1c63143cdaef95e3512086874" }; internal static string Why; internal static bool Known { get { return knownGames.Contains(GameId); } } static string gameId; const int MostStarts = 3; static ConfigFile cfg; static ConfigEntry<string> ok, look, last;
    static System.Reflection.Assembly Game { get { return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(q => q.GetName().Name == "Assembly-CSharp") ?? System.Reflection.Assembly.Load("Assembly-CSharp"); } } internal static string GameId { get { if (gameId == null) try { gameId = Game.ManifestModule.ModuleVersionId.ToString("N"); } catch { gameId = "unknown"; } return gameId; } }
    static string Root { get { return BepInEx.Paths.BepInExRootPath; } } static string StartsFile { get { return Path.Combine(Root, "xf_starts"); } } internal static string Left;   // Left: what could not be brought back
    void Awake()
    {
        gameObject.hideFlags |= HideFlags.HideAndDontSave; string file = Path.Combine(BepInEx.Paths.ConfigPath, "local.xf.perffix.cfg"); try { BringBack(file); } catch (Exception e) { Logger.LogError("Bringing your data back: " + e); }
        Why = "The mod's check at the start failed. Make sure that the BepInEx folder is not write-protected."; try { cfg = new ConfigFile(Path.Combine(BepInEx.Paths.ConfigPath, "local.xf.gate.cfg"), false); ok = cfg.Bind("Safety", "UseWithGame", "", "Written by the mod: a version of the game you chose to use it with, although it is not known yet."); look = cfg.Bind("Safety", "GameFile", "", "Written by the mod: how the game looked the last time everything was fine."); last = cfg.Bind("Safety", "LastCopy", "", "Written by the mod: for which version of the game and the mod the save was copied last."); copyAt = cfg.Bind("Safety", "CopyFolder", "", "Written by the mod: where that copy is."); log = Logger; Why = Reason(); if (Why != null) Logger.LogWarning("Paused: " + Why); } catch (Exception e) { Logger.LogError("Check of the game: " + e); }
        Application.quitting += StartedWell;   // closed by the player, wherever that was: not a failed start
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (s.name == "MENU - MAIN MENU") StartedWell(); }; if (Why != null) gameObject.AddComponent<XFPaused>().why = Why;
    }
    string Reason()
    {
        int tries = 0; try { if (File.Exists(StartsFile)) int.TryParse(File.ReadAllText(StartsFile), out tries); File.WriteAllText(StartsFile, (tries + 1).ToString()); } catch { }
        bool safe = false; try { safe = Backup(); } catch (Exception e) { Logger.LogError("Copy of the save: " + e.GetType().Name); } const string bySelf = "Please copy the .gs files from XF ExtremeFormula_Data to a safe place yourself.";
        if (!Known && ok.Value != GameId) return "The game has been updated, and this version of the mod hasn't been checked with it yet. " + (safe ? copyAt.Value == "" ? "" : "A copy of your save is in " + copyAt.Value + "." : "Your save could NOT be backed up. " + bySelf);
        if (!safe && ok.Value != GameId) return "Your save couldn't be backed up, so the mod doesn't change anything. " + bySelf;
        if (tries >= MostStarts) { StartedWell(); return "The game didn't reach the main menu " + tries + " times in a row, so the mod stays off this time."; }   // once, then another try
        try { var f = new FileInfo(Path.Combine(BepInEx.Paths.ManagedPath, "Assembly-CSharp.dll")); string now = f.Length + ":" + f.LastWriteTimeUtc.Ticks; if (look.Value != now) { look.Value = now; cfg.Save(); } } catch { } return null;
    }
    // Before the mod does anything for the first time, and again after every update of the game or the mod: a copy of the save, the game's settings and all campaigns, outside the game's folder. Nothing ever deletes these copies.
    // The game itself deletes a save of another version as soon as it reads it. That happens after this, whether the mod runs or not.
    internal static string Copied, testDocs, testGame; static ConfigEntry<string> copyAt; const string CopyName = "XF mod save backups";
    static bool Backup()
    {
        string now = GameId + " " + XFPerfFix.Version; if (last.Value == now) return true; var files = Directory.GetFiles(Application.dataPath, "*.gs*"); Func<string, SearchOption, string[]> inside = (q, how) => Directory.Exists(Path.Combine(Root, q)) ? Directory.GetFiles(Path.Combine(Root, q), "*", how) : new string[0]; var kept = inside("Campaigns", SearchOption.AllDirectories).Concat(inside("StoryDays", SearchOption.TopDirectoryOnly)).ToArray(); var older = new string[0]; try { older = inside("StoryDays\\deleted", SearchOption.AllDirectories); } catch { } if (files.Length == 0 && kept.Length == 0) { last.Value = now; cfg.Save(); return true; }   // a new player: nothing to lose yet
        string docs = testDocs; if (docs == null) try { docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); } catch { } string name = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture) + " (mod " + XFPerfFix.Version + ")";
        foreach (bool own in new[] { true, false })
        {
            if (own && string.IsNullOrEmpty(docs)) continue; string at = Path.Combine(own ? docs : testGame ?? BepInEx.Paths.GameRootPath, CopyName), to = Path.Combine(at, name), half = to + ".half";   // Windows can forbid writing to the documents: then next to the game
            try { Directory.CreateDirectory(half); foreach (var f in files) Same(f, Path.Combine(half, Path.GetFileName(f))); foreach (var f in kept) { string z = Path.Combine(half, f.Substring(Root.TrimEnd('\\', '/').Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(z)); Same(f, z); } foreach (var f in older) try { string z = Path.Combine(half, f.Substring(Root.TrimEnd('\\', '/').Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(z)); File.Copy(f, z, true); } catch { }   /* copies of earlier times with long names: nice to have, but never a reason to do without the rest */ Directory.Move(half, to); copyAt.Value = (own ? "Documents" : "the game's folder") + "\\" + CopyName; last.Value = now; cfg.Save(); Copied = copyAt.Value; return true; }
            catch (Exception e) { if (log != null) log.LogWarning("Copy of the save in " + (own ? "the documents" : "the game's folder") + ": " + e.GetType().Name); }
        }
        return false;
    }
#if !RELEASE
    // The copy in the documents, no second one without need, the way out when Windows forbids the documents, and a no when nothing works.
    internal static void BackupTest(Action<string> say)
    {
        string l = last.Value, c = copyAt.Value, was = Copied, tmp = Path.Combine(BepInEx.Paths.CachePath, "xf copy test"); Func<string, string[]> made = d => Directory.Exists(Path.Combine(tmp, d, CopyName)) ? Directory.GetDirectories(Path.Combine(tmp, d, CopyName)) : new string[0]; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp);
        try
        {
            testDocs = Path.Combine(tmp, "docs"); testGame = Path.Combine(tmp, "game"); last.Value = ""; bool a = Backup(); var one = made("docs"); int camps = Directory.Exists(Path.Combine(Root, "Campaigns")) ? Directory.GetFiles(Path.Combine(Root, "Campaigns"), "*", SearchOption.AllDirectories).Length : 0; bool same = one.Length == 1 && Directory.GetFiles(Application.dataPath, "*.gs*").All(f => File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(Path.Combine(one[0], Path.GetFileName(f))))), all = one.Length == 1 && (camps == 0 || Directory.GetFiles(Path.Combine(one[0], "Campaigns"), "*", SearchOption.AllDirectories).Length == camps);
            say("copy in the documents=" + a + ", " + (one.Length == 1 ? Directory.GetFiles(one[0]).Length : 0) + " files the same=" + same + ", campaigns too=" + all + " (" + camps + "), told: " + copyAt.Value); bool b = Backup(); say("next start: no second copy=" + (b && made("docs").Length == 1)); last.Value = "another version"; System.Threading.Thread.Sleep(1100); Backup(); say("after an update another one, the first stays=" + (made("docs").Length == 2 && Directory.Exists(one[0])));
            last.Value = ""; testDocs = "Q:\\not there"; bool d2 = Backup(); say("documents forbidden: next to the game=" + (d2 && made("game").Length == 1) + ", told: " + copyAt.Value); last.Value = ""; testGame = "Q:\\not there"; say("nowhere possible: says no=" + !Backup() + ", and asks again next time=" + (last.Value == ""));
        }
        finally { testDocs = testGame = null; last.Value = l; copyAt.Value = c; Copied = was; Directory.Delete(tmp, true); }
    }
#endif
    static BepInEx.Logging.ManualLogSource log; static void Same(string from, string to) { File.Copy(from, to, true); if (!File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(to))) throw new IOException("the copy is not the same"); }
    // What the uninstaller kept comes back when the mod is installed again. Only into places that are still empty, and each part for itself: one file in use must not hold up the rest.
    void BringBack(string settings)
    {
        string from = Path.Combine(BepInEx.Paths.GameRootPath, "XF mod - my data"); if (!Directory.Exists(from)) return; int n = 0, left = 0; Action<Action> go = what => { for (int k = 0; ; k++) try { what(); n++; return; } catch (Exception e) { if (k < 20) { System.Threading.Thread.Sleep(50); continue; } left++; Logger.LogError("Bringing your data back: " + e.Message); return; } };
        foreach (var d in new[] { "Campaigns", "Ghosts", "LapTimes", "Sections", "StoryDays" }) { string a = Path.Combine(from, d), b = Path.Combine(Root, d); if (!Directory.Exists(a)) continue; if (Directory.Exists(b) && Directory.GetFileSystemEntries(b).Length > 0) { left++; continue; } go(() => { if (Directory.Exists(b)) Directory.Delete(b); Directory.Move(a, b); }); }
        string c = Path.Combine(from, "local.xf.perffix.cfg"); if (File.Exists(c)) { if (File.Exists(settings)) left++; else go(() => File.Move(c, settings)); } if (Directory.GetFileSystemEntries(from).Length == 0) Directory.Delete(from); Logger.LogInfo("Your data from an earlier installation: " + n + " parts back, " + left + " left"); if (left > 0) Left = "Some of your data from an earlier installation couldn't be restored. It is still in the folder \"XF mod - my data\" in the game folder. Close the game and move it into the BepInEx folder yourself.";
    }
    internal static bool UseAnyway() { try { if (ok == null) return false; ok.Value = GameId; cfg.Save(); StartedWell(); return true; } catch { return false; } }
    internal static void StartedWell() { try { if (File.Exists(StartsFile)) File.Delete(StartsFile); } catch { } }
}

// Stands in for the whole mod while it is paused: it changes nothing and only tells about it in the main menu.
public class XFPaused : MonoBehaviour
{
    public string why; bool chosen; GUIStyle big, small; float since;
    void Update()
    {
        if (SceneManager.GetActiveScene().name != "MENU - MAIN MENU") { since = 0; return; } if (since == 0) { since = Time.unscaledTime; } if (chosen || Time.unscaledTime - since > 40f) return;   // only while the question can be seen
        if (Input.GetKeyDown(KeyCode.F1) || Input.GetKey(KeyCode.JoystickButton8) && Input.GetKey(KeyCode.JoystickButton9)) { since = Time.unscaledTime; chosen = XFGate.UseAnyway(); }
    }
    void OnGUI()
    {
        if (since == 0 || Time.unscaledTime - since > 40f || Event.current.type != EventType.Repaint) return; float u = Screen.height / 1080f, w = 980 * u, h = 196 * u, x = (Screen.width - w) / 2, y = 24 * u; if (big == null) { big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft }; small = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft }; }
        big.fontSize = Mathf.RoundToInt(24 * u); small.fontSize = Mathf.RoundToInt(18 * u); var old = GUI.color; GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.95f); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = new Color(1f, 0.78f, 0.2f); GUI.DrawTexture(new Rect(x, y, w, 4 * u), Texture2D.whiteTexture); GUI.Label(new Rect(x + 20 * u, y + 14 * u, w, 40 * u), "XF MOD " + XFPerfFix.Version + " IS PAUSED", big); GUI.color = Color.white;
        GUI.Label(new Rect(x + 20 * u, y + 52 * u, w - 40 * u, h), chosen ? "Done. Close the game and start it again to turn the mod on." : why + "\nThe game is running without the mod. To use the mod anyway the next time you start the game, press F1 or both sticks. If the game was updated, check for a new version of the mod first.", small); GUI.color = old;
    }
}
