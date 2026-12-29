using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Faults in the game's own code that can lose progress, leave the player stuck, keep back rewards or annoy. None of these changes how the game plays.
public partial class XFPerfFix
{
    static ConfigEntry<bool> FixProgress, FixRewards, FixSmall; static bool Guarded { get { return FixProgress.Value; } }
    static void SetupGameFixes(ConfigFile cfg, Harmony h)
    {
        FixProgress = cfg.Bind("Bug fixes", "ProtectProgress", true, "Fixes faults that could lose progress or leave you stuck."); FixRewards = cfg.Bind("Bug fixes", "MissingRewards", true, "Hands out rewards that are in the game but were not given."); FixSmall = cfg.Bind("Bug fixes", "SmallFaults", true, "Fixes small faults that only annoy.");
        I.Toggle("BUG FIXES", "Protect my progress", FixProgress, "Asks again before deleting your story and keeps a backup. Also stops the game from getting stuck in fights and the cup menu."); I.Toggle("BUG FIXES", "Missing rewards", FixRewards, "Gives you some rewards that are in the game but weren't given out, such as some cup medals and the last Night Races prize.");
        I.Toggle("BUG FIXES", "Small fixes", FixSmall, "Fixes many small bugs, such as split screen in cups and paying for damage after the finish.");
        // 1. progress
        I.Patch(h, typeof(CarInput), "FixedUpdate", null, nameof(StillMine)); I.Patch(h, typeof(CarPhysics), "Boost", nameof(MineBoosts), null); I.Patch(h, typeof(DeleteSaveDataButton), "Update", nameof(DeleteGuard), null); I.Patch(h, typeof(MainMenu), "Update", nameof(MainMenuGuard), null); I.Patch(h, typeof(MainMenu), "Start", null, nameof(SaveAgain)); I.Patch(h, typeof(ContentEndScreen), "Start", null, nameof(StoryEnds)); I.Patch(h, typeof(InputAssMenu), "Update", nameof(InputPageGuard), null);
        I.Patch(h, typeof(SimpleBossController), "Update", null, nameof(FightEnds)); I.Patch(h, typeof(CupSelectMenu), "Update", nameof(CupGuard), null); I.Patch(h, typeof(CharacterCardsInfo), "Update", nameof(FreeRestart), nameof(FreeRestartDone)); I.Patch(h, typeof(SaveData), "ResetData", nameof(BeforeReset), null); try { h.Patch(AccessTools.Method(typeof(SaveData), "LoadProgress"), finalizer: new HarmonyMethod(typeof(XFPerfFix), nameof(NeverNoProgress))); } catch (Exception e) { I.Logger.LogError("Could not patch SaveData.LoadProgress: " + e.Message); }
        // 2. rewards
        I.Patch(h, typeof(TournamentEndScene), "Start", null, nameof(CupMedals)); I.Patch(h, typeof(NightRacesMenu), "CheckForNightRaceRankUp", null, nameof(NightPrize)); I.Patch(h, typeof(CharacterCardsInfo), "StartCompleteCard", null, nameof(FirstClear));
        I.Patch(h, typeof(ProvingGrounds), "Start", null, nameof(FairScores)); I.Patch(h, typeof(ProvingGrounds), "Update", nameof(CarFirst), null); I.Patch(h, typeof(ProvingGrounds), "Update", nameof(ArcadeAttempts), nameof(SaveMedals)); I.Patch(h, typeof(ProvingGrounds), "OnDestroy", null, nameof(FairUnlocks)); I.Patch(h, typeof(Dialog.LineAction), "DoLineAction", nameof(NoEmptyEntries), null);
        // 3. small faults
        Swap(h, typeof(FinishUI), "Update", typeof(Rewired.Player), "GetButton", nameof(ResultsButton), 4); Halves(h); I.Patch(h, typeof(GarageMenu), "SaveCarStatusPostRace", nameof(HullAtFinish), null); Swap(h, typeof(RaceManager), "LateUpdate", typeof(Mathf), "FloorToInt", nameof(MarkerIndex), 1); I.Patch(h, typeof(SideBarInfoUI), "FakeUpdate", nameof(SideReady), null); I.Patch(h, typeof(RaceManager), "LateUpdate", nameof(FewCars), nameof(HideThirdMarker));
        Swap(h, typeof(SpecialMoves), "FixedUpdate", typeof(Input), "GetKeyDown", nameof(KeyTapped), 12); I.Patch(h, typeof(SpecialMoves), "FixedUpdate", null, nameof(KeysUsed)); I.Patch(h, typeof(CharacterInteractions), "OnTriggerStay", nameof(OncePerPickup), null); I.Patch(h, typeof(BossCamera), "LateUpdate", null, nameof(BossStick)); I.Patch(h, typeof(CharacterInput), "FixedUpdate", nameof(KeepLock), nameof(NoteLock));
        I.Patch(h, typeof(CarWeatherEffects), "FixedUpdate", null, nameof(SurfaceSounds)); I.Patch(h, typeof(CarUI), "Update", null, nameof(LapCount)); I.Patch(h, typeof(SplitScreenManager), "Update", nameof(BothPlayers), null); I.Patch(h, typeof(CarPhysics), "SideCollisionHappened", nameof(PlayerDamage), null); I.Patch(h, typeof(RootMotionTransfer), "FixedUpdate", nameof(StandStill), null);
        Application.quitting += LooseWindow; SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) { cameFrom = sceneNow; sceneNow = s.name; taken.Clear(); finishCar = null; } };
    }
    // In a conversation the walking code is switched off, and with it the brakes. The small sway of the talking animations is still added to the position, and so is any leftover speed, so people slowly slide away. Whoever has to walk in a conversation gets the walking code back for that, so nothing else is held.
    static bool StandStill(RootMotionTransfer __instance)
    {
        var a = __instance.Actions; var c = __instance.Char; if (!FixSmall.Value || a == null || c == null || a.Action != -99f || !c.Grounded || c.Sliding) return true;
        __instance.TotalMotion = Vector3.zero; if (__instance.Anim != null) { __instance.DeltaPosition = __instance.Anim.deltaPosition; __instance.DeltaRotation = __instance.Anim.deltaRotation; } if (!c.OnMovingPlatform && c.rigid != null && !c.rigid.isKinematic) c.rigid.linearVelocity = Vector3.Project(c.rigid.linearVelocity, c.GravityDir); return false;
    }
    static string sceneNow = "", cameFrom = "";
    // Sends one kind of call inside a game method to a function here instead.
    static void Swap(Harmony h, Type type, string method, Type from, string call, string to, int expected)
    {
        try { swapFrom = from; swapCall = call; swapTo = AccessTools.Method(typeof(XFPerfFix), to); swapHits = 0; h.Patch(AccessTools.Method(type, method), transpiler: new HarmonyMethod(typeof(XFPerfFix), nameof(SwapCalls))); if (swapHits < 1 || expected > 0 && swapHits != expected) I.Logger.LogWarning("Fix " + type.Name + "." + method + ": " + swapHits + " places instead of " + expected); } catch (Exception e) { I.Logger.LogError("Fix " + type.Name + "." + method + ": " + e.Message); }
    }
    static Type swapFrom; static string swapCall; static System.Reflection.MethodInfo swapTo; static int swapHits;
    static IEnumerable<CodeInstruction> SwapCalls(IEnumerable<CodeInstruction> code)
    {
        var want = swapTo.GetParameters().Select(q => q.ParameterType).ToArray(); foreach (var i in code) { var m = i.operand as System.Reflection.MethodInfo; if ((i.opcode == OpCodes.Call || i.opcode == OpCodes.Callvirt) && m != null && m.DeclaringType == swapFrom && m.Name == swapCall) { var got = m.GetParameters().Select(q => q.ParameterType); if (!m.IsStatic) got = new[] { m.DeclaringType }.Concat(got); if (got.SequenceEqual(want)) { i.opcode = OpCodes.Call; i.operand = swapTo; swapHits++; } } yield return i; }
    }

    // ------------------------------------------------------------ 1. progress
    static string KeepFolder { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "StoryDays", "deleted"); } }
    static bool KeepCopy(string why)
    {
        try { string to = Path.Combine(KeepFolder, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture) + " " + why); Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(Application.dataPath, "*.gs")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); if (SaveData.Data != null) File.WriteAllText(Path.Combine(to, "Save as it was in memory.gs"), JsonUtility.ToJson(SaveData.Data, true)); I.W("kept a copy of the saves: " + why); return true; } catch (Exception e) { I.Logger.LogError("Keeping a copy: " + e.Message); return false; }
    }
    // The original wipes the story after a button is held for a second, anywhere in the main menu. Now: only in the main menu itself, held twice, with a copy.
    static bool deleteArmed, deleteLetGo; static float deleteUntil, deleteHeld; static bool? testDelete;
    static bool PadHolds(string button) { if (!Rewired.ReInput.isReady) return false; bool was = ownRead; ownRead = true; try { return Rewired.ReInput.players.GetPlayer(0).GetButton(button); } finally { ownRead = was; } }
    static bool DeleteGuard(DeleteSaveDataButton __instance)
    {
        if (!Guarded) return !menuOpen; bool held = testDelete ?? (__instance.Inp != null && __instance.Inp.GetButton("Y") || Input.GetKey(KeyCode.Backspace)), down = held || testDelete == null && (Input.GetKey(KeyCode.Backspace) || PadHolds("Y")); var menu = FindAnyObjectByType<MainMenu>();
        if (menuOpen || menu == null || menu.Menu != MainMenu.MenuType.Main || FindAnyObjectByType<InputAssMenu>() != null || FindAnyObjectByType<GraphicsMenu>() != null) { held = false; deleteArmed = false; if (down) deleteLetGo = false; }   // a button still down when the mod's menu closes has to be let go first
        if (deleteArmed && Time.unscaledTime > deleteUntil) deleteArmed = false; if (!down) deleteLetGo = true; deleteHeld = held && deleteLetGo ? deleteHeld + Time.unscaledDeltaTime * 0.8f : Mathf.Max(0, deleteHeld - Time.unscaledDeltaTime * 2f); __instance.Circle.fillAmount = Mathf.Clamp01(deleteHeld); if (deleteHeld < 1f) return false;
        deleteHeld = 0; deleteLetGo = false; if (!deleteArmed) { deleteArmed = true; deleteUntil = Time.unscaledTime + 12f; Toast("CAREFUL", "This deletes your story. Let go and hold again to delete it. Wait to cancel."); toastUntil = Time.unscaledTime + 12f; return false; }
        deleteArmed = false; if (!KeepCopy("before deleting the story")) { Toast("CAREFUL", "Your story wasn't deleted, because no backup could be made."); return false; } __instance.RestartStoryMode(); Toast("SAVED", "Story deleted. A copy is in the folder BepInEx/StoryDays/deleted."); return false;
    }
    static bool MainMenuGuard() { return !Guarded || FindAnyObjectByType<InputAssMenu>() == null; }   // the controller page says "press any button", but the menu underneath listened too, and one of its buttons quits the game
    static GameObject standIn; static void InputPageGuard(InputAssMenu __instance) { if (!Guarded || __instance.PauseUI != null) return; if (standIn == null) { standIn = new GameObject("XF nothing") { hideFlags = HideFlags.HideAndDontSave }; standIn.SetActive(false); } __instance.PauseUI = standIn; }
    // Several story days switch saving off and nothing in the main menu switches it back on. It is off while something is not finished yet (a cup, a film, a lost race), so what is in memory must not be saved: the last save is loaded, as after a restart and as the game's own unused code would do it.
    static bool storyEnded; static void StoryEnds() { storyEnded = !practice; }   // at the very end the game itself sets the story back to its beginning, only in memory: that must not be undone
    static void SaveAgain() { bool ended = storyEnded; storyEnded = false; if (!Guarded || practice || LoadingScreen.SaveOnLoadingScreen) return; if (ended) { KeepCopy("at the end of the story"); LoadingScreen.SaveOnLoadingScreen = true; I.W("end of the story: kept what the game has set, saving is on again"); return; } string f = Path.Combine(Application.dataPath, "Save.gs"); if (!File.Exists(f) || !GoodFile(f)) return;
        try { var last = SaveData.LoadProgress(); if (last == null) return; SaveData.Data = last; if (StoryData.Instance != null) StoryData.InitiateStoryData(); LoadingScreen.SaveOnLoadingScreen = true; I.W("last save loaded, saving is on again"); } catch (Exception e) { I.Logger.LogError("Loading the last save: " + e.Message); }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SimpleBossController, object> hadBoss = new System.Runtime.CompilerServices.ConditionalWeakTable<SimpleBossController, object>();
    static void FightEnds(SimpleBossController __instance)
    {
        var b = __instance; if (b.BossCharacter != null) hadBoss.GetOrCreateValue(b); object o; if (!Guarded || !b.Fighting || !b.EndsWhenBossHP_ReachesZero || !hadBoss.TryGetValue(b, out o) || b.BossCharacter != null && b.BossCharacter.Interactions.Hp > 0f) return;
        b.EndTrigger = true; b.Fighting = false; foreach (var g in b.ToActivateOnEnd) if (g != null) g.SetActive(true); I.W("fight ended at exactly zero");   // the original waits for less than nothing
    }
    static void CupGuard(CupSelectMenu __instance) { if (Guarded && __instance.Dificulties != null && (__instance.ItenY >= __instance.Dificulties.Count || __instance.ItenY < 0)) __instance.ItenY = 0; }
    static readonly AccessTools.FieldRef<CharacterCardsInfo, ProgressIten> cardResets = Soft.Ref<CharacterCardsInfo, ProgressIten>("resets");
    static void FreeRestart(CharacterCardsInfo __instance, out bool __state) { __state = false; var r = Guarded && !__instance.ConsumeResetOnRestart ? cardResets(__instance) : null; if (r == null || r.ammount > 0f) return; r.ammount = 1f; __state = true; }
    static void FreeRestartDone(CharacterCardsInfo __instance, bool __state) { if (__state) cardResets(__instance).ammount = 0f; }
    static bool BeforeReset() { if (SaveData.Data == null || string.IsNullOrEmpty(SaveData.Data.GameVersion)) { if (Guarded && File.Exists(Path.Combine(LiveFolder, "Save.gs")) && !KeepCopy("before the game started over")) { saveLock = true; sayLater = "Your save couldn't be backed up, so nothing is saved for now. Free up some disk space and restart the game."; } return true; }   /* a first start or a campaign from zero: there is nothing to lose and nothing to say */ if (Guarded && !KeepCopy("before the game started over")) { saveLock = true; sayLater = "The game tried to start over, probably because of an update, but your save couldn't be backed up. Nothing is changed or saved for now. Free up some disk space and restart the game."; return false; } if (Guarded) sayLater = "The game started over, probably because of an update. Your previous save is in the folder BepInEx/StoryDays/deleted."; return true; }
    static Exception NeverNoProgress(Exception __exception, ref GameProgress __result)
    {
        if (__exception == null && __result != null || !Guarded || !File.Exists(Path.Combine(Application.dataPath, "Save.gs"))) return __exception; if (__exception is IOException || __exception is UnauthorizedAccessException) return __exception;   /* only not readable right now */ if (__exception != null && GoodFile(Path.Combine(Application.dataPath, "Save.gs"))) { saveLock = true; sayLater = "Your save couldn't be loaded, although the file is fine. Nothing is saved for now, so it stays as it is. Please restart the game, and turn off other mods if it happens again."; var z = FindAnyObjectByType<SaveData>(); __result = new GameProgress { GameVersion = z == null ? "" : z.GameVersion }; I.Logger.LogError("Loading the save failed, the file is fine: " + __exception); return null; } if (!KeepCopy("damaged save")) { saveLock = true; sayLater = "Your save is damaged and couldn't be copied. Nothing is saved until you restart the game. Free up some disk space first."; } var s = FindAnyObjectByType<SaveData>(); __result = new GameProgress { GameVersion = s == null ? "" : s.GameVersion }; I.Logger.LogError("The save was damaged and had no spare. A copy is kept and a new one is started."); if (!saveLock) Toast("CAREFUL", "Your save was damaged, so a new one was started. The old one is in the folder BepInEx/StoryDays/deleted."); return null;
    }
    // Closing crashes when a controller is reported after the game's code is gone: its controller library leaves a hidden window behind that still points there.
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string cls, string title); [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint pid); [DllImport("kernel32")] static extern uint GetCurrentProcessId();
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtrW(IntPtr w, int what, IntPtr to); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n); [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr m, string n);
    static List<IntPtr> LooseWindows() { var l = new List<IntPtr>(); IntPtr w = IntPtr.Zero; for (int k = 0; k < 50; k++) { w = FindWindowExW((IntPtr)(-3), w, "RewiredWDMWindow", null); if (w == IntPtr.Zero) break; uint pid; GetWindowThreadProcessId(w, out pid); if (pid == GetCurrentProcessId()) l.Add(w); } return l; }
    // Rarely the engine never gets to its end while closing: all its helpers run at full speed and the window stays. Everything is saved by then, so Windows itself ends the game if it is still there after a while. No code of the game or of this mod is needed for that any more.
    [DllImport("kernel32", SetLastError = true)] static extern bool CreateTimerQueueTimer(out IntPtr timer, IntPtr queue, IntPtr call, IntPtr with, uint first, uint again, uint how);
    static void EndForSure(uint after) { try { var end = GetProcAddress(GetModuleHandleW("kernel32.dll"), "TerminateProcess"); IntPtr t; if (end != IntPtr.Zero) I.W("closing: ends for sure in " + after / 1000 + " s=" + CreateTimerQueueTimer(out t, IntPtr.Zero, end, new IntPtr(-1), after, 0, 8)); } catch (Exception e) { I.Logger.LogError("Closing for sure: " + e.Message); } }
    static void LooseWindow() { try { var plain = GetProcAddress(GetModuleHandleW("user32.dll"), "DefWindowProcW"); if (plain == IntPtr.Zero) return; var l = LooseWindows(); foreach (var w in l) SetWindowLongPtrW(w, -4, plain); I.W("closing: windows made safe=" + l.Count); } catch (Exception e) { I.Logger.LogError("Closing: " + e.Message); } }

    // ------------------------------------------------------------ 2. rewards
    static bool Rewarded { get { return FixRewards.Value; } }
    static void CupMedals(TournamentEndScene __instance)
    {
        if (!Rewarded || Tourney.CurrentTourney == null) return; string n = Tourney.CurrentTourney.TourneyName, code = n == "Nomad Cup I" ? "NOMAD1" : n == "Nomad Cup II" ? "NOMAD2" : n == "Red Carnival Cup" ? "RED" : null; var x = Traverse.Create(__instance); if (code == null || !x.Field("win").GetValue<bool>()) return;
        AccessTools.Method(typeof(TournamentEndScene), "SetGallery").Invoke(__instance, new object[] { x.Field("VehicleIndex").GetValue<int>(), code }); I.W("medal given: " + code);
    }
    static void NightPrize(GameProgress Data)
    {
        if (!Rewarded || Data == null) return; var rank = Data.FindIten(Data.StoryFlags, "NR_Rank"); var last = Data.FindIten(Data.StoryFlags, "NRR_SpT"); var money = Data.FindIten(Data.StoryItens, "Money"); if (rank == null || last == null || money == null || last.unlocked || last.ammount <= 0 || rank.ammount < last.ammount) return;
        last.unlocked = last.notify = last.unChecked = true; money.ammount += 10000f; LoadingScreen.Messages.Add("Congratulations, you've completed the Night Races, earned: 10.000 L$"); I.W("last night race prize given");
    }
    // A stage finished for the first time gives resets, but the original marks it as finished first and then thinks it was not the first time.
    static void FirstClear(ref IEnumerator __result) { if (Rewarded) __result = FirstClearRun(__result); }
    static IEnumerator FirstClearRun(IEnumerator card)
    {
        ProgressIten stage = null, resets = null; float before = 0; bool open = false; var d = CharacterStageDetails.Current; if (d != null && SaveData.Data != null) { stage = SaveData.Data.FindIten(SaveData.Data.StoryItens, d.CurrentStageID); resets = SaveData.Data.FindIten(SaveData.Data.StoryItens, "Iten_Reset"); open = stage != null && resets != null && stage.ammount <= 0f && d.ResetsToGainOnComplete > 0; before = resets == null ? 0 : resets.ammount; }
        while (true) { bool more = card.MoveNext(); if (open && stage.ammount > 0f) { open = false; if (resets.ammount <= before) { resets.ammount += d.ResetsToGainOnComplete; LoadingScreen.Messages.Add("Got Reset!: " + d.ResetsToGainOnComplete + "x"); I.W("first clear: resets given=" + d.ResetsToGainOnComplete); } } if (!more) yield break; yield return card.Current; }
    }
    static void FairScores(ProvingGrounds __instance) { if (!Rewarded) return; __instance.StoryModeCompletionThreshold--; __instance.StoryModeCompletionThreshold2--; __instance.StoryModeCompletionThreshold3--; for (int i = 0; i < __instance.Unlockables.Count; i++) if (__instance.Unlockables[i] != null) __instance.Unlockables[i].value -= 0.5f; }   // "reach 100" now means 100, not 101
    static void FairUnlocks()
    {
        if (!Rewarded || SaveData.Data == null || StoryData.Instance == null || StoryData.Instance.StoryMode || ProvingGrounds.Progress == null) return; foreach (var k in new[] { "100:A_CR_BlueA", "150:A_CR_Haul", "200:A_CR_Corss", "300:A_CR_Centau" }) { var p = k.Split(':'); var i = ProvingGrounds.Progress.TotalScore >= int.Parse(p[0]) ? SaveData.Data.FindIten(SaveData.Data.Arcade, p[1]) : null; if (i != null && !i.unlocked) i.unlocked = i.unChecked = i.notify = true; }
    }
    static bool CarFirst(ProvingGrounds __instance) { return __instance.CarAnim.Count > 0 || __instance.Camera != null && __instance.Camera.Car != null; }   // it asks the camera for the car before the camera has one, and then again in every frame
    static bool chalMenu = true; static void ArcadeAttempts(ProvingGrounds __instance) { if (Rewarded && StoryData.Instance != null && !StoryData.Instance.StoryMode) __instance.Attempts = 15; }   // the limit belongs to the story; in arcade it is not even shown
    static void SaveMedals(ProvingGrounds __instance) { bool now = __instance.MenuMode; if (Rewarded && now && !chalMenu && ProvingGrounds.Progress != null) try { ProvingGrounds.SaveChallenges(ProvingGrounds.Progress); } catch (Exception e) { I.Logger.LogError("Challenges: " + e.Message); } chalMenu = now; }
    static void NoEmptyEntries(Dialog.LineAction action) { if (action == null) return; if (action.ToEnable != null && action.ToEnable.Any(q => q == null)) action.ToEnable = action.ToEnable.Where(q => q != null).ToArray(); if (action.ToDisable != null && action.ToDisable.Any(q => q == null)) action.ToDisable = action.ToDisable.Where(q => q != null).ToArray(); }

    // ------------------------------------------------------------ 3. small faults
    static bool Small { get { return On && FixSmall.Value; } }
    static bool ResultsButton(Rewired.Player p, string b) { return Small && b == "A" ? p.GetButtonDown(b) : p.GetButton(b); }   // the accelerator is the same button
    static void Halves(Harmony h) { try { h.Patch(AccessTools.Method(typeof(FinishUI), "ManagePayout"), transpiler: new HarmonyMethod(typeof(XFPerfFix), nameof(FullPay))); } catch (Exception e) { I.Logger.LogError("Fix payout: " + e.Message); } }
    static IEnumerable<CodeInstruction> FullPay(IEnumerable<CodeInstruction> code) { foreach (var i in code) { if (i.opcode == OpCodes.Ldc_R4 && (float)i.operand == 0.5f) { i.opcode = OpCodes.Call; i.operand = AccessTools.Method(typeof(XFPerfFix), nameof(PayShown)); } yield return i; } }
    static float PayShown() { return Small ? 1f : 0.5f; }
    static CarObjectInteraction finishCar; static float finishHull, finishFuel;
    static void HullAtFinish(CarPhysics car) { if (!Small || finishCar == null || finishCar.Car != car) return; car.Hull = Mathf.Max(car.Hull, finishHull); car.FuelAmmount = Mathf.Max(car.FuelAmmount, finishFuel); }
    static int MarkerIndex(float v) { int i = Mathf.FloorToInt(v), n = RaceManager.CurrentRaceManager == null ? 99 : RaceManager.CurrentRaceManager.CurrentCars.Count; return Small ? Mathf.Clamp(i - 1, 0, n - 1) : i; }
    // The list on the left asks for the own place or for the records of this track. Right after loading, the place can still be 0, and in practice the records may just have been changed for others: both were errors. It simply waits for the next time, half a second later.
    static readonly AccessTools.FieldRef<SideBarInfoUI, bool> sideLaps = Soft.Ref<SideBarInfoUI, bool>("RecordsMode"); static readonly AccessTools.FieldRef<SideBarInfoUI, int> sideStage = Soft.Ref<SideBarInfoUI, int>("StageIndex");
    static bool sideGuard = true; static bool SideReady(SideBarInfoUI __instance)
    {
        if (!sideGuard) return true; if (!sideLaps(__instance)) { var m = RaceManager.CurrentRaceManager; if (m == null || !m.Started) return m != null; var p = __instance.PlayerIndex ? m.Player2 : m.Player1; return p != null && p.GridPosition > 0; }
        var r = LapRecords.CurrentRecords; if (r == null || r.RecordLists == null) return false; int i = sideStage(__instance); if (i >= 0 && i < r.RecordLists.Count) return true; i = r.GetCurrentStageRecordsList(SceneManager.GetActiveScene().name); if (i < 0 || i >= r.RecordLists.Count) return false; sideStage(__instance) = i; return true;
    }
    // The markers over the cars ahead: the game counts on four cars at least, as its own races always have. With two others and in last place it looked for a fourth one, which was an error in every picture. Here: a marker for each of the two ahead, and none for a car that is not there.
    static readonly AccessTools.FieldRef<RaceManager, bool> introDone = Soft.Ref<RaceManager, bool>("CameraDone"), introOver = Soft.Ref<RaceManager, bool>("InitialEvents");
    static bool FewCars(RaceManager __instance)
    {
        var m = __instance; if (!m.Started || m.PlayerCar1 == null || m.CurrentCars == null) return true; int g = m.PlayerCar1.GridPosition, n = m.CurrentCars.Count; if (n == 0 || g < 2 || (g >= 3 ? Mathf.FloorToInt(Mathf.Lerp(3f, g, 0.8f)) : 1) < n) return true; if (!introDone(m) && !introOver(m)) return true;   // the camera of the start comes first
        for (int k = 0; k < 3 && k < m.CarIconsList.Count; k++) { var c = k < 2 && k < n ? m.CurrentCars[k] : null; bool on = !SplitScreenManager.SplitScreenOn && c != null && c.Instance != null && c.CarInteraction != m.PlayerCar1; if (on) { m.CarIconsList[k].CarPos = c.Instance.transform; m.CarIconsList[k].Name.text = c.CarName; } var o = m.CarIconsList[k].gameObject; if (o.activeSelf != on) o.SetActive(on); } return false;
    }
    static void HideThirdMarker(RaceManager __instance) { if (!Small || __instance.PlayerCar1 == null || __instance.PlayerCar1.GridPosition != 3 || __instance.CarIconsList == null || __instance.CarIconsList.Count < 3) return; var g = __instance.CarIconsList[2].gameObject; if (g.activeSelf) g.SetActive(false); }   // third place has only two cars ahead
    static readonly Dictionary<KeyCode, float> tapped = new Dictionary<KeyCode, float>(); static readonly KeyCode[] moveKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6 };
    static bool KeyTapped(KeyCode k) { return Small ? tapped.ContainsKey(k) : Input.GetKeyDown(k); }
    static void KeysUsed(SpecialMoves __instance) { if (__instance.Inp != null && __instance.Inp.Player) tapped.Clear(); }
    static readonly HashSet<int> taken = new HashSet<int>();
    static bool OncePerPickup(CharacterInteractions __instance, Collider col) { Collectable c; if (!Small || !col.CompareTag("Collectable") || __instance.Actions == null || __instance.Actions.Inp == null || !__instance.Actions.Inp.Player || !col.TryGetComponent(out c)) return true; return taken.Add(c.GetInstanceID()); }
    // Locking on remembers a place in a list that is made anew all the time, so it could jump to somebody else.
    static readonly AccessTools.FieldRef<CharacterInput, int> lockIndex = Soft.Ref<CharacterInput, int>("lockedtgtIndex"); static UnityEngine.Object lockedOn;
    static void KeepLock(CharacterInput __instance) { if (!Small || !__instance.Player || !__instance.LockedOn || lockedOn == null || __instance.NearTargets == null || __instance.NearTargets.Count == 0) return; for (int i = 0; i < __instance.NearTargets.Count; i++) if (__instance.NearTargets[i] == lockedOn) { lockIndex(__instance) = i; return; } __instance.LockedOn = false; lockedOn = null; }
    static void NoteLock(CharacterInput __instance) { if (__instance.Player) lockedOn = __instance.LockedOn ? __instance.CurrentTarget : null; }
    static readonly AccessTools.FieldRef<BossCamera, float> bossT = Soft.Ref<BossCamera, float>("t");
    static void BossStick(BossCamera __instance) { if (!Small || __instance.Target == null || __instance.Player == null || __instance.Player.Inp == null || __instance.Player.Inp.Inp == null) return; var p = __instance.Player.Inp.Inp; if (p.GetAxis("RightAnalogX") < -0.1f || p.GetAxis("RightAnalogY") < -0.1f) bossT(__instance) = __instance.UnlockDuration; }
    static readonly System.Reflection.MethodInfo fade = AccessTools.Method(typeof(CarWeatherEffects), "ManageFadeOfSound"); static readonly Action<CarWeatherEffects, AudioSource> fadeSound = Soft.Call<Action<CarWeatherEffects, AudioSource>>(fade);
    static void SurfaceSounds(CarWeatherEffects __instance) { var c = __instance.Car; if (!Small || c == null || c.AttachedCamera == null || fadeSound == null || c.Grounded && c.IsPlayer) return; fadeSound(__instance, __instance.WaterSound); fadeSound(__instance, __instance.SandSound); fadeSound(__instance, __instance.DirtSound); fadeSound(__instance, __instance.SnowSound); fadeSound(__instance, __instance.GrassSound); }
    static int lapShown = -1;
    static void LapCount(CarUI __instance) { var o = __instance.Obj; if (o != null && (!netRace || netTrain) && (o.MaxLaps > 900 || practice && o.MaxLaps >= 99) && __instance.Lap != null) { /* a drive without an end has no "of 9999" and, alone, no place either */ if (o.Race_Lap != lapShown || __instance.Lap.text.Contains("/")) { lapShown = o.Race_Lap; __instance.Lap.text = roamOn ? "" : (o.Race_Lap + 1).ToString(); } if (o.MaxRacers <= 1 && __instance.RacePosition != null) __instance.RacePosition.text = ""; return; } if (Small && o != null && o.MaxLaps > 0 && o.Race_Lap >= o.MaxLaps && __instance.Lap != null) __instance.Lap.text = o.MaxLaps + "/" + o.MaxLaps; }
    // Split screen looks for player 1 only at the moment it finds player 2. In a cup, whoever has more points is put on the grid later.
    static bool BothPlayers(SplitScreenManager __instance)
    {
        var m = __instance.Manager; if (!Small || SplitScreenManager.SplitScreenOn || m == null || m.CurrentCars == null) return true; var two = m.CurrentCars.FirstOrDefault(q => q.PlayerID == 1); if (two == null) return true; var one = m.CurrentCars.FirstOrDefault(q => q.PlayerID == 0 && q.CarInput != null && !q.CarInput.IsAi); if (one == null) return m.InitialCounter > 5f;   // gives up waiting after a while
        m.Player1 = m.PlayerCar1 = one.CarInteraction; m.Player2 = m.PlayerCar2 = two.CarInteraction; return true;
    }
    static void PlayerDamage(CarPhysics __instance, ref float HullDamageMulti) { if (Small && HullDamageMulti > 1f && SplitScreenManager.SplitScreenOn && __instance.IsPlayer) HullDamageMulti = 1f; }   // meant for the computer's cars

    // Every frame: things that only have to be noticed.
    static void WatchGame()
    {
        WatchDirectX(); WatchLine(); WatchSection(); WatchGhost(); NextStanding(); WatchBoard(); WatchInputs();
        if (!menuOpen) foreach (var k in moveKeys) if (Input.GetKeyDown(k)) tapped[k] = Time.unscaledTime; if (tapped.Count > 0) foreach (var k in moveKeys) { float at; if (tapped.TryGetValue(k, out at) && Time.unscaledTime - at > 0.2f) tapped.Remove(k); }
        var m = RaceManager.CurrentRaceManager; if (m == null || m.PlayerCar1 == null) return; var me = m.PlayerCar1; if (me.RaceComplete && finishCar != me && me.Car != null) { finishCar = me; finishHull = me.Car.Hull; finishFuel = me.Car.FuelAmmount; }
        if (Small && me.PosWarning == null && NextPos.PosPlayer1 != null && !SplitScreenManager.SplitScreenOn) me.PosWarning = NextPos.PosPlayer1;   // the popup for a new place is not there yet when the first cars appear
        WatchAutopilot(m, me);
    }

    // ------------------------------------------------------------ autopilot
    static bool autopilot, autoDriving; static CarObjectInteraction autoCar; static int autoLevel = 3; static float ownSkill, ownBoost; static bool ownSkilled; static float setSkill, setBoost; static bool ownAttack, ownBand; static float ownAccel, ownTurn; static AirstreamEffect[] ownAir = new AirstreamEffect[0];
    static readonly System.Reflection.MethodInfo findPlace = AccessTools.Method(typeof(CarInput), "GetSplinePos"); static readonly AccessTools.FieldRef<CarInput, bool> canBoost = Soft.Ref<CarInput, bool>("boostingAvailable"), boostWaits = Soft.Ref<CarInput, bool>("boostCoolingDown"); static readonly AccessTools.FieldRef<CarInput, List<float>> lastTurns = Soft.Ref<CarInput, List<float>>("turningholder");
    // The game stops treating a car as the player's while the computer drives it: no results screen at the finish, no lap times, none of the car options.
    // With the autopilot on, the car counts as a computer driver for a moment in every step, and exactly then it boosts: the view did not widen and the flash was missing.
    static void MineBoosts(CarPhysics __instance) { if (autoDriving && autoCar != null && autoCar.Car == __instance) __instance.IsPlayer = true; }
    static void StillMine(CarInput __instance) { if (autoDriving && autoCar != null && autoCar.Inp == __instance && __instance.IsAi && __instance.Car != null) { __instance.Car.IsPlayer = true; __instance.AccelModifier = __instance.TurningModifier = 1f; } }
    static void TakeWheel(CarInput inp)
    {
        ownAttack = inp.Agressive; ownBand = inp.UseRubberBandaid; ownAccel = inp.AccelModifier; ownTurn = inp.TurningModifier; ownAir = inp.GetComponentsInChildren<AirstreamEffect>().Where(q => q.gameObject.activeSelf).ToArray(); inp.Agressive = inp.UseRubberBandaid = false; inp.RB_FinalMultiplier = 1f; inp.AccelModifier = inp.TurningModifier = 1f; inp.Accelerate = true; if (lastTurns(inp) != null) lastTurns(inp).Clear(); canBoost(inp) = !inp.Car.Boosting; boostWaits(inp) = inp.Car.Boosting;
        if (inp.Path != null && inp.PathLow != null) { findPlace.Invoke(inp, null); if (!inp.startedGetSplinePosInvoke) { inp.startedGetSplinePosInvoke = true; inp.InvokeRepeating("GetSplinePos", inp.SplinePathCheckFrequency, inp.SplinePathCheckFrequency); } }   // without this it aims at the middle of the world for up to half a second
    }
    static void GiveWheel(CarInput inp)
    {
        inp.CancelInvoke("GetSplinePos"); inp.startedGetSplinePosInvoke = false; inp.Agressive = ownAttack; inp.UseRubberBandaid = ownBand; inp.AccelModifier = ownAccel; inp.TurningModifier = ownTurn; inp.RB_FinalMultiplier = 1f; inp.Ai_Boosting = inp.Ai_Spin = false; inp.StrafeInput = 0; inp.Car.RecieveingInput = Vector2.zero; foreach (var a in ownAir) if (a != null) a.gameObject.SetActive(true);   // the air stream effect switches itself off for good when it sees a computer driver
    }   // autoLevel: the same levels as for the other racers
    static void AutoSkill(CarInput inp) { float d = levelValue[Mathf.Clamp(autoLevel, 1, levelValue.Length - 1)]; setSkill = d; setBoost = ownBoost * d; inp.PilotSkill = d; inp.Skilled = d >= 1f; inp.Car.BoostMultiplier = setBoost; }
    static void WatchAutopilot(RaceManager m, CarObjectInteraction me)
    {
        var inp = me.Inp; if (inp == null) return; if (autoDriving && autoCar != me) autoDriving = false; if (autopilot && roamOn) { autopilot = false; Toast("NOT HERE", "There is no line to follow on this map."); } bool want = autopilot && inp.Inp != null && m.Started && !me.RaceComplete && !me.Disqualified && !SplitScreenManager.SplitScreenOn;
        if (want && !autoDriving) { ownSkill = inp.PilotSkill; ownBoost = inp.Car.BoostMultiplier; ownSkilled = inp.Skilled; AutoSkill(inp); TakeWheel(inp); inp.IsAi = true; if (m.RaceTime > 12f) inp.RaceManagerModifier = 1f; if (!inp.IsInvoking("FakeUpdate")) inp.InvokeRepeating("FakeUpdate", 0.05f, Mathf.Max(0.02f, inp.FakeUpdateRepeatRate)); autoDriving = true; autoCar = me; carCheated = true; I.W("autopilot on"); }
        else if (!want && autoDriving) { autoDriving = false; if (!me.RaceComplete) { inp.CancelInvoke("FakeUpdate"); inp.IsAi = false; GiveWheel(inp); inp.PilotSkill = ownSkill; inp.Skilled = ownSkilled; if (Mathf.Approximately(inp.Car.BoostMultiplier, setBoost)) inp.Car.BoostMultiplier = ownBoost; } I.W("autopilot off"); }
    }
    static bool Drives(CarInput c) { return c != null && (!c.IsAi || autoDriving && autoCar != null && autoCar.Inp == c); }
}
