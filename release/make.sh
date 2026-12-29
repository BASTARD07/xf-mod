#!/bin/bash
# Makes the package for everybody: the release build without test commands, no personal settings, saves or logs, no pictures of the game, and nothing of NVIDIA's as a file of its own.
# Usage, in the project folder: bash release/make.sh "<game folder>" "<folder of AMD's FidelityFX SDK>" "<folder with Intel's DirectX 12 files>"
# Intel's libxess_dx11.dll is expected in native/xess.
set -e; G="$1"; AMD="$2"; INTEL="$3"; V=$(grep -o 'Version = "[0-9.]*"' src/XFPerfFix.cs | grep -o '[0-9.]*'); N="XF-mod-$V-beta"; P="release/$N"; rm -rf "$P" "release/$N.zip"; B="$P/BepInEx"
rm -f release/XFPerfFix.dll src/early/XFEarly.dll; RELEASE=1 OUT=release/XFPerfFix.dll bash build.sh "$G/BepInEx/core" > release/build.log 2>&1 || { cat release/build.log; exit 1; }; [ -s release/XFPerfFix.dll ] && [ -s src/early/XFEarly.dll ] || { cat release/build.log; echo "not built"; exit 1; }; rm -f release/build.log; python - release/XFPerfFix.dll <<'PY'
import sys; b=open(sys.argv[1],'rb').read(); bad=[w for w in ('xf_cmd.txt','duelhost','monkey2') if w.encode('utf-16le') in b]; sys.exit('test commands inside: '+str(bad)) if bad else print('no test commands inside')
PY
mkdir -p "$B/plugins/fonts" "$B/patchers" "$P/XF ExtremeFormula_Data/Plugins/x86_64" "$P/XF mod - licenses"
cp "$G/winhttp.dll" "$G/doorstop_config.ini" "$G/.doorstop_version" "$P/"; mkdir -p "$B/core"; for f in 0Harmony 0Harmony20 BepInEx.Harmony BepInEx.Preloader BepInEx HarmonyXInterop Mono.Cecil.Mdb Mono.Cecil.Pdb Mono.Cecil.Rocks Mono.Cecil MonoMod.RuntimeDetour MonoMod.Utils; do cp "$G/BepInEx/core/$f.dll" "$B/core/"; done
cp release/XFPerfFix.dll native/xfupscale.dll native/xfstats.dll native/xfmusic.dll native/xflatency.dll "$B/plugins/"; cp fonts/OpenDyslexic-Regular.otf fonts/OpenDyslexic-LICENSE.txt "$B/plugins/fonts/"
cp "$INTEL/libxess.dll" "$INTEL/libxess_fg.dll" "$INTEL/libxell.dll" native/xess/libxess_dx11.dll "$B/plugins/"; cp "$AMD/Kits/FidelityFX/signedbin/amd_fidelityfx_loader_dx12.dll" "$AMD/Kits/FidelityFX/signedbin/amd_fidelityfx_upscaler_dx12.dll" "$B/plugins/"
cp src/early/XFEarly.dll native/xfframes.dll "$B/patchers/"; cp native/xfup12.dll "$P/XF ExtremeFormula_Data/Plugins/x86_64/"
cp release/files/* "$P/"; python release/guide.py docs/GUIDE.md "$P/XF mod - GUIDE.html"; cp release/licenses/* "$P/XF mod - licenses/"; cp LICENSE "$P/XF mod - licenses/XF Mod.txt"; cp fonts/OpenDyslexic-LICENSE.txt "$P/XF mod - licenses/"
# nothing that should not be here
find "$P" \( -name "*.gs" -o -name "*.log" -o -name "*.cfg" -o -name "nvngx*" -o -name "sl.*" -o -name "*.png" \) | grep . && { echo "does not belong in the package"; exit 1; } || true
python - "$P" "release/$N.zip" <<'PY'
import sys,os,zipfile,hashlib
p,z=sys.argv[1:]; f=zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,compresslevel=9); lines=[]
for r,_,fs in os.walk(p):
    for n in sorted(fs):
        a=os.path.join(r,n); q=os.path.relpath(a,p).replace('\\','/'); f.write(a,q); lines.append(hashlib.sha256(open(a,'rb').read()).hexdigest()+'  '+q)
f.close(); h=hashlib.sha256(open(z,'rb').read()).hexdigest(); open(z+'.sha256.txt','w').write(h+'  '+os.path.basename(z)+'\n\n'+'\n'.join(sorted(lines,key=lambda x:x[66:]))+'\n'); print(os.path.basename(z),round(os.path.getsize(z)/1e6,1),'MB',len(lines),'files',h)
PY
