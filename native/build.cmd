@echo off
rem Usage: build.cmd <folder with NVIDIA's DLSS files>
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
fxc /nologo /T cs_5_0 /O3 /E Before /Fh before.h /Vn g_Before passes.hlsl >nul || exit /b 1
fxc /nologo /T cs_5_0 /O3 /E After /Fh after.h /Vn g_After passes.hlsl >nul || exit /b 1
fxc /nologo /T cs_5_0 /O3 /E Bare /Fh bare.h /Vn g_Bare passes.hlsl >nul || exit /b 1
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE /I "%~1\include" xfupscale.cpp /Fe:xfupscale.dll /link /NOLOGO "%~1\lib\Windows_x86_64\x64\nvsdk_ngx_s.lib" d3d11.lib dxgi.lib advapi32.lib user32.lib shell32.lib
del xfupscale.obj xfupscale.exp xfupscale.lib 2>nul
