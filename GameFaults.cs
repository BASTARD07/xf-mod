using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

// More faults of the game itself, found by reading its code: money taken for nothing, prices that are not shown, buttons that count twice, and work done anew in every frame. All part of "Small fixes". Nothing here changes how the game drives or how strong anybody is.
public partial class XFPerfFix
{
    static readonly AccessTools.FieldRef<GarageMenu, ProgressIten> gaMoney = Soft.Ref<GarageMenu, ProgressIten>("progMoney"), gaHull = Soft.Ref<GarageMenu, ProgressIten>("progHull"), gaFuel = Soft.Ref<GarageMenu, ProgressIten>("progFuel"); static readonly AccessTools.FieldRef<GarageMenu, float> gaPrice = Soft.Ref<GarageMenu, float>("totalPrice");
    static readonly AccessTools.FieldRef<InterludeMenu, ProgressIten> inMoney = Soft.Ref<InterludeMenu, ProgressIten>("prog_money"), inHull = Soft.Ref<InterludeMenu, ProgressIten>("prog_hull"), inFuel = Soft.Ref<InterludeMenu, ProgressIten>("prog_fuel"); static readonly AccessTools.FieldRef<InterludeMenu, float> inPrice = Soft.Ref<InterludeMenu, float>("totalPrice");
    static readonly AccessTools.FieldRef<NogoMenu, ProgressIten> noMoney = Soft.Ref<NogoMenu, ProgressIten>("vxp_amm"); static readonly AccessTools.FieldRef<NogoMenu, int> noShown = Soft.Ref<NogoMenu, int>("vxp_display"); static readonly AccessTools.FieldRef<RaceManager, bool> gridBusy = Soft.Ref<RaceManager, bool>("PolePositionRunning");
    struct Bill { public bool known, main; public float hull, fuel, price; }

    // A place puts its light back when it is cleared away, but its lamp can already be gone by then: an error on leaving some tracks.
    static bool LightGone(AmbientTransition __instance) { return __instance.Sun != null && __instance.Volume != null; }
    // The proving grounds save their scores and hand out rewards while they are cleared away. By then practice can already be over.
    static readonly HashSet<int> groundsOnTrial = new HashSet<int>(); static void GroundsStart(ProvingGrounds __instance) { if (practice || netRace) groundsOnTrial.Add(__instance.GetInstanceID()); } static bool GroundsEnd(ProvingGrounds __instance) { return !groundsOnTrial.Remove(__instance.GetInstanceID()); }

    static void SetupGameFaults(Harmony h)
    {
        I.Patch(h, typeof(AmbientTransition), "OnDestroy", nameof(LightGone), null);
        I.Patch(h, typeof(ProvingGrounds), "Start", nameof(GroundsStart), null); I.Patch(h, typeof(ProvingGrounds), "OnDestroy", nameof(GroundsEnd), null);
        I.Patch(h, typeof(GarageMenu), "Update", nameof(GarageBefore), nameof(GarageAfter)); I.Patch(h, typeof(InterludeMenu), "Update", nameof(RepairBefore), nameof(RepairAfter));
        var price = AccessTools.GetDeclaredMethods(typeof(NogoMenu)).FirstOrDefault(q => q.Name.Contains("g__SetUpgradeValue")); if (price != null) try { h.Patch(price, postfix: new HarmonyMethod(typeof(XFPerfFix), nameof(LastPrice))); } catch (Exception e) { I.Logger.LogError("Last upgrade: " + e.Message); }
        I.Patch(h, typeof(NogoMenu), "Update", null, nameof(CounterArrives)); I.Patch(h, typeof(CharacterInteractions), "OnTriggerStay", nameof(TalkOnce), null); I.Patch(h, typeof(CharacterCamera), "LateUpdate", nameof(InvertBefore), nameof(InvertAfter));
        I.Patch(h, typeof(CharacterCardsInfo), "StartSceneTransition", null, nameof(FadeStarts)); I.Patch(h, typeof(InputDevice), "CheckController", null, nameof(UnknownPad));
        Action<Type, string, string> change = (t, m, by) => { try { h.Patch(AccessTools.Method(t, m), transpiler: new HarmonyMethod(typeof(XFPerfFix), by)); } catch (Exception e) { I.Logger.LogError(t.Name + "." + m + ": " + e.Message); } };
        foreach (var m in new[] { "OnTriggerEnter", "OnTriggerExit" }) change(typeof(LocalParticle), m, nameof(SecondIsOne)); change(typeof(CallendarScreen), "Update", nameof(NotPastTheEnd)); foreach (var t in new[] { typeof(CarWeatherEffects), typeof(CarObjectInteraction), typeof(PlayerAudio), typeof(CarPhysics) }) foreach (var m in AccessTools.GetDeclaredMethods(t).Where(q => q.Name == "FixedUpdate" || q.Name == "Update")) change(t, m.Name, nameof(KeptTags));
        try { h.Patch(AccessTools.Method(typeof(RaceManager), "SetRacersGridPosition"), finalizer: new HarmonyMethod(typeof(XFPerfFix), nameof(OrderGoesOn))); } catch (Exception e) { I.Logger.LogError("Race order: " + e.Message); }
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded += s => keptTags.Clear(); if (!testRun && !I.manual) Debug.unityLogger.filterLogType = LogType.Warning;   // the game writes notes for its author, some of them in every physics step
    }

