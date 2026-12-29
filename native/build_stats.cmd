@echo off
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE xfstats.cpp /Fe:xfstats.dll /link /NOLOGO d3d11.lib dxgi.lib pdh.lib psapi.lib gdi32.lib user32.lib
del xfstats.obj xfstats.exp xfstats.lib 2>nul
