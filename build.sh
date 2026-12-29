#!/bin/bash
# Builds the mod against the game's own files. For Windows with Git Bash, the .NET SDK and the game installed. Usage: build.sh <BepInEx core folder>
# Other places: GAME="<game folder>" CSC="<csc.dll of the .NET SDK>" bash build.sh ...
G="${GAME:-/c/Program Files (x86)/Steam/steamapps/common/XF Extreme Formula}/XF ExtremeFormula_Data/Managed"
CSC="${CSC:-$(ls -d "/c/Program Files/dotnet/sdk/"*/Roslyn/bincore/csc.dll | sort -V | tail -1)}"
cd "$(dirname "$0")"
refs=(); for d in "$G"/*.dll; do case "$(basename "$d")" in Unity.VisualScripting*|AmplifyShader*) ;; *) refs+=("-r:$(cygpath -w "$d")");; esac; done
# the order matters: values that are set at the start are set file by file
mod=(
  XFPerfFix ModMenu ButtonIcons Choices MouseInput GraphicsPage RenderScale IndoorShadows Upscaler PerfDisplay PerfPanel LowLatency
  BugFixes GameFixes GameFaults TrackPics QuickMenu TrackGrid MenuLook Shortcuts PointBind ColourWheel CarPick RacerPick CarShots
  CarSwap RaceMusic QuietScene Jukebox SongPairs SongSpoilers Playlists OwnMusic NowPlaying Presets StoryDays StoryCalendar Notices
  CarTune Unlocks Bounds Section Ghost NetRace NetPlay NetCar NetLobby NetCup NetMusic NetWatch NetBots NetLine NetGround Rivals
  KeyIcons KestrelStats NetCount MyCups RoomCode Release FitCheck LobbyCards StoryTold Roam Kestrel NetSteam 
  FrameGen LookAround Bubble LapTimes Search Words BestLook LapState GhostShelf MenuOrder Folders MenuStyle Soft LapBoard CostList
  Haze StoryNotes InputShow Campaigns DirectX Places
)
# only in the test build
tests=(TestTitle 
  Dx12Look RivalTest StutterTest RoamTest MonkeyTest AllTest GameFaultsTest StyleTest NavTest HudTest DuelTest NetTest CpuTest GpuTest Probe
  BandTest FixTest BoundsTests BubbleTests BugFixesTests ButtonIconsTests CampaignsTests CarPickTests CarShotsTests CarSwapTests
  CarTuneTests ChoicesTests ColourWheelTests CostListTests Dx12LookTests FitCheckTests FrameGenTests GhostShelfTests
  GraphicsPageTests HazeTests InputShowTests JukeboxTests KestrelStatsTests KeyIconsTests LapBoardTests LapStateTests LapTimesTests
  LobbyCardsTests LookAroundTests LowLatencyTests MenuLookTests MenuOrderTests ModMenuTests MouseInputTests MyCupsTests
  NetCountTests NetRaceTests NoticesTests NowPlayingTests OwnMusicTests PerfDisplayTests PlacesTests PlaylistsTests PointBindTests
  PresetsTests QuickMenuTests QuietSceneTests RaceMusicTests RacerPickTests ReleaseTests RenderScaleTests RoomCodeTests SearchTests
  SectionTests ShortcutsTests SongPairsTests SongSpoilersTests StoryCalendarTests StoryDaysTests StoryNotesTests StoryReadTests
  TrackGridTests UnlocksTests UpscalerTests
)
[ -n "$RELEASE" ] && tests=()
files=(); for n in "${mod[@]}"; do files+=("src/$n.cs"); done; for n in "${tests[@]}"; do files+=("src/tests/$n.cs"); done
dotnet "$CSC" -nologo -noconfig -nostdlib -target:library -optimize+ -langversion:latest -nowarn:0282,1701,1702,0618,0649 "${refs[@]}" "-r:$1/0Harmony.dll" "-r:$1/BepInEx.dll" ${RELEASE:+-define:RELEASE} -out:${OUT:-XFPerfFix.dll} "${files[@]}" || exit 1
# the small part that runs before the game's graphics start
dotnet "$CSC" -nologo -noconfig -nostdlib -target:library -optimize+ "-r:$(cygpath -w "$G/mscorlib.dll")" "-r:$(cygpath -w "$G/netstandard.dll")" "-r:$(cygpath -w "$G/System.Core.dll")" "-r:$(cygpath -w "$G/System.dll")" "-r:$1/BepInEx.dll" "-r:$1/Mono.Cecil.dll" -out:src/early/XFEarly.dll src/early/XFEarly.cs