    // The thirteenth part on a page of the garage has the same number as "refuel and repair" on the main page, and paid for that as well.
    static void GarageBefore(GarageMenu __instance, out Bill __state) { __state = new Bill(); if (!Small || gaMoney(__instance) == null || gaHull(__instance) == null || gaFuel(__instance) == null) return; __state = new Bill { known = true, main = __instance.MainMenu == null || __instance.MainMenu.activeSelf, hull = gaHull(__instance).ammount, fuel = gaFuel(__instance).ammount, price = gaPrice(__instance) }; }
    static void GarageAfter(GarageMenu __instance, Bill __state) { var s = __state; if (!s.known || s.main || s.hull >= 1f && s.fuel >= 1f || gaHull(__instance).ammount < 1f || gaFuel(__instance).ammount < 1f) return; gaHull(__instance).ammount = s.hull; gaFuel(__instance).ammount = s.fuel; gaMoney(__instance).ammount += s.price; I.W("garage: a repair nobody asked for was taken back"); }
    // Before a race of the story every press on "repair" costs money again, even with a car that is whole and full.
    static void RepairBefore(InterludeMenu __instance, out Bill __state) { __state = new Bill(); if (!Small || __instance.Index != 0 || inMoney(__instance) == null || inHull(__instance) == null || inFuel(__instance) == null) return; __state = new Bill { known = inHull(__instance).ammount >= 1f && inFuel(__instance).ammount >= 1f, price = inMoney(__instance).ammount }; }
    static void RepairAfter(InterludeMenu __instance, Bill __state) { if (__state.known && inMoney(__instance).ammount < __state.price && __instance.Index == 0) inMoney(__instance).ammount = __state.price; }
    // The last step of two upgrades said "MAX" although it could still be bought.
    static void LastPrice(NogoMenu __instance)
    {
        if (!Small || SaveData.Data == null) return; var names = new[] { "Shell_HP", "Shell_AP" }; for (int i = 0; i < 2 && i < __instance.Upgrades_Itens.Length; i++) { var have = SaveData.Data.FindIten(SaveData.Data.StoryItens, names[i]); var u = __instance.Upgrades_Itens[i]; var at = u == null ? null : u.transform.Find("cost"); if (have == null || at == null || (int)have.ammount != u.Integers.Count - 1) continue; at.GetComponent<Text>().text = u.Integers[(int)have.ammount] + " VXP"; }
    }
    // The counter in the shop stopped a little short of the real sum.
    static int counterWas = -1; static void CounterArrives(NogoMenu __instance) { var m = noMoney(__instance); if (!Small || m == null) return; int want = (int)m.ammount, now = noShown(__instance); if (now != want && now == counterWas) noShown(__instance) = now += Math.Sign(want - now); counterWas = now; }

    // The press that closes a conversation is still held when the game asks whether to start one, so the talk began again.
    static bool talkHeld; static void WatchTalk() { WatchFade(); if (TextBox.Instance != null && TextBox.Instance.gameObject.activeInHierarchy) { talkHeld = true; return; } if (talkHeld && Rewired.ReInput.isReady && !Rewired.ReInput.players.GetPlayer(0).GetButton("B")) talkHeld = false; }
    static void TalkOnce(CharacterInteractions __instance) { if (Small && talkHeld && __instance.Actions != null && __instance.Actions.Inp != null) __instance.Actions.Inp.JDashHold = false; }

