@echo off
setlocal EnableExtensions DisableDelayedExpansion
title XF mod - uninstall
rem This file only works inside the folder it lies in, and only if the game is there too.
rem It deletes nothing but files of the mod, each by its name. It never deletes a folder that still has something in it.
cd /d "%~dp0" || (echo The game folder could not be opened. Nothing was changed.& goto end)
if not exist "XF ExtremeFormula.exe" (echo This file must be in the game folder, next to "XF ExtremeFormula.exe". Nothing was changed.& goto end)
if not exist "XF ExtremeFormula_Data\" (echo The game folder is incomplete. Nothing was changed.& goto end)
"%SystemRoot%\System32\tasklist.exe" /FI "IMAGENAME eq XF ExtremeFormula.exe" 2>nul | "%SystemRoot%\System32\find.exe" /I "XF ExtremeFormula" >nul && (echo The game is still running. Close it and try again. Nothing was changed.& goto end)
if not exist "BepInEx\plugins\XFPerfFix.dll" (echo XF Mod is not installed in this folder. Nothing was changed.& goto end)
if exist "BepInEx\Campaigns\switching.txt" (echo A campaign switch was interrupted. Start the game once with the mod to finish it, then close the game and try again. Nothing was changed.& goto end)
echo This removes XF Mod from this folder:
echo   "%CD%"
echo.
echo Your save in the game is not changed. The campaign you played last stays there.
echo Your campaigns, ghosts, lap times, sections, story backups and settings are moved to "XF mod - my data", with a copy of your save.
echo Only this mod's files are deleted.
echo To be safe, first copy the .gs files from "XF ExtremeFormula_Data" to a folder outside the game folder.
echo.
if /I "%~1"=="/yes" goto go
set "ANSWER="
set /p "ANSWER=Remove the mod? Type Y and press Enter: "
if /I not "%ANSWER%"=="Y" (echo Nothing was changed.& goto end)
:go
set "BOTH="
if exist "XF mod - my data\save copy\" set "BOTH=1"
for %%F in (Campaigns Ghosts LapTimes Sections StoryDays) do if exist "BepInEx\%%F\" if exist "XF mod - my data\%%F\" set "BOTH=1"
if defined BOTH call :older
if defined BOTH if exist "XF mod - my data\" (echo The existing "XF mod - my data" folder could not be renamed. Nothing was changed.& goto end)
if not exist "XF mod - my data\" md "XF mod - my data" || (echo The folder for your data could not be created. Nothing was changed.& goto end)
rem First of all a copy of the save, compared with the original
if exist "XF ExtremeFormula_Data\*.gs" (
  md "XF mod - my data\save copy" 2>nul
  copy /b /y "XF ExtremeFormula_Data\*.gs" "XF mod - my data\save copy\" >nul || (echo Your save could not be copied, so nothing was removed. Is the disk full?& goto end)
  "%SystemRoot%\System32\fc.exe" /b "XF ExtremeFormula_Data\*.gs" "XF mod - my data\save copy\*.gs" >nul || (echo The copy of your save is incomplete, so nothing was removed.& goto end)
)
set "BAD="
for %%F in (Campaigns Ghosts LapTimes Sections StoryDays) do if exist "BepInEx\%%F\" (move "BepInEx\%%F" "XF mod - my data\%%F" >nul || set "BAD=1")
if exist "BepInEx\config\local.xf.perffix.cfg" (move /y "BepInEx\config\local.xf.perffix.cfg" "XF mod - my data\local.xf.perffix.cfg" >nul || set "BAD=1")
if defined BAD (
  for %%F in (Campaigns Ghosts LapTimes Sections StoryDays) do if exist "XF mod - my data\%%F\" if not exist "BepInEx\%%F\" move "XF mod - my data\%%F" "BepInEx\%%F" >nul
  if exist "XF mod - my data\local.xf.perffix.cfg" if not exist "BepInEx\config\local.xf.perffix.cfg" move "XF mod - my data\local.xf.perffix.cfg" "BepInEx\config\local.xf.perffix.cfg" >nul
  echo Some of your data is in use and could not be moved, so nothing was removed. Close all programs that use the game folder and try again.
  goto end
)
rem Half-written spares go only if the save itself is there, otherwise they may be all there is
for %%S in (new spare) do for %%G in ("XF ExtremeFormula_Data\*.gs.%%S") do if exist "XF ExtremeFormula_Data\%%~nG" (if not exist "XF mod - my data\spares\" md "XF mod - my data\spares"
  move /y "%%G" "XF mod - my data\spares" >nul)
