using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// The in-game mod menu: F1 on a keyboard, or both sticks pressed in on a controller.
public partial class XFPerfFix
{
    internal static ConfigEntry<KeyCode> MenuKey;
    internal static ConfigEntry<bool> MenuPad, ShowFps;

    class Row { public int page = 1, count; public bool wholeNote, inFolder; public string folder, section, label, help, lowestName, tag, origin, notice, noticeText; public Action<int> type; public Action<string> name; public Func<string[]> list; public Func<int> now; public Action<int> pick; public Func<int, bool> can; public Func<bool> hide; public int min, max; public Rect valueAt; public Func<string> defaultName; public Func<string> value, note; public Func<int> at; public Action<int> change; public Action press, reset; public Func<Action> lowest; }
    static readonly string[] pages = { "GRAPHICS", "CHEATS", "MOD", "GO TO", "SOUND", "ONLINE", "PRACTICE", "SAVES" }; static int page;
    static List<Row> rows;
    static bool menuOpen, ownRead, testForward, testThrottle;
    static int selected; static float savedTime = 1f, fpsShown;
    static readonly MenuExtensions navY = new MenuExtensions(), navX = new MenuExtensions();

    // ------------------------------------------------------------ character sliders (percent of normal; never saved, so every start is normal)
    static readonly string[] tuneNames = { "Run speed", "Acceleration", "Air control", "Jump strength", "Gravity", "Dash speed" }, tuneHelps = { "How fast you run.", "How quickly you reach full speed.", "How easily you change direction in mid-air.", "How high you jump.", "Lower means higher and longer jumps.", "How fast your dash is." };
    static readonly int[] tune = { 100, 100, 100, 100, 100, 100 };
    static int tuneVersion;
    class Normal { public float top, max, acc, air, j1, j2, grav, dash; public int version; }
    static readonly ConditionalWeakTable<CharacterBasicActions, Normal> normals = new ConditionalWeakTable<CharacterBasicActions, Normal>();
    static bool infiniteEnergy; static CharacterBasicActions energyOwner; static CharacterInteractions energyStats;
    static void KeepEnergyFull(CharacterBasicActions a)
    {
        if (energyOwner != a || energyStats == null) { energyOwner = a; energyStats = a.GetComponentInParent<CharacterInteractions>() ?? a.transform.root.GetComponentInChildren<CharacterInteractions>(); }
        if (energyStats != null && energyStats.EnMax > 0) energyStats.En = energyStats.EnMax;
    }
    // Special moves check and spend energy in one place, so filling it right before and right after means the game never sees less than full.
    static void EnergyAroundMoves() { if (infiniteEnergy && energyStats != null && energyStats.EnMax > 0) energyStats.En = energyStats.EnMax; }
    static void EnergyBeforeBar(CharacterInteractions __instance) { if (infiniteEnergy && __instance == energyStats && __instance.EnMax > 0) __instance.En = __instance.EnMax; }
    static void Tune(CharacterBasicActions a)
    {
        if (a.Inp == null || a.Char == null || !a.Inp.Player) return;
        if (infiniteEnergy) KeepEnergyFull(a);
        Normal n;
        if (!normals.TryGetValue(a, out n))
        {
            if (tuneVersion == 0) return;   // never touched: leave the game's own values alone
            n = new Normal { top = a.TopSpeed, max = a.MaxSpeed, acc = a.MoveAccell, air = a.AirMoveAccell, j1 = a.JumpInitialForce, j2 = a.JumpForce, grav = a.Char.GravityMultiplier, dash = a.DashSpeed, version = -1 };
            normals.Add(a, n);
        }
        if (n.version == tuneVersion) return;
        n.version = tuneVersion;
        a.TopSpeed = n.top * tune[0] / 100f; a.MaxSpeed = n.max * tune[0] / 100f;
        a.MoveAccell = n.acc * tune[1] / 100f; a.AirMoveAccell = n.air * tune[2] / 100f;
        a.JumpInitialForce = n.j1 * tune[3] / 100f; a.JumpForce = n.j2 * tune[3] / 100f;
        a.Char.GravityMultiplier = n.grav * tune[4] / 100f; a.DashSpeed = n.dash * tune[5] / 100f;
    }

