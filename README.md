 **Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

# XF Mod

An unofficial mod for **XF Extreme Formula** by Feperd Games. It adds online racing with friends, practice tools, multiple campaigns, a music player and more graphics options. It also tries to fix bugs found in the game.

[Download](../../releases) · [Player's Guide](docs/GUIDE.md) · [Report a problem](../../issues)

![The XF Mod menu open in XF Extreme Formula](docs/menu.jpg)

## Features

- **Online multiplayer:** race, play cups or practice with Steam friends, up to 4 players (experimental)
- **Practice tools:** rewind, repeat sections of a track, and race the ghost of your best lap
- **Multiple campaigns:** start a new campaign without losing your current save
- **Music player:** make playlists from the game's songs and your own music, and choose what plays on the final lap
- **Graphics options:** DLSS, XeSS, FSR and a working FPS limit. Some graphics settings that had no effect now work.
- **Save protection:** automatic backups, plus a spare copy in case the game crashes while saving

Practice and online races don't affect your story. Computer drivers work the way they do in the original game unless you choose a modified driving style.

The [Player's Guide](docs/GUIDE.md) explains every option.

## Planned features

- Photo mode
- Online multiplayer for up to 8 players
- Minimap
- And more

## Requirements

- The Steam version of **XF Extreme Formula** on a Windows PC
- **BepInEx 5**, the mod loader. It's included in the download, so you don't need to install it separately.

## Back up your save

 **Do this before you install the mod.**

 1. Close the game.
 2. In Steam, right-click **XF Extreme Formula** and select **Manage > Browse local files**. This opens the game folder.
 3. Open the `XF ExtremeFormula_Data` folder.
 4. Copy all the `.gs` files to a folder **outside the game folder**, such as Documents.

 These files contain your progress, records and settings. The mod also makes its own backup, but don't rely on that alone.

## Installation

1. Download `XF-mod-0.90.1-beta.zip` from [Releases](../../releases). You don't need the "Source code" files.
2. Extract the contents of the zip into the game folder, next to `XF ExtremeFormula.exe`.
3. Start the game from Steam. **XF MOD 0.90.1 BETA** should appear in the bottom right corner of the main menu.
4. Press **F1**, or press both controller sticks in, to open the mod menu.

**If the version number doesn't appear,** make sure `winhttp.dll` and the `BepInEx` folder are directly in the game folder, not inside another folder.

See the Player's Guide for [DLSS setup](docs/GUIDE.md#dlss) and [using other BepInEx mods](docs/GUIDE.md#other-mods).

## Uninstalling

1. Close the game and [back up your save](#back-up-your-save).
2. In the game folder, double-click `XF mod - UNINSTALL.cmd`.
3. Type `Y` and press Enter.

The campaign you played last stays in the game. Your other campaigns, save points, ghosts and mod settings are moved to a folder called `XF mod - my data`. If you reinstall the mod, it will find them there. If you plan to delete the whole game folder, copy `XF mod - my data` somewhere else first.

### Manual removal

If you use other BepInEx mods, follow the steps in the [Player's Guide](docs/GUIDE.md#remove-other-mods) instead. The steps below would remove those mods too.

1. Close the game and [back up your save](#back-up-your-save).
2. If there is a file called `switching.txt` in `BepInEx\Campaigns`, start the game once with the mod and close it again. This finishes an interrupted campaign switch. See [How switching.txt works](docs/GUIDE.md#switching).
3. To keep your campaigns, ghosts and mod settings, create a folder called `XF mod - my data` in the game folder. Then move these from the `BepInEx` folder into it. You may not have all of them:
   - `Campaigns`
   - `Ghosts`
   - `LapTimes`
   - `Sections`
   - `StoryDays`
   - `config\local.xf.perffix.cfg`
4. Delete these from the game folder:
   - `BepInEx` (folder)
   - `XF mod - licenses` (folder)
   - `winhttp.dll`
   - `doorstop_config.ini`
   - `.doorstop_version`
   - all files that start with `XF mod -`
5. Open `XF ExtremeFormula_Data\Plugins\x86_64` and delete `xfup12.dll`.

**Don't delete anything else in `XF ExtremeFormula_Data`.** That folder contains the game and your save.

## Known issues

- This beta has only been tested on two PCs.
- AMD graphics cards, Steam Deck and Linux have not been tested.
- Online play has only been tested with two PCs on the same home network. Longer distances and races with 3 or 4 players have not been tested.
- All players in an online room need the same version of the mod.
- DirectX 12, FSR and frame generation are experimental.
- After a game update, the mod backs up your save and pauses itself. Check [Releases](../../releases) for a new version.

## Reporting a problem

1. In the mod menu, select **MOD > Report a problem**. This creates a text file and opens the folder it's in.
2. Read through the file and describe what happened at the top.
3. Attach the file to a [new issue](../../issues).

Please don't report problems with the mod to Feperd Games. They didn't make it and don't support it.

## Privacy

The mod doesn't collect any data or download anything, and it has no server of its own. Online races use Steam's relay servers, so other players can't see your IP address. Your music files are never shared.

## Building from source

XF Mod is a BepInEx 5 plugin for Unity 6000.0.31f1 (Mono) with some C++ helper libraries.

- `build.sh` builds the plugin (requires the .NET SDK)
- `native/build*.cmd` builds the C++ libraries (requires Visual Studio 2022)
- `release/make.sh` creates the release package

## License

XF Mod's own code is released under the [MIT License](LICENSE), without any warranty. XF Extreme Formula and its assets belong to Feperd Games. Licenses for third-party components are in [release/licenses](release/licenses).
