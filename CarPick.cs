using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The car for practice: the base car's versions, the player's own story car, and every car unlocked so far. Same list and same locks as the game's car menu.
public partial class XFPerfFix
{
    static BepInEx.Configuration.ConfigEntry<string> PracticeCar; static bool carGrid; static int carX, carY; static GameObject carPrefab; static string carPrefabKey, carNameNow, carPilotNow;
    static readonly string[] carLocks = { null, "A_CR_Mk2", "A_CR_BlueA", "A_CR_Corss", "A_CR_Puni", "A_CR_Haul", "A_CR_Forg", "A_CR_Ferro", "A_CR_eWave", "A_CR_Centau", "A_CR_NPC_Edge", "A_CR_NPC_Fata", "A_CR_NPC_Gar", "A_CR_NPC_Avro", "A_CR_NPC_Niz" };
    static readonly string[][] carNames =
    {
        new[] { "White Kestrel|Shell", "White Kestrel ASP|Shell", "White Kestrel ATK|Shell", "White Kestrel AIR|Shell", "White Kestrel ALR|Shell", "White Kestrel|Shell" },
        new[] { "Red Kestrel|Cingul", "Dusty Kestrel|Cingul", "Blue Kestrel|Cingul", "Sky Kestrel|Cingul", "Dark Kestrel|Dingul" },
        new[] { "Blue Auron|Dr. Shoe", "White Auron|Dr. Shoe", "Red Auron|Dr. Shoe", "Yellow Auron|Dr. Shoe", "Black Auron|Dr. Shoe" },
        new[] { "Crosswinds|Wolfman", "Darkwinds|Wolfman", "Whitewinds|Wolfman", "Blackwinds|Wolfman", "Dustwinds|Wolfman" },
        new[] { "Pink Punisher|Digi-Girl", "Red Punisher|Digi-Girl", "Blue Punisher|Digi-Girl", "Green Punisher|Digi-Girl", "Classic Punisher|Digi-Girl" },
        new[] { "Long Haul|Uncle Clark", "Red Haul|Uncle Clark", "Dark Haul|Uncle Clark", "Sky Haul|Uncle Clark", "A.T Haul|Uncle Clark" },
        new[] { "Forgery LB|Green Vespa", "Red Forgery LB|Green Vespa", "Golden Forgery LB|Green Vespa", "Blue Forgery LB|Green Vespa", "Forgery LB RGB|Green Vespa", "Forgery|Green Vespa", "Red Forgery|Green Vespa", "Golden Forgery|Green Vespa", "Blue Forgery|Green Vespa", "Forgery RGB|Green Vespa" },
        new[] { "Ferronaut|Chrome", "Darkonaut|Chrome", "Aquonaut|Chrome", "Solonaut|Chrome" },
        new[] { "E-Wave|Hana", "DE-Wave|Hana", "BE-Wave|Hana", "BRE-Wave|Hana" },
        new[] { "Never Centauri|The Survivor", "Nevada Centauri|The Survivor", "Arizona Centauri|The Survivor", "National Centauri|The Survivor", "Army Centauri|The Survivor" },
        new[] { "Edge Taurus V|Dual Jettson", "Edge Taurus V|D.Douglas", "Edge Taurus V|Cornmann", "Edge Taurus V|Duffalo" },
        new[] { "Tristar Fata GT|OG Lynda", "Tristar Fata GT|Braga", "Tristar Fata GT|Fantas", "Tristar Fata GT|Dark Lewis" },
        new[] { "Garcion GT500|Green Groove", "Garcion GT500|Dallas", "Garcion GT500|Mercuman", "Garcion GT500|N.peecee" },
        new[] { "Avronaut Monton|Funny Emmy", "Avronaut Monton|Duster Levi", "Avronaut Monton|Dayman Jayden", "Avronaut Monton|Kilomiles" },
        new[] { "Nizza R45|Capitan Eyepea", "Nizza R45|John Ohio", "Nizza R45|Shootalo", "Nizza R45|Blood X" },
    };
    static string CarPart(int x, int y, int part) { return carNames[x][y].Split('|')[part]; }
    static bool OneCar(int x) { return x > 0 && carNames[x].All(q => q.Split('|')[0] == carNames[x][0].Split('|')[0]); }   // same car, different drivers
    static string CarLabel(int x, int y) { return x == 0 && y == 5 ? "Your story car" : OneCar(x) ? CarPart(x, y, 1) : x == 0 && y > 0 ? CarPart(x, y, 0).Replace("White ", "") : CarPart(x, y, 0); }
    static string CarFull(int x, int y) { return x == 0 && y == 5 ? "Your story car, with its own paint and parts" : CarPart(x, y, 0) + ", " + CarPart(x, y, 1); }
    static bool CarOpen(int x) { if (carLocks[x] == null || Unlocked) return true; var d = SaveData.Data; if (d == null || d.Arcade == null) return false; var i = d.Arcade.FirstOrDefault(q => q.name == carLocks[x]); return i != null && i.unlocked; }
    static bool testFew; static List<int> OpenCars { get { return testFew ? new List<int> { 0 } : Enumerable.Range(0, carNames.Length).Where(CarOpen).ToList(); } }
    static List<int> CarsInReach() { var open = OpenCars; carX = Mathf.Clamp(carX, 0, open.Count - 1); carY = Mathf.Clamp(carY, 0, carNames[open[carX]].Length - 1); return open; }   // a new player has one column only
    static void PickedCar(out int x, out int y)
    {
        x = y = 0; var p = PracticeCar.Value.Split(','); int a, b; if (p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && a >= 0 && a < carNames.Length && b >= 0 && b < carNames[a].Length && CarOpen(a)) { x = a; y = b; }
    }
    static string PickedKey { get { int x, y; PickedCar(out x, out y); return x + "," + y; } }   // what the game will really give: a car that is still locked is replaced
    static string PickedCarText { get { int x, y; PickedCar(out x, out y); return CarLabel(x, y); } }
    static bool carAlone;   // opened by itself, from the online page: then there is no track page behind it to go back to
    static void OpenCarAlone() { gridOpen = true; swapMode = false; OpenCarGrid(); carAlone = true; }
    static void CloseCarGrid() { carGrid = false; if (carAlone) gridOpen = false; carAlone = false; }
    static void OpenCarGrid() { carAlone = false; int x; PickedCar(out x, out carY); carX = OpenCars.IndexOf(x); carGrid = true; }
    const int CarCols = 8;
    static void MoveCar(int dx, int dy)
    {
        var open = CarsInReach(); if (dx != 0) { carX = (carX + dx + open.Count) % open.Count; carY = Mathf.Min(carY, carNames[open[carX]].Length - 1); }
        if (dy == 0) return; int y = carY + dy, n = carNames[open[carX]].Length;
        if (y >= n) { if (carX + CarCols < open.Count) { carX += CarCols; y = 0; } else { if (carX >= CarCols) carX %= CarCols; y = 0; } }   // off the bottom of the first band is the band below it
        else if (y < 0) { if (carX >= CarCols) carX -= CarCols; else if (carX + CarCols < open.Count) carX += CarCols; y = carNames[open[carX]].Length - 1; }
        carY = y;
    }
    static void ChooseCar() { if (racerPick >= 0) { ChooseRacer(); return; } PracticeCar.Value = CarsInReach()[carX] + "," + carY; CloseCarGrid(); if (swapMode) { I.OpenMenu(false); I.StartCoroutine(I.SwapCar()); } }

