# XF Mod (beta)

**An unofficial fan project for XF Extreme Formula by Feperd Games.** It changes how the game uses your PC, fixes options that did nothing, and adds practice tools, more save slots and online races with friends. You need the game itself. It is not made or supported by the developer.

> **Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

> ## Back up your save and settings first
> This is a beta, tested on two computers only. **Before you install it**, copy all files ending in `.gs` from the folder `XF ExtremeFormula_Data` to a place **outside the game's folder**, for example your Documents. (Steam: right-click the game > Manage > Browse local files.)
>
> The mod also makes its own copy in `Documents\XF mod save backups` before it does anything, and again after every update. If it cannot make one, it stays switched off. Please do not rely on that alone.

**[Download](../../releases)** | **[Guide for players](docs/GUIDE.md)**

![The mod's menu over the main menu of the game](docs/menu.jpg)

## What you get

**Performance**
- Removes the forced V-Sync, which on some PCs pulled the picture back while driving
- XeSS upscaling on Intel Arc. DLSS on NVIDIA RTX, after adding NVIDIA's file yourself (explained in the download)
- An FPS limit that works, less delay, less stutter

**Options that do what they say**
- A graphics menu with a live preview, which can also measure what each setting costs on your PC
- Fixes for things that did not work, such as the FPS limit and the list of resolutions. Each one can be turned off
- Computer drivers stay exactly as the game made them, unless you choose the modified ones

**New**
- Practice on any track with any car: repeat sections, rewind, race your own ghost
- Several campaigns side by side, and save points
- A music player with playlists and your own songs
- Shortcuts for every option, on keyboard and controller

**Experimental**
- Online races and cups for 1 to 4 Steam friends, with a room code
- DirectX 12, AMD FSR and frame generation

## Installing
1. Get `XF-mod-0.90.0-beta.zip` from the [downloads](../../releases) and unpack it.
2. Close the game and back up your save and settings, as described at the top.
3. In Steam: right-click the game > Manage > Browse local files. Copy everything from the download into that folder.
4. Start the game from Steam. **F1**, or both sticks pressed in, opens the menu.

To remove it, double-click `XF mod - UNINSTALL.cmd` in the game's folder. It deletes only files of this mod, each by its name. Your data is kept, and the game's own save is not touched.

## Problems?
In the menu, MOD > Report a problem writes a text file without names or folders. Nothing is sent. Please add what happened and attach it to an [issue](../../issues).

**Known:** everybody in a room needs the same version. After an update of the game the mod copies your save and pauses itself until there is a new version. AMD cards and Steam Deck have not been tested.

## Privacy
The mod has no server, collects nothing and downloads nothing. Online play runs through Steam, and players do not see each other's internet address.

## For developers

> **Spoilers:** the source names tracks, cars and songs that only come up later in the game.

A [BepInEx 5](https://github.com/BepInEx/BepInEx) plugin for Unity 6000.0.31f1 (Mono), with a few small C++ helpers.

- `bash build.sh "<game folder>/BepInEx/core"` builds the plugin against the installed game. It needs the .NET SDK; the paths at the top of the script may need changing. `RELEASE=1` leaves out the test commands.
- `native/build*.cmd` build the helpers with Visual Studio 2022. They need the SDKs of NVIDIA (DLSS, Streamline, NVAPI), Intel (XeSS) and AMD (FidelityFX), which are not stored here.
- `release/make.sh` puts the download together.
- `StoryTold.cs` holds short summaries of the story days for the calendar. Here it is empty, because they give away the whole story. Without them the calendar shows the game's own notes.

| Files | Part |
|---|---|
| `Release.cs` | check of the game version, copy of the save, problem report |
| `XFPerfFix.cs`, `BugFixes.cs`, `GameFixes.cs` | start, settings, performance, fixes |
| `Campaigns.cs`, `StoryDays.cs`, `StoryCalendar.cs` | campaigns, save points, calendar |
| `ModMenu.cs`, `GraphicsPage.cs`, `MenuLook.cs`, `Search.cs`, `Shortcuts.cs` | the menu |
| `Upscaler.cs`, `FrameGen.cs`, `LowLatency.cs`, `native/` | upscaling, frame generation, latency |
| `Section.cs`, `Ghost.cs`, `LapTimes.cs`, `Rivals.cs`, `Roam.cs` | practice |
| `Net*.cs`, `RoomCode.cs`, `LobbyCards.cs`, `Kestrel.cs` | online |
| `Jukebox.cs`, `Playlists.cs`, `OwnMusic.cs` | music |

Files ending in `Test.cs` are checks that run inside the game and are not part of the download.

**Why the picture was pulled back on some PCs:** the game switches V-Sync on in every scene. With V-Sync on, Unity reported a wrong time for longer frames (measured: up to 59 ms off), so the world nearly stopped for one frame and jumped in the next. With V-Sync off the error stays below 2 ms.

## License

Open source under the [MIT License](LICENSE): you may use, change and share it, as long as the license text stays with it. It comes without any warranty.

The license covers the mod's own code. It does not cover the game, its pictures and names, which belong to Feperd Games, or the parts made by others (BepInEx, Intel, AMD, NVIDIA and more), which keep their own licenses: see [release/licenses](release/licenses).
