using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

// Fixes for bugs in the game's own code that have nothing to do with graphics.
public partial class XFPerfFix
{
    internal static ConfigEntry<bool> SafeSaves, KeepRecords, SmoothCloth;

    static void SetupBugFixes(ConfigFile cfg, Harmony h)
    {
        SafeSaves = cfg.Bind("Bug fixes", "SafeSaves", true, "Writes every save completely before replacing the old one, and keeps the previous one as a spare. The original could lose everything if the game stopped while saving.");
        KeepRecords = cfg.Bind("Bug fixes", "KeepTimeTrialRecords", true, "Saves a time trial record at once. The original forgot it when you chose Restart.");
        SmoothCloth = cfg.Bind("Bug fixes", "SmoothCloth", true, "Moves jackets, hair and other loose parts on every frame. The original did it at a fixed rate, which made them jitter at high frame rates.");
        I.Patch(h, typeof(DynamicBone), "OnEnable", null, nameof(ClothOn));
        I.Patch(h, typeof(RaceManager), "InstantiateRace", nameof(PracticeLineup), null);
        int n = 0; var swap = new HarmonyMethod(typeof(XFPerfFix), nameof(SwapFileCalls));
        foreach (var m in new[] { "SaveData:SaveProgress", "SaveData:LoadProgress", "LapRecords:SaveRecords", "LapRecords:LoadRecords", "ProvingGrounds:SaveChallenges", "ProvingGrounds:LoadChallenges", "OptionsMenu:SaveSettings", "OptionsMenu:LoadSettings", "GraphicsEditor:SaveGraphicsSettings", "GraphicsEditor:LoadGraphicsSettings" })
            try { int had = swappedWrites; var t = AccessTools.Method(m); if (t != null) { h.Patch(t, transpiler: swap); n++; } if (swappedWrites > had) held.Add(m); } catch (Exception e) { I.Logger.LogError("Safe saves, " + m + ": " + e.Message); }
        foreach (var t in AccessTools.GetDeclaredMethods(typeof(ProvingGrounds)).Where(q => q.Name.Contains("g__LoadArcade"))) try { h.Patch(t, transpiler: swap); n++; } catch (Exception e) { I.Logger.LogError("Safe saves, challenges: " + e.Message); }
        I.Logger.LogInfo("Safe saves: " + n + " places, " + swapped + " file calls");
        if (!SavesHeld) I.Logger.LogError("Practice is off: this version of the game saves in another way than the mod knows."); FinishSaves();
        I.Patch(h, typeof(LapRecords), "AddRecord", null, nameof(AfterRecord));
        // The game writes hundreds of notes while playing. Finding out where each came from is slow and only useful for errors.
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
    }
    static void AfterRecord(bool __runOriginal) { if (KeepRecords.Value && __runOriginal) try { LapRecords.SaveRecords(); } catch (Exception e) { I.Logger.LogError("Record: " + e.Message); } }   // a record that was refused writes nothing

