using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

// First step towards DirectX 12: a test command only, nothing uses this yet.
public partial class XFPerfFix
{
    [DllImport("xfdx12")] static extern IntPtr XF12_Look(IntPtr anyTexture); [DllImport("xfdx12")] static extern IntPtr XF12_Event();
    IEnumerator Dx12Look()
    {
        W("  DX12 running on " + SystemInfo.graphicsDeviceType + " " + SystemInfo.graphicsDeviceVersion); string dll = Path.Combine(Path.GetDirectoryName(typeof(XFPerfFix).Assembly.Location), "xfdx12.dll"); bool own = File.Exists(dll), unity = File.Exists(Path.Combine(Application.dataPath, "Plugins/x86_64/xfdx12.dll")); if (!own && !unity) { W("  DX12 helper not there"); yield break; } if (own) LoadLibraryW(dll); W("  DX12 helper loaded by " + (own ? "the mod" : "Unity"));
        var rt = new RenderTexture(256, 128, 0, RenderTextureFormat.ARGBHalf) { enableRandomWrite = true }; rt.Create(); yield return null; var p = rt.GetNativeTexturePtr(); W("  DX12 first look: " + Marshal.PtrToStringAnsi(XF12_Look(p))); var b = new CommandBuffer(); b.IssuePluginEvent(XF12_Event(), 1); Graphics.ExecuteCommandBuffer(b); for (int i = 0; i < 5; i++) yield return null; W("  DX12 after an event: " + Marshal.PtrToStringAnsi(XF12_Look(p))); b.Release(); rt.Release(); Destroy(rt);
    }
}