    // "Invert camera" was only read in the car.
    static void InvertBefore(CharacterCamera __instance, out Vector2 __state) { __state = new Vector2(__instance.CamX_Sensitivity, __instance.CamY_Sensitivity); if (!Small || OptionsMenu.CurrentSettings == null) return; if (OptionsMenu.CurrentSettings.InvertX) __instance.CamX_Sensitivity *= -1; if (OptionsMenu.CurrentSettings.InvertY) __instance.CamY_Sensitivity *= -1; }
    static void InvertAfter(CharacterCamera __instance, Vector2 __state) { __instance.CamX_Sensitivity = __state.x; __instance.CamY_Sensitivity = __state.y; }
    // The fade between two places on foot counted pictures instead of time: shorter with more FPS, long on a slow computer.
    static CharacterCardsInfo fadeOf; static float fadeAt; static void FadeStarts(CharacterCardsInfo __instance) { fadeOf = __instance; fadeAt = -1; }
    static void WatchFade() { if (ReferenceEquals(fadeOf, null)) return; if (fadeOf == null || !fadeOf.enabled) { fadeOf = null; return; } float now = fadeOf.TransitionCounter; if (Small && fadeAt >= 0.12f && Mathf.Abs(now - fadeAt - Time.fixedDeltaTime) < 0.0005f) fadeOf.TransitionCounter = now = fadeAt + Mathf.Min(Time.deltaTime, 0.1f); fadeAt = now; }
    // A controller the game does not know by name was treated as whatever was used before, such as a keyboard.
    static void UnknownPad() { if (!Small || !Rewired.ReInput.isReady || InputDevice.CurrentControllerType != InputDevice.Device.Keyboard) return; var c = Rewired.ReInput.players.GetPlayer(0).controllers.GetLastActiveController(); if (c == null || c.type != Rewired.ControllerType.Joystick) return; InputDevice.CurrentControllerType = InputDevice.Device.XboxController; try { var e = AccessTools.Field(typeof(InputDevice), "ControllerChanged"); var go = e == null ? null : e.GetValue(null) as Delegate; if (go != null) go.DynamicInvoke(); } catch (Exception x) { I.Logger.LogWarning("Controller: " + x.Message); } }
    // The race order is worked out beside the game. If that ever fails, it was never asked again for the rest of the race.
    static Exception OrderGoesOn(RaceManager __instance, Exception __exception) { if (__exception != null) gridBusy(__instance) = false; return null; }

    // Player two has the number 1, not 2: the weather of a place never reached the second half of the screen.
    static IEnumerable<CodeInstruction> SecondIsOne(IEnumerable<CodeInstruction> code) { foreach (var i in code) { if (i.opcode == OpCodes.Ldc_I4_2) i.opcode = OpCodes.Ldc_I4_1; yield return i; } }
    // In the last days of the calendar it read one day behind the end, and the day itself never began.
    static IEnumerable<CodeInstruction> NotPastTheEnd(IEnumerable<CodeInstruction> code) { bool count = false; foreach (var i in code) { if (count && (i.opcode == OpCodes.Bgt || i.opcode == OpCodes.Bgt_S)) i.opcode = i.opcode == OpCodes.Bgt ? OpCodes.Bge : OpCodes.Bge_S; count = i.operand is System.Reflection.MethodInfo && ((System.Reflection.MethodInfo)i.operand).Name == "get_Count"; yield return i; } }
    // Asking a thing for its tag makes a new piece of text every time, and the cars asked up to fifteen times in every physics step.
    static readonly Dictionary<Component, string> keptTags = new Dictionary<Component, string>(); static string KeptTag(Component c) { string t; if (keptTags.TryGetValue(c, out t)) return t; if (keptTags.Count > 4000) keptTags.Clear(); return keptTags[c] = c.tag; }
    static IEnumerable<CodeInstruction> KeptTags(IEnumerable<CodeInstruction> code) { var tag = AccessTools.PropertyGetter(typeof(Component), "tag"); foreach (var i in code) { if (i.Calls(tag)) { i.opcode = OpCodes.Call; i.operand = AccessTools.Method(typeof(XFPerfFix), nameof(KeptTag)); } yield return i; } }
}
