 **Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

# XF Mod

An unofficial mod for **XF Extreme Formula** by Feperd Games.

- **Race your friends online.** Send a Steam invite, put together a cup of your own or just practice together. Online play is experimental.
- **Practice that one corner.** Missed it? Rewind and try again. You can loop a section, then take on the ghost of your best lap.
- **Keep several campaigns side by side.** Start the story again and come back to your old save whenever you like.
- **Bring your own music.** Make playlists with your favorite songs from the game and your own collection. You can even pick what plays on the final lap.

Practice and online races leave your story alone. Computer drivers stay as the game made them unless you choose the modified ones.

There are quieter changes too. The FPS limit now works, and so do some graphics settings that did nothing. New graphics options can help if the game runs slowly on your PC. And the mod keeps a spare copy of your save in case the game crashes while saving.

[Download XF Mod](../../releases) · [Player's guide](docs/GUIDE.md)

![The XF Mod menu open in XF Extreme Formula](docs/menu.jpg)

## What you need

- Windows and a copy of **XF Extreme Formula** on Steam.
- **BepInEx 5** to load the mod. It's included in the download. You don't need to install it yourself.

Feperd Games did not make or endorse this mod and does not provide support for it.

## Back up your save first

> **Before you install anything, make your own copy of your save.**
>
> 1. Close the game.
> 2. In your Steam library, right-click **XF Extreme Formula**. Choose **Manage**, then **Browse local files**.
> 3. Open `XF ExtremeFormula_Data`.
> 4. Copy **all the `.gs` files** to a folder **outside the game's folder**, somewhere like Documents.
>
> These files hold your progress, records and settings. The mod makes its own backup too, but please don't rely on that alone.

## Install XF Mod

1. Go to [Releases](../../releases) and download **`XF-mod-0.90.0-beta.zip`**. Skip the files called “Source code”.
2. Right-click the downloaded ZIP file and choose **Extract All**.
3. Go back to the game folder you opened through Steam. If you're still inside `XF ExtremeFormula_Data`, go up one folder.
4. Copy everything **inside** the extracted folder into the game folder. If Windows asks to merge folders, choose **Yes**.
5. Start the game from Steam. Look for **XF MOD 0.90.0 BETA** at the bottom right of the main menu.
6. Press **F1** or push **both controller sticks in** to open the mod menu.

**Can't see the version number?** Check that `winhttp.dll` and the `BepInEx` folder sit right next to `XF ExtremeFormula.exe`. It's easy to put them one folder too deep.

The [guide](docs/GUIDE.md#s2) also covers adding NVIDIA DLSS and installing next to other mods.

## Known limits

This beta has been tested on just two computers.

- AMD graphics cards, Steam Deck and Linux are untested.
- Online racing is experimental. Testing took place in one home. Long distances and races with 3 or 4 players are untested. Everyone needs the same mod version.
- DirectX 12, AMD FSR and frame generation are experimental.
- After a game update, the mod backs up your save and pauses itself. Check [Releases](../../releases) for a new version.

## Remove XF Mod

Close the game and make a fresh backup. In the game folder, double-click `XF mod - UNINSTALL.cmd`, type `Y` and press Enter.

The campaign you played last stays in the game. Your other campaigns, ghosts, save points and mod settings move to `XF mod - my data`. Keep that folder if you plan to delete the game.

### Removing it by hand

1. Close the game and make a fresh backup of your `.gs` files.
2. In the game folder, make a new folder called `XF mod - my data`. Move these from the `BepInEx` folder into it, as far as they are there: `Campaigns`, `Ghosts`, `LapTimes`, `Sections`, `StoryDays`, and the file `local.xf.perffix.cfg` from `config`. They are your campaigns, laps and settings. If you install the mod again, it finds them there.
3. Delete the folder `BepInEx` and the files `winhttp.dll`, `doorstop_config.ini` and `.doorstop_version`.
4. Delete `xfup12.dll` in `XF ExtremeFormula_Data\Plugins\x86_64`.
5. Delete `XF mod - licenses` and the files whose names start with `XF mod -`. Keep `XF mod - my data`.

Don't delete anything else in `XF ExtremeFormula_Data`. That is the game itself, and your save is in there. If you use other BepInEx mods, keep the `BepInEx` folder and follow the [guide](docs/GUIDE.md#s11) instead.

## Report a problem

Choose **MOD → Report a problem**. The mod creates a text file and opens the folder for you. Read it over, describe what happened at the top and attach it to a [new issue](../../issues).

## Privacy

Nothing gets sent automatically. The mod collects no data, downloads nothing and has no server of its own. Online races use Steam's relay servers, which keep your IP address private from other players. Your music files stay on your computer.

## For developers

Careful, the source names tracks, cars and songs from later in the game. `StoryTold.cs` is empty here, because its summaries give away the story.

XF Mod is a BepInEx 5 plugin for Unity 6000.0.31f1 (Mono), with C++ helpers. Build with `build.sh` and the .NET SDK. Use `native/build*.cmd` with Visual Studio 2022 for the helpers and `release/make.sh` to package the mod.

## License

XF Mod's own code is available under the [MIT License](LICENSE), without warranty. The game and its assets belong to Feperd Games. See [release/licenses](release/licenses) for the licenses of the parts made by others.
