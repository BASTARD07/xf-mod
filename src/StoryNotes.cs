using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// What happens on the days of the story, in the author's own words: the game keeps a short note and a kind for every day. And one switch that hides whatever the player has not reached yet: days, tracks and cars.
public partial class XFPerfFix
{
    static ConfigEntry<bool> HideSpoilers; class DayInfo { public int kind; public string title = "", text = "", week = "", scene, song; public string[] where = new string[0]; } static Dictionary<string, DayInfo> dayInfos; static bool daysAsked; static string reachedDay;
    static readonly string[] dayKinds = { "CUP", "RACE", "CUTSCENE", "CONVERSATION", "FREE DAY", "BURN DAY", "NIGHT RACE" };
    static readonly Color[] dayColours = { new Color(1f, 0.79f, 0.22f), new Color(0.95f, 0.45f, 0.35f), new Color(0.75f, 0.6f, 1f), new Color(0.5f, 0.8f, 1f), new Color(0.6f, 0.85f, 0.6f), new Color(1f, 0.52f, 0.16f), new Color(0.98f, 0.6f, 0.85f) };
    static void EnsureDays() { if (dayInfos != null || daysAsked || travelling || swapping || netRace) return; daysAsked = true; I.StartCoroutine(I.ReadDays()); }
    // The notes are in the screen that turns the page to the next day. It is only opened to read them and gone before it can do anything; saving is held back meanwhile all the same.
    static bool readingDays;
    IEnumerator ReadDays()
    {
        int index = SceneUtility.GetBuildIndexByScenePath("MENU - STORY DAY CHANGE"); if (index < 0) { W("days: the screen is not there"); yield break; } float t0 = Time.realtimeSinceStartup; readingDays = true; try
        {
            yield return ReadScene(index, scene =>
            {
                var s = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CallendarScreen>(true)).FirstOrDefault(); var dates = s != null && s.Dates != null ? s.Dates : scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<Callendar>(true)).FirstOrDefault(); if (dates == null) return; var all = new Dictionary<string, DayInfo>();
                foreach (var q in dates.Days)
                {
                    if (q == null || q.Day == null) continue; var d = q.Day; int m = Array.FindIndex(monthNames, z => z.Equals((d.month ?? "").Trim(), StringComparison.OrdinalIgnoreCase)); if (m < 0 || YearOf(m) != d.year || d.day < 1 || d.day > 31) continue; var i = new DayInfo { text = (d.description ?? "").Replace("\r", "").Replace("\n", " ").Trim(), week = d.dayweek == Callendar.Day.WeekDay.None ? "" : d.dayweek.ToString() }; var ev = d.Events == null ? Callendar.Day.Event.None : d.Events.CurrentDayEvent; var t = d.AttachedTourney == null ? null : d.AttachedTourney.CurrentTournament;
                    i.kind = ev == Callendar.Day.Event.CupRace ? t != null && t.Type == Tourney.Type.NightRace ? 6 : 0 : ev == Callendar.Day.Event.MiscRace ? 1 : ev == Callendar.Day.Event.FMV ? 2 : ev == Callendar.Day.Event.TextCutscene || ev == Callendar.Day.Event.MapTextCutscene ? 3 : ev == Callendar.Day.Event.BurnDay ? 5 : 4; if (ev == Callendar.Day.Event.CupRace && t != null) { i.title = (t.Name ?? "").Trim(); if (t.RaceTracks != null) i.where = t.RaceTracks.ToArray(); } if (ev == Callendar.Day.Event.MiscRace && d.Events.Scene != null) i.where = new[] { d.Events.Scene }; if (d.Events != null) i.scene = d.Events.Scene; SpecialDaySettings sp; if (q.TryGetComponent(out sp) && sp.AlternateMusic && sp.NewLoop != null) i.song = sp.NewLoop.name; all[DateKey(m, d.day)] = i;
                }
                dayInfos = all;
            });
        }
        finally { readingDays = false; if (dayInfos == null) daysAsked = false; }
        W("days read: " + (dayInfos == null ? 0 : dayInfos.Count) + ", with a note " + (dayInfos == null ? 0 : dayInfos.Values.Count(q => q.text != "")) + ", longest note " + (dayInfos == null || dayInfos.Count == 0 ? 0 : dayInfos.Values.Max(q => q.text.Length)) + " letters, " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s");
    }
    // Where the story is, or was, before it was moved back: those days are no secret.
    static bool Reached(string key) { return reachedDay != null && string.CompareOrdinal(key, reachedDay) <= 0; }
    static void FindReached() { string r = RealDay; if (Directory.Exists(DayFolder)) foreach (var f in Directory.GetFiles(DayFolder, "*-*-*.gs").Select(Path.GetFileNameWithoutExtension)) { int m, d; if (ReadKey(f, out m, out d) && (r == null || string.CompareOrdinal(f, r) > 0)) r = f; } reachedDay = r; seenTracks = null; }
    // What the page says about a day: the mod's own summary (StoryTold.cs), else the game's short note. Free days say what is coming, as far as that is no secret.
    static string noteOf, noteText; static string DayNote(int m, int d, DayInfo i)
    {
        string key = DateKey(m, d), id = key + HideSpoilers.Value + reachedDay; if (noteOf == id) return noteText; noteOf = id; string own; bool played = !HideSpoilers.Value || string.CompareOrdinal(key, reachedDay) < 0; if (!played || !StoryTold.TryGetValue(key, out own)) own = i.text; if (!played && i.kind != 4 && i.kind != 5) return noteText = (own == "" ? "" : own.TrimEnd('.', ' ') + ". ") + "The summary of this day appears here once you have played it."; if (i.kind == 5) return noteText = (own == "" ? "The ship is under way." : own) + " The story skips this day."; if (own != "") return noteText = own;
        if (i.kind != 4) return noteText = "Nothing more is known about this day.";
        int am = m, ad = d; for (int k = 0; k < 90; k++) { if (++ad > monthDays[am]) { ad = 1; if (++am >= monthDays.Length) break; } DayInfo n; string nk = DateKey(am, ad); if (!dayInfos.TryGetValue(nk, out n) || n.kind != 0 && n.kind != 6) continue; if (DaySecret(nk)) break; string t = n.title; int cut = t.IndexOf(" - "); if (cut > 0) t = t.Substring(0, cut); return noteText = "A free day: nothing is planned. The next race is " + t.Trim() + " on " + monthNames[am] + " " + ad + (k == 0 ? ", tomorrow." : ", in " + (k + 1) + " days."); }
        return noteText = "A free day: nothing is planned, so you can do what you like.";
    }
    static int[] kindsShown = new int[0]; static string kindsFor;
    static int[] KindsShown() { string f = reachedDay + HideSpoilers.Value + (dayInfos != null); if (f != kindsFor) { kindsFor = f; kindsShown = dayInfos == null ? new int[0] : dayInfos.Where(q => !DaySecret(q.Key)).Select(q => q.Value.kind).Distinct().OrderByDescending(q => q).ToArray(); } return kindsShown; }
    static bool DaySecret(string key) { return HideSpoilers.Value && !Reached(key); }

    // ------------------------------------------------------------ tracks: known when the planet is open in the game, or when the player has been there. Only this campaign counts: a new one starts without knowing anything, although lap records and ghosts are shared
    static HashSet<string> seenTracks, visited; static float seenNext; static string VisitedFile { get { return Path.Combine(DayFolder, "tracks.txt"); } }
    static bool testLocked, testSpoil; static bool PlanetOpen(string track) { if (track.StartsWith("MERCURY")) return true; if (testLocked) return false; var d = SaveData.Data; if (d == null || d.Arcade == null) return false; string p = PlanetOf(track); p = p.StartsWith("OUTER") ? "Outer" : p.Length < 2 ? p : p.Substring(0, 1) + p.Substring(1).ToLower(); return d.Arcade.Any(q => q.unlocked && (q.name == p + " Cup" || q.name.StartsWith("TA - " + p))); }
    static void NoteTrack(string scene) { try { if (!tracks.Contains(scene) && !(scene == RoamDesert && StoryData.Instance != null && StoryData.Instance.StoryMode)) return; if (visited == null) visited = File.Exists(VisitedFile) ? new HashSet<string>(File.ReadAllLines(VisitedFile)) : new HashSet<string>(); if (testRun || !visited.Add(scene)) return; Directory.CreateDirectory(Path.GetDirectoryName(VisitedFile)); File.WriteAllLines(VisitedFile, visited.ToArray()); seenTracks = null; } catch (Exception e) { I.Logger.LogError("Tracks: " + e.Message); } }
    static bool TrackSecret(string track)
    {
        if (HideSpoilers == null || !HideSpoilers.Value || testRun && !testSpoil || !IsPlace(track) || SceneManager.GetActiveScene().name == track || Unlocked || net != null && trackOk.Contains(track)) return false; return !TrackSeen(track);
    }
    static bool TrackSeen(string track)
    {
        if (seenTracks == null || Time.unscaledTime > seenNext)
        {
            if (reachedDay == null) FindReached();
            seenNext = Time.unscaledTime + 5f; if (visited == null) NoteTrack("-"); if (visited == null) try { visited = File.Exists(VisitedFile) ? new HashSet<string>(File.ReadAllLines(VisitedFile)) : new HashSet<string>(); } catch { visited = new HashSet<string>(); }
            var s = new HashSet<string>(visited); s.Remove(RoamTraining); if (!testLocked && SaveData.Data != null && SaveData.Data.Arcade != null && SaveData.Data.Arcade.Any(q => q != null && q.name == "PG_Chal2" && q.unlocked)) s.Add(RoamTraining);   /* free driving there is the last of the trials, behind the lock that opens at 150 points */ if (!testLocked && SaveData.Data != null && SaveData.Data.Arcade != null && SaveData.Data.Arcade.Any(q => q != null && q.name != null && q.name.EndsWith("_RED"))) s.Add(RoamDesert);   /* a prize from the races held there */ foreach (var t in tracks) if (PlanetOpen(t)) s.Add(t); if (dayInfos != null) foreach (var d in dayInfos) if (Reached(d.Key)) foreach (var t in d.Value.where) if (t != null) s.Add(t); seenTracks = s;
        }
        return seenTracks.Contains(track);
    }
    static List<string> KnownTracks { get { var l = tracks.Where(q => !TrackSecret(q)).ToList(); return l.Count == 0 ? tracks : l; } }

    // The story skips burn days: the page simply turns once more. So picking one leads to the next day on which something happens.
    static bool BurnDay(int m, int d) { DayInfo i; return dayInfos != null && dayInfos.TryGetValue(DateKey(m, d), out i) && i.kind == 5; }
    static bool SkipBurn()
    {
        if (!BurnDay(dayM, dayD)) return false; int m = dayM, d = dayD; for (int k = 0; k < 60 && BurnDay(m, d); k++) { if (++d > monthDays[m]) { d = 1; if (++m >= monthDays.Length) return false; } }
        if (DaySecret(DateKey(m, d))) { Bubble(Tell.No, "BURN DAY", "Nothing happens on this day, and the next one with something on is still ahead of you.", 5f); return true; } dayM = m; dayD = d; sure = null; Bubble(Tell.Done, "BURN DAY SKIPPED", "Nothing happens on burn days. " + DateText(m, d) + " is the next day with something on. Press again to visit it.", 6f); return true;
    }
    static void ToggleSpoilers()
    {
        if (!HideSpoilers.Value) { HideSpoilers.Value = true; seenTracks = null; Bubble(Tell.Done, "HIDDEN", "Days, tracks and cars you have not reached stay a surprise.", 3f); return; }
        if (!ShelfAsked("spoil")) { shelfAsk = "spoil"; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, "SPOILERS AHEAD", "This shows all days of the story with what happens on them, and all tracks. Press again to show them.", 4f); return; } shelfAsk = null; HideSpoilers.Value = false; Bubble(Tell.Done, "EVERYTHING IS SHOWN", "Switch it back here at any time.", 3f);
    }
    static void SetupNotes(ConfigFile cfg)
    {
        HideSpoilers = cfg.Bind("Story", "HideSpoilers", true, "Hides days of the story and tracks the player has not reached yet."); int at = rows.FindIndex(q => q.label == "Story calendar");
        rows.Insert(at + 1, new Row { page = 3, section = "STORY", label = "Hide spoilers", help = "Hides story days, planets and tracks you have not reached yet. Locked cars are always hidden.", value = () => HideSpoilers.Value ? "ON" : ShelfAsked("spoil") ? "PRESS AGAIN" : "OFF", change = d => ToggleSpoilers(), press = ToggleSpoilers, reset = () => { HideSpoilers.Value = true; seenTracks = null; } }); SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) NoteTrack(s.name); };   // songs and pictures open tracks in the background: that is no visit
    }

    // ------------------------------------------------------------ small pictures for the kinds of days, drawn from simple shapes
    static readonly Texture2D[] dayPics = new Texture2D[7];
    static bool InPic(int kind, float x, float y)
    {
        Func<float, float, float, float, bool> box = (x0, x1, y0, y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1; Func<float, float, float, bool> disc = (cx, cy, r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
        switch (kind)
        {
            case 0: return y >= -0.1f && y <= 0.8f && Mathf.Abs(x) <= 0.3f + 0.25f * Mathf.Sqrt(Mathf.Clamp01((y + 0.1f) / 0.9f)) || (disc(-0.58f, 0.42f, 0.3f) && !disc(-0.58f, 0.42f, 0.17f) || disc(0.58f, 0.42f, 0.3f) && !disc(0.58f, 0.42f, 0.17f)) && y > 0.1f || box(-0.1f, 0.1f, -0.6f, -0.05f) || box(-0.45f, 0.45f, -0.82f, -0.58f);
            case 1: return box(-0.76f, -0.6f, -0.88f, 0.88f) || box(-0.6f, 0.8f, 0f, 0.84f) && (Mathf.FloorToInt((x + 0.6f) / 0.35f) + Mathf.FloorToInt(y / 0.28f)) % 2 == 0;
            case 2: return box(-0.88f, 0.88f, -0.64f, 0.64f) && !(x > -0.28f && x < 0.46f && Mathf.Abs(y) < 0.42f * (1 - (x + 0.28f) / 0.74f));
            case 3: return (box(-0.86f, 0.86f, -0.28f, 0.74f) || y < -0.2f && y > -0.8f && x > -0.55f && x < -0.55f + (y + 0.8f) * 0.8f) && !disc(-0.42f, 0.23f, 0.12f) && !disc(0, 0.23f, 0.12f) && !disc(0.42f, 0.23f, 0.12f);
            case 4: return (disc(0, 0.3f, 0.52f) || y < 0.1f && y > -0.88f && Mathf.Abs(x) < (y + 0.88f) * 0.5f) && !disc(0, 0.3f, 0.2f);
            case 5:   // a flame with a lighter heart
            {
                float bend = 0.16f * Mathf.Sin((y + 0.4f) * 2.6f), up = Mathf.Clamp01((y + 0.3f) / 1.2f), low = Mathf.Clamp01((y + 0.46f) / 0.62f); bool outer = disc(0, -0.3f, 0.56f) || y > -0.3f && y < 0.9f && Mathf.Abs(x - bend * up) < 0.56f * Mathf.Pow(1 - up, 0.75f), inner = disc(0, -0.46f, 0.24f) || y > -0.46f && y < 0.16f && Mathf.Abs(x) < 0.24f * Mathf.Pow(1 - low, 0.8f); return outer && !inner;
            }
            default: return disc(0, 0, 0.8f) && !disc(0.38f, 0.28f, 0.66f);
        }
    }
    static Texture2D DayPic(int kind)
    {
        if (dayPics[kind] != null) return dayPics[kind]; const int n = 64, s = 4; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int hit = 0; for (int k = 0; k < s * s; k++) if (InPic(kind, (x + (k % s + 0.5f) / s) / n * 2 - 1, (y + (k / s + 0.5f) / s) / n * 2 - 1)) hit++; t.SetPixel(x, y, new Color(1, 1, 1, hit / (float)(s * s))); } t.Apply(); return dayPics[kind] = t;
    }
    static void DrawDayPic(Rect r, int kind, float see) { var old = GUI.color; var c = dayColours[kind]; c.a = see; GUI.color = c; GUI.DrawTexture(r, DayPic(kind)); GUI.color = old; }
}