    void SetupMenu(Harmony h)
    {
        Patch(h, typeof(SpecialMoves), "FixedUpdate", nameof(EnergyAroundMoves), nameof(EnergyAroundMoves));
        Patch(h, typeof(CharacterInteractions), "Update", nameof(EnergyBeforeBar), null);
        MenuKey = Config.Bind("Mod menu", "MenuKey", KeyCode.F1, "Opens the mod menu.");
        MenuPad = Config.Bind("Mod menu", "OpenWithBothSticks", true, "Pressing both sticks in opens the mod menu.");
        ShowFps = Config.Bind("Mod menu", "ShowFps", false, "Shows the frame rate in the corner.");
        // While the menu is open the game must not see any input
        foreach (var name in new[] { "GetButton", "GetButtonDown", "GetButtonUp" }) PatchInput(h, name, name == "GetButton" ? nameof(BlockHeld) : name == "GetButtonDown" ? nameof(BlockDown) : nameof(BlockButton));
        foreach (var name in new[] { "GetAxis", "GetAxisRaw" }) PatchInput(h, name, nameof(BlockAxis));

        rows = new List<Row>();
        SetupGraphicsPage(Config); MarkOrigins();
        for (int i = 0; i < tune.Length; i++)
        {
            int k = i;
            rows.Add(new Row { section = "ON FOOT", label = tuneNames[k], help = tuneHelps[k] + " 100% is the normal game.", value = () => tune[k] + "%", change = d => { tune[k] = Mathf.Clamp(tune[k] + d * 10, 10, 500); tuneVersion++; }, reset = () => { tune[k] = 100; tuneVersion++; } });
        }
        rows.Add(new Row { section = "ON FOOT", label = "Infinite jump", help = "Jump again in mid-air as often as you like.", value = () => infiniteJump ? "ON" : "OFF", change = d => infiniteJump = d > 0, press = () => infiniteJump = !infiniteJump, reset = () => infiniteJump = false });
        rows.Add(new Row { section = "ON FOOT", label = "Infinite energy", help = "Keeps the EN bar full, so special moves never run out.", value = () => infiniteEnergy ? "ON" : "OFF", change = d => infiniteEnergy = d > 0, press = () => infiniteEnergy = !infiniteEnergy, reset = () => infiniteEnergy = false });
        rows.Add(new Row { section = "ON FOOT", label = "Reset on-foot settings", help = "Resets all on-foot options.", value = () => "", press = () => { for (int i = 0; i < tune.Length; i++) tune[i] = 100; tuneVersion++; infiniteJump = infiniteEnergy = false; } });

        rows.Add(new Row { page = 2, section = "COMPARE", label = "Fixes and changes", help = "OFF shows the game without fixes, changes, upscaling and picture options, so you can compare. Your save stays protected.", value = () => On ? "ON" : "OFF", change = d => { if (On != d > 0) Swap("menu"); }, press = () => Swap("menu"), reset = () => { if (!On) Swap("menu"); } });
        rows.Add(new Row { page = FixPage, section = "OPTIONAL", label = "Bounced light version", help = "Compares this mod's bounced light with the original. Needs Bounced light on OVERKILL.", value = () => GraphicsEditor.CurrentSettings.GI_Quality != 3 ? "NEEDS OVERKILL" : new[] { "REBUILT", "ORIGINAL", "OFF" }[lightMode], change = d => { if (GraphicsEditor.CurrentSettings.GI_Quality == 3) { lightMode = (lightMode + d + 3) % 3; ApplyState(); ResetWindow(); } }, reset = () => { lightMode = 0; ApplyState(); } });
        Toggle("GRAPHICS", "Faster bounced light", FastOverkill, "Makes Bounced light on OVERKILL about three times faster. Looks nearly the same.");
        Toggle("OPTIONAL", "Faster reflections", FastReflections, "Draws OVERKILL reflections at ULTRA size, which is faster. OFF keeps full detail.");
        Toggle("GRAPHICS", "Working corner shading", FixAO, "Makes HIGH work. In the original it does nothing. There it is called ambient occlusion NORMAL.");
        Toggle("GRAPHICS", "Working FPS limit", HonorFpsLimit, "Makes the FPS limit work. In the original, V-Sync is always on, so the limit has no effect.");

        Toggle("GRAPHICS", "Real shadow sharpness", RealShadowSizes, "Gives every shadow level its own detail. In the original, most look the same on high-resolution screens.");
        Toggle("GAME'S OWN MENUS", "Hold to scroll", FastMenus, "Hold the D-pad or left stick to scroll faster and faster.");
        Toggle("GAME'S OWN MENUS", "Real resolution list", RealResolutions, "Only lists sizes your monitor can show. Takes effect after the next loading screen.");
        Toggle("GAME'S OWN MENUS", "Allow shadows OFF", ShadowsOff, "Adds OFF to the shadow option in the game's own graphics menu.");

        Toggle("BUG FIXES", "Safe saves", SafeSaves, "Keeps a spare copy of your save. Without it, a crash while saving can lose all progress.");
        Toggle("BUG FIXES", "Keep time trial records", KeepRecords, "Saves a new record right away. Without this it is lost if you choose Restart.");
        Toggle("BUG FIXES", "Smooth jackets and hair", SmoothCloth, "Stops them from shaking at high frame rates.");
        rows.Add(new Row { page = 2, section = "SCREEN", label = "All aspect ratios", help = "Adds more shapes to Aspect ratio, such as 16:10, 4:3 and ultrawide. They leave black bars.", value = () => AllShapes.Value ? "ON" : "OFF", change = d => { if (AllShapes.Value != d > 0) { AllShapes.Value = d > 0; ShapesChanged(); } }, press = () => { AllShapes.Value = !AllShapes.Value; ShapesChanged(); }, reset = () => { if (AllShapes.Value) { AllShapes.Value = false; ShapesChanged(); } } });
        Toggle("STARTUP", "Skip the intro", SkipIntro, "Goes straight to the main menu when the game starts.");
Step("SetupQuickMenu", () => SetupQuickMenu(h)); Step("SetupRelease", SetupRelease); Step("SetupUnlocks", () => SetupUnlocks(h)); Step("SetupPractice", () => SetupPractice(Config, h)); Step("SetupGameFixes", () => SetupGameFixes(Config, h)); Toggle("BUG FIXES", "Lap times in time trials", LapBars, "Fills the two empty bars at the bottom right. Yellow is your last lap, red is your best."); Step("SetupPerf", () => SetupPerf(Config)); Step("SetupFixPage", () => SetupFixPage()); Step("SetupFrameGen", () => SetupFrameGen(Config)); Step("SetupDirectX", () => SetupDirectX(Config)); Step("SetupPlaces", () => SetupPlaces(Config)); Step("SetupPresets", () => SetupPresets(Config)); Step("SetupCarTune", () => SetupCarTune(h)); Step("SetupBounds", () => SetupBounds(h)); Step("SetupSwap", () => SetupSwap()); Step("SetupRaceMusic", () => SetupRaceMusic(Config, h)); Step("SetupLook", () => SetupLook(Config)); Step("SetupJukebox", () => SetupJukebox(Config, h)); Step("SetupCalendar", () => SetupCalendar()); Step("SetupOwnMusic", () => SetupOwnMusic()); Step("SetupSection", () => SetupSection(Config)); Step("SetupGhost", () => SetupGhost(Config)); Step("SetupLapTimes", () => SetupLapTimes(Config)); Step("SetupRoam", () => SetupRoam(h)); Step("SetupGameFaults", () => SetupGameFaults(h)); Step("SetupNet", () => SetupNet(Config, h)); Step("SetupCount", () => SetupCount(Config)); Step("SetupCups", () => SetupCups(Config)); Step("SetupNowPlaying", () => SetupNowPlaying(Config)); Step("SetupCosts", () => SetupCosts()); Step("SetupNotes", () => SetupNotes(Config)); Step("SetupInputs", () => SetupInputs(Config, h)); Step("SetupCampaigns", () => SetupCampaigns(Config)); Step("OrderMenu", () => OrderMenu()); Step("SetupShortcuts", () => SetupShortcuts(Config)); Step("SetupNotices", () => SetupNotices()); Step("SetupTyping", () => SetupTyping()); Step("SetupChoices", () => SetupChoices()); Step("FoldShortcuts", FoldShortcuts); Step("LoadShortcuts", () => LoadShortcuts(ShortStore.Value)); Step("GiveNewKeys", () => GiveNewKeys(Config)); if (ShowFps.Value) { PerfLevel.Value = Mathf.Max(1, PerfLevel.Value); ShowFps.Value = false; }
    }
    // One part that cannot start, for example after an update of the game, must not take all the others with it.
    static int stepsLost; static void Step(string name, Action what) { try { what(); } catch (Exception e) { stepsLost++; I.Logger.LogError("Set-up of " + name + ": " + e); if (I.log != null) I.W("  ERROR set-up of " + name + ": " + e.Message); sayLater = stepsLost + (stepsLost == 1 ? " part" : " parts") + " of the mod could not start, probably because the game was updated. The rest works."; } }
    void Toggle(string section, string label, ConfigEntry<bool> e, string help)
    {
        rows.Add(new Row { page = section == "GRAPHICS" || section == "BUG FIXES" || section == "GAME'S OWN MENUS" || section == "OPTIONAL" ? FixPage : 2, section = section, label = label, help = help, value = () => e.Value ? "ON" : "OFF", change = d => { e.Value = d > 0; ApplyState(); }, press = () => { e.Value = !e.Value; ApplyState(); }, reset = () => { e.Value = (bool)e.DefaultValue; ApplyState(); } });
    }
    void PatchInput(Harmony h, string method, string prefix)
    {
        try { h.Patch(AccessTools.Method(typeof(Rewired.Player), method, new[] { typeof(string) }), new HarmonyMethod(typeof(XFPerfFix), prefix)); }
        catch (Exception e) { Logger.LogError("Could not patch input " + method + ": " + e.Message); }
    }
    static bool BlockHeld(string __0, ref bool __result) { if (testBoost && !menuOpen && __0 == "X") { __result = true; return false; } if (testOverdrive && !menuOpen && __0 == "Y") { __result = true; return false; } return BlockButton(__0, ref __result); }
    // The press that closes the menu is meant for the menu: in the same moment the game took Esc for its own pause menu.
    static int shutFrame = -99; static bool BlockDown(string __0, ref bool __result) { if (!ownRead && !menuOpen && Time.frameCount - shutFrame < 3) { __result = false; return false; } return BlockButton(__0, ref __result); }
    static string testPress; static bool testBoost;
    static bool BlockButton(string __0, ref bool __result) { if (stickIn && !ownRead && ShortcutHolds(__0)) { __result = false; return false; } if (testPress != null && !menuOpen && __0 == testPress) { __result = Time.frameCount % 30 < 2; return false; } if (testThrottle && !menuOpen && __0 == "A") { __result = true; return false; } if (!menuOpen || ownRead) return true; __result = false; return false; }
    static bool BlockAxis(string __0, ref float __result)
    {
        if (testForward && !menuOpen && __0 == "LeftAnalogY") { __result = 1f; return false; }
        if (!menuOpen || ownRead) return true;
        __result = 0f; return false;
    }

