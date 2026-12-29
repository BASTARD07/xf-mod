@echo off
rem Usage: build_frames.cmd <folder of Intel's XeSS SDK> <folder of NVIDIA's Streamline>. The result belongs in BepInEx\patchers, next to XFEarly.dll.
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE /I "%~1\inc" /I "%~2\include" xfframes.cpp /Fe:xfframes.dll /link /NOLOGO dxgi.lib user32.lib gdi32.lib
del xfframes.obj xfframes.exp xfframes.lib 2>nul
