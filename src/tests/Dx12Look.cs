using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

// Looks at how the game uses DirectX 12.
public partial class XFPerfFix
{
    [DllImport("xfdx12")] static extern IntPtr XF12_Look(IntPtr anyTexture); [DllImport("xfdx12")] static extern IntPtr XF12_Event();
}
