using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Upscaling by place: one choice for on foot, one for races, and a choice of its own for any track.
public partial class XFPerfFix
{
    static ConfigEntry<bool> PlaceOn; static ConfigEntry<string> PlaceStore; static int placeBefore; static bool placeTest, upGrid; static int upX, upY;
    const string Foot = "on foot", Races = "races";
    // A choice is one number: 0 is off, 1 and up is a DLSS quality.
    static string[] UpNames { get { return new[] { "OFF" }.Concat(modeNames.Select(q => q.ToUpper())).ToArray(); } }
    static int UpNow { get { return UpscalerKind.Value == 0 ? 0 : UpscalerMode.Value + 1; } }
    static void UseUp(int k) { if (k == UpNow) return; UpscalerKind.Value = k == 0 ? 0 : UpFav.Value; if (k > 0) UpscalerMode.Value = k - 1; UpdateRenderScale(); }

    static string Place(string scene) { return scene.StartsWith("MENU") || scene.StartsWith("LOADING") ? null : tracks.Contains(scene) || IsRoam(scene) && (practice || netRace) ? Races : Foot; }
    static Dictionary<string, int> places;
    static Dictionary<string, int> AllPlaces { get { if (places == null) { places = new Dictionary<string, int>(); int v; foreach (var p in PlaceStore.Value.Split('|').Select(q => q.Split('=')).Where(q => q.Length == 2)) if (int.TryParse(p[1], out v) && v >= 0 && v <= modeNames.Length) places[p[0]] = v; } return places; } }
    static int PlaceChoice(string key) { int v; return AllPlaces.TryGetValue(key, out v) ? v : -1; }
    static void SetPlace(string key, int v) { if (v < 0) AllPlaces.Remove(key); else AllPlaces[key] = v; PlaceStore.Value = string.Join("|", AllPlaces.Select(q => q.Key + "=" + q.Value)); EnterPlace(SceneManager.GetActiveScene().name); }
    static int TracksSet { get { return AllPlaces.Keys.Count(q => tracks.Contains(q)); } }
    static string PlaceKey(string scene) { return tracks.Contains(scene) && PlaceChoice(scene) >= 0 ? scene : Place(scene); }   // the track's own choice, or the one for all races