    // The jacket used mode 1: worked out only on frames with a physics step (60 per second), while the animation redraws it on every frame. Above 60 FPS it flips between the two.
    // Mode 0 and 2 also run at a fixed rate. Mode 3 updates every frame, scaled to its length.
    static readonly Dictionary<DynamicBone, DynamicBone.UpdateMode> cloth = new Dictionary<DynamicBone, DynamicBone.UpdateMode>();
    static void ClothOn(DynamicBone __instance)
    {
        DynamicBone.UpdateMode was; if (!cloth.TryGetValue(__instance, out was)) { foreach (var dead in cloth.Keys.Where(q => q == null).ToList()) cloth.Remove(dead); cloth[__instance] = was = __instance.m_UpdateMode; }
        __instance.m_UpdateMode = SmoothCloth.Value && !(was == DynamicBone.UpdateMode.AnimatePhysics && AnimatesWithPhysics(__instance)) ? DynamicBone.UpdateMode.Default : was;
    }
    static bool AnimatesWithPhysics(DynamicBone d) { var a = d.GetComponentInParent<Animator>(); return a != null && (int)a.updateMode == 1; }
    static void ApplyCloth() { foreach (var c in cloth.Keys.Where(q => q != null).ToList()) ClothOn(c); }
    System.Collections.IEnumerator ClothTest()
    {
        var me = FindObjectsByType<CharacterBasicActions>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(q => q.Inp != null && q.Inp.Player); var mine = me.transform.root.GetComponentsInChildren<DynamicBone>();
        W("  CLOTH parts=" + mine.Length + " " + string.Join("; ", mine.Take(6).Select(q => q.name + " mode was " + cloth[q] + " rate=" + q.m_UpdateRate)) + " | body interpolation=" + me.rigid.interpolation + " animator=" + (me.anim == null ? "-" : me.anim.updateMode.ToString()));
        var tips = new List<Transform>(); foreach (var d in mine) { var t = d.m_Root != null ? d.m_Root : d.m_Roots != null && d.m_Roots.Count > 0 ? d.m_Roots[0] : null; while (t != null && t.childCount > 0) t = t.GetChild(0); if (t != null) tips.Add(t); }
        bool keep = SmoothCloth.Value; int cap = Application.targetFrameRate, uk = UpscalerKind.Value; UpscalerKind.Value = 1;
        foreach (int fps in new[] { 60, 1000 }) foreach (bool smooth in new[] { false, true })
        {
            SmoothCloth.Value = smooth; ApplyCloth(); Application.targetFrameRate = fps; yield return new WaitForSecondsRealtime(1f);
            foreach (bool run in new[] { false, true })
            {
                testForward = run; yield return new WaitForSecondsRealtime(0.5f); var a = new Vector3[tips.Count]; var b = new Vector3[tips.Count]; double shake = 0; int n = 0; float t0 = Time.unscaledTime;
                while (Time.unscaledTime - t0 < 1.2f) { yield return new WaitForEndOfFrame(); for (int i = 0; i < tips.Count; i++) { var p = me.Skin.InverseTransformPoint(tips[i].position); if (n > 1) { var v1 = b[i] - a[i]; var v2 = p - b[i]; if (Vector3.Dot(v1, v2) < 0) shake += Mathf.Min(v1.magnitude, v2.magnitude); } a[i] = b[i]; b[i] = p; } n++; }
                W("  CLOTH cap " + fps + " " + (smooth ? "smooth" : "original") + (run ? " running" : " standing") + ": " + (n / 1.2f).ToString("F0") + " fps, back-and-forth shake per second=" + (shake / 1.2 * 1000 / Math.Max(1, tips.Count)).ToString("F2"));
            }
            testForward = false;
        }
        SmoothCloth.Value = keep; ApplyCloth(); Application.targetFrameRate = cap; UpscalerKind.Value = uk;
    }

