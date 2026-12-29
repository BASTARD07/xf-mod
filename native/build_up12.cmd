@echo off
rem Usage: build_up12.cmd <folder with NVIDIA's DLSS files> <AMD's folder Kits\FidelityFX>. The result belongs in the game's Plugins\x86_64 folder.
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
fxc /nologo /T cs_5_0 /O3 /E After /Fh after.h /Vn g_After passes.hlsl >nul || exit /b 1
fxc /nologo /T cs_5_0 /O3 /E Bare /Fh bare.h /Vn g_Bare passes.hlsl >nul || exit /b 1
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE /I "%~1\include" /I "%~2\api\include" xfup12.cpp /Fe:xfup12.dll /link /NOLOGO "%~1\lib\Windows_x86_64\x64\nvsdk_ngx_s.lib" d3d12.lib dxgi.lib advapi32.lib user32.lib shell32.lib
del xfup12.obj xfup12.exp xfup12.lib 2>nul