    static void SetupPlaces(ConfigFile cfg)
    {
        PlaceOn = cfg.Bind("Upscaler", "ByPlace", false, "Separate upscaling for on foot, races and single tracks."); PlaceStore = cfg.Bind("Upscaler", "Places", "", "Written by the mod: the upscaling chosen for each place.");
        var list = new List<Row>(); Action<Row> add = r => { r.page = 0; r.section = "SCREEN"; r.wholeNote = true; r.tag = "NEW"; r.origin = "Added by this mod."; list.Add(r); };
        add(new Row { label = "Upscaling by place", help = "Lets you use different upscaling on foot, in races and on single tracks.", value = () => PlaceOn.Value ? "ON" : "OFF", note = () => PlaceOn.Value ? "Set each one just below. It switches by itself." : "Off: the same upscaling everywhere.", change = d => SwitchPlaces(d > 0), press = () => SwitchPlaces(!PlaceOn.Value), reset = () => SwitchPlaces(false), defaultName = () => "OFF" });
        foreach (var k in new[] { Foot, Races })
        {
            var key = k; add(new Row { label = k == Foot ? "   On foot" : "   In races", hide = () => !PlaceOn.Value, help = k == Foot ? "Used whenever you are on foot." : "Used on every track without its own setting.", value = () => UpNames[Mathf.Max(0, PlaceChoice(key))], note = () => Place(SceneManager.GetActiveScene().name) == key && PlaceKey(SceneManager.GetActiveScene().name) == key ? "In use right now." : "Not in use where you are now.",
                list = () => UpNames, now = () => Mathf.Max(0, PlaceChoice(key)), pick = v => { StartCost(); SetPlace(key, v); }, change = d => SetPlace(key, Mathf.Clamp(PlaceChoice(key) + d, 0, UpNames.Length - 1)), defaultName = () => "the same as before" });
        }
        add(new Row { label = "   Single tracks", hide = () => !PlaceOn.Value, help = "Give any track its own upscaling.", value = () => TracksSet == 0 ? "SAME AS RACES" : TracksSet + " SET", press = OpenUpGrid, defaultName = () => "same as races" });
        rows.InsertRange(rows.FindIndex(q => q.label == "Upscaling quality") + 1, list);
        SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) EnterPlace(s.name); };
    }
    static void SwitchPlaces(bool on)
    {
        if (on == PlaceOn.Value) return; PlaceOn.Value = on; if (!on) return;
        foreach (var k in new[] { Foot, Races }) if (PlaceChoice(k) < 0) AllPlaces[k] = UpNow; SetPlace(Foot, PlaceChoice(Foot));   // both start from what is set now
    }
    static void EnterPlace(string scene)
    {
        if (PlaceOn == null || !PlaceOn.Value || I.manual && !placeTest) return; string key = PlaceKey(scene); if (key == null) return; int v = PlaceChoice(key); if (v < 0 || v == UpNow) return;
        UseUp(v); placeBefore = v; I.W("upscaling for " + key + ": " + UpNames[v]);
    }
    // Changing the normal upscaling options while this is on changes the choice for the place you are in.
    static void PlaceMenu(bool open)
    {
        if (open) { placeBefore = UpNow; return; } if (!PlaceOn.Value || I.manual && !placeTest || placeBefore == UpNow) return; string key = PlaceKey(SceneManager.GetActiveScene().name); if (key != null) { SetPlace(key, UpNow); I.W("upscaling set for " + key + ": " + UpNames[UpNow]); }
    }

    // Only what the player has reached, as in the game's own menus: planets and tracks still ahead are left out, and so is their number. Looks again now and then, because more can become known while the list is open.
    static List<string> planetTracks = new List<string>(); static float planetsNext;
    static void LoadPlanets(bool now)
    {
        if (!now && planets != null && Time.unscaledTime < planetsNext) return; planetsNext = Time.unscaledTime + 0.5f; var known = KnownTracks.Concat(roamMaps.Where(q => q == RoamTraining || !TrackSecret(q))).ToList(); if (planets != null && known.SequenceEqual(planetTracks)) return;
        string g = planets == null || planets.Count == 0 ? null : GridTrack, p0 = g == null ? null : UpTrack; planetTracks = known; planets = planetOrder.Select(p => new KeyValuePair<string, List<string>>(p, known.Where(t => t.StartsWith(p + " - ")).ToList())).Concat(new[] { new KeyValuePair<string, List<string>>("FREE ROAM", known.Where(IsRoam).ToList()) }).Where(p => p.Value.Count > 0).ToList(); PlanetAt(g, ref gridX, ref gridY); PlanetAt(p0, ref upX, ref upY);
    }
    static void PlanetAt(string track, ref int x, ref int y) { int at = track == null ? -1 : planets.FindIndex(p => p.Value.Contains(track)); if (at >= 0) { x = at; y = planets[at].Value.IndexOf(track); } else x = y = 0; }
    static void OpenUpGrid() { FindReached(); EnsureDays(); LoadPlanets(true); string now = SceneManager.GetActiveScene().name; int at = planets.FindIndex(p => p.Value.Contains(now)); if (at >= 0) { upX = at; upY = planets[at].Value.IndexOf(now); } upGrid = true; }
    static string UpTrack { get { var l = planets[upX].Value; return l[Mathf.Min(upY, l.Count - 1)]; } }
    static readonly Row upRow = new Row { label = "", page = -1 };
    static void OpenUpChoices()
    {
        string t = UpTrack; upRow.label = TrackName(t); upRow.list = () => new[] { "SAME AS RACES (" + UpNames[Mathf.Max(0, PlaceChoice(Races))] + ")" }.Concat(UpNames).ToArray(); upRow.now = () => PlaceChoice(t) + 1; upRow.pick = k => SetPlace(t, k - 1); OpenChoices(upRow);
    }
    static void UpdateUpGrid(float x, float y, bool ok, bool back, bool clear)
    {
        if (back) { upGrid = false; return; } int dx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), dy = HoldStep(navY, y); if (dx != 0) { upX = (upX + dx + planets.Count) % planets.Count; upY = Mathf.Min(upY, planets[upX].Value.Count - 1); } if (dy != 0) { int n = planets[upX].Value.Count; upY = (Mathf.Min(upY, n - 1) + dy + n) % n; }
        if (ok) OpenUpChoices(); if (clear) SetPlace(UpTrack, -1);
    }
    void DrawUpGrid(float u, Color accent, Color dim)
    {
        float w = Mathf.Min(Screen.width - 48 * u, 1840 * u), left = (Screen.width - w) / 2f, line = 50 * u, col = Mathf.Min((w - 32 * u) / planets.Count, 330 * u), h = 170 * u + planets.Max(p => p.Value.Count) * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f); Rect at = default(Rect); string here = SceneManager.GetActiveScene().name;
        Fill(new Rect(left, top, w, h), Back(0.95f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 32 * u), "UPSCALING FOR EACH TRACK", Color.white, TextAnchor.MiddleLeft, 21 * u, true); Draw(new Rect(left, top + 12 * u, w - 24 * u, 32 * u), "All other tracks: " + UpNames[Mathf.Max(0, PlaceChoice(Races))], dim, TextAnchor.MiddleRight, 16 * u);
        for (int x = 0; x < planets.Count; x++)
        {
            float cx = left + 16 * u + x * col; Draw(new Rect(cx + 8 * u, top + 50 * u, col, 28 * u), planets[x].Key, x == upX ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true);
            for (int y = 0; y < planets[x].Value.Count; y++)
            {
                string t = planets[x].Value[y]; int own = PlaceChoice(t); bool me = t == UpTrack; var r = new Rect(cx, top + 82 * u + y * line, col - 8 * u, line - 5 * u); if (me) at = r; Fill(r, me ? Chosen(0.34f) : new Color(1, 1, 1, own >= 0 ? 0.14f : 0.05f)); if (own >= 0) Fill(new Rect(r.x, r.y, 4 * u, r.height), accent);
                Draw(new Rect(r.x + 12 * u, r.y + 2 * u, r.width, 23 * u), TrackName(t) + (t == here ? "  (here)" : ""), Color.white, TextAnchor.MiddleLeft, 15 * u, me); Draw(new Rect(r.x + 12 * u, r.y + 22 * u, r.width, 20 * u), own < 0 ? "same as races" : UpNames[own], own < 0 ? new Color(0.6f, 0.63f, 0.68f) : accent, TextAnchor.MiddleLeft, 13 * u, own >= 0);
                int hx = x, hy = y; if (popRow == null) Hot(r, () => { upX = hx; upY = hy; }, OpenUpChoices);
            }
        }
        float fy = top + h - 70 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); Draw(new Rect(left + 24 * u, fy + 8 * u, w - 48 * u, 26 * u), "Lower qualities are faster. Your choice is used every time you drive that track.", Color.white, TextAnchor.MiddleLeft, 15 * u); Keys(new Rect(left + 24 * u, fy + 38 * u, w - 48 * u, 24 * u), "A / Enter: choose    Y / R: same as races    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
        if (popRow == upRow) { upRow.valueAt = at; DrawChoices(at.x, at.width, u, accent, dim); }
    }

    IEnumerator PlaceTest()
    {
        bool on0 = PlaceOn.Value; int was = UpNow, mode = UpscalerMode.Value, bad = 0; string p0 = PlaceStore.Value; placeTest = true; PlaceStore.Value = ""; places = null; PlaceOn.Value = false; UseUp(2); string foot = "NOMAD - ProvingGrounds Outside", a = tracks.First(q => q.EndsWith("Beach")), b = tracks.First(q => q.EndsWith("Mountain"));
        page = 0; selected = rows.FindIndex(q => q.label == "Upscaling by place"); OpenMenu(true); int hidden = rows.Count(q => Shown(q)); SwitchPlaces(true); W("  PLACE rows shown off/on=" + hidden + "/" + rows.Count(q => Shown(q)) + ", starts as foot=" + UpNames[PlaceChoice(Foot)] + " races=" + UpNames[PlaceChoice(Races)]); SetPlace(Foot, 1); SetPlace(Races, 5); SetPlace(b, 2); yield return new WaitForSecondsRealtime(0.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "places.png")); yield return new WaitForSecondsRealtime(0.4f); OpenUpGrid(); upX = 0; upY = 1; OpenUpChoices(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "upgrid.png")); yield return new WaitForSecondsRealtime(0.4f); popRow = null; OpenMenu(false);
        foreach (var t in new[] { Tuple.Create(foot, 1), Tuple.Create(a, 5), Tuple.Create(b, 2), Tuple.Create(foot, 1) }) { yield return TravelNow(t.Item1, null); yield return new WaitForSecondsRealtime(0.8f); bool ok = UpNow == t.Item2; if (!ok) bad++; W("  PLACE " + t.Item1 + ": " + UpNames[UpNow] + (ok ? " ok" : " WRONG, wanted " + UpNames[t.Item2])); }
        OpenMenu(true); UseUp(3); OpenMenu(false); W("  PLACE changed the normal option on foot: on foot=" + UpNames[PlaceChoice(Foot)] + " races=" + UpNames[PlaceChoice(Races)] + ", wrong=" + bad + " stored=" + PlaceStore.Value); placeTest = false; PlaceOn.Value = on0; PlaceStore.Value = p0; places = null; UpscalerMode.Value = mode; UseUp(was);
    }
}