    static int swapped, swappedWrites; static readonly HashSet<string> held = new HashSet<string>(); static bool SavesHeld { get { return held.Contains("SaveData:SaveProgress") && held.Contains("ProvingGrounds:SaveChallenges"); } }   // without these two, practice would write into the real story
    static IEnumerable<CodeInstruction> SwapFileCalls(IEnumerable<CodeInstruction> code)
    {
        var w = AccessTools.Method(typeof(File), "WriteAllText", new[] { typeof(string), typeof(string) }); var r = AccessTools.Method(typeof(File), "ReadAllText", new[] { typeof(string) });
        foreach (var i in code) { if (i.Calls(w)) { i.operand = AccessTools.Method(typeof(XFPerfFix), nameof(SafeWrite)); swapped++; swappedWrites++; } else if (i.Calls(r)) { i.operand = AccessTools.Method(typeof(XFPerfFix), nameof(SafeRead)); swapped++; } yield return i; }
    }
    static bool Looks(string t) { if (string.IsNullOrEmpty(t)) return false; t = t.Trim(); return t.Length > 2 && t[0] == '{' && t[t.Length - 1] == '}'; }
    // A story save has to be readable as one, not only to begin and end with brackets: one cut off behind an inner bracket looked fine.
    static bool Fine(string path, string t) { if (!Looks(t)) return false; if (!Path.GetFileName(path).StartsWith("Save.gs")) try { JsonUtility.FromJson<AnyFile>(t); return true; } catch { return false; } try { return JsonUtility.FromJson<GameProgress>(t) != null; } catch { return false; } }
    [Serializable] class AnyFile { public int nothing = 0; }
    static bool saveLock; static int savesDone;
    static string sayLater, sayTitle = "CAREFUL"; static void SayLater() { if (sayLater == null) { if (XFGate.Copied == null) return; sayLater = "Your save and settings were copied to " + XFGate.Copied + ". Please keep a copy of your own as well."; sayTitle = "SAVE COPIED"; XFGate.Copied = null; } Toast(sayTitle, sayLater); sayTitle = "CAREFUL"; toastUntil = Time.unscaledTime + 14f; sayLater = null; }   // what happened before there was anything to read it on
    // Practice started from the quick menu never touches progress: the proving grounds switch themselves to story mode.
    static bool practice;
    internal static void SafeWrite(string path, string text)
    {
        if ((practice || readingDays && sharedHeld) && (Path.GetFileName(path).StartsWith("Save") || Path.GetFileName(path).StartsWith("ChalProgress"))) { I.W("practice: not saving " + Path.GetFileName(path)); return; }
        if (saveLock && path.StartsWith(Application.dataPath)) { I.Logger.LogWarning("Not saved, to protect the damaged save: " + Path.GetFileName(path)); return; }
        if (!I.manual) KeepDay(path, text);
        if (!SafeSaves.Value) { File.WriteAllText(path, text); return; }
        if (!Looks(text)) { I.Logger.LogError("Refused to save an empty " + Path.GetFileName(path) + ", the old one is kept"); return; }
        // The good save is only touched once the new one is completely on the disk. If anything goes wrong before that, the old one simply stays.
        string fresh = path + ".new", spare = path + ".spare"; try
        {
            File.WriteAllText(fresh, text); ToDisk(fresh); string check = File.ReadAllText(fresh); if (!Fine(path, check) || check.Length != text.Length) throw new IOException("the new save was not written completely");
            if (!GoodFile(path)) { if (File.Exists(path)) File.Delete(path); File.Move(fresh, path); }
            else try { File.Replace(fresh, path, spare); }
                catch (Exception e)
                {   // the spare cannot be written: save without one, that is still better than not at all
                    bool done = false; try { File.Replace(fresh, path, null); done = true; } catch { } I.Logger.LogWarning("Safe save " + (done ? "without a spare: " : "step by step: ") + e.Message);
                    if (!done)
                    {   // some drives and folders do not allow swapping two files: step by step then, with the spare as the way back
                        File.Copy(path, spare, true); if (!GoodFile(spare)) throw; try { File.Copy(fresh, path, true); if (!GoodFile(path)) throw new IOException("the save was not copied completely"); } catch { File.Copy(spare, path, true); throw; } File.Delete(fresh);
                    }
                }
            if (Path.GetFileName(path) == "Save.gs") { savedAt = Time.unscaledTime; savesDone++; }
        }
        catch (Exception e)
        {   // no exception leaves here: the original stopped for good on its loading screen
            I.Logger.LogError("Could not save " + Path.GetFileName(path) + ": " + e.Message); bool good = GoodFile(path); if (!good) try { File.WriteAllText(path, text); good = GoodFile(path); } catch (Exception again) { I.Logger.LogError("Nor the normal way: " + again.Message); }
            Toast("CAREFUL", "Could not save " + Path.GetFileName(path) + (good ? ", the last save is kept" : "") + ". Is the disk full, or the folder protected?");
        }
    }
    static bool GoodFile(string path) { try { return File.Exists(path) && Fine(path, File.ReadAllText(path)); } catch { return File.Exists(path); } }   // cannot be read right now: better treated as good than overwritten
    internal static string SafeRead(string path)
    {
        string t = null; Exception bad = null; for (int k = 0; k < 20; k++) { bad = null; try { t = File.ReadAllText(path); break; } catch (Exception e) { bad = e; if (!File.Exists(path)) break; System.Threading.Thread.Sleep(50); } }   // in use by another program for a moment, such as a virus scanner: wait for it rather than take an older save
        if (bad == null && (!SafeSaves.Value || Fine(path, t))) return t;
        if (SafeSaves.Value) foreach (var other in new[] { path + ".new", path + ".spare" }) try { if (!File.Exists(other)) continue; string s = File.ReadAllText(other); if (Fine(path, s))
        {
            string name = Path.GetFileName(path); bool shut = bad != null && File.Exists(path), game = name.StartsWith("Save") || name.StartsWith("ChalProgress"); I.Logger.LogWarning(name + (shut ? " cannot be opened, using " : " was damaged, using ") + Path.GetFileName(other));
            if (shut && game) { saveLock = true; sayLater = "Another program is using " + name + ", so an older copy is loaded and nothing is saved. Close that program and restart the game."; }   // the real save may be newer: it must not be written over
            else { Toast("CAREFUL", name + (shut ? " cannot be opened, so the copy from before it is used." : " was damaged, so the copy from before it is used.")); if (bad == null) { try { File.Copy(path, path + ".damaged", true); } catch (Exception e) { I.Logger.LogWarning("Keeping the damaged file: " + e.Message); } try { File.Copy(other, path, true); } catch (Exception e) { I.Logger.LogWarning("Putting the good copy in place: " + e.Message); if (game) { saveLock = true; sayLater = "The good copy of " + name + " could not be put in place, so nothing is saved for now. Close other programs that use the game's files and restart the game."; } } } }   // the next save writes over the ".new" file, which may be the only good one
            return s;
        } } catch { }
        if (bad != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(bad).Throw(); return t;
    }
    // The game stopped exactly between taking the old file away and putting the new one there: the new one is complete, so it only has to be put in place.
    static void FinishSaves() { if (File.Exists(CampNote)) return; /* a change of the campaign is finished first, and brings its own files */ try { foreach (var f in Directory.GetFiles(Application.dataPath, "*.gs.new")) { string to = f.Substring(0, f.Length - 4); if (!File.Exists(to) && GoodFile(f)) { File.Move(f, to); I.Logger.LogWarning("Finished an interrupted save: " + Path.GetFileName(to)); } } foreach (var f in Directory.GetFiles(Application.dataPath, "*.gs.spare")) { string to = f.Substring(0, f.Length - 6); if (!File.Exists(to) && GoodFile(f)) { File.Copy(f, to); I.Logger.LogWarning("Missing save put back from its spare: " + Path.GetFileName(to)); if (Path.GetFileName(to) == "Save.gs") sayLater = "Your save was missing, so the copy from before it is used."; } } } catch (Exception e) { I.Logger.LogError("Interrupted save: " + e.Message); } }
    static string SaveTest()
    {
        string p = Path.Combine(BepInEx.Paths.CachePath, "savetest.gs"); foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        SafeWrite(p, "{\"a\":1}"); SafeWrite(p, "{\"a\":2}"); bool two = File.ReadAllText(p) == "{\"a\":2}" && File.ReadAllText(p + ".spare") == "{\"a\":1}";
        SafeWrite(p, ""); SafeWrite(p, "null"); bool refused = File.ReadAllText(p) == "{\"a\":2}"; File.WriteAllText(p, ""); bool restored = SafeRead(p) == "{\"a\":1}"; File.WriteAllText(p, "{\"a\":3,"); bool half = SafeRead(p) == "{\"a\":1}";
        SafeWrite(p, "{\"a\":4}"); bool spareKept = File.ReadAllText(p + ".spare") == "{\"a\":1}" && File.ReadAllText(p) == "{\"a\":4}"; foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        SafeWrite(p, "{\"a\":5}"); Directory.CreateDirectory(p + ".new"); SafeWrite(p, "{\"a\":6}"); bool stays = File.ReadAllText(p) == "{\"a\":5}"; Directory.Delete(p + ".new"); Directory.CreateDirectory(p + ".spare"); SafeWrite(p, "{\"a\":7}"); bool staysToo = File.ReadAllText(p) == "{\"a\":7}"; Directory.Delete(p + ".spare"); SafeWrite(p, "{\"a\":8}"); bool goesOn = File.ReadAllText(p) == "{\"a\":8}"; File.Delete(p); bool gone = SafeRead(p) == "{\"a\":7}"; toast = null; foreach (var x in new[] { p, p + ".spare", p + ".new" }) if (File.Exists(x)) File.Delete(x);
        return "disk trouble keeps the old save, a blocked spare does not stop saving=" + (stays && staysToo) + " and later ones work=" + goesOn + " missing file comes from the spare=" + gone + " normal save+spare=" + two + " empty refused=" + refused + " empty file restored=" + restored + " half file restored=" + half + " damaged file never becomes the spare=" + spareKept + " | places=" + swapped + " | input loop=" + Rewired.ReInput.configuration.updateLoop;
    }
}
