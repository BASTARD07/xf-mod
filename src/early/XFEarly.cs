using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Mono.Cecil;

// Runs before the game's graphics start. The DirectX version can only be chosen by the way the game is started, so when another one was picked in the menu, the game is started again with the right option before anything is on the screen.
public static class XFEarly
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string p); [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr m, string n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)] delegate void Early(string folder, string log); [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Maker(int who);
    public static IEnumerable<string> TargetDLLs { get { yield break; } } public static void Patch(AssemblyDefinition a) { }
    const string Dx12 = "-force-d3d12"; static string Trying { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "xf_dx12_trying"); } }
    public static void Initialize()
    {
        try
        {
            var args = Environment.GetCommandLineArgs(); int w = Array.IndexOf(args, "-xfwait"), pid; if (w > 0 && w + 1 < args.Length && int.TryParse(args[w + 1], out pid)) try { Process.GetProcessById(pid).WaitForExit(20000); } catch { }   // the old window has to be gone first
            string cfg = Path.Combine(BepInEx.Paths.ConfigPath, "local.xf.perffix.cfg"); var lines = File.Exists(cfg) ? File.ReadAllLines(cfg) : new string[0]; bool is12 = args.Any(q => q.Equals(Dx12, StringComparison.OrdinalIgnoreCase)), again = Environment.GetEnvironmentVariable("XF_RESTARTED") == "1"; string want = Value(lines, "DirectXVersion"); if (!SameGame(lines)) { want = is12 ? want : "11"; lines = new string[0]; }
            if (is12 && !again && File.Exists(Trying)) { File.Delete(Trying); File.WriteAllText(Trying + "_failed", ""); if (StartAgain(args, false)) return; }   // forced by the start options of Steam, and it did not get to the menu last time
            if (want == "12" && !is12 && !again) { if (File.Exists(Trying)) { File.Delete(Trying); File.WriteAllText(Trying + "_failed", ""); } else if (StartAgain(args, true)) return; }   // the last try never reached the menu: stay with the version that works
            else if (want == "11" && is12 && !again && StartAgain(args, false)) return;
            if (!is12) return; File.WriteAllText(Trying, ""); bool off = Value(lines, "FrameGeneration") == "0" || Value(lines, "FrameGeneration") == null; string ready = Value(lines, "FrameGenerationAtStart"); if (off && ready == "2") return;   // loaded even when it is off, so that it can be switched on without a restart
            string plugins = BepInEx.Paths.PluginPath.TrimEnd('\\'), dll = Path.Combine(BepInEx.Paths.PatcherPluginPath, "xfframes.dll"); if (!File.Exists(dll)) return;
            var m = LoadLibraryW(dll); var at = m == IntPtr.Zero ? IntPtr.Zero : GetProcAddress(m, "XF_Early"); int who; int.TryParse(Value(lines, "FrameGenerationMaker") ?? "0", out who); var by = m == IntPtr.Zero ? IntPtr.Zero : GetProcAddress(m, "XF_Maker"); if (by != IntPtr.Zero) ((Maker)Marshal.GetDelegateForFunctionPointer(by, typeof(Maker)))(who); var quiet = m == IntPtr.Zero ? IntPtr.Zero : GetProcAddress(m, "XF_Quiet"); if (off && quiet == IntPtr.Zero) return; if (quiet != IntPtr.Zero) ((Maker)Marshal.GetDelegateForFunctionPointer(quiet, typeof(Maker)))(!off ? 0 : ready == "1" ? 2 : 1); if (at != IntPtr.Zero) ((Early)Marshal.GetDelegateForFunctionPointer(at, typeof(Early)))(plugins, Path.Combine(BepInEx.Paths.BepInExRootPath, "xf_frames.log"));
        }
        catch { }   // never in the way of the game
    }
    // After an update of the game, and after starts that never got to the menu, nothing special is tried: the mod itself will say that it is paused.
    static bool SameGame(string[] lines) { try { int n; string s = Path.Combine(BepInEx.Paths.BepInExRootPath, "xf_starts"); if (File.Exists(s) && int.TryParse(File.ReadAllText(s), out n) && n >= 3) return false; string gate = Path.Combine(BepInEx.Paths.ConfigPath, "local.xf.gate.cfg"), was = File.Exists(gate) ? Value(File.ReadAllLines(gate), "GameFile") : null; if (string.IsNullOrEmpty(was)) return true; var f = new FileInfo(Path.Combine(BepInEx.Paths.ManagedPath, "Assembly-CSharp.dll")); return was == f.Length + ":" + f.LastWriteTimeUtc.Ticks; } catch { return true; } }
    static string Value(string[] lines, string name) { var l = lines.LastOrDefault(q => q.StartsWith(name + " = ")); return l == null ? null : l.Substring(name.Length + 3).Trim(); }
    static bool StartAgain(string[] args, bool to12)
    {
        var me = Process.GetCurrentProcess(); string exe = me.MainModule.FileName; var p = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }; var list = new List<string>(); for (int i = 1; i < args.Length; i++) { if (args[i] == "-xfwait") { i++; continue; } if (!args[i].Equals(Dx12, StringComparison.OrdinalIgnoreCase)) list.Add(args[i]); } if (to12) list.Add(Dx12); list.Add("-xfwait"); list.Add(me.Id.ToString());
        p.Arguments = string.Join(" ", list.Select(q => q.Contains(' ') ? "\"" + q + "\"" : q).ToArray()); foreach (var k in p.EnvironmentVariables.Keys.Cast<string>().Where(q => q.StartsWith("DOORSTOP_", StringComparison.OrdinalIgnoreCase)).ToList()) p.EnvironmentVariables.Remove(k); p.EnvironmentVariables["XF_RESTARTED"] = "1"; if (Process.Start(p) == null) return false; me.Kill(); return true;
    }
}
