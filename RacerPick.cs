using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Who else is in a practice race, and how good each of them is. Opened with the RACERS button under the tracks.
public partial class XFPerfFix
{
    class RacerSlot { public int x = -1, y, level; }   // x -1: whoever the track itself has in this place
    class CarFound { public GameObject prefab; public string car, pilot; }
    const int MostRacers = 29; static readonly RacerSlot[] slots = Enumerable.Range(0, MostRacers).Select(q => new RacerSlot()).ToArray(); static ConfigEntry<string> SlotStore; static readonly Dictionary<string, CarFound> racerCars = new Dictionary<string, CarFound>();
    static bool racerGrid; static int racerY, racerX, racerTop, racerPick = -1, gridFoot = -1; static readonly string[] racerExtra = { "RANDOM RACERS", "BACK TO TRACK DEFAULT" };
    // The names and numbers of the game's own single race menu. There a level counts for the whole race; here for one racer.
    static readonly string[] levelNames = { "TRACK DEFAULT", "NORMAL", "INTENSE", "EXTREME", "BEYOND" }; static readonly float[] levelValue = { 1f, 0.5f, 0.75f, 1f, 1.1f };
    static void SetupRacers(ConfigFile cfg)
    {
        SlotStore = cfg.Bind("Practice", "Racers", "", "Written by the mod: who races against you in practice, and how good they are."); LoadSlots();
    }
    static void LoadSlots()
    {
        foreach (var s in slots) { s.x = -1; s.y = s.level = 0; } var parts = SlotStore.Value.Split('|');
        for (int i = 0; i < parts.Length && i < slots.Length; i++) { var p = parts[i].Split(':'); int l; if (p.Length != 2 || !int.TryParse(p[1], out l) || l < 0 || l >= levelNames.Length) continue; slots[i].level = l; var c = p[0].Split('.'); int x, y; if (c.Length == 2 && int.TryParse(c[0], out x) && int.TryParse(c[1], out y) && x >= 0 && x < carNames.Length && y >= 0 && y < carNames[x].Length && !(x == 0 && y == 5)) { slots[i].x = x; slots[i].y = y; } }
    }
    static string SlotText { get { int last = Array.FindLastIndex(slots, q => q.x >= 0 || q.level > 0); return string.Join("|", slots.Take(last + 1).Select(q => (q.x < 0 ? "-" : q.x + "." + q.y) + ":" + q.level)); } }
    static void SaveSlots() { SlotStore.Value = SlotText; }
    static void SetRacerCount(int n) { PracticeRacers.Value = Mathf.Clamp(n, 0, MostRacers); }
    static int LevelOfAll { get { int n = PracticeRacers.Value; if (n == 0) return slots[0].level; int l = slots[0].level; return slots.Take(n).All(q => q.level == l) ? l : -1; } }
    static void AllLevels(int l) { foreach (var s in slots) s.level = l; SaveSlots(); }
    static void RandomRacers()
    {
        var all = OpenCars.SelectMany(x => Enumerable.Range(0, carNames[x].Length).Where(y => !(x == 0 && y == 5)).Select(y => new[] { x, y })).OrderBy(q => dice.Next()).ToList(); if (PracticeRacers.Value == 0) SetRacerCount(5); for (int i = 0; i < slots.Length; i++) { var c = all[i % all.Count]; slots[i].x = c[0]; slots[i].y = c[1]; } SaveSlots();
    }
    static void RemoveSlot(int i) { for (int k = i; k < slots.Length - 1; k++) { slots[k].x = slots[k + 1].x; slots[k].y = slots[k + 1].y; slots[k].level = slots[k + 1].level; } var last = slots[slots.Length - 1]; last.x = -1; last.y = last.level = 0; SetRacerCount(PracticeRacers.Value - 1); SaveSlots(); }
    static void OpenRacers() { racerGrid = true; racerY = racerX = racerTop = 0; }
    static void PickRacer(int i) { racerPick = i; var s = slots[i]; carX = Mathf.Max(0, OpenCars.IndexOf(s.x)); carY = s.x < 0 ? 0 : s.y; carGrid = true; }
    static bool NotForRacers(int x, int y) { return racerPick >= 0 && x == 0 && y == 5; }   // the story car belongs to the player
    static void ChooseRacer() { int x = OpenCars[carX]; if (NotForRacers(x, carY)) return; slots[racerPick].x = x; slots[racerPick].y = carY; SaveSlots(); racerPick = -1; carGrid = false; }
    static void RacerPress(int y, int side)
    {
        int n = PracticeRacers.Value; if (y == 0) { SetRacerCount(n >= MostRacers ? 0 : n + 1); return; } if (y == 1) { AllLevels((Mathf.Max(0, LevelOfAll) + 1) % levelNames.Length); return; } int i = y - 2;
        if (i < n) { if (side == 0) PickRacer(i); else { slots[i].level = (slots[i].level + 1) % levelNames.Length; SaveSlots(); } } else if (i == n) RandomRacers(); else { foreach (var s in slots) { s.x = -1; s.y = s.level = 0; } SaveSlots(); }
    }
    static void UpdateRacers(float x, float y, bool ok, bool back, bool clear, bool remove)
    {
        if (back) { racerGrid = false; return; } int n = 2 + PracticeRacers.Value + racerExtra.Length, dy = HoldStep(navY, y) + (Input.mouseScrollDelta.y > 0 ? -1 : Input.mouseScrollDelta.y < 0 ? 1 : 0), dx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x); racerY = (Mathf.Min(racerY, n - 1) + dy + n) % n; int i = racerY - 2;
        if (dx != 0) { if (racerY == 0) SetRacerCount(PracticeRacers.Value + dx); else if (racerY == 1) AllLevels((Mathf.Max(0, LevelOfAll) + dx + levelNames.Length) % levelNames.Length); else racerX = 1 - racerX; }
        if (ok) RacerPress(racerY, racerX); else if (i >= 0 && i < PracticeRacers.Value) { if (clear) { slots[i].x = -1; SaveSlots(); } else if (remove) RemoveSlot(i); }
    }

    // ------------------------------------------------------------ putting them in the race
    static List<string> CarsNeeded { get { int x, y; PickedCar(out x, out y); return new[] { x + "," + y }.Concat(Enumerable.Range(0, Mathf.Min(DriversHere, slots.Length)).Select(BotCar).Where(q => q != null)).Distinct().ToList(); } }
    static List<string> RacersNeeded { get { return Enumerable.Range(0, Mathf.Min(DriversHere, slots.Length)).Select(BotCar).Where(q => q != null).Distinct().ToList(); } }
    static bool HaveRacers { get { return RacersNeeded.All(q => racerCars.ContainsKey(q) && racerCars[q].prefab != null); } }
    static void KeepRacers(CarSelectMenu m)
    {
        racerCars.Clear(); foreach (var k in RacersNeeded) { var p = k.Split(','); int x = int.Parse(p[0]), y = int.Parse(p[1]); if (x >= m.CarsList.Count || y >= m.CarsList[x].Cars.Count) continue; var c = m.CarsList[x].Cars[y]; if (c.BasePrefabs != null) racerCars[k] = new CarFound { prefab = c.BasePrefabs, car = c.CarInfo == null ? CarPart(x, y, 0) : c.CarInfo.CarName.Trim(), pilot = c.CarInfo == null ? CarPart(x, y, 1) : c.CarInfo.PilotName }; }
    }
    static void DressRacers(List<RaceDataContainer.Racer> others)
    {
        for (int i = 0; i < others.Count && i < slots.Length; i++)
        {
            var r = others[i]; var s = slots[i]; CarFound c; string want = BotCar(i); if (want != null && racerCars.TryGetValue(want, out c) && c.prefab != null) { r.CarPrefab = c.prefab; r.CarName = c.car; r.PilotName = c.pilot; }
            // As the game does it for a whole race, as far as it concerns the others: closer to the best line, and stronger boosts.
            if (s.level > 0) { float d = levelValue[s.level]; r.SkillMultiplier = r.LearningMultiplier = d; r.BoostMultiplier *= d; r.Skilled = d >= 1f; }
        }
    }

    // ------------------------------------------------------------ the screen
    void DrawRacers(float u, Color accent, Color dim)
    {
        int count = PracticeRacers.Value, n = 2 + count + racerExtra.Length, fit = Mathf.Clamp((int)((Screen.height / u - 210) / 41), 6, n); racerY = Mathf.Min(racerY, n - 1); racerTop = Mathf.Clamp(racerTop, Mathf.Max(0, racerY - fit + 1), Mathf.Min(racerY, n - fit));
        float w = Mathf.Min(Screen.width - 48 * u, 1080 * u), left = (Screen.width - w) / 2f, line = 41 * u, h = 170 * u + fit * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f), x0 = left + 16 * u, full = w - 32 * u, who = full * 0.56f, how = full * 0.2f;
        Fill(new Rect(left, top, w, h), Back(0.95f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 34 * u), "RACERS", Color.white, TextAnchor.MiddleLeft, 22 * u, true); if (fit < n) Draw(new Rect(left, top + 12 * u, w - 24 * u, 34 * u), (racerTop + 1) + " to " + (racerTop + fit) + " of " + n, dim, TextAnchor.MiddleRight, 15 * u);
        for (int k = 0; k < fit; k++)
        {
            int y = racerTop + k, i = y - 2; bool me = y == racerY; float ry = top + 60 * u + k * line, rh = line - 5 * u; var row = new Rect(x0, ry, full, rh);
            if (i < 0)
            {
                Fill(row, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.1f)); Hot(row, () => racerY = y, () => RacerPress(y, 0)); Draw(new Rect(x0 + 12 * u, ry, full, rh), y == 0 ? "HOW MANY" : "DIFFICULTY FOR EVERYONE", me ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true); int all = LevelOfAll; Draw(new Rect(x0 + who, ry, full - who - 50 * u, rh), y == 0 ? count == 0 ? "ALONE" : count.ToString() : all < 0 ? "MIXED" : levelNames[all], Color.white, TextAnchor.MiddleCenter, 17 * u, true);
                foreach (int side in new[] { -1, 1 }) { int d = side; var a = new Rect(side < 0 ? x0 + who : x0 + full - 90 * u, ry, 40 * u, rh); Draw(a, side < 0 ? "<" : ">", me ? Color.white : dim, TextAnchor.MiddleCenter, 18 * u, true); Hot(a, () => racerY = y, () => { if (y == 0) SetRacerCount(PracticeRacers.Value + d); else AllLevels((Mathf.Max(0, LevelOfAll) + d + levelNames.Length) % levelNames.Length); }); } continue;
            }
            if (i >= count) { Fill(row, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.1f)); Draw(new Rect(x0 + 12 * u, ry, full, rh), racerExtra[i - count], me ? Color.white : accent, TextAnchor.MiddleLeft, 16 * u, true); Hot(row, () => racerY = y, () => RacerPress(y, 0)); continue; }
            var s = slots[i]; bool locked = s.x >= 0 && !CarOpen(s.x), own = s.x < 0 || locked; var a1 = new Rect(x0, ry, who, rh); var a2 = new Rect(x0 + who + 6 * u, ry, how, rh); bool in1 = me && racerX == 0, in2 = me && racerX == 1; Fill(a1, in1 ? Chosen(0.34f) : new Color(1, 1, 1, me ? 0.12f : 0.05f)); Fill(a2, in2 ? Chosen(0.34f) : new Color(1, 1, 1, me ? 0.12f : 0.05f));
            Draw(new Rect(x0 + 10 * u, ry, 34 * u, rh), (i + 1).ToString(), dim, TextAnchor.MiddleLeft, 14 * u); if (!own) DrawShot(new Rect(x0 + 44 * u, ry + 1 * u, 76 * u, rh - 2 * u), s.x, s.y); Draw(new Rect(x0 + (own ? 50 : 128) * u, ry, who - 134 * u, rh), own ? "Track default" : CarPart(s.x, s.y, 1) + ", " + CarPart(s.x, s.y, 0), own ? dim : Color.white, TextAnchor.MiddleLeft, 16 * u, in1); Draw(a2, levelNames[s.level], in2 ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleCenter, 15 * u, in2);
            Hot(a1, () => { racerY = y; racerX = 0; }, () => RacerPress(y, 0)); Hot(a2, () => { racerY = y; racerX = 1; }, () => RacerPress(y, 1)); var rem = new Rect(a2.xMax + 8 * u, ry, x0 + full - a2.xMax - 8 * u, rh); if (me) { Fill(rem, new Color(1, 1, 1, 0.2f)); Draw(rem, "REMOVE", Color.white, TextAnchor.MiddleCenter, 13 * u, true); Hot(rem, null, () => RemoveSlot(i)); } else { Fill(rem, new Color(1, 1, 1, 0.05f)); Hot(rem, () => racerY = y, null); }
        }
        float fy = top + h - 98 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f)); Draw(new Rect(left + 24 * u, fy + 6 * u, w - 48 * u, 44 * u), racerY == 1 || racerY > 1 && racerY - 2 < count && racerX == 1 ? "Higher levels take the fastest way through corners and boost harder." : "Changes apply when you next start or restart a practice track. Lap records only count when you are alone.", Color.white, TextAnchor.MiddleLeft, 15 * u);
        Keys(new Rect(left + 24 * u, fy + 58 * u, w - 48 * u, 24 * u), "A / Enter: change    X / C: track default    Y / R: remove    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    IEnumerator RacerTest()
    {
        string keep = SlotStore.Value, car0 = PracticeCar.Value; int count = PracticeRacers.Value; PracticeCar.Value = "0,0"; Action<string> shot = q => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "racers_" + q + ".png")); SlotStore.Value = ""; LoadSlots(); SetRacerCount(6);
        page = 3; selected = rows.FindIndex(q => q.label == "Pick a track"); OpenMenu(true); OpenGrid(); gridY = 0; MoveGrid(0, -1); string foot = "up from the top track: button " + gridFoot; MoveGrid(1, 0); foot += ", right: " + gridFoot; gridFoot = 1; yield return new WaitForSecondsRealtime(0.3f); shot("button"); yield return new WaitForSecondsRealtime(0.4f); PressFoot(); W("  RACERS " + foot + ", pressing RACERS opens the menu=" + racerGrid); MoveGrid(0, 0);
        RacerPress(2, 0); carX = OpenCars.IndexOf(3); carY = 0; bool picking = carGrid; yield return new WaitForSecondsRealtime(0.3f); shot("pick"); yield return new WaitForSecondsRealtime(0.4f); ChooseCar(); RacerPress(3, 0); carX = 0; carY = 5; ChooseCar(); bool blocked = carGrid; carX = OpenCars.IndexOf(8); if (carX < 0) carX = 1; carY = 1; ChooseCar(); slots[0].level = 1; slots[1].level = 4; slots[2].level = 1; slots[3].level = 4; slots[4].level = 3; SaveSlots(); string text = SlotStore.Value; LoadSlots(); W("  RACERS picking opened=" + picking + ", story car refused=" + blocked + ", saved " + text + " and read back the same=" + (SlotText == text)); racerY = 3; racerX = 1; yield return new WaitForSecondsRealtime(0.3f); shot("menu"); yield return new WaitForSecondsRealtime(0.4f); OpenMenu(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && (RaceManager.CurrentRaceManager == null || RaceManager.CurrentRaceManager.CurrentCars.Count < 7)) yield return null; yield return new WaitForSecondsRealtime(3f); var m = RaceManager.CurrentRaceManager; var ai = m.CurrentCars.Where(q => q.CarInput != null && q.CarInput.IsAi).ToList(); var from = ai.Select(q => q.Instance.transform.position).ToList(); var way = new float[ai.Count]; float s0 = Time.time; while (Time.time - s0 < 25f) { yield return new WaitForSeconds(0.25f); for (int i = 0; i < ai.Count; i++) if (ai[i].Instance != null) { var p = ai[i].Instance.transform.position; way[i] += (p - from[i]).magnitude; from[i] = p; } }
        for (int i = 0; i < ai.Count; i++) W("  RACERS " + (i + 1) + " " + ai[i].PilotName + " / " + ai[i].CarName + " wanted " + levelNames[slots[i].level] + ": skill=" + ai[i].CarInput.PilotSkill.ToString("F2") + " boost=" + ai[i].CarInteraction.BoosterMultiplier.ToString("F2") + " best line=" + ai[i].CarInput.Skilled + " drove " + way[i].ToString("F0") + " m in 25 s, checkpoint " + ai[i].CarInteraction.Race_CurrentCheckpoint);
        shot("race"); yield return new WaitForSecondsRealtime(0.4f); RandomRacers(); RemoveSlot(0); W("  RACERS random then one removed: " + PracticeRacers.Value + ", all chosen=" + slots.Take(5).All(q => q.x >= 0)); SlotStore.Value = keep; LoadSlots(); PracticeRacers.Value = count; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null);
    }
}