    void DrawCarGrid(float u, Color accent, Color dim)
    {
        var open = CarsInReach(); float w = Mathf.Min(Screen.width - 48 * u, 1840 * u), line = 43 * u, col = (w - 32 * u) / CarCols; w = Mathf.Min(w, Mathf.Max(1040 * u, 32 * u + col * Mathf.Min(CarCols, open.Count))); float left = (Screen.width - w) / 2f; int bands = (open.Count + CarCols - 1) / CarCols;
        var tall = Enumerable.Range(0, bands).Select(b => open.Skip(b * CarCols).Take(CarCols).Max(x => carNames[x].Length)).ToList(); float h = 290 * u + bands * 42 * u + tall.Sum() * line, top = Mathf.Max(24 * u, (Screen.height - h) / 2f), y0 = top + 60 * u;
        Fill(new Rect(left, top, w, h), Back(0.94f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 14 * u, w, 34 * u), racerPick >= 0 ? "PICK RACER " + (racerPick + 1) : "PICK YOUR CAR", Color.white, TextAnchor.MiddleLeft, 22 * u, true);
        for (int b = 0; b < bands; b++)
        {
            for (int k = 0; k < CarCols && b * CarCols + k < open.Count; k++)
            {
                int i = b * CarCols + k, x = open[i]; float cx = left + 16 * u + k * col; Draw(new Rect(cx + 8 * u, y0, col - 10 * u, 28 * u), (OneCar(x) ? CarPart(x, 0, 0) : x == 0 ? "White Kestrel" : CarPart(x, 0, 1)).ToUpper(), i == carX ? Color.white : accent, TextAnchor.MiddleLeft, 14 * u, true);
                for (int y = 0; y < carNames[x].Length; y++)
                {
                    bool me = i == carX && y == carY; var r = new Rect(cx, y0 + 32 * u + y * line, col - 8 * u, line - 5 * u); if (me) tellBy = r; Fill(r, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.06f));
                    DrawShot(new Rect(r.xMax - 84 * u, r.y + 1 * u, 80 * u, r.height - 2 * u), x, y);
                    string tag = racerPick >= 0 ? null : KeyTag(CarQuick(x, y, false)); if (tag != null) { var cq = CarQuick(x, y, false); float iw = KeyIcons(cq, 0, 0, 17 * u, false, false); var at = new Rect(r.xMax - iw - 8 * u, r.yMax - 21 * u, iw + 6 * u, 20 * u); Cap(at, new Color(0.05f, 0.06f, 0.09f, 0.85f)); KeyIcons(cq, at.x + 3 * u, at.center.y, 17 * u, true, false); }
                    Draw(new Rect(r.x + 8 * u, r.y, r.width - 90 * u, r.height), CarLabel(x, y), me ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 15 * u, me); int hx = i, hy = y; Hot(r, () => { carX = hx; carY = hy; }, ChooseCar);
                }
            }
            y0 += 42 * u + tall[b] * line;
        }
        float fy = top + h - 226 * u; int hidden = carNames.Length - open.Count; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f));
        DrawShot(new Rect(left + w - 436 * u, fy + 8 * u, 412 * u, 206 * u), open[carX], carY);
        Draw(new Rect(left + 24 * u, fy + 14 * u, w - 490 * u, 30 * u), (NotForRacers(open[carX], carY) ? "Only you can drive your story car" : CarFull(open[carX], carY)) + "." + (hidden > 0 && !HideSpoilers.Value ? "   " + hidden + (hidden == 1 ? " car is" : " cars are") + " still locked." : ""), Color.white, TextAnchor.MiddleLeft, 17 * u);
        if (racerPick < 0) Draw(new Rect(left + 24 * u, fy + 50 * u, w - 490 * u, 52 * u), bindSaid != null && Time.unscaledTime - bindSaidAt < 5f ? bindSaid : PadNames("For a shortcut to a car, select it and press a free key, or hold VIEW and press a button. Works in practice."), bindSaid != null && Time.unscaledTime - bindSaidAt < 5f ? accent : dim, TextAnchor.UpperLeft, 15 * u);
        Keys(new Rect(left + 24 * u, fy + 180 * u, w - 490 * u, 24 * u), "A / Enter: choose    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }

    // The cars themselves are only loaded with the game's car menu, so pass through it once per chosen car.
    IEnumerator FetchCar()
    {
        int x, y; PickedCar(out x, out y); string key = x + "," + y; if (carPrefabKey == key && carPrefab != null && HaveRacers) yield break; carPrefab = null; carPrefabKey = null;
        SceneManager.LoadScene("MENU - CAR SELECT"); yield return null; yield return null; var m = FindAnyObjectByType<CarSelectMenu>();
        if (m == null || x >= m.CarsList.Count || y >= m.CarsList[x].Cars.Count) { Logger.LogError("Practice car " + key + " is not in the game's list"); yield break; }
        KeepRacers(m);
        var c = m.CarsList[x].Cars[y]; string found = c.CarInfo == null ? "" : c.CarInfo.CarName.Trim(); if (found != CarPart(x, y, 0)) W("practice car " + key + " is called " + found + " in this version of the game");
        carPrefab = c.BasePrefabs; carPrefabKey = key; carNameNow = found; carPilotNow = c.CarInfo == null ? "" : c.CarInfo.PilotName; W("practice car: " + found + " (" + (carPrefab == null ? "none" : carPrefab.name) + ")");
    }
    static void UseCar(List<RaceDataContainer.Racer> all) { var me = all.FirstOrDefault(q => !q.Is_AI); if (me != null && carPrefab != null) { me.CarPrefab = carPrefab; me.CarName = carNameNow; me.PilotName = carPilotNow; } }

    IEnumerator CarTest()
    {
        string keep = PracticeCar.Value; int racers = PracticeRacers.Value; PracticeRacers.Value = 0; var open = OpenCars; W("  CARPICK unlocked=" + string.Join(", ", open.Select(x => CarPart(x, 0, 0))) + " | locked=" + string.Join(", ", Enumerable.Range(0, carNames.Length).Where(x => !CarOpen(x)).Select(x => CarPart(x, 0, 0))));
        page = 3; selected = rows.FindIndex(q => q.label == "Pick a track"); OpenMenu(true); OpenGrid(); OpenCarGrid(); yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "cargrid.png")); yield return new WaitForSecondsRealtime(0.4f);
        carX = carY = 0; var seen = new HashSet<string>(); for (int k = 0; k < open.Count; k++) { for (int j = 0; j < 30; j++) { seen.Add(carX + "," + carY); MoveCar(0, 1); } MoveCar(1, 0); } W("  CARPICK reachable=" + seen.Count + " of " + open.Sum(x => carNames[x].Length)); OpenMenu(false);
        foreach (var t in new[] { "0,0", "0,5", "0,2", open.Last() + ",1", "14,0" })
        {
            PracticeCar.Value = t; yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(3.2f); var m = RaceManager.CurrentRaceManager; var c = m.CurrentCars.First(q => q.CarInput != null && !q.CarInput.IsAi); var a = c.Instance.GetComponentInChildren<CarStatsApplier>();
            W("  CARPICK " + t + " (" + PickedCarText + "): driving " + c.Instance.name + ", name=" + c.CarName + ", paint=" + (a == null || a.LiveryMesh.Count == 0 ? "-" : a.LiveryMesh[0].sharedMaterial.name) + ", parts on=" + (a == null ? 0 : a.Parts.Count(q => q.gameObject.activeSelf))); ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "car_" + t.Replace(",", "_") + ".png")); yield return new WaitForSecondsRealtime(0.4f);
        }
        PracticeCar.Value = keep; PracticeRacers.Value = racers;
    }
}
