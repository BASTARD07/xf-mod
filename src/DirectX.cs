using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Which DirectX the game runs in: shown in the performance display, chosen in the graphics menu. The part that starts the game the right way is early/XFEarly.cs.
public partial class XFPerfFix
{
    static ConfigEntry<string> DirectX; static readonly string[] dxNames = { "DIRECTX 11", "DIRECTX 12" }; static string DxTrying { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "xf_dx12_trying"); } } static bool dxSaid;
    static string DxNow { get { return Dx12 ? "DirectX 12" : SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 ? "DirectX 11" : SystemInfo.graphicsDeviceType.ToString(); } }
    static bool Want12 { get { return DirectX.Value == "12" || DirectX.Value != "11" && Dx12; } }
    static void SetupDirectX(ConfigFile cfg)
    {
        DirectX = cfg.Bind("Look", "DirectXVersion", "", "Written by the mod: 11, 12, or empty to leave it to the way the game is started."); int at = rows.FindIndex(q => q.label == "Window mode");
        rows.Insert(at + 1, new Row { page = 0, section = "SCREEN", label = "DirectX version", wholeNote = true, tag = Trial, origin = "Added by this mod.", defaultName = () => "DIRECTX 11", help = "How the game uses your graphics card. 12 can be much faster and is needed for Frame generation. The Reflex option only works with 11.",
            value = () => dxNames[Want12 ? 1 : 0] + (Want12 != Dx12 ? " (RESTART)" : ""), note = () => Want12 == Dx12 ? "Running now." : "Still running in " + DxNow + ". Press A or Enter to restart the game now.", change = d => PickDirectX(d > 0), list = () => dxNames, now = () => Want12 ? 1 : 0, pick = k => PickDirectX(k == 1), press = () => { if (Want12 == Dx12) return; Sure("DirectX version", () => I.StartCoroutine(I.RestartGame())); }, reset = () => PickDirectX(false) });
    }
    static void PickDirectX(bool to12)
    {
        if (to12 && !File.Exists(Up12File)) { Bubble(Tell.No, "NOT POSSIBLE", "The mod's file for DirectX 12 is missing.", 5f); return; } DirectX.Value = to12 ? "12" : "11"; if (Want12 != Dx12) Bubble(Tell.Ask, "AFTER A RESTART", "Press A or Enter to restart the game now, or keep playing. It changes the next time you start the game.", 7f);
    }
    // Reached the menu: this version works. If the last try did not get here, the early part has gone back to 11 by itself.
    static bool dxWorks;
    static void WatchDirectX()
    {
        if (!dxWorks && Time.frameCount > 120 && Time.realtimeSinceStartup > 3f) { dxWorks = true; Application.quitting += () => { try { if (File.Exists(DxTrying)) File.Delete(DxTrying); } catch { } }; }   // it draws: whoever quits normally before the menu keeps the choice, but a crash on the way there still counts as failed
        if (dxSaid || SceneManager.GetActiveScene().name != "MENU - MAIN MENU" || Time.timeSinceLevelLoad < 1.5f) return; dxSaid = true; try { if (File.Exists(DxTrying)) File.Delete(DxTrying); if (File.Exists(DxTrying + "_failed")) { File.Delete(DxTrying + "_failed"); DirectX.Value = "11"; Toast("CAREFUL", "DirectX 12 did not start, so the game is using DirectX 11 again."); toastUntil = Time.unscaledTime + 12f; } } catch (Exception e) { I.Logger.LogError("DirectX: " + e.Message); }
    }
    IEnumerator RestartGame()
    {
#if !RELEASE
        if (monkeyOn) yield break;
#endif
        OpenMenu(false); Toast("INFO", "Restarting in " + (Want12 ? "DirectX 12" : "DirectX 11") + "..."); yield return new WaitForSecondsRealtime(0.6f); Config.Save(); var me = Process.GetCurrentProcess(); string exe = me.MainModule.FileName; var list = new List<string>(); var args = Environment.GetCommandLineArgs();
        for (int i = 1; i < args.Length; i++) { if (args[i] == "-xfwait" || args[i] == "+connect_lobby") { i++; continue; } if (!args[i].Equals("-force-d3d12", StringComparison.OrdinalIgnoreCase)) list.Add(args[i]); } if (Want12) list.Add("-force-d3d12");
        // The game allows only one copy of itself, so a small helper waits until this one is really gone, and then starts the new one.
        Func<string, string> quote = q => "'" + q.Replace("'", "''") + "'"; string cmd = "Wait-Process -Id " + me.Id + " -Timeout 30 -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 300; Start-Process -FilePath " + quote(exe) + " -WorkingDirectory " + quote(Path.GetDirectoryName(exe)) + (list.Count > 0 ? " -ArgumentList " + string.Join(",", list.Select(q => quote(q)).ToArray()) : "");
        var p = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, Arguments = "-NoProfile -NonInteractive -Command \"" + cmd.Replace("\"", "\\\"") + "\"" }; foreach (var k in p.EnvironmentVariables.Keys.Cast<string>().Where(q => q.StartsWith("DOORSTOP_", StringComparison.OrdinalIgnoreCase)).ToList()) p.EnvironmentVariables.Remove(k); p.EnvironmentVariables["XF_RESTARTED"] = "1"; bool ok = false; try { ok = Process.Start(p) != null; } catch (Exception e) { Logger.LogError("Restart: " + e.Message); }
        if (ok) { W("starting again: " + string.Join(" ", list.ToArray())); Application.Quit(); } else Toast("CAREFUL", "The game could not restart itself. Close it and start it from Steam.");
    }
}
