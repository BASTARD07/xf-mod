 **Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

# XF Mod (0.90.0 Beta)

XF Mod is an unofficial mod for **XF Extreme Formula** by Feperd Games, adding practice, save, music, and experimental online tools alongside graphics changes and fixes for settings that did not work. You need the game itself; Feperd Games does not make, endorse, or support this mod.

> **Back up your save first.**
> Tested on two computers only. Before installing, close the game and copy all `.gs` files from `XF ExtremeFormula_Data` to a place **outside** the game's folder (such as Documents). The mod also makes its own copy in `Documents\XF mod save backups` and stays off if it cannot; do not rely on that alone.

[Download](../../releases) | [Player Guide](docs/GUIDE.md)

![XF Mod menu shown over the game](docs/menu.jpg)

## What It Does

- Removes forced V-Sync (which caused timing jumps on some PCs) and fixes the FPS limit, resolution list sizes that had no effect, and options that did nothing. Each fix can be turned off.
- Adds a live graphics menu, presets, an option cost test, low latency (with NVIDIA Reflex in DirectX 11), modified lighting options, and Intel XeSS upscaling (on Intel Arc, and on other newer cards with DirectX 12; RTX users can add NVIDIA's file for DLSS).
- Practice the tracks your story has reached with the cars you have unlocked, swap cars mid-run, rewind 30 seconds, loop sections, and race your ghosts. Practice and online play never change your story.
- Keep multiple campaigns side by side, create manual save points, and use a story calendar (spoilers hidden by default).
- Play game songs or your own files (`My Music`) with custom playlists, and assign keyboard or controller shortcuts.
- Unlock every car, cup, and track if you want to: until you close the game, or for good in one save.
- Computer drivers stay as the game made them unless you choose the modified ones.
- **Experimental:** Online races, cups, and practice for 1 to 4 Steam friends (invite or room code); DirectX 12, AMD FSR, and frame generation (off by default).

## Requirements

- Windows with **XF Extreme Formula** on Steam.
- **BepInEx 5**, the program that loads the mod. **It is included in the download.** You do not have to install it yourself.
- **Microsoft Visual C++ 2015-2022 Redistributable (x64)** if upscaling reports a missing Windows file.
- Steam Deck and Linux are untested (the launch option is in [docs/GUIDE.md](docs/GUIDE.md)).

## How to Install

1. Close the game and back up all `.gs` files from `XF ExtremeFormula_Data` outside the game's folder.
2. Download `XF-mod-0.90.0-beta.zip` from [Releases](../../releases) and unzip it. (Not "Source code", that is not the mod.)
3. In Steam: right-click **XF Extreme Formula** > **Manage** > **Browse local files**.
4. Copy the unzipped files next to `XF ExtremeFormula.exe` (merge folders if asked).
5. Start the game from Steam. The main menu now says **XF MOD 0.90.0 BETA** at the bottom right. Press **F1** or press **both controller sticks in** to open the menu.

If it does not say that, `winhttp.dll` and the `BepInEx` folder are not right next to `XF ExtremeFormula.exe`.

To add NVIDIA DLSS, or if you already use other BepInEx mods for this game, see the [Player Guide](docs/GUIDE.md).

## How to Remove

Close the game and double-click `XF mod - UNINSTALL.cmd` in the game folder, then enter `Y`. It copies your `.gs` files first, leaves your active save untouched, moves mod data into `XF mod - my data`, and deletes only mod files by name.

To disable temporarily, rename `winhttp.dll` to `winhttp.off`.

## Known Limits

- Tested on two computers only. AMD graphics cards, Steam Deck, and Linux have not been tested.
- Online play is experimental: tested only with two devices in one home and simulated lag, not over long distances or with 3 or 4 real players. Everyone needs the same mod version; rewind is off in online practice.
- DirectX 12, AMD FSR, and frame generation are experimental (FSR and frame generation require DirectX 12; the mod's Reflex option works only in DirectX 11 so far). Upscaling pauses in split screen.
- After a game update, the mod backs up your save and pauses itself until there is a new mod version or you choose to use it anyway.

## Reporting a Problem

Open **MOD > Report a problem** in the menu. It writes a local text file in `XF mod reports` with names, paths, IDs, IP addresses, and emails removed. Review it, add what happened at the top, and attach it on [Issues](../../issues).

## Privacy

The mod has no server of its own, collects no data, and downloads nothing. Online play uses Steam relay servers so players do not see each other's IP address. Room music shares only song numbers and timestamps; `My Music` files stay on your PC.

## For Developers

> **Spoilers:** source files name tracks, cars, and songs from later in the game.

BepInEx 5 plugin for Unity 6000.0.31f1 (Mono) with C++ helpers.

- **Building:** Run `build.sh` with the .NET SDK against `BepInEx/core` (edit paths at top if needed; `RELEASE=1` leaves out test commands), `native/build*.cmd` with Visual Studio 2022 for C++ helpers, and `release/make.sh` to package.
- **Not stored here:** game files, NVIDIA (DLSS, Streamline, NVAPI), Intel (XeSS), and AMD (FidelityFX) SDKs, and NVIDIA runtime DLLs.
- **`StoryTold.cs`:** Left empty because its story-day summaries spoil the whole story; without them, the calendar shows the game's own notes.

## License

This mod's own code uses the [MIT License](LICENSE), with no warranty. It does not cover **XF Extreme Formula** or its assets (Feperd Games), or third-party parts (BepInEx, Unity Doorstop, HarmonyX, Intel XeSS, AMD FSR, NVIDIA SDK code, OpenDyslexic); see [release/licenses](release/licenses).
