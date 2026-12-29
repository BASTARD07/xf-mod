@echo off
rem Usage: build_latency.cmd <folder with NVIDIA's NVAPI files>
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /I "%~1" xflatency.cpp /Fe:xflatency.dll /link /NOLOGO "%~1\amd64\nvapi64.lib" d3d11.lib
del xflatency.obj xflatency.exp xflatency.lib 2>nul
