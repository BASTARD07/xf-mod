# XF Mod

**An unofficial mod for XF Extreme Formula**

*Guide for version 0.90.0 (beta)*

**In a hurry?** Read sections 2 (back up your save!), 3 (installing) and 5 (first steps). The rest is for looking things up.

1. [What It Is, and What It Is Not](#s1)
2. [Before You Start: Back Up Your Save and Settings](#s2)
3. [Installing, Updating, Adding DLSS, Removing, and Switching Off](#s3)
4. [The Menu](#s4)
5. [First Steps](#s5)
6. [All Pages of the Menu](#s6)
7. [Practice](#s7)
8. [Campaigns, Save Points, Story Calendar, and Hiding Spoilers](#s8)
9. [Online with Friends](#s9)
10. [Upscaling, DirectX 12, and Frame Generation](#s10)
11. [Problems and Troubleshooting](#s11)
12. [Where Your Data Is, Privacy, and Licenses](#s12)
13. [Known Limits of This Beta](#s13)

<a id="s1"></a>

## 1. What It Is, and What It Is Not

**XF Mod** is an unofficial mod for **XF Extreme Formula** by Feperd Games. It is not made, endorsed, or supported by the game's developer. It contains none of the game's own files, so you must own and install the game first.

This release is a **public beta (version 0.90.0)**. It has been tested on **two computers only**. Please expect rough edges and bugs.

> **Made with AI.** This mod was made completely with AI: the code, the texts and this guide. The person behind it has no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

What the mod does:

- **Changes how the game uses your PC.** It removes the forced V-Sync, which on some PCs pulled the picture back while driving. It makes the frame rate limit work, and adds upscaling, a low latency option, and faster versions of heavy graphics effects.
- **Fixes things that did not work.** Examples are graphics settings that did nothing, sizes in the resolution list that had no effect, and faults that could lose progress or lock a menu. Every fix can be turned off individually.
- **Adds new tools.** You get a practice mode with sections, rewind, and ghost cars; multiple campaigns and manual save points; a built-in music player with playlists and your own songs; keyboard and controller shortcuts; and experimental online racing with Steam friends.

We do not know what the developer intended in every place. So where the mod alters how the game plays, this guide calls it a change, not a fix, and you can switch it off.

What the mod is not:

- It leaves the story and the cups to play as the game made them, unless you turn on cheats or choose modified computer drivers.
- Practice runs and online races never change your story progress or unlocks.
- Your active save stays in the original game's format, so you can play without the mod again at any time.

---

<a id="s2"></a>

## 2. Before You Start: Back Up Your Save and Settings

> **IMPORTANT — BACK UP YOUR SAVE AND SETTINGS FIRST**
>
> This mod is a beta tested on only two computers. **Before you install anything**, make your own backup outside the game folder:
>
> 1. Close **XF Extreme Formula**.
> 2. Open Steam, right-click **XF Extreme Formula**, choose **Manage**, and click **Browse local files**.
> 3. Open the folder `XF ExtremeFormula_Data`.
> 4. Find every file ending in `.gs`:
>    - `Save.gs`
>    - `ChalProgress.gs`
>    - `ChalProgressSTORY.gs`
>    - `Records.gs`
>    - `Settings.gs`
>    - `GraphicSettings.gs`
> 5. Copy all of those `.gs` files to a safe place **outside the game folder**, such as a new folder in your `Documents` folder or a USB drive.
>
> **How to restore your backup at any time:**
>
> 1. Close the game.
> 2. Copy your saved `.gs` files back into `XF ExtremeFormula_Data`, replacing the files there.
>
> If Steam then asks which save to keep, choose the one on this computer.

### The Mod's Automatic Backup

As a second safety net, the mod makes its own copy before it changes anything. It creates a backup the first time it starts, and again after every update of the game or the mod.

- It copies your `.gs` files and any mod campaigns to `Documents\XF mod save backups`.
- If Windows blocks writing to `Documents`, it places `XF mod save backups` inside the game folder instead.
- If the mod cannot make a backup at all, it stays switched off and touches nothing.
- The mod never deletes these backups.

This automatic copy is only a backup safety net. **It does not replace your own copy outside the game folder.**

### What the Uninstaller Does and Does Not Touch

When you remove the mod with `XF mod - UNINSTALL.cmd`:

- **It never changes the game's own save.** Whichever campaign you played last stays in the game folder and continues to work in the unmodded game.
- **It saves a copy first.** Before removing anything, it copies your `.gs` files into `XF mod - my data\save copy` and checks that the copy matches. If the copy fails, it stops and changes nothing.
- **It keeps your mod data.** Your extra campaigns, save points, ghosts, lap times, sections, story copies, and mod settings are moved into `XF mod - my data` inside the game folder. If you install the mod again later, it finds and restores that folder automatically.
- **It deletes only mod files, by name.** It never deletes non-empty folders and leaves files from other mods untouched. If another mod uses BepInEx, BepInEx stays installed.

---

<a id="s3"></a>

## 3. Installing, Updating, Adding DLSS, Removing, and Switching Off

### Installing

1. Close the game and back up your `.gs` files as shown in Section 2.
2. In Steam, right-click **XF Extreme Formula** > **Manage** > **Browse local files**.
3. Copy everything from the mod download into that folder, next to `XF ExtremeFormula.exe`. If Windows asks whether to merge folders, choose **Yes**.
4. Start the game from Steam.
5. Press **F1** on your keyboard, or press **both controller sticks in**, to open the mod menu.

If you already use BepInEx 5 for this game, copy only the folders `BepInEx\plugins`, `BepInEx\patchers`, and `XF ExtremeFormula_Data` from the download.

On **Steam Deck or Linux** (**not tested**), add this line to the game's Launch Options in Steam:

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

The first time you open the car list, the mod takes pictures of the cars from your own copy of the game. This takes about 10 seconds and happens once.

### Updating

1. Close the game.
2. Copy the new version's files over the old ones in the game folder.
3. Start the game from Steam. Your campaigns, ghosts, lap times, sections, and settings stay intact.

### Adding DLSS (NVIDIA RTX Cards)

NVIDIA's files are not included in the download. Everything else works without them, and you can add them yourself from NVIDIA.

**For DLSS upscaling:**

1. Open NVIDIA's DLSS page: `https://github.com/NVIDIA/DLSS`
2. Go to `lib > Windows_x86_64 > rel` and download `nvngx_dlss.dll`.
3. Copy `nvngx_dlss.dll` into `BepInEx\plugins` inside the game folder.
4. Start the game and open **GRAPHICS > UPSCALING > Upscaling > DLSS**.

**For DLSS frame generation (RTX 40 and 50 cards, experimental):**

1. Open NVIDIA's Streamline releases page: `https://github.com/NVIDIA-RTX/Streamline/releases`
2. Download `streamline-sdk-v2.14.16.zip` (the version this mod was built with).
3. Inside the zip, open `bin\x64` (not `development`) and copy these six files into `BepInEx\plugins`:
   - `sl.interposer.dll`
   - `sl.common.dll`
   - `sl.dlss_g.dll`
   - `sl.reflex.dll`
   - `sl.pcl.dll`
   - `nvngx_dlssg.dll`
4. In the game, set **GRAPHICS > DirectX version** to **DIRECTX 12**, restart the game, and turn on **Upscaling** and **Frame generation**.

Without those six files, frame generation uses Intel XeSS instead, which also works on NVIDIA cards (at **2X** only).

### Switching Off for a While

1. Close the game.
2. Open the game folder and rename `winhttp.dll` to `winhttp.off`.
3. Start the game. It now runs without the mod.

To turn the mod back on, close the game and rename `winhttp.off` back to `winhttp.dll`.

### Removing Completely

1. Close the game.
2. Open the game folder and double-click `XF mod - UNINSTALL.cmd`.
3. Type `Y` and press **Enter**.

Your last-played campaign stays in the game. Your other campaigns, save points, ghosts, lap times, sections, and mod settings stay in `XF mod - my data`. Delete that folder only if you never want them back. Note that high graphics settings stay saved, and without the mod's optimizations they may run slower in the unmodded game.

---

<a id="s4"></a>

## 4. The Menu

### Opening and Closing

- **Keyboard:** Press **F1** to open or close the menu. Press **F2** to jump straight to the **GO TO** page.
- **Controller:** Press **both sticks in** (L3 + R3) at the same time.
- Until you open the menu for the first time, the main menu displays a short reminder at the top of the screen.

**Which version do I have?** It is shown at the bottom right of the main menu, below the game's own version, and above the mod menu. For online races everybody needs the same one.

While the menu is open, the game stops reading your controls so you do not accidentally press buttons behind it. The game stands still while the menu is open. On the **GRAPHICS** page it creeps on very slowly, so you can see lighting and picture changes at once. In an online race the game never stops for the menu: everybody else keeps driving.

### Moving Around

- **Controller:**
  - **Left stick / D-pad Up and Down:** Move through options.
  - **Left stick / D-pad Left and Right:** Change a value, or expand/minimize a category.
  - **A** (Cross on PlayStation): Activate an action, open a choice list, or expand/minimize a category.
  - **L1 / R1** (LB / RB): Switch between pages.
  - **Right stick:** Rotate the camera around your car or character while in a race or on foot.
  - **B** (Circle): Go back one screen, or close the menu.
  - **Hold X** (Square) on **GRAPHICS**: Preview the selected setting at its lowest level. Let go to return.
  - **R2** on **GRAPHICS**: Switch between sorting by topic and sorting by performance cost.
  - **L2** on **GRAPHICS**: Measure the cost of the selected option by itself.
- **Keyboard and mouse:**
  - **Arrow keys:** Move up and down, or adjust values left and right.
  - **Enter / Space:** Activate an action, open a choice list, or type a number directly on numeric options.
  - **Q / E** or **Tab:** Switch pages.
  - **Esc** or **Right-click:** Go back or close the menu.
  - **Hold C** on **GRAPHICS:** Preview the selected setting at its lowest level.
  - **F** on **GRAPHICS:** Sort by topic or by performance cost. **G** measures the selected option.
  - **Mouse:** Click tabs, rows, or `<` / `>` arrows. Scroll with the mouse wheel or drag the scrollbar. Click a number to type it directly. Click and drag in the empty space beside the menu to rotate the camera.

Pages with many settings group them into collapsible categories (marked with `>`). Use **EXPAND ALL** or **MINIMIZE ALL** to open or close every category on a page at once.

### Search

You can search every option in plain English, even with small typos or different words (such as "framerate" or "anti-aliasing").

- **Keyboard / Mouse:** Press `/` or **Ctrl+F**, or click the search bar beside the menu.
- **Controller:** Tap **VIEW** (Share on PlayStation) while the menu is open. An on-screen keyboard appears: press **A** to type, **X** to delete, **Y** for space, and **Down** or **R1** to jump into the results list.
- Press **Enter** or **A** on a result to jump straight to that option. Its category opens automatically.

### Shortcuts

You can assign a keyboard key or controller combo to almost any menu option, built-in action, or individual car:

1. Highlight any option in the menu (or any car in the car list). A small **+** next to its name means that it has no key yet.
2. Press any free keyboard key, **or** hold **VIEW** (Share), **LT** (L2), or a stick and press a controller button.
3. If that key already does something else, the menu tells you. Press it again to move it here.
4. Press the same key or combo on that option again to take it away.

You can also view and edit all shortcuts under **MOD > Shortcuts**. While playing, a shortcut for an ON/OFF switch toggles it right away, and a shortcut for a list or action opens or triggers it immediately. Keys the game or the menu already use cannot be taken.

**Keys that work without the menu:** **F8** turns all fixes and changes off and on again, for comparing. **F6** turns infinite jump on or off while you are on foot. **F7** switches between the mod's bounced light, the original one, and none, if **Bounced light** is on **OVERKILL**. If something looks or feels different all of a sudden, you may have pressed one of them.

### Returning an Option to Its Default

Highlight any option and press **Y** (Triangle on PlayStation) on a controller, or **R** on a keyboard.

### What the Marks Mean

On the **GRAPHICS** page, the bottom bar shows a badge for the selected option:

- **NEW:** Added by this mod.
- **CHANGED:** An original game option that works differently or offers more with this mod.
- **EXPERIMENTAL:** Added by this mod, still experimental and not tested on every setup.
- **No badge:** Original game option, unchanged.

On other pages, colored banners explain how an option affects your save:

- **NOT SAVED:** Does not change your story, unlocks, or challenges. On section and rewind options, it warns that going back invalidates only that lap.
- **SAVED:** Normal game progress is still saved while using this option. (With car cheats, story and cups still save, but lap records do not.)
- **CAREFUL:** Warns that progress can be lost or that you are turning off a safety fix.
- **SAFE:** Never affects your progress, whether on or off.

---

<a id="s5"></a>

## 5. First Steps

Before changing dozens of settings, five choices make the biggest difference right away:

1. **Pick a Preset** (**GRAPHICS > Preset**). Try **FAST**, **BALANCED**, or **BEST LOOKING**. The mod keeps your previous setup under **MY SETTINGS** so you can always go back.
2. **Turn on Upscaling** (**GRAPHICS > UPSCALING > Upscaling**). Pick **DLSS** (NVIDIA RTX after adding NVIDIA's file), **XeSS** (Intel Arc, or any newer card under DirectX 12), or **FSR** (experimental, DirectX 12 only).
3. **Set your FPS limit** (**GRAPHICS > FRAME RATE > FPS limit**). Set it to match your monitor's refresh rate (such as 60, 120, or 144). This works because the mod removes the forced V-Sync.
4. **Turn on Low latency** (**GRAPHICS > FRAME RATE > Low latency**). Use **REFLEX** on NVIDIA cards (DirectX 11) or **ON** on any other card for quicker button response at almost no FPS cost.
5. **Check your performance** (**MOD > PERFORMANCE DISPLAY > On-screen numbers**, or press **R2 / F** on **GRAPHICS** and run **Test graphics options**). This shows how fast the game runs and which settings cost the most FPS on your PC.

You may also want to turn on **MOD > Skip the intro** to go straight to the main menu on startup, and **SOUND > GAME VOLUME > Even out volume** if track music volumes feel uneven.

### Suggested Starting Setups

| Setting | Slower PC | Strong PC | Handheld |
|---|---|---|---|
| **Preset** (try this first) | **FAST** | **BALANCED** or **BEST LOOKING** | **FAST** |
| **Upscaling** | **DLSS** or **XeSS**, if your card can use it | **DLSS** or **XeSS**, if your card can use it | **XeSS** on Intel Arc |
| **Upscaling quality** | **PERFORMANCE (50%)** or **BALANCED (58%)** | **QUALITY (67%)** or **DLAA** | **PERFORMANCE (50%)** or **BALANCED (58%)** |
| **FPS limit** | 60 (or screen refresh rate) | Monitor refresh rate | 40 to 60 (or screen refresh rate) |
| **Low latency** | **ON** (or **REFLEX** on NVIDIA DX11) | **REFLEX** (NVIDIA DX11) or **ON** | **ON** |
| **Light haze** | **OFF** or **FAST** | **FAST** or **FULL** | **OFF** or **FAST** |
| **Upscaling by place** | Optional: lower quality **In races** | Usually **OFF** | Helpful: higher **On foot**, faster **In races** |

---

<a id="s6"></a>

## 6. All Pages of the Menu

The menu has eight main pages in this order: **GRAPHICS**, **GO TO**, **SAVES**, **PRACTICE**, **CHEATS**, **SOUND**, **ONLINE**, and **MOD**. Some options only appear when relevant (for example, inside an online room or when upscaling is on).

### GRAPHICS

#### GENERAL

- **Preset** (Default: **ORIGINAL GAME**): Changes most graphics options at once between **MY SETTINGS**, **ORIGINAL GAME**, **FAST**, **BALANCED**, and **BEST LOOKING**. Your custom mix is saved as **MY SETTINGS**.
- **DirectX version** (Default: **DIRECTX 11**, *Experimental*): Switches between **DIRECTX 11** and **DIRECTX 12**. DirectX 12 can run faster and is required for **FSR** and **Frame generation**, while **NVIDIA Reflex** works in DirectX 11 only. Press **A / Enter** after switching to restart the game into the new version.
- **Test graphics options** (Visible when sorted by cost via **R2 / F**): Measures each graphics option where you are standing or driving (takes about 20 seconds, not available in menus) and shows how much FPS you gain by lowering or turning off each setting.

#### SCREEN

- **Screen resolution** (Default: monitor's own) and **Aspect ratio** (Default: monitor's own): Control the full output size and shape, including menus and text. Leave at your monitor's native size for crisp text; lower **3D resolution** or use **Upscaling** instead for speed.
- **All aspect ratios** (Default: **OFF**): Adds extra screen shapes (such as 16:10, 4:3, and ultrawide) to **Aspect ratio**. Non-native shapes add black bars.
- **3D resolution** (Default: same as screen) and **Render scale** (Default: **100%**): Control the resolution of the 3D world only, keeping menus sharp. Without upscaling, **Render scale** runs from 50% to 200%. With upscaling on, both adjust the input size before upscaling.
- **Window mode** (Default: **FULL SCREEN**): Switches between **FULL SCREEN** and a movable **WINDOW**.

#### UPSCALING

- **Upscaling** (Default: **OFF**): Draws the 3D world smaller and rebuilds it to full size, replacing **Edge smoothing** and **Render scale**. Choices: **OFF**, **DLSS**, **XESS**, **FSR**.
- **Upscaling quality** (Default: **QUALITY**): Picks the input size: **DLAA** (100%, full-size edge smoothing), **QUALITY** (67%), **BALANCED** (58%), **PERFORMANCE** (50%), **ULTRA PERFORMANCE** (33%, best for 4K), or **CUSTOM**.
- **Custom size** (Default: **75%**, shown when upscaling is on): Sets your own input percentage (34% to 100%) and switches **Upscaling quality** to **CUSTOM**.
- **Sharpness** (Default: **40%**, shown when upscaling is on): Adds post-upscaling sharpening (0% to 100%). Lower it if edges look harsh.
- **Full-size reflections** (Default: **ON**, shown when upscaling is on): Keeps reflections at full-screen resolution instead of dropping with the scaled 3D image. Turn **OFF** for extra speed.
- **DLSS model** (Default: **AUTOMATIC**, NVIDIA cards only when using DLSS): Chooses between **AUTOMATIC**, **K (DLSS 4)**, **L (DLSS 4.5)**, and **M (DLSS 4.5)**. Models L and M are slower on RTX 20 and 30 cards.
- **Upscaling by place** (Default: **OFF**): Lets you set separate upscaling levels for **On foot**, **In races**, and **Single tracks** (all three appear when turned on). Helpful if a few tracks run heavier than others.

#### FRAME RATE

- **FPS limit** (Default: your monitor's refresh rate, minimum 60): Caps frame rate from 30 to 1000 FPS. Going above your monitor's refresh rate helps very little.
- **Frame generation** (Default: **OFF**, *Experimental*): Adds extra frames (**2X**, **3X**, or **4X**, up to your card's limit) for a smoother image. Requires **DIRECTX 12** and **Upscaling**. Controls do not react faster; works best from 60 FPS up and on a screen with 120 Hz or more (see Section 10).
- **Low latency** (Default: **OFF**): Reduces delay between pressing a button and seeing it on screen. **ON** works on any card; **REFLEX** and **REFLEX + BOOST** are for NVIDIA cards on DirectX 11 (if unavailable, it falls back to **ON**).

#### LIGHT

- **Bounced light** (Default: game's default) and **Bounced light strength** (Default: **100%**): Global illumination where bright objects light nearby surfaces. Levels: **OFF**, **GOOD**, **ULTRA**, **OVERKILL** (made about 3x faster by this mod). Strength runs 0% to 200%.
- **Reflections** (Default: game's default): Shiny surface reflections (**OFF**, **NORMAL**, **ULTRA**, **OVERKILL**). Usually one of the heaviest settings.
- **Corner shading** (Default: game's default) and **Corner shading strength** (Default: **100%**): Soft shadows where surfaces meet (ambient occlusion). Levels: **OFF**, **LOW**, **HIGH** (did nothing in the original, works with this mod). Strength runs 0% to 200%.
- **Light haze** (Default: **FAST**): Light glowing in the air (volumetrics). **FAST** looks nearly the same as **FULL** (the original's ON) at much lower cost, or set **OFF** for more FPS.

#### SHADOWS

- **Shadows** (Default: game's default): Sun shadows (**OFF**, **HARD EDGES**, **SOFT EDGES**).
- **Shadow sharpness** (Default: game's default): Shadow detail (**LOWEST**, **LOW**, **MEDIUM**, **HIGH**). With this mod every level looks different.
- **Indoor shadows** (Default: **OFF**): Lets the nearest **1 LAMP** or **2 LAMPS** cast real shadows indoors. Requires **Shadows** to be on.

#### DETAIL

- **Textures** (Default: game's default): Surface sharpness (**LOWEST** to **BEST**). Higher uses more VRAM. Waits briefly before reloading so stepping through levels freezes only once.
- **Texture filtering** (Default: game's default; forced level defaults to **16x**): Keeps roads sharp at a distance (**OFF**, **PER SURFACE**, **2x**, **4x**, **8x**, **16x**).
- **Distant detail** (Default: game's default): How far away objects keep full detail (**NORMAL**, **FAR**, **FURTHER**, **VERY FAR**, **MAXIMUM**).
- **Texture memory limit** (Default: game's default): How much VRAM textures may use (25%, 40%, 70% of your card's VRAM, or **NO LIMIT**). Also shows live texture memory usage.

#### EFFECTS

- **Edge smoothing** (Default: game's default): Anti-aliasing (**OFF**, **FXAA**, **SMAA**, **TAA**). Shows **DONE BY UPSCALING** when upscaling is active.
- **Bloom** (Default: game's default) and **Bloom strength** (Default: **100%**): Glow around bright lights (**OFF**, **SUBTLE**, **FULL**; strength 0% to 200%).
- **Motion blur** (Default: game's default): Blurs fast movement while driving (**OFF**, **ON**, **SMOOTHER**).
- **Dark screen edges** (Default: **ON**) and **Color fringes** (Default: **ON**): Toggles for vignette and chromatic aberration.

---

### GO TO

- **PRACTICE — Pick a track / Proving grounds:** Jump straight to the full track picker (practice any track with any car and optional racers) or walk and drive freely in the Proving grounds. Nothing here changes your story.
- **WHERE YOU ARE NOW — Reset position / Restart / Quit to main menu:** **Reset position** moves your car or character back to the last safe spot without retiring you. **Restart** reloads the current race or area (disabled in online races). **Quit to main menu** returns to the title screen. Leaving an active race or area asks you to press twice to confirm.
- **STORY — Story calendar / Hide spoilers / Restore my story:** Visit or roll back to any reached story day (see Section 8). **Hide spoilers** (Default: **ON**) hides unreached story days, planets, and tracks. **Restore my story** undoes moving back to an earlier day.
- **GAME MODES — Single race / Time trial / Cups:** Jump straight to the game's normal menus. Progress and records save as usual.
- **COMPUTER DRIVERS — Driving style** (Default: **ORIGINAL**) and **Rubber banding** (Default: **ORIGINAL**): Controls how the computer drivers behave and catch up (see Section 7).

---

### SAVES

- **MY GAME — My campaigns / Save now / Save points:** Manage multiple playthroughs side by side, create a manual save point right away, or view and load save points from the main menu (see Section 8).
- **SAVING — Save messages** (Default: **ON**) and **Open save folder:** **Save messages** shows a small "GAME SAVED" note whenever the game writes your progress. **Open save folder** opens the Windows folder containing your mod campaigns and save points.

---

### PRACTICE

- **CAR AND START — Start practice / Change car / Back to the start line / After every lap:** Start practice on any track, swap cars mid-run without restarting (practice only), jump back to the start line while keeping ghosts and best laps, or choose what happens **After every lap** (Default: **DRIVE ON**; also **BACK TO THE LINE** and **LIKE MY GHOST**).
- **GHOST — Ghost car** (Default: **MY BEST LAP**), **Best lap with** (Default: **THIS CAR**), **Ghost color** (Default: **BLUE**), **Ghost marker** (Default: **ARROW AND DISTANCE**), **Nearby ghost** (Default: **STAYS**): Configure your see-through ghost car, color (including a custom color wheel), overhead marker, and whether it fades when right beside you (see Section 7).
- **LAP TIMES — Lap time difference** (Default: **ALWAYS**), **Lap list** (Default: **BY START TYPE**), **Best lap color** (Default: **GOLD**), **Delete my best laps**, **Restore my best laps** (appears after deleting): Control live time deltas, the split lap board on the left, new-best banner color (gold, purple, rainbow, or custom), and deleting/restoring this car's ghosts on the current track.
- **SECTIONS — Mark a section / Back to section start / Choose a section / When a section ends** (Default: **DRIVE ON**) / **Delete this section:** Create, retry, switch, loop, and delete up to 12 practice sections per track (see Section 7).
- **REWIND — Rewind** (Default: **ON**), **Pause after rewind** (Default: **OFF**, 0.0 to 3.0 seconds), **Stick shortcuts** (Default: **ON**): Rewind up to 30 seconds in practice, add a brief freeze to get ready after jumping back, or disable controller stick shortcuts to use your own keys instead.

---

### CHEATS

Cheats are **never saved** when you close the game, so every launch starts normal. They are **automatically turned off in online races**. Using car cheats disables lap records for that run, though story and cup progress still save.

- **IN THE CAR AND ON FOOT — No boundaries** (Default: **OFF**): Lets you leave the track or invisible walls without being reset or disqualified. You only return after falling for 10 seconds.
- **IN THE CAR:**
  - **Autopilot** (Default: **OFF**) and **Autopilot skill** (Default: **EXTREME**; choices: **NORMAL**, **INTENSE**, **EXTREME**, **BEYOND**): Lets the computer drive your car while you watch.
  - **Infinite hull**, **Infinite fuel**, **Infinite O2**, **Full RAM**, **Overdrive everywhere** (all Default: **OFF**): Prevent hull damage, fuel drain, or O2 drain; keep air intake at maximum; or unlock Overdrive anywhere.
  - **Top speed** (Default: **100%**, 10% to 500%), **Acceleration** (Default: **100%**, 10% to 500%), **Fixed speed** (Default: **OFF**, up to 6,000 KP/H): Adjust car speed or lock to a fixed speed while accelerating.
  - **Reset car settings:** Turns off all car cheats and restores speeds to normal.
- **ON FOOT:**
  - **Run speed**, **Acceleration**, **Air control**, **Jump strength**, **Gravity**, **Dash speed** (all Default: **100%**, 10% to 500%).
  - **Infinite jump** and **Infinite energy** (Default: **OFF**): Jump repeatedly in mid-air or keep your EN bar full.
  - **Reset on-foot settings:** Restores all on-foot options to normal.

---

### SOUND

- **MUSIC PLAYER — Play** (Default: **OFF**), **Now playing**, **Next song**, **Previous song**, **Volume** (Default: **100%** when replacing game music, **40%** when game sounds are turned down): Plays game songs or your own files instead of the usual music.
- **SONGS — Song list**, **Music source** (Default: **ALL SONGS**; also **MY OWN MUSIC** or any playlist), **Add to playlist**, **Shuffle** (Default: **ON**), **Plays per song** (Default: **2x**, 1x to 10x; your own songs always play once), **Hide song spoilers** (Default: **ON**), **My music folder** (opens `<game folder>\My Music`, supports MP3, M4A, AAC, FLAC, WMA, WAV, and OGG up to 20 minutes each).
- **PLAYLISTS — New playlist / Rename playlist / Delete playlist:** Create, rename, or remove custom playlists (deleting a playlist keeps all songs).
- **SONG PAIRS AND FINAL LAP — Follow the race** (Default: **OFF**), **Songs in races** (Default: **ONLY PAIRS**, shown when **Follow the race** is on), **Play pairs together** (Default: **ON**), **Song pairs:** Pair regular songs with final-lap partners so they switch automatically on the final lap or play back-to-back as one track.
- **PLAYER OPTIONS — Where it plays** (Default: **EVERYWHERE**; or **ONLY IN RACES**) and **Game sounds** (Default: **AS USUAL**; or **TURNED DOWN** to put music in front).
- **NOW PLAYING BAR — Show the bar** (Default: **WHEN A SONG STARTS**; also **OFF** and **ALWAYS**), **Bar position** (Default: **BOTTOM**; or **TOP**), **Bar size** (Default: **100%**, 70% to 150%): Displays the current song with moving equalizer bars; hides automatically in menus, pauses, and conversations.
- **GAME VOLUME — Music**, **Cars**, **Effects** (linked to the game's own volume settings), **Music in races** (Default: **100%**, 50% to 400%), **Even out volume** (Default: **OFF**): Balances all game tracks to the same loudness.

---

### ONLINE

Experimental online racing for 1 to 4 Steam friends (see Section 9 for full details).

- **ROOM — Open a room**, **Join a friend**, **Join with a code**, plus (while in a room) **Room page**, **Room code**, **Invite a friend**, and **Leave the room**.
- **RACE — Track** (hidden outside a room), **Laps** (Default: **3**, hidden outside a room), **Your car** (also used in practice), **My Kestrel** (build up to six free online-only White Kestrels with custom paint and parts without touching your story car), **My cups** (create up to 12 custom online cups), and **Start the race** (hidden outside a room).
- **ON THE TRACK — Short name** (Default: first 3 letters/digits of your Steam name), **Names over cars** (Default: **SHORT NAME**; also **FULL NAME** with distance, or **OFF**), **Player trails** (Default: **ON**), **Room sign** (Default: **ON**, reminds you while doing something else that you are in a room), **Connection display** (Default: **ALWAYS**; also **WHEN IT IS BAD** or **OFF**), **Share my playlists** (Default: **ON**, lets the host play your game-song playlists for the room).

---

### MOD

- **THIS MENU — Menu look / Shortcuts:** Open the subpages for menu appearance and shortcut keys.
- **HELP — Report a problem:** Creates a privacy-scrubbed diagnostic text file in `XF mod reports` (see Section 11).
- **STARTUP — Skip the intro** (Default: **OFF**): Skips startup logos straight to the main menu.
- **FIXES AND CHANGES — Fixes and changes** (Default: **ON**) and **See every change:** Turn off **Fixes and changes** to compare with the unmodded game (save protection stays active). Open **See every change** to toggle each of the 14 entries individually (all **ON** by default):
  - *Graphics:* **Faster bounced light**, **Working corner shading**, **Working FPS limit**, **Real shadow sharpness**.
  - *Bug fixes:* **Safe saves**, **Keep time trial records**, **Smooth jackets and hair**, **Protect my progress**, **Missing rewards**, **Small fixes**, **Lap times in time trials**.
  - *Game's own menus:* **Hold to scroll**, **Real resolution list**, **Allow shadows OFF**.
  - *Optional:* **Bounced light version** (compares rebuilt, original, and off when Bounced light is on OVERKILL) and **Faster reflections** (Default: **OFF**; runs OVERKILL reflections at ULTRA resolution for more speed).
- **PERFORMANCE DISPLAY — On-screen numbers** (Default: **OFF**; **FPS**, **FPS + LOWS**, **FULL**), **Position** (Default: **TOP RIGHT**), **Display size** (Default: **100%**), **Display background** (Default: **78%**), **Frame time graph** (Default: **OFF**; yellow and red bars mark stutter), **Graph length** (Default: **5 SECONDS**), **Reset the numbers**.
- **INPUT DISPLAY — Show my inputs** (Default: **OFF**; **AUTOMATIC**, **CONTROLLER**, **KEYBOARD**) and **Input display size** (Default: **100%**): Shows your live inputs while driving and on foot, or the autopilot's steering and boosts when autopilot is on.

#### MOD > Menu look

Customize **Style** (Default: **GAME**; or **BASIC**), **Font** (Default: **DEFAULT**; includes game fonts, Windows fonts, and **OpenDyslexic**), **Size** (Default: **100%**), **Color** (Default: **YELLOW**; or **YOUR OWN** color wheel), **Background** (Default: **100%**), **Menu position** (Default: **LEFT**; or **MIDDLE**, **RIGHT**), and **Reset the menu look**.

#### MOD > Shortcuts

Lists every built-in shortcut under **OPEN A LIST**, **OPEN A PAGE**, and **DO AT ONCE**, plus any options or cars you bound yourself under **FROM THE MENU** and **CARS**. By default, only **Next section** (`VIEW + RB`), **Previous section** (`VIEW + LB`), and **Ready or not** (`N` or `VIEW + DOWN`, if free) are pre-assigned.

---

<a id="s7"></a>

## 7. Practice

Open **GO TO > Pick a track** (or **PRACTICE > Start practice**) to launch practice on any track. At the bottom of the track picker you can pick your **CAR**, set **RACERS** (0 to 29 other cars, with custom cars and difficulty per racer or randomized), toggle **SAVE LAP RECORDS**, and open **MY GHOSTS**.

- **Practice lap records:** By default, practice saves nothing to the game's records. Turn on **SAVE LAP RECORDS** if you want clean solo practice laps to count as time trial records (Overdrive is then blocked, as in the game's own time trials; story and unlocks are still untouched).
- **Changing cars mid-run:** Open **PRACTICE > Change car** (or use a car shortcut) to switch cars at the same spot and speed without reloading. Changing cars invalidates only that lap for records and ghosts.

### Sections

Use sections to drill a single corner or stretch of track:

1. Drive to where you want the section to begin and press the **left stick** (or **PRACTICE > SECTIONS > Mark a section**).
2. Drive to where you want it to end and press again. You can save up to **12 sections per track**; each remembers its best time and stays saved on disk.
3. Tap the **right stick** (**Back to section start**) to jump back to the start with the exact speed, O2, hull, and fuel you had.
4. Switch between sections while driving with **VIEW + LB / RB** (**Choose a section**).
5. Hold the **left stick** for one second (**Delete this section**) to remove the active section.

If you fall off the track during a section try, the mod puts you right back at the section start. Set **When a section ends** to **REPEAT** to loop automatically.

### Rewind and Instant Restart

- Hold the **right stick** (or your rewind shortcut) to run time backward up to **30 seconds**. Other cars rewind too. Let go to drive on.
- Set **Pause after rewind** (0.1 to 3.0 seconds) if you want a brief freeze to line up your steering before moving again.
- Rewinding or jumping to a section stops that lap from counting for ghosts or records; the next full lap counts again.
- Use **PRACTICE > Back to the start line** to reset instantly to a standing start without reloading the track.

### Ghosts and Lap Times

- Your clean solo laps in both **Practice** and the game's own **Time trial** are recorded as see-through ghosts.
- The mod stores **standing-start** and **rolling-start** best laps separately for every car, so you always race a fair comparison.
- **Lap time difference** shows green (faster) and red (slower) deltas live on track and in a summary banner at the finish line, including start-speed difference against your best lap.
- **Lap list** on the left separates **STARTING LINE** and **ROLLING START** times instead of mixing them.
- **After every lap** lets you keep going (**DRIVE ON**), jump back to a standing start (**BACK TO THE LINE**), or start each lap matched to your ghost's exact position, speed, and O2 (**LIKE MY GHOST**; laps started this way do not save records).
- Open **MY GHOSTS** on the track picker to review all saved best laps, jump straight into racing any ghost, delete laps, or restore the last deleted batch.

### Free Roam

The rightmost column on the track picker holds two large open maps for free driving:

- The **training map** with its full road network, unlocked once you reach 150 points in its trials (just like in the game).
- A **second open map**, which appears once your story reaches it.

Turning off **Hide spoilers** (or enabling **Unlock everything** in an online room) opens both right away. Free roam has no laps and no computer rivals, keeps your fuel full, repairs your car if hull runs low, and puts you back on the last safe road spot if you fall off.

### Computer Drivers

Under **GO TO > COMPUTER DRIVERS**:

- **Driving style** (Default: **ORIGINAL**, exactly as the game made them): In the original game, the computer drivers steer only partly for the first seconds after the start, and only half as much on the lower difficulties. That may well be on purpose, to set the difficulty. **MODIFIED** gives them full steering from the start and changes how they aim, boost, overtake, use the width of the road, choose routes where the road splits, and carry on after a fall. In our measurements they touched the walls less often and were a few percent faster. **MODIFIED, NOT STORY OR CUPS** uses this in practice, in single races started from the mod and online. **MODIFIED EVERYWHERE** applies it to the story and cups too.
- **Rubber banding** (Default: **ORIGINAL**): Reduces (**GENTLE**) or removes (**OFF**) the game's speed catch-up for drivers ahead of or behind you (also disables late-race braking on **OFF**). Requires **Driving style** to be set to one of the **MODIFIED** options.

---

<a id="s8"></a>

## 8. Campaigns, Save Points, Story Calendar, and Hiding Spoilers

### Campaigns

The original game has only one save slot. **SAVES > My campaigns** lets you keep several playthroughs side by side.

- Your existing save automatically becomes your first campaign.
- From the **main menu**, you can switch campaigns, copy or rename a campaign, delete an inactive campaign (and restore the last deleted one), or start a new campaign:
  - **New Game Plus:** Restarts the story while keeping your unlocked cars, tracks, and cups.
  - **From Zero:** Starts completely fresh, as on day one.
- Each campaign has its own story progress and save points. Settings, lap records, ghosts, sections, and music playlists are shared across all campaigns.
- If Steam Cloud or another computer changes your save outside the mod, the mod automatically saves your current campaign's previous state as a save point so nothing is overwritten.

### Save Points

- Press **SAVES > Save now** at any time to snapshot your current campaign (up to **30 manual save points** per campaign). If you are in the middle of a race or scene where the game does not save, the save point captures the last time the game saved.
- Open **SAVES > Save points** from the main menu to jump back to any saved point. Before rolling back, the mod automatically keeps your current progress as a new save point.

### Story Calendar and Hiding Spoilers

- Open **GO TO > Story calendar** to browse every story day you have reached, each with a short note.
- From the calendar, you can **visit** a day just to look around (nothing is saved while visiting), or **move your story back** to an earlier day you have already played.
- If you moved your story back, **GO TO > Restore my story** returns it to where you were before.
- **GO TO > Hide spoilers** is **ON** by default and hides story days, planets, and tracks you have not yet reached (locked cars are always hidden). **SOUND > SONGS > Hide song spoilers** is also **ON** by default and hides songs you have not yet heard in the current campaign.

---

<a id="s9"></a>

## 9. Online with Friends

> **EXPERIMENTAL FEATURE**
>
> Online racing has been tested with **two devices in one home** over Steam and with simulated lag on one PC. It has **not yet been tested over long internet distances or with 3 or 4 real players**. Everyone in a room must use the **same mod version**.

Online races support **1 to 4 Steam friends**. Cheats are automatically disabled online, and nothing in an online room changes your story, cups, or lap records.

### Making a Room and Inviting Friends

1. Start the game from Steam and open **ONLINE > Open a room**.
2. The **Room page** opens automatically and shows all player cards, cars, connections, and race settings.
3. Choose **Who can join** (under **PLAYERS**):
   - **FRIENDS OF THE HOST** (default): Only your Steam friends can stay.
   - **FRIENDS OF EVERYONE:** Friends of any player in the room can find it; non-friends of the host wait for approval.
   - **INVITED ONLY:** Hidden from friends lists; join only by Steam invite or room code.
4. Invite friends with **Invite a friend** (opens the Steam invite dialog), let them click **ONLINE > Join a friend** (or **Join game** in Steam), or share the **Room code**.

Friends cannot see your room automatically if you or they are set to **Invisible** in Steam, if the game is marked **Private** in Steam, or if **Who can join** is **INVITED ONLY**. Direct Steam invites and the room code still work.

### The Room Code and Letting Somebody In

- The host sees an **8-letter Room code** at the top of the room page (press **Room code** to copy it). It stays valid only until that room closes.
- Friends open **ONLINE > Join with a code** and type or paste (**Ctrl+V**) the code.
- **Knowing the code is never enough by itself.** Under **FRIENDS OF THE HOST**, non-friends are turned away automatically. Under **FRIENDS OF EVERYONE** or **INVITED ONLY**, a player who is not a Steam friend of the host waits at the door—unseen and unheard—until the host selects **LET SOMEBODY IN?** at the top of the room page and chooses **YES** or **NO**.

### Ready, Spoilers, and Countdown

1. Guests pick their car (or build a free online-only **My Kestrel**) and press **PRESS HERE WHEN READY** on the room page—or use the **Ready or not** shortcut (default `N` or `VIEW + DOWN`).
2. If the host picks a track a guest has not reached in their story, that guest must first choose **PLAY IT ANYWAY** or **ASK FOR ANOTHER TRACK** on the room page.
3. When the host chooses **START THE RACE**, everyone sees a **5-second countdown**.
4. Any player can press **Ready or not** (or the top room button) to pause the countdown if they need a moment. Pressing again resumes it, or the host can choose **START WITHOUT THEM**.
5. Players who are busy in the story or in another game race are never pulled away—they sit that race out unless they pause the countdown and leave to a menu first.

### Race Rules, Cups, and Practice Together

On the room page, the host sets:

- **Race or practice:** Switch between **RACE** and **PRACTICE TOGETHER** (drive together on any track or free roam map with sections, start line, ghosts, and live car swaps; rewind is off, and others can join at any time).
- **Race or cup:** Run a **SINGLE RACE**, one of the game's unlocked cups, a **RANDOM CUP** (4 tracks everyone has reached), or a custom cup created under **ONLINE > My cups** (up to 12 cups of 2 to 12 tracks). Cup points are **10, 7, 5, and 3** among players (computer drivers do not take cup points; wrecking out or timing out scores 0).
- **RACE RULES:** **Contact** (ON/OFF), **Computer drivers** (0 to 12, simulated on the host's PC using the host's practice racer setup), **After a wreck** (**BACK ON THE TRACK** or **OUT, WATCH THE OTHERS**), **Finish timer** (OFF, or 15 to 90 seconds once only one player is left driving), and **Track intro** (ON/OFF).
- **MUSIC:** Play all game songs or any player's game-song playlist in sync for everyone (tracks that would spoil someone are skipped, and personal audio files in `My Music` are never sent). Each player can set **Listen to** to **THE ROOM** or **MY OWN MUSIC**.

### Watching Others

If you finish early or are knocked out under **OUT, WATCH THE OTHERS**, you can watch the remaining players and computer drivers through the game's own camera.

- After a wreck, the game's out screen appears first; press **A / Enter** to jump straight to watching.
- Switch between cars with **L1 / R1** (**Q / E** or Left/Right arrows).
- Press **A / Enter** to open the room page while watching.

### When Somebody Leaves

- If a guest leaves mid-race, everyone else continues normally. If they already finished, their place, win, and cup points stay recorded and return if they rejoin.
- If the host leaves, another player automatically becomes the new host and inherits the room's settings. If computer drivers were active during a race, those computer drivers leave with the old host (any that already finished keep their places).
- The host can also transfer control manually (**Change host**) or kick a player (**Remove a player**; removed players cannot rejoin that room).

---

<a id="s10"></a>

## 10. Upscaling, DirectX 12, and Frame Generation

**DirectX 12**, **AMD FSR**, and **Frame generation** are **experimental** and **OFF by default**. None of them have been tested on an AMD graphics card.

| Feature | Supported Graphics Cards | DirectX Required | Extra Setup Needed |
|---|---|---|---|
| **DLSS** (upscaling) | NVIDIA RTX | DX11 or DX12 | Download `nvngx_dlss.dll` from NVIDIA (Section 3) |
| **XeSS** (upscaling) | Intel Arc (DX11); any newer card (DX12) | DX11 or DX12 | Included in the download |
| **FSR** (upscaling, *experimental*) | Any newer card (FSR 4 on newer Radeon, FSR 3.1 on others) | DX12 only | Included in the download |
| **Frame generation** (*experimental*) | RTX 40/50 for DLSS (up to card's limit); other newer cards for Intel XeSS (up to 4X on Intel Arc, 2X on others) | DX12 + Upscaling | Optional: 6 NVIDIA Streamline files for DLSS FG (Section 3); XeSS FG is included |
| **Low latency — REFLEX** | NVIDIA | DX11 only | Included (uses **ON** in DX12) |

### Switching to DirectX 12

1. Open **GRAPHICS > DirectX version** and change it to **DIRECTX 12**.
2. Press **A / Enter** to restart the game right away (or close and relaunch it later).
3. If DirectX 12 fails to reach the main menu, start the game again: the mod detects the failed launch, switches back to **DIRECTX 11** automatically, and tells you in the main menu.

### Is Frame Generation Worth It on My Screen?

With NVIDIA's version, all frames together cannot go above your screen's refresh rate. On a 60 Hz screen, **2X** therefore leaves only 30 real frames per second and **3X** only 20: the picture may look smooth, but the car reacts more slowly. Use it on screens with 120 Hz or more, and leave it **OFF** on a 60 Hz screen.

### If Upscaling or Frame Generation Does Not Work

- **Upscaling pauses in split screen:** It only works for a single camera view and turns back on when split screen ends.
- **Upscaling fails repeatedly:** The mod falls back to normal rendering so the game stays playable. Change an upscaling option to retry, or switch **Upscaling** to **OFF**.
- **Frame generation stays off or stops:** Make sure **DirectX version** is **DIRECTX 12** (restarted), **Upscaling** is turned on, and you are not in a menu or loading screen (frame generation pauses there automatically). If it hits a driver error, change **Frame generation** to **OFF** and back to retry, or leave it **OFF**.
- **Missing Windows component:** Install the Visual C++ runtime listed in Section 11.

---

<a id="s11"></a>

## 11. Problems and Troubleshooting

### The Mod Pauses Itself

The mod stops itself on purpose in three situations, showing a banner at the top of the main menu:

1. **The game was updated:** This version of the mod does not recognize the new game files yet. It first copies your save (because the game itself can delete saves from an older version) and pauses itself. Look for an updated mod release first. If you still want to run the mod at your own risk, press **F1** or both sticks in the main menu, then restart the game.
2. **No backup could be made:** If the mod cannot write its automatic save backup (for example, disk full or folder permissions blocked), it stays off. Free up disk space or back up your `.gs` files manually.
3. **Three failed starts in a row:** If the game crashes or closes before reaching the main menu three times in a row, the mod steps aside for one launch so you can start the game cleanly.

If only one part of the mod fails to initialize after a game update, the rest stays active and a warning message tells you how many parts could not start.

### The Game Does Not Start

- Rename `winhttp.dll` in the game folder to `winhttp.off` and launch the game again. That disables the mod completely without touching your files.
- If the crash happened right after turning on **DIRECTX 12**, simply launch the game once more so the mod can automatically fall back to **DIRECTX 11**.

### A Part of Windows Is Missing

If upscaling reports that a part of Windows is missing, download and install **Microsoft Visual C++ 2015-2022 Redistributable (x64)** from Microsoft, then restart the game.

### Options That Say NOT AVAILABLE (or Similar)

- **Upscaling shows `(NOT AVAILABLE)`:** Check the note at the bottom of the **GRAPHICS** page. Common causes are a missing `nvngx_dlss.dll` file for DLSS, **FSR** selected while running DirectX 11, an unsupported graphics card or older driver, or the missing Visual C++ runtime above.
- **Upscaling shows `(PAUSED)`:** Normal during split screen.
- **Frame generation says not available or needs restart:** Requires **DIRECTX 12** (restarted), **Upscaling** turned on, and a supported card and driver.
- **IN PRACTICE ONLY / ON A TRACK ONLY / NEEDS OVERKILL / NO OTHER PLAYERS:** The option only works when you are in that mode or have the required setting enabled.

### Reporting a Problem

1. Open **MOD > Report a problem**.
2. The mod writes a text file into `XF mod reports` inside the game folder and opens that folder behind the game.
3. Open the newest file, read through it, and type what happened at the top under `WHAT HAPPENED:`.
4. Attach that file when sharing your report.

Nothing is sent automatically. The report includes your game/mod version, Windows and hardware specs, non-default numeric and toggle settings, and recent mod logs. Windows user names, PC names, Steam names, friend names, folder paths, account and room numbers, IP addresses, and email addresses are removed automatically.

---

<a id="s12"></a>

## 12. Where Your Data Is, Privacy, and Licenses

### Where Your Data Lives

- **Game saves and settings:** `<game folder>\XF ExtremeFormula_Data\` (`Save.gs`, `ChalProgress.gs`, `ChalProgressSTORY.gs`, `Records.gs`, `Settings.gs`, `GraphicSettings.gs`).
- **Mod automatic save backups:** `Documents\XF mod save backups` (or `<game folder>\XF mod save backups` if Windows blocks `Documents`).
- **Mod data while installed:** Inside `<game folder>\BepInEx\`:
  - `Campaigns` (campaigns and save points)
  - `Ghosts` (saved ghost laps and recently deleted ghosts)
  - `LapTimes` (split lap boards)
  - `Sections` (saved practice sections)
  - `StoryDays` (story backups, including `StoryDays\deleted` when a story is reset or deleted)
  - `config\local.xf.perffix.cfg` (mod settings)
  - `cache\cars` (car pictures generated from your own game)
- **Your own music:** `<game folder>\My Music`.
- **Problem reports:** `<game folder>\XF mod reports`.
- **Kept after uninstalling:** `<game folder>\XF mod - my data`.

### Privacy

- This mod has **no server of its own**, collects no data, sends no telemetry, and downloads nothing.
- Online play runs entirely through **Steam** over Valve's relay servers so players do not see each other's internet (IP) address.
- Shared room music sends only song numbers and timestamps. Your own files in `My Music` never leave your PC.
- Problem reports stay on your PC until you choose to share them, and personal details are scrubbed before the file is written.

### Licenses

This mod is open source under the MIT License: you may use, change and share it, as long as the license text stays with it. It comes without any warranty. The license covers the mod's own code, not the game and not the parts made by others. The source code is at `https://github.com/BASTARD07/xf-mod`.

Full license texts for third-party parts included with or used by this mod are in the `XF mod - licenses` folder inside the game folder:

- **BepInEx 5.4.23.5** and **Unity Doorstop 4.5.0** (`winhttp.dll`): LGPL 2.1.
- **HarmonyX / Harmony**, **Mono.Cecil**, **MonoMod**, **NVIDIA NVAPI**, and **Steamworks.NET** (bundled with the game): MIT License.
- **OpenDyslexic** font: SIL Open Font License 1.1.
- **Intel XeSS, XeSS-FG, XeLL** and **AMD FSR**: included under their respective licenses in `XF mod - licenses`.
- **NVIDIA DLSS SDK / Streamline:** The mod's integration helpers contain source code provided by NVIDIA Corporation under NVIDIA's SDK licenses; NVIDIA's own DLL files are not included and are downloaded directly by the player.

---

<a id="s13"></a>

## 13. Known Limits of This Beta

- **Limited hardware testing:** Tested on only two computers so far.
- **Untested platforms and cards:** **AMD graphics cards** and **Steam Deck / Linux** have not been tested.
- **Online testing limits:** Online racing has only been tested with two devices in one home—not yet over long distances or with 3 or 4 players. Everyone in a room must use the same mod version.
- **Experimental graphics features:** **DirectX 12**, **AMD FSR**, and **Frame generation** are experimental and off by default.
- **DirectX 11 vs. 12 trade-off:** **NVIDIA Reflex** works only in DirectX 11, while **AMD FSR** and **Frame generation** require DirectX 12.
- **Split screen:** Upscaling pauses automatically during split screen.
- **Online practice:** Rewind is not available in online **Practice together**.
- **Game updates:** After an official game update, the mod pauses itself until a compatible update of the mod is released.
- **Custom music limits:** Files in `My Music` can be up to 20 minutes each and are not shared with other players in online rooms.