    // Graphics page: 0 everything by topic, 1 sorted by what it costs. Starts by topic each time the menu opens.
    static int filter; static readonly string[] filterNames = { "by topic", "by cost" };
    static bool Shown(Row r) { return r.page == page && InView(r) && (r.hide == null || !r.hide()) && (page != 0 || filter == 0 || InCosts(r)); }
    static void NextFilter() { EndCompare(); SetFilter(1 - filter); if (!Shown(rows[selected]) || filter == 1) { selected = rows.FindIndex(q => Shown(q)); PageChanged(); } }
    IEnumerator FilterTest()
    {
        page = 0; selected = rows.FindIndex(q => q.label == "Shadow sharpness"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.6f);
        for (int k = 0; k < 4; k++)
        {
            W("  FILTER " + filterNames[filter] + ": " + rows.Count(q => Shown(q)) + " settings, on: " + rows[selected].label + " | " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label)));
            if (k < 1) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "filter" + k + ".png")); yield return new WaitForSecondsRealtime(0.4f); NextFilter(); yield return new WaitForSecondsRealtime(0.4f); }
        }
        NextFilter(); OpenMenu(false); OpenMenu(true); W("  FILTER after reopening: " + filterNames[filter]); OpenMenu(false);
    }

    // The separate fixes live on their own page, opened from the MOD page, so that page stays short.
    const int FixPage = 10;
    static void SetupFixPage()
    {
        int at = rows.FindIndex(q => q.label == "Fixes and changes"); Func<IEnumerable<Row>> all = () => rows.Where(q => q.page == FixPage && q.section != "OPTIONAL");
        var fixes = rows.Where(q => q.page == FixPage).ToList(); rows.RemoveAll(q => q.page == FixPage); foreach (var sec in new[] { "GRAPHICS", "BUG FIXES", "GAME'S OWN MENUS", "OPTIONAL" }) rows.AddRange(fixes.Where(q => q.section == sec));
        rows.Insert(at + 1, new Row { page = 2, section = rows[at].section, label = "See every change", help = "Lists what this mod fixes or changes in the game itself. You can turn each one off.", value = () => { int n = all().Count(), k = all().Count(q => q.value() == "ON"); return k == n ? "ALL " + n + " ON" : k + " OF " + n + " ON"; }, press = () => { page = FixPage; selected = rows.FindIndex(q => q.page == FixPage); PageChanged(); } });
    }
    IEnumerator FixPageTest()
    {
        page = 2; selected = rows.FindIndex(q => q.label == "See every change"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); W("  FIXPAGE mod page: " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label + "=" + q.value())));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mod.png")); yield return new WaitForSecondsRealtime(0.4f);
        rows[selected].press(); yield return new WaitForSecondsRealtime(0.4f); W("  FIXPAGE fixes: " + string.Join(", ", rows.Where(q => Shown(q)).Select(q => q.label + "=" + q.value())));
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "fixes.png")); yield return new WaitForSecondsRealtime(0.4f); LeaveSubPage(); W("  FIXPAGE back on: " + rows[selected].label); OpenMenu(false);
    }

    // ------------------------------------------------------------ running it
    void OpenMenu(bool open)
    {
        EndKesPick(false); cupGrid = cupEdit = cupGrab = false; lobbyPop = null; searching = false; gridOpen = carGrid = dayGrid = swapMode = songGrid = songHead = pairGrid = upGrid = racerGrid = shelfGrid = campGrid = campPoints = naming = netGrid = kesGrid = false; pairStep = 0; racerPick = gridFoot = -1; if (open == menuOpen) return; if (!open) { EndCompare(); CostBack(); }
        menuOpen = open; if (open && !testRun && !MenuKnown.Value) MenuKnown.Value = true; PlaceMenu(open); NoticeMenu(open); MenuCursor(open);
        if (open) { if (filter != 0) SetFilter(0); savedTime = rewinding ? 1f : Time.timeScale; if (rows[selected].page != page || rows[selected].hide != null && rows[selected].hide()) selected = FirstOn(page); }
        else { shutFrame = Time.frameCount; EndCompare(); ApplyPickedSize(); SaveVolumes(); Time.timeScale = netRace ? 1f : savedTime; }
        PageChanged();
        W("MODMENU " + (open ? "open" : "closed"));
    }
    static Rect menuPanel;
    static readonly Action gPerf = Perf0, gFall = Fall0, gJuke = Juke0, gBar = Bar0, gWatch = Watch0;
    void LateUpdate() { UpdateLook(); if (menuOpen) KeepCursor(); if (menuOpen) Time.timeScale = netRace ? 1f : livePage ? LiveSpeed : 0f; }   // online the others drive on, so the clock must not stop here
    static bool KeepMenuSpeed() { return !menuOpen; }   // the on-foot camera resets the game speed every frame
    static bool uiHidden;
    static void PageChanged()
    {
        typing = null; popRow = null; wheelOpen = false; binding = null; followRow = true; ShowSelected();
        if (livePage != uiHidden) { uiHidden = livePage; HideGameUi(uiHidden); }
        measuring = false; settled = -1; samples.Clear(); changedAt = Time.unscaledTime; costText = ""; ApplyState();   // the bounced light needs to know whether the game is crawling
    }

    void UpdateMenu()
    {
        if (testFault) throw new Exception("test fault"); Guard(4, gPerf); Guard(5, gFall); Guard(6, gJuke); Guard(7, gBar); Guard(8, gWatch);
        if (Time.unscaledDeltaTime > 0.5f && Time.timeSinceLevelLoad > 4f && Time.frameCount > 300) W("STALL " + Time.unscaledDeltaTime.ToString("F1") + " s in " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + ", focus=" + Application.isFocused + ", memory " + (GC.GetTotalMemory(false) >> 20) + " MB");
        fpsShown = Mathf.Lerp(fpsShown, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
        bool l2Tap = false; bool goTo = Input.GetKeyDown(KeyCode.F2), toggle = Input.GetKeyDown(MenuKey.Value) || goTo, ok = false, back = false, compare = false, reset = false, sift = false, carKey = false, left2 = false; int turn = 0; float x = 0, y = 0;
        ownRead = true;
        try
        {
            if (Rewired.ReInput.isReady)
            {
                var p = Rewired.ReInput.players.GetPlayer(0);
                if (MenuPad.Value && p.GetButton("LeftAnalogPress") && p.GetButton("RightAnalogPress") && (p.GetButtonDown("LeftAnalogPress") || p.GetButtonDown("RightAnalogPress"))) toggle = true;
                lookInX = lookInY = 0; if (menuOpen)
                {
                    WatchView(p); lookInX = OnStick(p, "RightAnalogX"); lookInY = OnStick(p, "RightAnalogY"); x = p.GetAxis("LeftAnalogX") + (p.GetButton("D_Right") ? 1 : 0) - (p.GetButton("D_Left") ? 1 : 0);
                    y = -p.GetAxis("LeftAnalogY") + (p.GetButton("D_Down") ? 1 : 0) - (p.GetButton("D_Up") ? 1 : 0);
                    ok = p.GetButtonDown("A"); back = p.GetButtonDown("B"); compare = p.GetButton("X"); carKey = p.GetButtonDown("X"); sift = p.GetButtonDown("R2"); left2 = p.GetButtonDown("L2"); if (left2) l2At = Time.unscaledTime; l2Tap = p.GetButtonUp("L2") && Time.unscaledTime - l2At < 0.45f; reset = p.GetButtonDown("Y"); turn = (p.GetButtonDown("R1") ? 1 : 0) - (p.GetButtonDown("L1") ? 1 : 0);
                    if (TypingNow) { ok &= FromPad(p, "A"); back &= FromPad(p, "B"); carKey &= FromPad(p, "X"); reset &= FromPad(p, "Y"); if (!FromPad(p, "R1") && !FromPad(p, "L1")) turn = 0; x = OnStick(p, "LeftAnalogX") + PadHeld(p, "D_Right") - PadHeld(p, "D_Left"); y = -OnStick(p, "LeftAnalogY") + PadHeld(p, "D_Down") - PadHeld(p, "D_Up"); }
                    else { ok &= !FromKeys(p, "A"); back &= !FromKeys(p, "B"); compare &= !FromKeys(p, "X"); carKey &= !FromKeys(p, "X"); sift &= !FromKeys(p, "R2"); reset &= !FromKeys(p, "Y"); if (left2 && FromKeys(p, "L2")) { left2 = false; l2At = -9; } if (FromKeys(p, "R1") || FromKeys(p, "L1")) turn = 0; }   // in a race the arrow keys are also gas and brake, C and others are buttons: the menu reads its keys itself, below
                }
            }
        }
        finally { ownRead = false; }
        if (testDown) y = 1; if (monkeyOn) MonkeyPress(ref x, ref y, ref ok, ref back, ref carKey, ref reset, ref sift, ref left2, ref turn, ref toggle);
        if (menuOpen && !toggle && !goTo && UpdateSearch(x, y, ok, back, carKey, reset, turn)) return; if (!menuOpen) searching = false;
        bool used = false; ownRead = true; try { used = !naming && UpdateShortcuts(Rewired.ReInput.isReady ? Rewired.ReInput.players.GetPlayer(0) : null); } finally { ownRead = false; } if (used) { l2At = -9; return; }   // LT together with another button is a shortcut, LT alone is not
        if (goTo && (!menuOpen || page != 3)) { EndCompare(); page = 3; selected = rows.FindIndex(q => q.page == 3); if (menuOpen) PageChanged(); else OpenMenu(true); return; }
        if (toggle) { OpenMenu(!menuOpen); return; }
        if (!menuOpen) return;
        if (costing) { if (back || Input.GetKeyDown(KeyCode.Escape)) costing = false; return; }   // every other button waits until the measuring is over
        if (UpdateWheel(x, y, ok, back, turn, reset)) return;
        if (popRow == null && typing == null && LookMouse(menuPanel, MouseAt)) return;
        if (UpdateMouse()) return;
        if (typing == null && Input.GetMouseButtonDown(1)) back = true;
        float wheel = Input.mouseScrollDelta.y; if (wheel != 0 && ListOpen) ScrollBy(-wheel * 3f);
        if (Input.GetKey(KeyCode.DownArrow)) y = 1; if (Input.GetKey(KeyCode.UpArrow)) y = -1;
        if (Input.GetKey(KeyCode.RightArrow)) x = 1; if (Input.GetKey(KeyCode.LeftArrow)) x = -1;
        ok |= Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) && !TypingNow; back |= Input.GetKeyDown(KeyCode.Escape);
        compare |= Input.GetKey(KeyCode.C) || forceCompare; if (!TypingNow) { if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.E)) turn = 1; if (Input.GetKeyDown(KeyCode.Q)) turn = -1; }
        if (UpdateChoices(x, y, ok, back)) return;
        if (naming && !campGrid) { UpdateName(x, y, ok, back, carKey); return; }   // the window for a name lies over every other page
        if (upGrid) { UpdateUpGrid(x, y, ok, back || turn != 0, reset || Input.GetKeyDown(KeyCode.R)); return; }
        if (songGrid) { if (turn != 0 && pairStep == 0) { if (songLists.Count > 1) UseList(ListNow.Value + turn); return; } UpdateSongs(x, y, ok, back, carKey || Input.GetKeyDown(KeyCode.C), reset || Input.GetKeyDown(KeyCode.R), sift || Input.GetKeyDown(KeyCode.F)); return; }
        if (pairGrid) { UpdatePairs(x, y, ok, back || turn != 0, carKey || Input.GetKeyDown(KeyCode.C), reset || Input.GetKeyDown(KeyCode.R), sift || Input.GetKeyDown(KeyCode.F)); return; }
        if (cupGrid) { UpdateCups(x, y, ok, back, carKey, reset, sift); return; }
        if (kesGrid) { UpdateKestrel(x, y, ok, back, carKey, reset, left2, turn, sift); return; }
        if (netGrid && gridOpen && !carGrid) gridOpen = false; if (netGrid && !gridOpen) { UpdateLobby(x, y, ok, back); return; }
        if (campGrid) { UpdateCamps(x, y, ok, back || turn != 0 && !naming, carKey, reset, sift, left2); return; }
        if (dayGrid)
        {
            if (back || turn != 0) { dayGrid = false; sure = null; return; }
            MoveDay(HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), HoldStep(navY, y)); if (ok) DayVisit(); else if (reset || Input.GetKeyDown(KeyCode.R)) DayBack(); else if (sift || Input.GetKeyDown(KeyCode.F)) ToggleSpoilers(); return;
        }
        if (gridOpen && carGrid)
        {
            if (back || turn != 0) { CloseCarGrid(); racerPick = -1; if (swapMode) gridOpen = swapMode = false; return; }
            MoveCar(HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), HoldStep(navY, y)); if (ok) ChooseCar(); return;
        }
        if (gridOpen && racerGrid) { UpdateRacers(x, y, ok, back || turn != 0, carKey || Input.GetKeyDown(KeyCode.C), reset || Input.GetKeyDown(KeyCode.R)); return; }
        if (gridOpen && shelfGrid) { UpdateShelf(x, y, ok, back || turn != 0, carKey, reset, sift); return; }
        if (gridOpen)
        {
            if (left2 || Input.GetKeyDown(KeyCode.G)) { OpenShelf(); return; }
            if (carKey || Input.GetKeyDown(KeyCode.C)) { OpenCarGrid(); return; }
            if (back || turn != 0) { gridOpen = false; sure = null; return; }
            MoveGrid(HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x), HoldStep(navY, y)); if (reset || Input.GetKeyDown(KeyCode.R)) NextRacers(); if (sift || Input.GetKeyDown(KeyCode.F)) ToggleRecords(); if (ok) { if (gridFoot >= 0) PressFoot(); else StartGridTrack(); } return;
        }
        if (SubPage && (back || turn != 0)) { LeaveSubPage(); if (back) return; }
        if (back) { OpenMenu(false); return; }
        if (turn != 0) { EndCompare(); page = NextTab(turn); selected = FirstOn(page); PageChanged(); return; }
        if (costing) return;
        if (page == 0 && (sift || Input.GetKeyDown(KeyCode.F))) { NextFilter(); return; }
        if (page == 0 && (l2Tap || Input.GetKeyDown(KeyCode.G))) { EndCompare(); MeasureOne(rows[selected]); return; }
        if (livePage) { UpdateLivePage(compare); if (comparing) return; }
        int dy = HoldStep(navY, y), dx = HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x);
        if (dy != 0) followRow = true;
        if (dy != 0) MoveSelected(dy);
        var r = rows[selected];
        if (dx != 0 && r.folder != null) SetOpen(r, dx > 0);
        if (dx != 0 && r.change != null) Step(r, dx, holds.GetOrCreateValue(navX).started == Time.unscaledTime);
        if (ok && r.press != null) r.press();
        if ((reset || Input.GetKeyDown(KeyCode.R)) && r.reset != null) r.reset();
    }

    const float MenuWide = 640, MenuLine = 32;   // one size for every page: going from one to the next must not make anything jump
    static readonly Dictionary<int, string> pageSays = new Dictionary<int, string> { { 3, "Tracks, game modes and your story" }, { SavesPage, "Campaigns and save points" }, { PracticePage, "Ghosts, lap times, sections and rewind" }, { 1, "Car and foot cheats are off online" }, { MusicPage, "Music player, playlists and volume" }, { OnlinePage, "Race with your Steam friends  (experimental)" }, { 2, "Settings of this mod" }, { LookPage, "MOD  >  Menu look" }, { ShortPage, "MOD  >  Shortcuts" }, { FixPage, "MOD  >  See every change" } };
    static bool Barred(Row r) { return r.at != null && r.count > 2; }   // on or off needs no bar: the word says it, and stays in line with the others
    static float l2At = -9; GUIStyle rowStyle;
    // The last two words of a sentence stay together, so that no line ever holds a single one. Remembered, because the same few texts are drawn with every picture.
    static readonly Dictionary<string, string> paired = new Dictionary<string, string>();
    static string Pair(string s) { if (s == null || s.Length < 40) return s; string p; if (paired.TryGetValue(s, out p)) return p; int k = s.LastIndexOf(' '); p = k > 0 && s.Length - k < 16 && s.IndexOf('\n', k) < 0 ? s.Substring(0, k) + "\u00A0" + s.Substring(k + 1) : s; if (paired.Count > 500) paired.Clear(); return paired[s] = p; }
    void Draw(Rect r, string text, Color c, TextAnchor a, float size, bool bold = false)
    {
        bool prose = styling && (a <= TextAnchor.UpperRight || text != null && text.Length > 24 && text[text.Length - 1] == '.');   /* explanations, and every whole sentence */ if (prose) { Face(false); text = Pair(text); } rowStyle.fontSize = FontPx(size); rowStyle.alignment = a; rowStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; rowStyle.normal.textColor = c == Accent ? c.gamma : c;   // words come out darker than surfaces of the same colour: without this, yellow headings look orange
        if (fitOn && !string.IsNullOrEmpty(text)) FitDraw(r, text);
        // The game's lettering loses the lower dot of a colon when it is made bold, and its middle weight, used in a race, loses it always. The plain weight printed twice, a hair apart, looks the same and keeps it.
        if (text != null && raceFace != null && text.IndexOf(':') >= 0)
        {
            var had = rowStyle.font; Font mid; bool middle = !ReferenceEquals(had, null) && fontCache.TryGetValue(gameFonts[0, 0], out mid) && ReferenceEquals(had, mid);
            if ((middle || bold && ReferenceEquals(had, raceFace)) && a >= TextAnchor.MiddleLeft && a <= TextAnchor.MiddleRight && !prose)
            {
                Func<string, float> wide = q => q == "" ? 0 : rowStyle.CalcSize(new GUIContent(q + ".")).x - rowStyle.CalcSize(new GUIContent(".")).x; bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; float all = wide(text), x = a == TextAnchor.MiddleLeft ? r.x : a == TextAnchor.MiddleRight ? r.xMax - all : r.center.x - all / 2, hair = Mathf.Max(0.5f, rowStyle.fontSize * (bold ? 0.016f : 0.007f)); rowStyle.alignment = TextAnchor.MiddleLeft; int from = 0;
                for (int k = 0; k <= text.Length; k++) { if (k < text.Length && text[k] != ':') continue; if (k > from) GUI.Label(new Rect(x + wide(text.Substring(0, from)), r.y, all + 4, r.height), text.Substring(from, k - from), rowStyle); if (k < text.Length) { float at = x + wide(text.Substring(0, k)), slot = wide(text.Substring(0, k + 1)) - wide(text.Substring(0, k)); rowStyle.font = raceFace; rowStyle.fontStyle = FontStyle.Normal; rowStyle.alignment = TextAnchor.MiddleCenter; foreach (float o in new[] { -hair, hair }) GUI.Label(new Rect(at + o, r.y, slot, r.height), ":", rowStyle); rowStyle.font = had; rowStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; rowStyle.alignment = TextAnchor.MiddleLeft; } from = k + 1; }
                rowStyle.alignment = a; rowStyle.wordWrap = wrap; return;
            }
        }
        GUI.Label(r, text, rowStyle); if (prose) Face(true);
    }
    static void Fill(Rect r, Color c) { if (fitOn) { FitFill(r, c.a); fitOn = false; Fill(r, c); fitOn = true; return; } if (styling) { StyledFill(r, c); return; } var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

    const string Trial = "EXPERIMENTAL";
    float Pill(float x, float y, string tag, float u)
    {
        float w = (tag == "NEW" ? 34 : tag == Trial ? 92 : 68) * u; Fill(new Rect(x, y, w, 15 * u), tag == Trial ? new Color(0.9f, 0.55f, 0.15f, 0.95f) : tag == "NEW" ? new Color(0.25f, 0.75f, 0.45f, 0.9f) : new Color(0.3f, 0.55f, 0.95f, 0.9f));
        Draw(new Rect(x, y - 0.5f * u, w, 16 * u), tag, Color.white, TextAnchor.MiddleCenter, 11 * u, true); return w;
    }

    void DrawMenu()
    {
        if (!menuOpen && sceneNow != "MENU - MAIN MENU" && !netRace && !ghostTag && !ghostRace && !BoardOn && !InputsOn && !SaveShown && !(LapDiff != null && LapDiff.Value > 0 && (liveOn || Time.unscaledTime - cardAt < CardEnd)) && PerfLevel.Value == 0 && !RoomSign && barIn <= 0 && part == Part.None && !rewinding && (toast == null || Time.unscaledTime > toastUntil) || Event.current.type != EventType.Repaint) return;
        if (rowStyle == null) rowStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Overflow };
        FitLook(); spots.Clear(); UseFont(); StyleOn(true); float u = MenuUnit, big = BigUnit; Color accent = Accent, dim = new Color(0.72f, 0.75f, 0.8f);
        if (menuOpen && AnyOverlay && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MENU - MAIN MENU") Flat(new Rect(0, Screen.height - 122 * big, Screen.width, 122 * big), new Color(0, 0, 0, 0.97f));   // the game's own buttons and version number are not for the page in front and only stuck out below it
        if (menuOpen && upGrid) { DrawUpGrid(big, accent, dim); return; }
        if (menuOpen && songGrid) { DrawSongs(big, accent, dim); DrawBubble(big); if (naming) DrawName(big, accent, dim); return; }
        if (menuOpen && pairGrid) { DrawPairs(big, accent, dim); DrawBubble(big); return; }
        if (menuOpen && cupGrid) { DrawCups(big, accent, dim); DrawBubble(big); if (naming) DrawName(big, accent, dim); return; }
        if (menuOpen && kesGrid) { DrawKestrel(big, accent, dim); DrawBubble(big); if (naming) DrawName(big, accent, dim); return; }
        if (menuOpen && netGrid && !(gridOpen && carGrid)) { DrawLobby(big, accent, dim); DrawBubble(big); return; }
        if (menuOpen && campGrid) { DrawCamps(big, accent, dim); DrawBubble(big); return; }
        if (menuOpen && dayGrid) { DrawCalendar(big, accent, dim); DrawBubble(big); return; }
        if (menuOpen && gridOpen) { if (carGrid) DrawCarGrid(big, accent, dim); else if (racerGrid) DrawRacers(big, accent, dim); else if (shelfGrid) DrawShelf(big, accent, dim); else DrawGrid(big, accent, dim); DrawBubble(big); return; }
        DrawPerf(Screen.height / 1080f * PerfSize.Value / 100f);
        DrawNow(); DrawSection(); DrawBoard(); DrawNet(); DrawGhostTag(); DrawInputs(); DrawGhostList(); DrawLapTimes(); DrawSaved(Mathf.Min(Screen.height / 1080f, Screen.width / 1920f)); if (sceneNow == "MENU - MAIN MENU" && !AnyOverlay) { float vu = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f); Draw(new Rect(Screen.width - 454 * vu, Screen.height - 23 * vu, 400 * vu, 20 * vu), VersionText, new Color(0.78f, 0.81f, 0.86f), TextAnchor.MiddleRight, 14 * vu, true); }   // right below the game's own
        if (!menuOpen) { DrawToast(u); StyleOn(false); return; }

        bool live = livePage; float w = MenuWide * u, line = MenuLine * u, left = MenuLeft(w, u), top = 36 * u, height = Screen.height - 72 * u; Face(false); rowStyle.fontSize = FontPx(17 * u); rowStyle.fontStyle = FontStyle.Normal; float more = Mathf.Max(0, rowStyle.CalcHeight(new GUIContent(rows[selected].help ?? ""), w - 48 * u) - (live ? 46 : rows[selected].notice != null ? 78 : 130) * u); Face(true); float foot = (live ? 236 : 178) * u + more;
        menuPanel = new Rect(left, top, w, height); Fill(menuPanel, Back(live ? 0.68f : 0.94f)); if (live) { Flat(new Rect(left, top, w, 80 * u), Back(0.75f)); Fill(new Rect(left, top + height - foot, w, foot), Back(0.6f)); }   // the game's own display must not shine through the words
        if (styling) Flat(new Rect(left, top, w, 3 * u), accent);
        { float vw = 178 * u; var tag = new Rect(left + w - vw, top - 24 * u, vw, 24 * u); Flat(tag, Back(live ? 0.75f : 0.94f)); Draw(tag, VersionText, dim, TextAnchor.MiddleCenter, 13.5f * u, true); }   // on every page, above the window
        float tx = left + 24 * u, ts = 20.5f, gap; float[] tabW; do { ts -= 0.5f; rowStyle.fontSize = FontPx(ts * u); rowStyle.fontStyle = FontStyle.Bold; tabW = tabs.Select(q => rowStyle.CalcSize(new GUIContent(pages[q])).x).ToArray(); gap = Mathf.Min(34 * u, (w - 48 * u - tabW.Sum()) / (tabs.Length - 1)); } while (gap < 13 * u && ts > 12);   // the letters shrink until all tabs fit
        bool tabWrap = rowStyle.wordWrap; rowStyle.wordWrap = false; for (int i = 0; i < tabs.Length; i++)   // a tab a hair too wide must not break into two lines
        {
            var t = new Rect(tx, top + 14 * u, tabW[i] + 6 * u, 34 * u); tx += tabW[i] + gap;
            int to = tabs[i]; bool tab = to == page || to == 2 && SubPage; float air = Mathf.Min(15 * u, gap * 0.55f); if (tab && styling) Bar(new Rect(Mathf.Round(t.x - air), Mathf.Round(t.y + 3 * u), Mathf.Round(tabW[i] + 2 * air), Mathf.Round(28 * u)), Mathf.Round(8 * u), accent, false); Draw(t, pages[to], tab ? styling ? new Color(0.05f, 0.05f, 0.07f) : Color.white : dim, TextAnchor.MiddleLeft, ts * u, tab); if (tab && !styling) Fill(new Rect(t.x, t.yMax, t.width, 3 * u), accent);
            Hot(t, null, () => { if (page == to) return; EndCompare(); page = to; selected = FirstOn(to); PageChanged(); });
        }
        rowStyle.wordWrap = tabWrap; var list = Enumerable.Range(0, rows.Count).Where(i => Shown(rows[i])).ToList();
        if (page == 0) Keys(new Rect(left + 24 * u, top + 56 * u, w - 48 * u, 22 * u), "Sorted " + filterNames[filter] + "    R2 / F: sort " + filterNames[1 - filter] + (LookReady ? padNow ? "     Right stick: look around" : "     Drag beside the menu: look around" : ""), filter == 0 ? dim : accent, TextAnchor.MiddleLeft, 14 * u); else { string says; if (pageSays.TryGetValue(page, out says)) Keys(new Rect(left + 24 * u, top + 56 * u, w - 48 * u, 22 * u), says, dim, TextAnchor.MiddleLeft, 14 * u * (FaceIsNarrow ? 1.14f : 1f)); }
        // lay rows out with section titles, then scroll so the selected one stays in view
        float key = 22 * u, bodyTop = top + 62 * u + key, bodyH = height - 62 * u - key - foot, y = 0, selY = 0; string sec = null; var pos = new float[rows.Count];
        foreach (int i in list) { if (SectionOf(rows[i]) != sec) { sec = SectionOf(rows[i]); y += line * (sec.Trim() == "" ? 0.6f : y == 0 ? 1f : 1.3f); } pos[i] = y; if (i == selected) selY = y; y += line; }
        // The list follows the selection only for the stick and the keys. With the mouse it stays put until it is scrolled.
        scrollMax = Mathf.Max(0, y - bodyH); scrollLine = line; if (followRow) scrollAt = selY - bodyH * 0.5f; float scroll = scrollAt = Mathf.Clamp(scrollAt, 0, scrollMax); sec = null; listArea = new Rect(left, bodyTop, w, bodyH); scrollBar = default(Rect);
        if (scrollMax > 0) { scrollBar = new Rect(left + w - 9 * u, bodyTop, 7 * u, bodyH); float th = Mathf.Max(30 * u, bodyH * bodyH / y); Fill(scrollBar, new Color(1, 1, 1, 0.08f)); Fill(new Rect(scrollBar.x, bodyTop + (bodyH - th) * scroll / scrollMax, scrollBar.width, th), dragBar ? accent : new Color(1, 1, 1, 0.4f)); }
        foreach (int i in list)
        {
            var r = rows[i]; float ry = bodyTop + pos[i] - scroll;
            if (SectionOf(r) != sec) { sec = SectionOf(r); if (ry - line >= bodyTop - 1 && ry <= bodyTop + bodyH) { var head = new Rect(left + 24 * u, ry - line, w - 48 * u, line); if (styling && sec.Trim() != "") StyledHead(head, sec, 15 * u, u, false); else Draw(head, sec, accent, TextAnchor.MiddleLeft, 15 * u, true); } if (page == 0 && filter == 1 && costs.Count > 0 && r.label != MeasureLabel && ry - line >= bodyTop - 1 && ry <= bodyTop + bodyH) Draw(new Rect(left, ry - line, w - 24 * u, line), "IF TURNED OFF OR DOWN", dim, TextAnchor.MiddleRight, 12 * u, true); }
            if (ry < bodyTop - 1 || ry + line > bodyTop + bodyH + 1) continue;
            bool me = i == selected; if (me) { tellBy = new Rect(left + 14 * u, ry, w - 28 * u, line); float flash = r == flashRow ? Mathf.Clamp01(1.6f - (Time.unscaledTime - flashAt)) : 0; Fill(tellBy, Chosen(0.24f + 0.5f * flash)); }
            var c = me ? Color.white : r.folder == AllFolders ? dim : new Color(0.84f, 0.86f, 0.9f); float ind = r.inFolder && !ByCost ? 20 * u : 0; if (!me && r.folder != AllFolders && (r.folder != null || r.section == " ") && !ByCost) Fill(new Rect(left + 14 * u, ry + 2 * u, w - 28 * u, line - 4 * u), new Color(1, 1, 1, 0.055f)); if (ind > 0) Flat(new Rect(left + 27 * u, ry, 2 * u, line), Chosen(0.4f));
            Draw(new Rect(left + 24 * u + ind, ry, w, line), r.label, c, TextAnchor.MiddleLeft, 19 * u, me); string set = RowKey(r); bool could = set == null && me && typing == null && !padNow && r.folder == null && r.page != ShortPage; if (could) set = "+"; if (set != null) { rowStyle.fontSize = FontPx(19 * u); rowStyle.fontStyle = me ? FontStyle.Bold : FontStyle.Normal; float ends = left + 24 * u + ind + rowStyle.CalcSize(new GUIContent(r.label)).x, lx = ends + 10 * u; rowStyle.fontSize = FontPx(12 * u); rowStyle.fontStyle = FontStyle.Bold; var keyOf = could ? null : QuickOf(r, false); float icon = 21 * u, kw = could ? rowStyle.CalcSize(new GUIContent(set)).x + 12 * u : KeyIcons(keyOf, 0, 0, icon, false, false); if (could && me && r.change != null) lx = Mathf.Min(lx, left + w - ((Barred(r) ? 98 : 24) + ValueWidth + 23) * u); var tag = new Rect(lx, ry + 7 * u, kw, line - 14 * u); if (could && lx < ends + 1 * u) { } else if (could) EmptyKey(new Rect(lx, tag.center.y - 9 * u, 20 * u, 18 * u), u); else KeyIcons(keyOf, lx, tag.center.y, icon, true, false); }
            // The arrows never move: they sit at the two ends of a fixed space, and only the text between them changes.
            bool write = typing == r, arrows = r.change != null; string v = comparing && me ? r.lowestName : r.value(); if (write) v = r.name != null ? typed == "" ? "TYPE A NAME..." : typed + (Time.unscaledTime % 1f < 0.5f ? "|" : " ") : typed + (Time.unscaledTime % 1f < 0.5f ? "|" : " ") + "   (" + r.min.ToString("N0") + " to " + r.max.ToString("N0") + ")";
            bool byCost = page == 0 && filter == 1; float edge = left + w - (byCost ? 116 : Barred(r) ? 98 : 24) * u, aw = ArrowWidth * u; r.valueAt = new Rect(edge - ValueWidth * u, ry, ValueWidth * u, line); if (write) Fill(new Rect(r.valueAt.x + aw, ry + 2 * u, r.valueAt.width - 2 * aw, line - 4 * u), new Color(0, 0, 0, 0.7f));
            if (me && arrows && !write) for (int k = 0; k < 2; k++) { var ar = new Rect(k == 0 ? r.valueAt.x : edge - aw, ry + 3 * u, aw, line - 6 * u); bool on = Time.unscaledTime - mouseSeen < 3f && ar.Contains(MouseAt); Draw(ar, k == 0 ? "<" : ">", on ? accent : Color.white, TextAnchor.MiddleCenter, 19 * u, true); }
            int mine = i; Hot(new Rect(left + 14 * u, ry, w - 28 * u, line), () => { followRow = false; if (selected != mine && typing == null) { EndCompare(); selected = mine; } }, () => ClickRow(rows[mine], rows[mine].valueAt));
            var listed = r.page == ShortPage && !write ? QuickOf(r, false) : null; if (listed != null && (listed.key != KeyCode.None || listed.pad != "") && v == ShortText(listed)) { float iw = KeyIcons(listed, 0, 0, 22 * u, false, true); KeyIcons(listed, edge - aw - 7 * u - iw, ry + line / 2, 22 * u, true, true); } else { float vs = 19 * u, room = (ValueWidth - 2 * ArrowWidth - 10) * u; if (arrows && !write && v != null && v.Length > 20) { float tw = TextWidth(v, vs, true); if (tw > room) vs *= Mathf.Max(0.8f, room / tw); } /* between the arrows, also in bold */ Draw(new Rect(left, ry, edge - left - aw - 7 * u, line), v, write ? accent : c, TextAnchor.MiddleRight, vs, me); }
            if (r.folder != null && r.folder != AllFolders) Chevron(new Rect(edge - aw, ry, aw, line), IsOpen(r), me ? Color.white : accent, 19 * u);
            if (byCost) { string ct = CostText(r); Draw(new Rect(left, ry, w - 24 * u, line), ct, ct == "?" || ct == "NO CHANGE" ? dim : ct.Contains("-") ? new Color(1f, 0.6f, 0.5f) : new Color(0.55f, 1f, 0.62f), TextAnchor.MiddleRight, 16 * u, true); if (ct != "") { var one = r; Hot(new Rect(edge + 4 * u, ry, left + w - 14 * u - edge, line), null, () => { selected = rows.IndexOf(one); MeasureOne(one); }); } continue; }
            if (!Barred(r)) continue;
            // small bar: how far up this option is turned
            int off = r.lowestName == "OFF" ? 1 : 0, bars = r.count - off; float bw = 64 * u, seg = (bw - (bars - 1) * 2 * u) / bars; int cur = (comparing && me ? 0 : r.at()) - off;
            for (int k = 0; k < bars; k++) Fill(new Rect(left + w - 24 * u - bw + k * (seg + 2 * u), ry + line * 0.5f - 4 * u, seg, 8 * u), k <= cur ? accent : new Color(1, 1, 1, 0.22f));
        }
        var sr = rows[selected]; float fy = top + height - foot + 8 * u, fx = left + 24 * u, fw = w - 48 * u; Fill(new Rect(fx, fy, fw, 1 * u), new Color(1, 1, 1, 0.25f));
        string note = sr.note == null ? null : sr.note();
        bool bar = !live && sr.notice != null; if (bar) DrawBanner(fx, fy + 8 * u, fw, 46 * u, sr.notice, sr.noticeText, u);
        Draw(new Rect(fx, fy + (bar ? 62 : 8) * u, fw, 46 * u), PadNames(sr.help), Color.white, TextAnchor.UpperLeft, 17 * u);
        if (live && sr.folder == null)
        {
            fy += more; if (note != null) Draw(new Rect(fx, fy + 54 * u, fw, 24 * u), sr.wholeNote ? note : sr.value() + ": " + note, accent, TextAnchor.UpperLeft, 16 * u);
            Draw(new Rect(fx, fy + 82 * u, fw, 24 * u), msNow > 0 ? "Graphics card: " + msNow.ToString("F1") + " ms per frame" : "", dim, TextAnchor.UpperLeft, 16 * u);
            Draw(new Rect(fx, fy + 104 * u, fw, 24 * u), costText != "" && (measuring || Time.unscaledTime - changedAt < 6f) || CostSentence(sr) == "" ? costText : CostSentence(sr), Color.white, TextAnchor.UpperLeft, 16 * u, true);
            // what this mod added or changed is said here, for the selected option only
            float ox = fx; if (!string.IsNullOrEmpty(sr.tag)) ox += Pill(fx, fy + 157 * u, sr.tag, u) + 8 * u;
            Draw(new Rect(ox, fy + 153 * u, fw - (ox - fx), 24 * u), string.IsNullOrEmpty(sr.tag) ? "Original option, unchanged." : sr.origin, Color.white, TextAnchor.UpperLeft, 15 * u);
            Draw(new Rect(fx, fy + 176 * u, fw, 22 * u), "Default: " + sr.defaultName(), dim, TextAnchor.UpperLeft, 14 * u);
            Keys(new Rect(fx, fy + 132 * u, fw, 24 * u), sr.lowest == null || !comparing && sr.at != null && sr.at() == 0 ? "" : comparing ? "Showing " + sr.lowestName + ". Let go to go back." : "Hold X / C to see it at " + sr.lowestName + (CanMeasure(sr) ? "    L2 / G: measure only this" : ""), accent, TextAnchor.UpperLeft, 16 * u, true);
        }
        Keys(new Rect(fx, top + height - 30 * u, fw, 24 * u), binding != null ? padNow ? PadNames("Hold VIEW, LT or a stick and press a button    B / Esc: cancel") : "Press a key. Delete: clear    B / Esc: cancel" : bindSaid != null && Time.unscaledTime - bindSaidAt < 5f ? bindSaid : typing != null ? typing.name != null ? "Type a name, then Enter. Esc: keep the old one" : "Type a number, then Enter. Esc: cancel" : (sr.type != null && !padNow ? "Enter or click the number: type it    " : sr.list != null && sr.list().Length > 2 ? "A / Enter: list    " : sr.folder != null ? sr.folder == AllFolders ? "A / Enter: choose    " : IsOpen(sr) ? "A / Enter: minimize    " : "A / Enter: expand    " : sr.press != null ? "A / Enter: choose    " : "") + (sr.reset != null ? "Y / R: default    " : "") + "L1 R1 / Q E: page    B / Esc: " + (SubPage ? "back" : "close"), dim, TextAnchor.MiddleLeft, 14 * u);
        DrawBubble(u); if (naming) DrawName(big, accent, dim); DrawSearch(u, accent, dim); DrawChoices(left, w, u, accent, dim); DrawWheel(left, w, u, accent, dim);
    }

    // ------------------------------------------------------------ self test, used by the test remote
    IEnumerator MenuTest()
    {
        var c = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.Inp != null && q.Inp.Player);
        page = 1; selected = rows.FindIndex(q => q.page == 1); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f);
        var p = Rewired.ReInput.players.GetPlayer(0);
        W("  MENU open: timescale=" + Time.timeScale + " game sees stick=" + p.GetAxis("LeftAnalogY") + " sees A=" + p.GetButton("A") + " rows=" + rows.Count);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "menu1.png")); yield return new WaitForSecondsRealtime(0.5f);
        testInput = navY; yield return new WaitForSecondsRealtime(1.6f); testInput = null; W("  MENU held down 1.6s, now on: " + rows[selected].label);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "menu2.png")); yield return new WaitForSecondsRealtime(0.5f);
        OpenMenu(false); yield return null; W("  MENU closed: timescale=" + Time.timeScale);
        if (c == null) { W("  MENU no character here"); yield break; }
        var home = c.transform.position; var rot = c.transform.rotation;
        foreach (var t in new[] { new[] { 100, 100 }, new[] { 200, 100 }, new[] { 200, 200 }, new[] { 50, 100 }, new[] { 100, 100 } })
        {
            tune[0] = t[0]; tune[1] = t[1]; tuneVersion++;
            c.rigid.position = home; c.rigid.linearVelocity = Vector3.zero; yield return new WaitForSeconds(0.4f);
            testForward = true; float s0 = Time.time, best = 0, half = -1; while (Time.time - s0 < 1.8f) { best = Mathf.Max(best, c.Char.SpeedMagnitude); if (half < 0 && c.Char.SpeedMagnitude > 5f) half = Time.time - s0; yield return null; }
            testForward = false; W("  MENU run speed " + t[0] + "% accel " + t[1] + "%: top speed reached " + best.ToString("F1") + ", time to speed 5 = " + half.ToString("F2") + "s (TopSpeed=" + c.TopSpeed + " Max=" + c.MaxSpeed + " Accel=" + c.MoveAccell + ")");
        }
        c.rigid.position = home; c.rigid.linearVelocity = Vector3.zero;
    }
}
