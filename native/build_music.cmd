@echo off
for /f "usebackq delims=" %%V in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do call "%%V\VC\Auxiliary\Build\vcvars64.bat" >nul 2>nul
cd /d "%~dp0"
cl /nologo /std:c++17 /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE xfmusic.cpp /Fe:xfmusic.dll /link /NOLOGO mfplat.lib mfreadwrite.lib mfuuid.lib ole32.lib propsys.lib
del xfmusic.obj xfmusic.exp xfmusic.lib 2>nul