rem Only the files of this mod, each by its name
for %%F in (XFPerfFix xfupscale xfstats xfmusic xflatency libxess libxess_dx11 libxess_fg libxell amd_fidelityfx_loader_dx12 amd_fidelityfx_upscaler_dx12 nvngx_dlss nvngx_dlssg sl.interposer sl.common sl.dlss_g sl.reflex sl.pcl) do if exist "BepInEx\plugins\%%F.dll" del /f /q "BepInEx\plugins\%%F.dll"
for %%F in (XFEarly xfframes) do if exist "BepInEx\patchers\%%F.dll" del /f /q "BepInEx\patchers\%%F.dll"
if exist "BepInEx\plugins\XFPerfFix.dll" (echo The mod could not be removed: its file is in use or write-protected. Your data is safe in "XF mod - my data" and comes back the next time the mod starts. Close all programs that use the game folder and try again.& goto end)
for %%F in (OpenDyslexic-Regular.otf OpenDyslexic-LICENSE.txt) do if exist "BepInEx\plugins\fonts\%%F" del /q "BepInEx\plugins\fonts\%%F"
if exist "XF ExtremeFormula_Data\Plugins\x86_64\xfup12.dll" del /q "XF ExtremeFormula_Data\Plugins\x86_64\xfup12.dll"
for %%F in (XFPerf.log xf_frames.log xf_starts xf_dx12_trying xf_dx12_trying_failed config\local.xf.gate.cfg cache\xf_story_car.png) do if exist "BepInEx\%%F" del /q "BepInEx\%%F"
rem What NVIDIA's file writes down in the folder of this mod
if exist "BepInEx\cache\dlss\*.log" del /q "BepInEx\cache\dlss\*.log"
rem Pictures of the cars, named by two numbers
for %%D in (plugins cache) do for /L %%A in (0,1,20) do for /L %%B in (0,1,9) do if exist "BepInEx\%%D\cars\%%A_%%B.png" del /q "BepInEx\%%D\cars\%%A_%%B.png"
for %%F in ("XF Mod.txt" "AMD FSR.txt" "Intel XeSS.txt" "LGPL-2.1.txt" "NVIDIA DLSS SDK.txt" "NVIDIA NVAPI.txt" "NVIDIA Streamline.txt" "OpenDyslexic-LICENSE.txt" "READ ME FIRST.txt") do if exist "XF mod - licenses\%%~F" del /q "XF mod - licenses\%%~F"
for %%F in ("XF mod - READ ME.txt" "XF mod - ADD DLSS.txt" "XF mod - GUIDE.html") do if exist %%F del /q %%F
rem From here on "rd" without any switch: it only takes away folders that are empty
for %%F in ("BepInEx\plugins\fonts" "BepInEx\plugins\cars" "BepInEx\cache\cars" "BepInEx\cache\dlss" "XF mod - licenses") do if exist "%%~F\" rd "%%~F" 2>nul
rem BepInEx itself goes only if no other mod uses it
set "OTHER="
for /f "delims=" %%F in ('dir /b /s /a-d "BepInEx\plugins\*" "BepInEx\patchers\*" 2^>nul') do set "OTHER=1"
for /f "delims=" %%F in ('dir /b /a-d "BepInEx\config\*" 2^>nul') do if /I not "%%F"=="BepInEx.cfg" set "OTHER=1"
if defined OTHER (echo Another mod uses BepInEx, so BepInEx was not removed.& goto done)
for %%F in (0Harmony.dll 0Harmony20.dll BepInEx.Harmony.dll BepInEx.Preloader.dll BepInEx.dll HarmonyXInterop.dll Mono.Cecil.Mdb.dll Mono.Cecil.Pdb.dll Mono.Cecil.Rocks.dll Mono.Cecil.dll MonoMod.RuntimeDetour.dll MonoMod.Utils.dll) do if exist "BepInEx\core\%%F" del /q "BepInEx\core\%%F"
for %%F in (chainloader_typeloader.dat harmony_interop_cache.dat) do if exist "BepInEx\cache\%%F" del /q "BepInEx\cache\%%F"
for %%F in (LogOutput.log config\BepInEx.cfg) do if exist "BepInEx\%%F" del /q "BepInEx\%%F"
for %%F in (winhttp.dll doorstop_config.ini .doorstop_version) do if exist "%%F" del /q "%%F"
for %%F in (core cache config plugins patchers) do if exist "BepInEx\%%F\" rd "BepInEx\%%F" 2>nul
if exist "BepInEx\" rd "BepInEx" 2>nul
if exist "BepInEx\" echo The "BepInEx" folder still contains files that are not part of this mod. They were not deleted.
:done
echo.
echo Done. XF Mod has been removed.
echo Your data is in "XF mod - my data". Keep this folder if you might reinstall the mod.
if exist "XF mod reports\" echo Your problem reports are still in "XF mod reports".
if /I not "%~1"=="/yes" pause
(goto) 2>nul & del "%~f0"
:older
set /a N=1
:next
if exist "XF mod - my data (older %N%)\" (set /a N+=1& goto next)
move "XF mod - my data" "XF mod - my data (older %N%)" >nul
goto :eof
:end
echo.
if /I not "%~1"=="/yes" pause
endlocal
