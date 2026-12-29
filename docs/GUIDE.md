**Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

# XF Mod: Player's Guide

*For version 0.90.1 (beta)*

XF Mod is an unofficial mod for XF Extreme Formula by Feperd Games. It isn't made or supported by the developer. You need to own the game.

This is a beta. It has only been tested on two PCs. AMD graphics cards, Steam Deck and Linux haven't been tested.

Sections 1 to 3 cover installation and the basics. The rest is a reference.

1. [Back up your save](#s1)
2. [Installation](#s2)
3. [Getting started](#s3)
4. [Using the menu](#s4)
5. [Practice](#s5)
6. [Saves and story](#s6)
7. [Playing online](#s7)
8. [DLSS, XeSS, FSR and frame generation](#s8)
9. [All options](#s9)
10. [Troubleshooting](#s10)
11. [Updating, disabling and uninstalling](#s11)
12. [Files, privacy and license](#s12)

<a id="s1"></a>

## 1. Back up your save

> **Do this before you install the mod.**
>
> 1. Close the game.
> 2. In Steam, right-click the game and select **Manage > Browse local files**. This opens the game folder.
> 3. Open the `XF ExtremeFormula_Data` folder.
> 4. Copy these six files to a folder **outside the game folder**, such as Documents or a USB drive:
>    - `Save.gs`
>    - `ChalProgress.gs`
>    - `ChalProgressSTORY.gs`
>    - `Records.gs`
>    - `Settings.gs`
>    - `GraphicSettings.gs`
>
> These files contain your progress, records and settings. If one is missing, the game hasn't created it yet.

**Restoring your backup:** close the game and copy the files back into `XF ExtremeFormula_Data`. This overwrites your current save, so back that up first if you want to keep it. If Steam asks which save to use, choose the one on this computer.

**Automatic backups:** the mod backs up your save before it runs for the first time, and again after every update of the game or the mod. You can find these backups in the `XF mod save backups` folder in Documents. They include your campaigns. If Windows blocks access to Documents, the folder is created in the game folder instead. The mod never deletes these backups. If it can't make one, it stays off.

Don't rely on automatic backups alone. Keep your own copy too.

**If you use multiple campaigns:** the six files above only contain the campaign you're currently playing. To back up the others, select **SAVES > Open save folder** in the mod menu and copy that folder too.

<a id="s2"></a>

## 2. Installation

Everything you need is in the download, including BepInEx, the mod loader. You don't need to install it separately.

1. Download `XF-mod-0.90.1-beta.zip`. You don't need the "Source code" files on the download page.
2. Close the game and [back up your save](#s1).
3. In Steam, right-click the game and select **Manage > Browse local files** to open the game folder.
4. Extract the contents of the zip into the game folder, next to `XF ExtremeFormula.exe`.
5. Start the game from Steam. **XF MOD 0.90.1 BETA** should appear in the bottom right corner of the main menu.
6. Press **F1**, or press **both sticks in**, to open the mod menu.

**If the version number doesn't appear,** make sure `winhttp.dll` and the `BepInEx` folder are directly in the game folder, not inside another folder.

To use DLSS on an NVIDIA RTX card, you need one more file. See [Add DLSS](#dlss).

<a id="linux"></a>

### Steam Deck and Linux (untested)

Add this to the game's launch options in Steam:

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

<a id="other-mods"></a>

### Using other BepInEx mods

If you already use BepInEx 5 with this game, you can keep your version. Copy only these from the zip:

- `BepInEx\plugins`
- `BepInEx\patchers`
- `XF ExtremeFormula_Data`
- `XF mod - UNINSTALL.cmd`

<a id="s3"></a>

## 3. Getting started

### Start practicing

1. Open the menu and go to **GO TO**.
2. Choose **Pick a track**.
3. Choose your car at the bottom of the page. The first time, this takes about ten seconds.
4. Choose a track. It loads right away.
5. Hold the **right stick** in to rewind. Let go to continue driving.

On a keyboard, assign a key to **Rewind (hold)** under **MOD > Shortcuts**.

Practice never changes your story.

### Set up graphics

1. Go to **GRAPHICS** and choose a **Preset**: **FAST**, **BALANCED** or **BEST LOOKING**. Your previous settings are saved as **MY SETTINGS**.
2. Set **Upscaling** to an option your graphics card supports (see [section 8](#s8)). This makes the game run faster.
3. Set **Low latency** to **ON**, or to **REFLEX** if you have an NVIDIA card. This reduces input lag.

Recommended starting points:

**Low-end PC**

- Preset: FAST
- Upscaling quality: PERFORMANCE or BALANCED
- Light haze: FAST or OFF

**High-end PC**

- Preset: BALANCED or BEST LOOKING
- Upscaling quality: QUALITY
- Light haze: FAST or FULL

**Handheld**

- Preset: FAST
- Upscaling quality: PERFORMANCE or BALANCED
- FPS limit: 40 to 60
- Light haze: FAST or OFF

To see how fast the game runs, turn on **On-screen numbers** on the [**MOD** page](#p8).

<a id="s4"></a>

## 4. Using the menu

The game is paused while the menu is open. On the GRAPHICS page it keeps moving very slowly, so you can see your changes right away. Online races are not paused.

### With a controller

Button names are for Xbox controllers, with PlayStation buttons in parentheses.

- **Both sticks in:** open or close the menu
- **Left stick or D-pad:** navigate the menu and change values
- **A** (Cross): select
- **B** (Circle): back
- **LB / RB** (L1 / R1): switch pages
- **Y** (Triangle): reset to default
- **View** (Share): search
- **Right stick:** move the camera

### With keyboard and mouse

- **F1:** open or close the menu
- **F2:** open the GO TO page
- **Arrow keys:** navigate the menu and change values
- **Enter:** select
- **Esc** or **right-click:** back
- **Q / E:** switch pages
- **R:** reset to default
- **/** or **Ctrl+F:** search

With the mouse, click an option to change it. Click a number to type a value.

### Extra buttons on the GRAPHICS page

- **Hold X** (Square) or **C:** preview the option at its lowest setting
- **RT** (R2) or **F:** sort the options by performance cost
- **LT** (L2) or **G:** measure the performance cost of the selected option

### Search

Type what you're looking for, such as "framerate". Small typos are fine. Select a result to jump to that option.

<a id="shortcuts"></a>

### Shortcuts

You can assign a key or button to almost every option.

1. Highlight an option without opening it. A small **+** means it doesn't have a shortcut yet.
2. Press an unused key. On a controller, hold **View**, **LT** or a stick button, then press another button.
3. To remove the shortcut, press the same key on that option again.

If the key is already in use, the menu tells you. Press it again to reassign it. Keys used by the game or the menu can't be assigned.

### Fixed shortcuts

- **F6:** turn infinite jump on or off (on foot)
- **F7:** compare bounced light with the original (OVERKILL only)
- **F8:** turn all of the mod's fixes and changes off or on, including upscaling

If the game suddenly looks or behaves differently, you may have pressed one of these.

### What the labels mean

- **NEW:** added by this mod
- **CHANGED:** an option from the game that works differently with this mod
- **EXPERIMENTAL:** not tested on enough PCs yet
- **SAVED:** the game still saves your progress while you use this
- **NOT SAVED:** nothing you do here is saved to your story
- **SAFE:** never affects your progress
- **CAREFUL:** read the description first, as you could lose something

### Version number

The version number is in the bottom right corner of the main menu and above the mod menu.

<a id="s5"></a>

## 5. Practice

Choose **GO TO > Pick a track**. You can use every track you've reached in the story and every car you've unlocked. At the bottom of that page you choose your car and up to 29 other racers.

### Practice a section

A section is a part of the track that you can repeat.

1. Drive to where the section should start and press the **left stick** in.
2. Drive to where it should end and press the **left stick** in again.
3. Tap the **right stick** to go back to the start. You restart with the same speed, O2, fuel and hull as the first time.

You can save up to 12 sections per track. Hold **View** and press **LB** or **RB** to switch between them. To delete one, hold the left stick in for one second. On a keyboard, use the options on the [**PRACTICE** page](#p4) or assign keys to them.

To repeat a section automatically, set **When a section ends** to **REPEAT**.

### Rewind

Hold the **right stick** in to rewind up to 30 seconds. The other cars rewind too. Let go to continue driving.

### Race your ghost

The mod records your best laps and shows them as a transparent car. Best laps are saved separately for each car.

Laps are also separated by how they start:

- **Starting line:** the lap began from a standstill.
- **Rolling start:** you were already moving when you crossed the line.

While you drive, green numbers mean you're ahead of your best lap. Red numbers mean you're behind.

To see all your ghosts, open **MY GHOSTS** at the bottom of the track page.

### Which laps are recorded

The mod records laps for your ghosts when you drive alone and without cheats. A lap isn't recorded if you rewind, jump to a section or change cars during it. The next full lap is recorded as usual. If you use a car cheat, no laps are recorded until you reload the track.

Practice laps aren't added to the game's own records. To add them, turn on **SAVE LAP RECORDS** on the track page. This disables Overdrive, just like in the game's time trials.

### Free roam

The last column of the track page has two large maps where you can drive freely, without laps or opponents. The first one unlocks when you have 150 points in its trials, as in the game. The second one unlocks when you reach it in the story. You have unlimited fuel, and if you fall off, you're put back on the road.

### Computer drivers

By default, computer drivers work the way they do in the original game. To change this, set **GO TO > Driving style** to one of the two **MODIFIED** choices. These make them steer fully from the start and change how they boost, overtake and choose their line. In our tests, they hit walls less often and were a few percent faster.

<a id="s6"></a>

## 6. Saves and story

### Multiple campaigns

The game only has one save. With the mod, you can keep multiple campaigns. Your current save becomes the first one.

Open **SAVES > My campaigns** in the main menu. There you can start, switch, copy, rename or delete campaigns. You can't delete the one you're playing, and you can restore the last one you deleted. There are two ways to start a new campaign:

- **New Game Plus:** the story starts over, but you keep your cars, tracks and cups.
- **From Zero:** everything starts over.

Each campaign has its own story and save points. Settings, lap records, ghosts, sections and playlists are shared between campaigns.

### Save points

**SAVES > Save now** creates a copy of your progress that you can return to later. During a race or a scene, it uses the game's last save. You can have up to 30 save points per campaign.

To go back, open **SAVES > Save points** in the main menu. Your current progress is saved as a save point first, so you can undo this.

<a id="calendar"></a>

### Story calendar

**GO TO > Story calendar** shows every day of the story you've reached, with a short summary of the days you've played. You can visit a day without anything being saved. You can also move your story back to an earlier day. **Restore my story** undoes that.

<a id="unlock"></a>

### Unlock everything

The [**CHEATS** page](#p5) has two ways to unlock every car and track:

- **Unlock all for now:** everything is unlocked until you close the game. Your save isn't changed. Anything you win is still saved as usual.
- **Unlock all in this save:** everything is permanently unlocked in this campaign. This only works in the main menu. The mod creates a save point first, so you can undo it.

Both unlock cars, cups and tracks. Your story progress doesn't change. This can reveal things you haven't reached yet, so the mod asks you to confirm.

### Spoilers

The mod hides days, tracks and songs you haven't reached yet. To see everything, turn off **Hide spoilers** on the [GO TO page](#p2) and **Hide song spoilers** on the [SOUND page](#p6). Locked cars stay hidden until you unlock them.

<a id="s7"></a>

## 7. Playing online

> **Online play is experimental.** It has only been tested with two PCs on the same home network. Long distances and races with 3 or 4 players haven't been tested.

You can race with Steam friends, up to 4 players in total. Everyone needs the same version of the mod. Online play doesn't affect your story. Car and on-foot cheats are disabled.

### Open a room

1. Start the game from Steam.
2. Choose **ONLINE > Open a room**.
3. Choose **Invite a friend**, or give your friend the **room code** at the top of the page.

### Join a room

There are three ways to join:

- Accept the invite in Steam.
- Choose **ONLINE > Join a friend**.
- Choose **ONLINE > Join with a code** and enter the 8 letters.

If you can't see your friend's room, one of you may be set to Invisible on Steam or have the game marked as private. Invites and room codes still work.

### Who can join

The host decides this under **Who can join**:

- **FRIENDS OF THE HOST:** only the host's Steam friends
- **FRIENDS OF EVERYONE:** friends of anyone in the room can find it too
- **INVITED ONLY:** nobody can see the room, so players need an invite or the code

The room code alone isn't enough to get in. Players who aren't on the host's Steam friends list need the host's approval, or they're turned away.

### Start a race

1. The host chooses a track or a cup.
2. Everyone chooses a car. Everyone except the host selects **PRESS HERE WHEN READY**.
3. The host selects **START THE RACE**. A 5-second countdown begins.
4. Once everyone has loaded, the game's own countdown starts.

To stop the first countdown, press the ready button again. The race waits until you're ready or the host starts without you.

If you haven't reached the track in your story, the mod asks you first. You can play it anyway or ask for a different one.

If you're in the story or another race, you won't be pulled out of it. The others race without you.

### Host settings

- **Race or practice:** in practice everyone drives freely, and others can join at any time. Rewind is disabled.
- **Race or cup:** a single race, one of the game's cups, a random cup or a custom cup. Players who finish get 10, 7, 5 and 3 points. Computer drivers don't get points.
- **Computer drivers:** up to 12.
- **Contact:** whether cars can touch and attack each other.
- **After a wreck:** respawn, or drop out and watch.
- **Finish timer:** how long the last player has after everyone else finishes.
- **Track intro:** whether the track's opening scene plays first.
- **Room music:** the same song for everyone. Your own music files are never sent.
- **Unlock everything:** unlocks all cars and tracks in this room only. This can contain spoilers.

### Spectating

After you finish or drop out, you can watch the rest of the race. Switch between the cars with **LB / RB** (L1 / R1) or **Q / E**.

### If someone leaves

The race continues. Players who already finished keep their position and points. If the host leaves, another player becomes the host, and computer drivers still on the track disappear.

<a id="s8"></a>

## 8. DLSS, XeSS, FSR and frame generation

### What upscaling does

Upscaling renders the game at a lower resolution and scales it up to full size, which makes the game run faster. The options depend on your graphics card:

**DLSS**

- For NVIDIA RTX cards
- Requires a file from NVIDIA (see [Add DLSS](#dlss))

**XeSS**

- For Intel Arc cards
- Also works on other recent cards with DirectX 12

**FSR** (experimental)

- For recent cards from any manufacturer
- Requires DirectX 12

<a id="dlss"></a>

### Add DLSS

The file from NVIDIA isn't included in the download.

1. Open `https://github.com/NVIDIA/DLSS`
2. Go to `lib`, `Windows_x86_64`, `rel` and download `nvngx_dlss.dll`.
3. Copy the file to `BepInEx\plugins` in the game folder.
4. In the game, set **GRAPHICS > Upscaling** to **DLSS**.

<a id="dx12"></a>

### Switch to DirectX 12 (experimental)

1. Set **GRAPHICS > DirectX version** to **DIRECTX 12**.
2. Press **A** or **Enter** to restart the game.

If the game doesn't start, try starting it again. It will switch back to DirectX 11 automatically. The **REFLEX** setting for Low latency currently only works with DirectX 11. With DirectX 12, the mod uses ON instead. If you add NVIDIA's own frame generation (below), Reflex is used too.

<a id="framegen"></a>

### Frame generation (experimental)

Frame generation adds extra frames between the real ones, so motion looks smoother. It doesn't reduce input lag. It requires DirectX 12, and upscaling has to be on.

> **Use this only on a monitor with 120 Hz or more.** On a 60 Hz monitor, NVIDIA's version at 2X leaves only 30 real frames per second, which increases input lag.

The download includes Intel's version. It can do up to 4X on Intel Arc and 2X on other cards.

NVIDIA's own version is for RTX 40 and 50 cards. To add it:

1. Open `https://github.com/NVIDIA-RTX/Streamline/releases`
2. Download `streamline-sdk-v2.14.16.zip` and open the folder `bin\x64` in it (not `development`).
3. Copy these six files into `BepInEx\plugins`:
   - `sl.interposer.dll`
   - `sl.common.dll`
   - `sl.dlss_g.dll`
   - `sl.reflex.dll`
   - `sl.pcl.dll`
   - `nvngx_dlssg.dll`
4. In the game, switch to DirectX 12 and restart. Then turn on **Upscaling** and **Frame generation**.

<a id="s9"></a>

## 9. All options

Defaults are in parentheses. "As in the game" means the mod doesn't change your setting.

- [GRAPHICS](#p1)
- [GO TO](#p2)
- [SAVES](#p3)
- [PRACTICE](#p4)
- [CHEATS](#p5)
- [SOUND](#p6)
- [ONLINE](#p7)
- [MOD](#p8)

<a id="p1"></a>

### GRAPHICS

#### General

**Preset** (ORIGINAL GAME)  
Changes most options at once. Your own settings are saved as MY SETTINGS.

**DirectX version** (DIRECTX 11)  
DirectX 12 is experimental. It's required for FSR and frame generation.

**Test graphics options**  
Measures the performance cost of each option at your current location. It takes about 20 seconds and doesn't work in menus. It only appears when the page is sorted by performance cost.

#### Screen

**Screen resolution** (your monitor)  
The resolution of the whole game. If you need more performance, lower 3D resolution instead.

**3D resolution** (same as the screen)  
The resolution of the 3D world. Menus and text stay sharp.

**Render scale** (100%)  
3D resolution as a percentage. Lower is faster. Above 100% is sharper but much slower. With upscaling on, this is the resolution before upscaling.

**Aspect ratio** (your monitor)  
The shape of the picture. If it doesn't match your monitor, you'll see black bars or a stretched picture.

**All aspect ratios** (OFF)  
Shows more aspect ratios, such as 4:3 and ultrawide.

**Window mode** (FULL SCREEN)  
Full screen or windowed.

#### Upscaling

**Upscaling** (OFF)  
DLSS, XeSS or FSR. See [section 8](#s8).

**Upscaling quality** (QUALITY)  
The resolution before upscaling. Lower is faster. DLAA (NATIVE AA with XeSS and FSR) uses full resolution and only smooths edges.

**Custom size** (75%)  
Sets the resolution before upscaling as a percentage. This changes the quality to CUSTOM.

**Sharpness** (40%)  
Sharpens the final image. Lower it if edges look too harsh.

**Full-size reflections** (ON)  
Keeps reflections sharp while upscaling. OFF is faster.

**DLSS model** (AUTOMATIC)  
Which DLSS model is used. L and M are slower on RTX 20 and 30 cards.

**Upscaling by place** (OFF)  
Uses different upscaling settings in different places. This adds three options: **On foot**, **In races** and **Single tracks**. Settings for a single track override In races.

#### Frame rate

**FPS limit** (your monitor's rate, at least 60)  
The maximum frame rate. Going above your monitor's refresh rate has little benefit.

**Frame generation** (OFF)  
Experimental. See [Frame generation](#framegen).

**Low latency** (OFF)  
Reduces input lag. ON works with any card. REFLEX is for NVIDIA cards with DirectX 11.

#### Light

**Bounced light** (as in the game)  
Bright objects light up their surroundings. With the mod, OVERKILL runs about three times faster.

**Bounced light strength** (100%)  
100% matches the original game.

**Reflections** (as in the game)  
Reflections on metal and wet roads. This is often the most demanding option.

**Corner shading** (as in the game)  
Soft shadows where objects meet (ambient occlusion). HIGH had no effect in the game, but works with the mod.

**Corner shading strength** (100%)  
100% matches the original game.

**Light haze** (FAST)  
Light glowing in the air. FAST looks almost the same as FULL and runs much faster.

#### Shadows

**Shadows** (as in the game)  
Sun shadows: off, hard edges or soft edges.

**Shadow sharpness** (as in the game)  
How detailed the shadows are.

**Indoor shadows** (OFF)  
The nearest one or two lights cast shadows too. Requires Shadows to be on.

#### Detail

**Textures** (as in the game)  
How sharp surfaces look. Higher settings use more video memory.

**Texture filtering** (as in the game)  
Keeps the road sharp in the distance.

**Distant detail** (as in the game)  
How far away objects keep their full detail.

**Texture memory limit** (as in the game)  
How much video memory textures can use.

#### Effects

**Edge smoothing** (as in the game)  
Smooths jagged edges (anti-aliasing). Upscaling already includes this.

**Bloom** (as in the game)  
Glow around bright lights.

**Bloom strength** (100%)  
100% matches the original game.

**Motion blur** (as in the game)  
Blurs fast movement while you drive.

**Dark screen edges** (ON)  
Darkens the edges of the picture.

**Color fringes** (ON)  
Thin colored lines near the edges of the picture.

<a id="p2"></a>

### GO TO

#### Practice

**Pick a track**  
Choose a track, a car and opponents. See [Practice](#s5).

**Proving grounds**  
Walk and drive around freely in the Proving Grounds.

#### Where you are now

**Reset position**  
Puts you back at the last safe spot.

**Restart**  
Restarts the race or area. Not available online.

**Quit to main menu**  
Press twice if you're in a race or in the story.

#### Story

**Story calendar**  
See [Story calendar](#calendar).

**Hide spoilers** (ON)  
Hides days, planets and tracks you haven't reached.

**Restore my story**  
Restores your progress after you move your story back to an earlier day.

#### Game modes

**Single race, Time trial, Cups**  
The game's own modes. Everything is saved as usual.

#### Computer drivers

**Driving style** (ORIGINAL)  
ORIGINAL: the same as in the original game. MODIFIED, NOT STORY OR CUPS: modified in practice and online only. MODIFIED EVERYWHERE: modified in all races, including the story and cups.

**Rubber banding** (ORIGINAL)  
The game slows drivers far ahead of you and speeds up those behind. GENTLE reduces this and OFF disables it. Requires one of the MODIFIED driving styles.

<a id="p3"></a>

### SAVES

**My campaigns**  
Start, switch, copy, rename or delete a campaign.

**Save now**  
Creates a save point.

**Save points**  
Shows your save points. You can load one from the main menu.

**Save messages** (ON)  
Shows a short message each time the game saves.

**Open save folder**  
Opens the folder that contains your campaigns.

<a id="p4"></a>

### PRACTICE

#### Car and start

**Start practice**  
Choose a track, a car and up to 29 opponents.

**Change car**  
Switches to another car at the same place and speed. The current lap isn't recorded.

**Back to the start line**  
Restarts from the starting line. Your ghosts and best laps are kept.

**After every lap** (DRIVE ON)  
DRIVE ON: keep going. BACK TO THE LINE: restart from a standstill. LIKE MY GHOST: restart with your ghost's position, speed and O2. These laps don't set records.

#### Ghost

**Ghost car** (MY BEST LAP)  
Shows your best lap, your last lap or no ghost.

**Best lap with** (THIS CAR)  
Your best lap with this car or with any car.

**Ghost color** (BLUE)  
Choose a color or create your own.

**Ghost marker** (ARROW AND DISTANCE)  
What is shown above the ghost.

**Nearby ghost** (STAYS)  
FADES hides the ghost when it's right next to you.

#### Lap times

**Lap time difference** (ALWAYS)  
Shows how far ahead (green) or behind (red) your best lap you are.

**Lap list** (BY START TYPE)  
The list on the left. It separates laps from a standing start and a rolling start. You can also show the game's own list.

**Best lap color** (GOLD)  
The color of the message for a new best lap.

**Delete my best laps**  
Deletes this car's best laps and ghosts on this track.

**Restore my best laps**  
Restores the best laps and ghosts you deleted. This works until you set a new one with this car.

#### Sections

**Mark a section**  
Use it once at the start and once at the end. You can also press the left stick in.

**Back to section start**  
Goes back to the start of the section, with the car as it was then. You can also tap the right stick.

**Choose a section**  
Switches between the sections of this track. You can also hold View and press LB or RB.

**When a section ends** (DRIVE ON)  
REPEAT takes you back to the start automatically.

**Delete this section**  
You can also hold the left stick in for one second.

#### Rewind

**Rewind** (ON)  
Hold the right stick in to rewind up to 30 seconds.

**Pause after rewind** (OFF)  
Pauses for up to 3 seconds after you rewind or jump back, so you can get ready.

**Stick shortcuts** (ON)  
Turn this off to use your own shortcuts instead of the sticks.

<a id="p5"></a>

### CHEATS

Cheats turn off when you restart the game. Car and on-foot cheats are disabled online. With car cheats on, the story and cups are still saved, but lap records are not.

#### Unlock

**Unlock all for now** (OFF)  
Unlocks every car, cup and track until you close the game. Your save isn't changed.

**Unlock all in this save**  
Permanently unlocks every car, cup and track in this campaign. Only available in the main menu. A save point is created first.

#### In the car and on foot

**No boundaries** (OFF)  
You can leave the track without being put back on it. If you fall for 10 seconds, you're put back.

#### In the car

**Autopilot** (OFF)  
The computer drives your car while you watch.

**Autopilot skill** (EXTREME)  
How well the autopilot drives.

**Infinite hull** (OFF)  
Crashes and heat don't cause damage.

**Infinite fuel** (OFF)  
You never run out of fuel.

**Infinite O2** (OFF)  
You never run out of O2, so you can boost without limits.

**Full RAM** (OFF)  
The air intake always runs at full power, so O2 fills up quickly.

**Overdrive everywhere** (OFF)  
Use Overdrive even where the game blocks it.

**Top speed** (100%)  
From 10% to 500%.

**Acceleration** (100%)  
How quickly the car reaches its top speed.

**Fixed speed** (OFF)  
The car holds exactly this speed while you accelerate.

**Reset car settings**  
Turns off all of these.

#### On foot

**Run speed, Acceleration, Air control, Jump strength, Gravity, Dash speed** (100%)  
Each can be set from 10% to 500%.

**Infinite jump** (OFF)  
Lets you keep jumping in the air.

**Infinite energy** (OFF)  
The EN bar stays full.

**Reset on-foot settings**  
Turns off all of these.

<a id="p6"></a>

### SOUND

#### Music player

**Play** (OFF)  
Plays the game's songs or your own music instead of the usual music.

**Now playing, Next song, Previous song**  
Shows the current song and lets you change it.

**Volume** (100%)  
The volume of the music player. If Game sounds is set to TURNED DOWN, it starts at 40%.

#### Songs

**Song list**  
Listen to songs and add them to a playlist.

**Music source** (ALL SONGS)  
All songs, only your own music, or a playlist.

**Add to playlist**  
Adds the current song.

**Shuffle** (ON)  
Plays songs in random order. Every song plays once before any repeat.

**Plays per song** (2x)  
How many times each of the game's songs plays before the next one. Your own songs play once.

**Hide song spoilers** (ON)  
Hides songs you haven't heard in this campaign.

**My music folder**  
Opens the folder for your own music. Supported files: MP3, M4A, AAC, FLAC, WMA, WAV or OGG, up to 20 minutes each.

#### Playlists

**New playlist, Rename playlist, Delete playlist**  
Deleting a playlist never deletes the songs.

#### Song pairs and final lap

Many races have a second song for the final lap.

**Follow the race** (OFF)  
Plays one song until the final lap, then switches to the next one or its pair.

**Songs in races** (ONLY PAIRS)  
Whether songs without a pair can play in races too. Only appears when Follow the race is on.

**Play pairs together** (ON)  
Plays both songs of a pair back to back. Your playlists aren't changed.

**Song pairs**  
View and edit song pairs or create your own.

#### Player options

**Where it plays** (EVERYWHERE)  
Plays everywhere or only in races.

**Game sounds** (AS USUAL)  
TURNED DOWN lowers engine and effect sounds while music plays.

#### Now playing bar

**Show the bar** (WHEN A SONG STARTS)  
Shows a small bar with the name of the song. You can also turn it off or always show it.

**Bar position** (BOTTOM), **Bar size** (100%)  
The position and size of the bar.

#### Game volume

**Music, Cars, Effects**  
The same as in the game's settings.

**Music in races** (100%)  
Music volume during races.

**Even out volume** (OFF)  
Plays all songs at the same volume.

<a id="p7"></a>

### ONLINE

See [Playing online](#s7). Some of these only appear while you're in a room.

#### Room

**Open a room, Join a friend, Join with a code**  
Create or join a room.

**Room page**  
Shows all players, their cars and the next race.

**Room code**  
Select it to copy it.

**Invite a friend**  
Opens your Steam friends list.

**Leave the room**  
The others can keep playing without you.

#### Race

**Track, Laps** (3 laps)  
The host chooses the track and the number of laps.

**Your car**  
The car you use in online races and practice.

**My Kestrel**  
Build up to six White Kestrels for online races, with any paint and parts. The one in your story isn't changed.

**My cups**  
Create up to 12 custom cups with 2 to 12 tracks each.

**Start the race**  
Host only.

#### On the track

**Short name** (from your Steam name)  
The three letters or numbers other players see above your car.

**Names over cars** (SHORT NAME)  
FULL NAME also shows the distance to each player.

**Player trails** (ON)  
Shows a trail of light behind other players, so you can tell them apart from computer drivers.

**Room sign** (ON)  
Shows a reminder that you're in a room while you do something else.

**Connection display** (ALWAYS)  
Shows the connection quality of each player.

**Share my playlists** (ON)  
Lets the host play one of your playlists for everyone. Other players can see your playlist names. Your music files aren't shared.

<a id="p8"></a>

### MOD

**Menu look**  
Changes the look of the mod menu:

- **Style** (GAME): like the race display, or plain
- **Font** (DEFAULT): OpenDyslexic is made for people with dyslexia
- **Size** (100%)
- **Color** (YELLOW)
- **Background** (100%): background opacity
- **Menu position** (LEFT)
- **Reset the menu look**

**Report a problem**  
See [Reporting a problem](#report).

**Shortcuts**  
Shows all your shortcuts. You can also assign keys to actions, such as opening a page, skipping a song, rewinding or marking a section. These three are assigned by default if the keys aren't already in use:

- **Next section:** View + RB
- **Previous section:** View + LB
- **Ready or not:** N, or View + D-pad down

**Skip the intro** (OFF)  
Goes straight to the main menu when you start the game.

#### Fixes and changes

**Fixes and changes** (ON)  
Turn this off to compare with the original game. This also turns off upscaling and the graphics options. Your save stays protected.

**See every change**  
Lets you turn each change on or off. All are ON by default, except **Faster reflections**.

> Please leave **Safe saves** and **Protect my progress** on. Without them, a crash or an accidental button press can cost you your progress.

- **Faster bounced light:** OVERKILL runs about three times faster.
- **Working corner shading:** HIGH now has an effect.
- **Working FPS limit:** V-Sync no longer overrides it.
- **Real shadow sharpness:** each setting now looks different.
- **Safe saves:** keeps a spare copy in case the game crashes while saving.
- **Keep time trial records:** keeps your record even if you choose Restart.
- **Smooth jackets and hair:** no shaking at high frame rates.
- **Protect my progress:** asks before your story is deleted, and keeps a copy.
- **Missing rewards:** gives you some rewards that are in the game but weren't given out.
- **Small fixes:** fixes many small bugs, such as split screen in cups.
- **Lap times in time trials:** fills in two bars that were empty.
- **Hold to scroll:** scroll faster in the game's menus.
- **Real resolution list:** only shows resolutions your monitor supports.
- **Allow shadows OFF:** adds an OFF setting to the game's own menu.
- **Bounced light version:** compares the mod's light with the original.
- **Faster reflections:** OFF by default. Less detail on OVERKILL, but faster.

#### Performance display

**On-screen numbers** (OFF)  
FPS shows the frame rate. FPS + LOWS adds the lowest frame rates. FULL adds hardware information. With frame generation, it shows the real FPS and the FPS you see.

**Position** (TOP RIGHT), **Display size** (100%), **Display background** (78%)  
The position, size and background of the display.

**Frame time graph** (OFF)  
Yellow and red bars show stutter. Requires On-screen numbers to be on.

**Graph length** (5 SECONDS), **Reset the numbers**  
How many seconds the graph shows, and a reset for the numbers.

#### Input display

**Show my inputs** (OFF)  
Shows the buttons you press or the inputs of the autopilot.

**Input display size** (100%)  
The size of the input display.

<a id="s10"></a>

## 10. Troubleshooting

**The game starts, but the mod doesn't**  
Check the bottom right corner of the main menu. If it doesn't say XF MOD, the files are in the wrong place. See [Installation](#s2).

**The game doesn't start**  
If you just switched to DirectX 12, try starting the game again. If that doesn't help, rename `winhttp.dll` in the game folder to `winhttp.off`. The game will then run without the mod.

**The main menu says the mod is paused**  
There are three possible reasons:

- **The game was updated,** and this version of the mod hasn't been checked with it. Your save has been backed up. Check for a new version of the mod. To use the current version anyway, press F1 or both sticks in the main menu and restart the game. This is at your own risk, so make your own backup first.
- **Your save couldn't be backed up.** Check whether your drive is full.
- **The game didn't reach the main menu three times in a row.** The mod stays off this time and turns back on the next time you start the game.

**Upscaling says NOT AVAILABLE**  
Read the note at the bottom of the GRAPHICS page. Often, the DLSS file is missing or FSR is selected without DirectX 12.

**Upscaling says PAUSED**  
Upscaling doesn't work in split screen. It turns back on afterwards.

**A message says that a part of Windows is missing**  
Install the "Microsoft Visual C++ 2015-2022 Redistributable (x64)" from Microsoft and restart the game.

**Frame generation doesn't turn on**  
It requires DirectX 12 and upscaling. It also pauses in menus and while loading.

<a id="report"></a>

**Reporting a problem**  
Select **MOD > Report a problem**. The mod creates a text file and opens the folder it's in. Read through the file and describe what happened at the top, then attach it to a new issue at `https://github.com/BASTARD07/xf-mod/issues`. The file doesn't include names, folder paths, account numbers or IP addresses. Nothing is sent automatically.

<a id="switching"></a>

### How switching.txt works

`switching.txt` is a temporary file that the mod creates in `BepInEx\Campaigns` while it switches campaigns or loads a save point.

The game only supports one save, which is made up of three files. When you switch campaigns, the mod:

1. Stores your current campaign in its own folder.
2. Creates `switching.txt`, which notes the campaign you're switching from and the one you're switching to.
3. Replaces the game's three files with the ones from the new campaign.
4. Deletes `switching.txt`.

Normally, the file is gone again almost immediately. It only stays if the switch was interrupted, for example by a crash or a power outage. The next time you start the game with the mod, the mod finds the file and finishes the switch.

**Why it matters when you remove the mod**

While `switching.txt` is still there, the game's save may contain files from two different campaigns.

- **If you remove the mod now,** the game keeps using that mixed save. Your progress and your unlocks may not match.
- **If you only delete `switching.txt`,** the mod can't tell that the switch wasn't finished and treats the mixed save as your real one.

Your complete campaigns are still in `BepInEx\Campaigns`, so don't delete that folder.

**What to do**

Start the game once with the mod, wait for the main menu and close the game. `switching.txt` should now be gone, and you can continue with [Uninstalling](#uninstall) or [Manual removal](#manual-removal).

The uninstaller checks for this file automatically. If it's there, nothing is removed.

<a id="s11"></a>

## 11. Updating, disabling and uninstalling

### Updating

Close the game and [back up your save](#s1). Then extract the new version into the game folder and replace the old files. Your campaigns, ghosts and settings are kept.

<a id="disable"></a>

### Disabling the mod temporarily

Close the game and rename `winhttp.dll` to `winhttp.off`. To turn the mod back on, close the game and change the name back.

This also disables any other BepInEx mods. While the mod is off, the game uses the campaign you played last.

<a id="uninstall"></a>

### Uninstalling

1. Close the game and back up your save.
2. In the game folder, double-click `XF mod - UNINSTALL.cmd`.
3. Type `Y` and press Enter.

What happens to your files:

- The save in the game isn't changed. The campaign you played last stays there.
- Your save is copied first. If that fails, nothing is removed.
- Your campaigns, save points, ghosts, sections and settings are moved to the `XF mod - my data` folder in the game folder. If you reinstall the mod, it will find them there.
- Only this mod's files are deleted.
- Problem reports stay in `XF mod reports`.

> **If you plan to delete the whole game folder,** copy `XF mod - my data` somewhere else first. Your other campaigns are only stored there.

Your graphics settings are kept too. High settings may run slower without the mod.

<a id="manual-removal"></a>

### Manual removal

Use these steps if the uninstaller doesn't work, or if you're on Linux.

1. Close the game and [back up your save](#s1).
2. Check whether `BepInEx\Campaigns` contains a file called `switching.txt`. If it does, start the game once with the mod and close it again. This finishes an interrupted campaign switch. See [How switching.txt works](#switching).
3. To keep your campaigns, ghosts and settings, create a folder called `XF mod - my data` in the game folder. Then move these from the `BepInEx` folder into it. You may not have all of them:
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
5. Open `XF ExtremeFormula_Data\Plugins\x86_64` and delete only `xfup12.dll`.

Keep the `XF mod - my data` folder. If you reinstall the mod, it will find your files there.

> **Don't delete anything else in `XF ExtremeFormula_Data`.** That folder contains the game and your save.

<a id="remove-other-mods"></a>

#### If you use other BepInEx mods

In step 4 of [Manual removal](#manual-removal), keep the `BepInEx` folder, `winhttp.dll`, `doorstop_config.ini` and `.doorstop_version`. Your other mods need them. Delete only `XF mod - licenses` and the files that start with `XF mod -`. Then delete these files from the `BepInEx` folder:

In `plugins`:

- `XFPerfFix.dll`
- `xfupscale.dll`
- `xfstats.dll`
- `xfmusic.dll`
- `xflatency.dll`
- `libxess.dll`
- `libxess_dx11.dll`
- `libxess_fg.dll`
- `libxell.dll`
- `amd_fidelityfx_loader_dx12.dll`
- `amd_fidelityfx_upscaler_dx12.dll`
- the two OpenDyslexic files in `fonts`

In `plugins`, if you added the NVIDIA files:

- `nvngx_dlss.dll`
- `nvngx_dlssg.dll`
- the five files that start with `sl.`

In `patchers`:

- `XFEarly.dll`
- `xfframes.dll`

In `config`:

- `local.xf.gate.cfg`

In `cache`:

- `cars` (folder)

<a id="s12"></a>

## 12. Files, privacy and license

**File locations**

- Save backups: `XF mod save backups` in Documents
- Your music: `My Music` in the game folder
- Problem reports: `XF mod reports` in the game folder
- Campaigns: select **SAVES > Open save folder**

**Privacy**  
The mod doesn't collect any data or download anything, and it has no server of its own. Online play uses Steam's relay servers, so other players can't see your IP address.

**License**  
The mod is open source under the MIT License. You can use, change and share it as long as you include the license text. It comes without any warranty. The license covers the mod's own code, but not the game or third-party components. Their licenses are in the `XF mod - licenses` folder. The source code is at `https://github.com/BASTARD07/xf-mod`.
