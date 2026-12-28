**Made with AI.** This mod was made completely with AI: the code, the texts and the guide. I have no personal coding experience whatsoever. Please keep that in mind when you decide whether to use it, and back up your save.

# XF Mod: Player's Guide

*For version 0.90.0 (beta)*

XF Mod is an unofficial mod for XF Extreme Formula by Feperd Games. The developer did not make it and does not support it. You need the game itself.

This is a beta. It has been tested on two computers only, never with an AMD graphics card, and not on a Steam Deck or on Linux.

**New here?** Read sections 1 to 3. Look up the rest when you need it.

1. [Back up your save](#s1)
2. [Install the mod](#s2)
3. [Your first ten minutes](#s3)
4. [Using the menu](#s4)
5. [Practice](#s5)
6. [Saves and story](#s6)
7. [Playing online](#s7)
8. [DLSS, XeSS, FSR and frame generation](#s8)
9. [Every option, page by page](#s9)
10. [When something goes wrong](#s10)
11. [Update, switch off or remove](#s11)
12. [Files, privacy and license](#s12)

<a id="s1"></a>

## 1. Back up your save

> **Do this before you install anything.**
>
> 1. Close the game.
> 2. In Steam, right-click the game. Choose **Manage**, then **Browse local files**.
> 3. Open the folder `XF ExtremeFormula_Data`.
> 4. Copy these six files to a place **outside the game's folder**, such as a new folder in Documents or a USB stick:
>    - `Save.gs`
>    - `ChalProgress.gs`
>    - `ChalProgressSTORY.gs`
>    - `Records.gs`
>    - `Settings.gs`
>    - `GraphicSettings.gs`
>
> They hold your progress, records and settings. Is one of them missing? Then the game has not made it yet.

**To go back to your backup:** close the game and copy your files into `XF ExtremeFormula_Data` again. This replaces the game you are playing now, so copy today's files somewhere else first. If Steam asks which save to keep, choose the one on this computer.

**The mod makes a copy too.** It does this before its first start, and again after every update of the game or the mod. You find the copies in Documents, in the folder `XF mod save backups`. Your campaigns are in there too. If Windows does not allow that, the folder is next to the game instead. The mod never deletes these copies. If it cannot make one, it stays switched off.

Please do not rely on that alone. Keep your own copy.

**Do you use several campaigns later?** The six files hold only the one you are playing. The others are in the folder that **SAVES > Open save folder** opens. Copy that folder too.

<a id="s2"></a>

## 2. Install the mod

**Everything you need is in the download.** That includes BepInEx, a free program that loads the mod when the game starts. You do not have to install it, or anything else, yourself.

Take the file `XF-mod-0.90.0-beta.zip`. The files called "Source code" on the download page are not the mod.

1. Close the game and back up your save (section 1).
2. In Steam, right-click the game. Choose **Manage**, then **Browse local files**.
3. Unpack the download. Copy everything that is in it into the game's folder, so that `winhttp.dll` is right next to `XF ExtremeFormula.exe`. If Windows asks to merge folders, choose Yes.
4. Start the game from Steam and go to the main menu.
5. Look at the bottom right. It says **XF MOD 0.90.0 BETA**. The mod is running.
6. Press **F1** or press **both sticks in**. The mod's menu opens.

**It does not say that?** Then the files are in the wrong place. `winhttp.dll` and the folder `BepInEx` have to be right next to `XF ExtremeFormula.exe`, not inside another folder.

You have an NVIDIA RTX card and want DLSS? It needs one more file. See section 8.

**Steam Deck and Linux (not tested):** add this to the game's launch options in Steam:

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

**Only if you already have other mods for this game that use BepInEx 5:** you can keep your BepInEx. In step 3, copy only the folders `BepInEx\plugins`, `BepInEx\patchers` and `XF ExtremeFormula_Data`, and the file `XF mod - UNINSTALL.cmd`. If you have never heard of BepInEx, this is not about you.

<a id="s3"></a>

## 3. Your first ten minutes

### Try practice

1. Open the menu and go to **GO TO**.
2. Choose **Pick a track**.
3. Choose your car at the bottom of the page. The first time, this takes about ten seconds.
4. Choose a track. You are on it right away.
5. Made a mistake? Hold the **right stick** in to turn back time. Let go to drive on.

You play with the keyboard? Give **Rewind (hold)** a key under **MOD > Shortcuts**.

Practice never changes your story.

### Set up the picture

1. Go to **GRAPHICS** and choose a **Preset**: **FAST**, **BALANCED** or **BEST LOOKING**. Your old settings are kept as **MY SETTINGS**.
2. Set **Upscaling** to what your card can use (see section 8). It makes the game run faster.
3. Set **Low latency** to **ON**, or to **REFLEX** if you have an NVIDIA card. The car then reacts sooner to your buttons.

Not sure where to begin?

**Slower PC**

- Preset: FAST
- Upscaling quality: PERFORMANCE or BALANCED
- Light haze: FAST or OFF

**Strong PC**

- Preset: BALANCED or BEST LOOKING
- Upscaling quality: QUALITY
- Light haze: FAST or FULL

**Handheld**

- Preset: FAST
- Upscaling quality: PERFORMANCE or BALANCED
- FPS limit: 40 to 60
- Light haze: FAST or OFF

To see how fast the game runs, turn on **On-screen numbers** on the **MOD** page.

<a id="s4"></a>

## 4. Using the menu

The game stands still while the menu is open. On the GRAPHICS page it still moves a tiny bit, so you can see your changes at once. In an online race nothing stops: the others keep driving.

### With a controller

The names are for an Xbox controller, with PlayStation in brackets.

- **Both sticks in:** open or close the menu
- **Left stick or D-pad:** move, and change a value
- **A** (Cross): choose
- **B** (Circle): back
- **LB / RB** (L1 / R1): other page
- **Y** (Triangle): back to the default
- **View** (Share): search
- **Right stick:** look around

### With keyboard and mouse

- **F1:** open or close the menu
- **F2:** open the GO TO page
- **Arrow keys:** move, and change a value
- **Enter:** choose
- **Esc** or **right-click:** back
- **Q / E:** other page
- **R:** back to the default
- **/** or **Ctrl+F:** search

With the mouse, click on anything you want to change. Click a number to type it.

### Extra buttons on the GRAPHICS page

- **Hold X** (Square) or **C:** see the option at its lowest level
- **RT** (R2) or **F:** sort the options by how much speed they cost
- **LT** (L2) or **G:** measure the chosen option

### Search

Type what you are looking for in your own words, such as "framerate". Small typing mistakes do not matter. Choose a result to jump to that option.

### Shortcuts

You can put nearly every option on a key of your own.

1. Move to an option, but do not open it. A small **+** means that it has no key yet.
2. Press a free key. On a controller, hold **View**, **LT** or a stick, and press a button.
3. Press the same key on that option again to remove it.

If the key already does something else, the menu tells you. Press it once more to use it here instead. Keys that the game or the menu needs cannot be used.

### Keys that always work

- **F6:** infinite jump on or off, while on foot
- **F7:** compare the bounced light, if it is set to OVERKILL
- **F8:** all fixes and changes of the mod off or on, upscaling included

Something suddenly looks different? You may have pressed one of these.

### What the labels mean

- **NEW:** added by this mod
- **CHANGED:** an option of the game that works differently with this mod
- **EXPERIMENTAL:** not tried on enough computers yet
- **SAVED:** the game still saves your progress while you use this
- **NOT SAVED:** nothing you do here is saved to your story
- **SAFE:** never touches your progress
- **CAREFUL:** read the text first, you could lose something

### Which version do I have?

Look at the bottom right of the main menu, or above the mod's menu.

<a id="s5"></a>

## 5. Practice

Choose **GO TO > Pick a track**. You can drive every track your story has reached, with every car you have unlocked. At the bottom of that page you choose your car and up to 29 other racers.

### Practice one corner

This is called a section.

1. Drive to the place where it should begin. Press the **left stick** in.
2. Drive to where it should end. Press the **left stick** in again.
3. Tap the **right stick** to go back to the beginning. You start with the same speed, O2, fuel and hull as the first time.

You can keep 12 sections for every track. Hold **View** and press **LB** or **RB** to switch between them. Hold the left stick in for one second to delete one. With a keyboard, use the options on the **PRACTICE** page or give them keys.

Would you like to repeat it without pressing anything? Set **When a section ends** to **REPEAT**.

### Turn back time

Hold the **right stick** in to go back up to 30 seconds. The other cars go back too. Let go to drive on.

### Race your ghost

The mod records your best laps and shows them as a see-through car. Every car has its own best laps.

There are two kinds of lap, and they are kept apart:

- **Starting line:** you began the lap standing still.
- **Rolling start:** you were already moving when you crossed the line.

While you drive, green numbers mean that you are faster than your best lap. Red means slower.

To see all your ghosts, open **MY GHOSTS** at the bottom of the track page.

### Which laps count?

A lap counts for your ghosts if you drive it alone and without cheats. It does not count if you turned back time, jumped to a section or changed the car. The next full lap counts again. After a car cheat, nothing counts until you load the track again.

Practice laps do not go into the game's own records. If you want that, turn on **SAVE LAP RECORDS** on the track page. Overdrive is then blocked, as in the game's time trials.

### Free roam

The last column of the track page has two big maps to drive around on, without laps or rivals. The first one opens when you have 150 points in its trials, as in the game. The second one opens when your story gets there. Fuel never runs out, and if you fall off, you come back to the road.

### Computer drivers

They drive exactly as the game made them. If you want to try something different, set **GO TO > Driving style** to one of the two **MODIFIED** choices. They then steer fully from the start, and they boost, overtake and choose their way differently. When we measured it, they hit walls less often and were a few percent faster.

<a id="s6"></a>

## 6. Saves and story

### Several campaigns

The game itself has one save. With the mod you can keep several games side by side. Your present save becomes the first one.

Open **SAVES > My campaigns** in the main menu. There you can start, switch, copy, rename or delete campaigns. The one you are playing cannot be deleted, and you can bring back the last one you deleted. A new one can begin in two ways:

- **New Game Plus:** the story starts again, and you keep your cars, tracks and cups.
- **From Zero:** everything starts again.

Each campaign has its own story and save points. Settings, lap records, ghosts, sections and playlists are the same for all of them.

### Save points

**SAVES > Save now** keeps a copy of your game that you can go back to. In the middle of a race or a scene, it keeps the last moment the game itself saved. You can have 30 for every campaign.

To go back, open **SAVES > Save points** in the main menu. Where you are now is kept as a save point first, so you can change your mind.

### Story calendar

**GO TO > Story calendar** shows every day of the story you have reached, with a short summary once you have played it. You can visit a day just to look, and nothing is saved. You can also move your story back to an earlier day. **Restore my story** undoes that.

### Unlock everything

You would like to drive every car and track without winning the cups first? The **CHEATS** page has two ways:

- **Unlock all for now:** everything is open until you close the game. Your save does not change. What you win is still saved as usual.
- **Unlock all in this save:** everything stays open in this campaign. This works only in the main menu. The mod makes a save point first, so you can go back to it if you change your mind.

Both open cars, cups and tracks. Your story stays as it is. They show you things you may not have reached yet, so you are asked first.

### Spoilers

The mod hides days, tracks and songs you have not reached yet. If you want to see everything, turn off **Hide spoilers** on the GO TO page and **Hide song spoilers** on the SOUND page. Locked cars stay hidden until you unlock them.

<a id="s7"></a>

## 7. Playing online

> **Online play is experimental.** It has been tested with two devices in one home. It has not been tested over long distances, or with 3 or 4 players.

Up to 4 Steam friends can race together. Everyone needs the same version of the mod. Nothing you do online changes your story, and cheats are off.

### Open a room

1. Start the game from Steam.
2. Choose **ONLINE > Open a room**.
3. Choose **Invite a friend**, or read them the **room code** at the top of the page.

### Join a room

You can do this in three ways:

- Accept the invitation in Steam.
- Choose **ONLINE > Join a friend**.
- Choose **ONLINE > Join with a code** and enter the 8 letters.

You do not see your friend's room? One of you may be invisible in Steam or have set the game to private. An invitation or the code still works.

### Who can come in

The host decides this under **Who can join**:

- **FRIENDS OF THE HOST:** only the host's Steam friends
- **FRIENDS OF EVERYONE:** friends of anyone in the room can find it too
- **INVITED ONLY:** nobody sees the room, so they need an invitation or the code

The code alone is never enough. If somebody is not the host's Steam friend, the host is asked first, or they are turned away.

### Start a race

1. The host chooses a track or a cup.
2. Everyone chooses a car. The guests press **PRESS HERE WHEN READY**.
3. The host presses **START THE RACE**. Everyone sees a countdown of 5 seconds.
4. When all have loaded, the game's own countdown begins at the starting line.

You need a moment? Press the ready button again during the first countdown. It then stops until you are ready, or until the host starts without you.

You have not reached the track in your story? The mod asks you first. You can play it anyway or ask for another one.

You are in the story or in another race? Then you are never pulled out of it. The others race without you.

### What the host can set

- **Race or practice:** in practice everyone drives freely, and others can join at any time. Turning back time is off.
- **Race or cup:** a single race, a cup of the game, a random cup or your own. The players who finish get 10, 7, 5 and 3 points. Computer drivers get none.
- **Computer drivers:** up to 12.
- **Contact:** whether cars can touch and attack each other.
- **After a wreck:** back on the track, or out and watching.
- **Finish timer:** how long the last player has once everyone else is in.
- **Track intro:** whether the track's opening scene plays first.
- **Room music:** the same song for everyone. Your own music files are never sent.
- **Unlock everything:** all cars and tracks, only in this room. This can spoil things.

### Watch the others

When you have finished or are out, you can watch the rest of the race. Switch between the cars with **LB / RB** (L1 / R1) or **Q / E**.

### If somebody leaves

The race goes on. Whoever had already finished keeps their place and points. If the host leaves, another player becomes the host. Computer drivers who are still on the track then disappear.

<a id="s8"></a>

## 8. DLSS, XeSS, FSR and frame generation

### What upscaling does

The game draws a smaller picture and rebuilds it to full size. That makes it faster. Which kind you can use depends on your graphics card:

**DLSS**

- For NVIDIA RTX cards
- Needs a file from NVIDIA, see below

**XeSS**

- For Intel Arc cards
- With DirectX 12, for other newer cards too

**FSR** (experimental)

- For newer cards of all makers
- Only with DirectX 12

### Add DLSS

NVIDIA's file is not part of the download.

1. Open `https://github.com/NVIDIA/DLSS`
2. Go to `lib`, `Windows_x86_64`, `rel` and download `nvngx_dlss.dll`.
3. Put the file into `BepInEx\plugins` in the game's folder.
4. In the game, set **GRAPHICS > Upscaling** to **DLSS**.

### Switch to DirectX 12 (experimental)

1. Set **GRAPHICS > DirectX version** to **DIRECTX 12**.
2. Press **A** or **Enter** to restart the game.

If the game does not start, start it once more. It then goes back to DirectX 11 by itself. The **REFLEX** choice under Low latency works only with DirectX 11 so far. With DirectX 12 the mod uses ON instead. If you add NVIDIA's own frame generation (below), Reflex runs along with it.

### Frame generation (experimental)

It adds extra frames between the real ones, so the picture looks smoother. The car does not react any faster. You need DirectX 12, and upscaling has to be on.

> **Only for fast screens.** On a 60 Hz screen, only 30 real frames are left with NVIDIA's version at 2X, and the car reacts more slowly. Use it only on a screen with 120 Hz or more.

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

## 9. Every option, page by page

The default is in brackets. "As in the game" means that the mod leaves your setting alone.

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
Sets most options at once. Your own mix is kept as MY SETTINGS.

**DirectX version** (DIRECTX 11)  
Experimental. 12 is needed for FSR and frame generation.

**Test graphics options**  
Measures how much speed each option costs on your PC, right where you are. Takes about 20 seconds and does not work in menus. You only see it when the page is sorted by cost.

#### Screen

**Screen resolution** (your monitor)  
The size of the whole picture. Leave it as it is, and lower 3D resolution if you need speed.

**3D resolution** (same as the screen)  
The size of the 3D world only. Menus and text stay sharp.

**Render scale** (100%)  
The same as a percentage. Lower is faster, above 100% is sharper but much slower. With upscaling on, it sets the size that upscaling starts from.

**Aspect ratio** (your monitor)  
The shape of the picture. Other shapes leave black bars or look stretched.

**All aspect ratios** (OFF)  
Lists more shapes, such as 4:3 and ultrawide.

**Window mode** (FULL SCREEN)  
Full screen, or a window you can move.

#### Upscaling

**Upscaling** (OFF)  
DLSS, XeSS or FSR. See section 8.

**Upscaling quality** (QUALITY)  
How big the picture is before it is rebuilt. Smaller is faster. DLAA uses the full size and only smooths edges.

**Custom size** (75%)  
Choose the size yourself, as a percentage. This sets the quality to CUSTOM.

**Sharpness** (40%)  
Sharpens the finished picture. Lower it if edges look harsh.

**Full-size reflections** (ON)  
Keeps reflections sharp while upscaling. OFF is faster.

**DLSS model** (AUTOMATIC)  
Which version of NVIDIA's method is used. L and M are slower on RTX 20 and 30 cards.

**Upscaling by place** (OFF)  
Different settings for different places. Three more options then appear: **On foot**, **In races** and **Single tracks**. A single track's own setting goes before In races.

#### Frame rate

**FPS limit** (your monitor's rate, at least 60)  
The highest number of frames per second. More than your monitor can show helps very little.

**Frame generation** (OFF)  
Experimental. See section 8.

**Low latency** (OFF)  
The game reacts sooner to your buttons. ON works with every card. REFLEX is for NVIDIA cards with DirectX 11.

#### Light

**Bounced light** (as in the game)  
Bright things light up what is near them. With the mod, OVERKILL runs about three times faster.

**Bounced light strength** (100%)  
100% is the look of the game.

**Reflections** (as in the game)  
On metal and wet roads. Often the option that costs the most speed.

**Corner shading** (as in the game)  
Soft shadows where things touch. HIGH did nothing in the game and works with the mod.

**Corner shading strength** (100%)  
100% is the look of the game.

**Light haze** (FAST)  
Light that glows in the air. FAST looks nearly like FULL and costs much less.

#### Shadows

**Shadows** (as in the game)  
Shadows from the sun: off, with hard edges or with soft edges.

**Shadow sharpness** (as in the game)  
How detailed they are.

**Indoor shadows** (OFF)  
The nearest one or two lamps cast shadows too. Shadows has to be on.

#### Detail

**Textures** (as in the game)  
How sharp surfaces are. Higher needs more graphics memory.

**Texture filtering** (as in the game)  
Keeps the road sharp far ahead.

**Distant detail** (as in the game)  
How far away things keep all their detail.

**Texture memory limit** (as in the game)  
How much graphics memory textures may use.

#### Effects

**Edge smoothing** (as in the game)  
Removes jagged edges. Upscaling does this by itself.

**Bloom** (as in the game)  
Glow around bright lights.

**Bloom strength** (100%)  
100% is the look of the game.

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
Choose a track, a car and other racers. See section 5.

**Proving grounds**  
Walk and drive around freely.

#### Where you are now

**Reset position**  
Back to the last safe place.

**Restart**  
Starts the race or area again. Not possible online.

**Quit to main menu**  
Press twice if you are in a race or in the story.

#### Story

**Story calendar**  
See section 6.

**Hide spoilers** (ON)  
Hides days, planets and tracks you have not reached.

**Restore my story**  
Undoes moving your story back.

#### Game modes

**Single race, Time trial, Cups**  
The game's own modes. Everything is saved as usual.

#### Computer drivers

**Driving style** (ORIGINAL)  
ORIGINAL: as the game made them. MODIFIED, NOT STORY OR CUPS: changed in practice, in races you start from the mod, and online. MODIFIED EVERYWHERE: in the story and in cups too.

**Rubber banding** (ORIGINAL)  
The game slows drivers far ahead of you and speeds up those behind. GENTLE does this less, OFF not at all. Needs one of the MODIFIED driving styles.

<a id="p3"></a>

### SAVES

**My campaigns**  
Start, switch, copy, rename or delete a campaign.

**Save now**  
Makes a save point.

**Save points**  
Shows them. You can go back to one from the main menu.

**Save messages** (ON)  
A small note each time the game saves.

**Open save folder**  
Opens the Windows folder with your campaigns.

<a id="p4"></a>

### PRACTICE

#### Car and start

**Start practice**  
Choose a track, a car and up to 29 other racers.

**Change car**  
Another car, at the same place and speed. This lap does not count.

**Back to the start line**  
Start again from the line. Your ghosts and best laps stay.

**After every lap** (DRIVE ON)  
DRIVE ON: keep going. BACK TO THE LINE: start again from standing. LIKE MY GHOST: start with your ghost's place, speed and O2. These laps set no records.

#### Ghost

**Ghost car** (MY BEST LAP)  
Shows your best lap, your last lap or no ghost.

**Best lap with** (THIS CAR)  
The best lap with this car, or with any car.

**Ghost color** (BLUE)  
Choose one, or mix your own.

**Ghost marker** (ARROW AND DISTANCE)  
What you see above the ghost.

**Nearby ghost** (STAYS)  
FADES makes the ghost disappear when it is right beside you.

#### Lap times

**Lap time difference** (ALWAYS)  
How much faster (green) or slower (red) you are than your best lap.

**Lap list** (BY START TYPE)  
The list on the left. It keeps laps from a standing start and rolling laps apart. You can also show the game's own list.

**Best lap color** (GOLD)  
The color of the message for a new best lap.

**Delete my best laps**  
Deletes this car's best laps and ghosts on this track.

**Restore my best laps**  
Brings them back. This works until you set a new one with this car.

#### Sections

**Mark a section**  
Once where it begins, once where it ends. Or press the left stick in.

**Back to section start**  
Back to the beginning, as you were then. Or tap the right stick.

**Choose a section**  
Another section of this track. Or hold View and press LB or RB.

**When a section ends** (DRIVE ON)  
REPEAT takes you straight back to the beginning.

**Delete this section**  
Or hold the left stick in for one second.

#### Rewind

**Rewind** (ON)  
Hold the right stick in to go back up to 30 seconds.

**Pause after rewind** (OFF)  
Up to 3 seconds to get ready after a rewind or a jump back.

**Stick shortcuts** (ON)  
Turn this off if you want to use keys of your own instead of the sticks.

<a id="p5"></a>

### CHEATS

Cheats are off again when you start the game, and car and foot cheats are off online. With car cheats, the story and cups are saved, but lap records are not.

#### Unlock

**Unlock all for now** (OFF)  
Opens every car, cup and track until you close the game. Your save does not change.

**Unlock all in this save**  
Opens every car, cup and track in this campaign for good. Only in the main menu. A save point is made first.

#### In the car and on foot

**No boundaries** (OFF)  
Leave the track without being put back. You come back after falling for 10 seconds.

#### In the car

**Autopilot** (OFF)  
The computer drives your car while you watch.

**Autopilot skill** (EXTREME)  
How well it drives.

**Infinite hull** (OFF)  
Crashes and heat do no damage.

**Infinite fuel** (OFF)  
The tank never empties.

**Infinite O2** (OFF)  
Boost as long as you like.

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
Jump again in the air as often as you like.

**Infinite energy** (OFF)  
The EN bar stays full.

**Reset on-foot settings**  
Turns off all of these.

<a id="p6"></a>

### SOUND

#### Music player

**Play** (OFF)  
Plays the game's songs or your own instead of the usual music.

**Now playing, Next song, Previous song**  
Shows and changes the song.

**Volume** (100%)  
How loud the player is. With Game sounds on TURNED DOWN it starts at 40%.

#### Songs

**Song list**  
Listen to songs and add them to a playlist.

**Music source** (ALL SONGS)  
All songs, only your own music, or a playlist.

**Add to playlist**  
Adds the song that is playing.

**Shuffle** (ON)  
Random order. Every song plays once before one repeats.

**Plays per song** (2x)  
How often a song of the game plays before the next one. Your own songs play once.

**Hide song spoilers** (ON)  
Hides songs you have not heard in this campaign.

**My music folder**  
Put your own music here: MP3, M4A, AAC, FLAC, WMA, WAV or OGG, up to 20 minutes each.

#### Playlists

**New playlist, Rename playlist, Delete playlist**  
The songs themselves are never deleted.

#### Song pairs and final lap

Many races have a second song for the final lap.

**Follow the race** (OFF)  
One song plays for the whole race and changes on the final lap.

**Songs in races** (ONLY PAIRS)  
Whether songs without a second one play in races too. Appears when Follow the race is on.

**Play pairs together** (ON)  
Plays both songs one after the other. This does not change playlists.

**Song pairs**  
See the pairs, change them or make your own.

#### Player options

**Where it plays** (EVERYWHERE)  
Or only in races.

**Game sounds** (AS USUAL)  
TURNED DOWN makes engines and effects quieter while music plays.

#### Now playing bar

**Show the bar** (WHEN A SONG STARTS)  
A small bar with the name of the song. It can also be off or always there.

**Bar position** (BOTTOM), **Bar size** (100%)  
Where it is, and how big.

#### Game volume

**Music, Cars, Effects**  
The same as in the game's settings.

**Music in races** (100%)  
Only for races.

**Even out volume** (OFF)  
Makes every song equally loud.

<a id="p7"></a>

### ONLINE

See section 7. Some of these appear only while you are in a room.

#### Room

**Open a room, Join a friend, Join with a code**  
The ways in.

**Room page**  
All players, their cars and the next race.

**Room code**  
Press it to copy it.

**Invite a friend**  
Opens your Steam friends.

**Leave the room**  
The others can go on without you.

#### Race

**Track, Laps** (3 laps)  
The host chooses them.

**Your car**  
For online races and practice.

**My Kestrel**  
Build up to six White Kestrels for online races, with any paint and parts. The one in your story does not change.

**My cups**  
Make up to 12 cups of your own, with 2 to 12 tracks each.

**Start the race**  
For the host.

#### On the track

**Short name** (from your Steam name)  
The three letters or numbers others see over your car.

**Names over cars** (SHORT NAME)  
FULL NAME also shows how far away they are.

**Player trails** (ON)  
A line of light behind other players, so you can tell them from computer drivers.

**Room sign** (ON)  
Reminds you that you are in a room while you do something else.

**Connection display** (ALWAYS)  
How good the connection to each player is.

**Share my playlists** (ON)  
Lets the host play one of your playlists for everyone. The others see their names. Your own music files are not shared.

<a id="p8"></a>

### MOD

**Menu look**  
How the menu itself looks:

- **Style** (GAME): like the race display, or plain
- **Font** (DEFAULT): OpenDyslexic is made for people with dyslexia
- **Size** (100%)
- **Color** (YELLOW)
- **Background** (100%): how solid the menu is
- **Menu position** (LEFT)
- **Reset the menu look**

**Report a problem**  
See section 10.

**Shortcuts**  
All your keys, and ready-made actions you can put on a key: open a list or a page, next song, rewind, mark a section and more. These three have keys from the start, if they are free:

- **Next section:** View + RB
- **Previous section:** View + LB
- **Ready or not:** N, or View + D-pad down

**Skip the intro** (OFF)  
Goes straight to the main menu when the game starts.

#### Fixes and changes

**Fixes and changes** (ON)  
Turn it off to compare with the game without the mod. Upscaling and the picture options are off then too. Your save stays protected.

**See every change**  
A list with a switch for each one. All are ON except the last two, which are only for trying things out.

> Please leave **Safe saves** and **Protect my progress** on. Without them, a crash or a wrong button can cost you your progress.

- **Faster bounced light:** OVERKILL runs about three times faster.
- **Working corner shading:** HIGH now has an effect.
- **Working FPS limit:** V-Sync no longer overrules it.
- **Real shadow sharpness:** every level looks different.
- **Safe saves:** keeps a spare copy, in case the game crashes while saving.
- **Keep time trial records:** a record stays, even if you choose Restart.
- **Smooth jackets and hair:** no shaking at high frame rates.
- **Protect my progress:** asks before your story is deleted, and keeps a copy.
- **Missing rewards:** hands out some rewards that were not given.
- **Small fixes:** many small faults, such as split screen in cups.
- **Lap times in time trials:** fills two bars that were empty.
- **Hold to scroll:** scroll faster in the game's menus.
- **Real resolution list:** shows only sizes your monitor can use.
- **Allow shadows OFF:** adds OFF to the game's own menu.
- **Bounced light version:** compares the mod's light with the original.
- **Faster reflections:** OFF by default. Less detail on OVERKILL, but faster.

#### Performance display

**On-screen numbers** (OFF)  
FPS shows the frame rate. FPS + LOWS adds the slowest moments. FULL adds your hardware.

**Position** (TOP RIGHT), **Display size** (100%), **Display background** (78%)  
How it looks.

**Frame time graph** (OFF)  
Yellow and red bars show when the game stutters. On-screen numbers has to be on.

**Graph length** (5 SECONDS), **Reset the numbers**  
How much time it shows, and a fresh start.

#### Input display

**Show my inputs** (OFF)  
Shows the buttons you press, or what the autopilot does.

**Input display size** (100%)  
How big it is.

<a id="s10"></a>

## 10. When something goes wrong

**The game starts, but there is no mod**  
Look at the bottom right of the main menu. If it does not say XF MOD there, the files are in the wrong place. See section 2.

**The game does not start**  
Did you just switch to DirectX 12? Then start the game once more. Otherwise rename `winhttp.dll` in the game's folder to `winhttp.off`. The game then runs without the mod.

**The main menu says that the mod is paused**  
There are three possible reasons:

- **The game was updated,** and the mod does not know the new version yet. Your save has been copied. Look for a new version of the mod. You can use this one anyway: press F1 or both sticks in the main menu and restart the game. That is at your own risk, so make your own backup first.
- **No copy of your save could be made.** Check whether the disk is full.
- **The game failed to reach the main menu three times in a row.** The mod stays off for this start and is on again the next time.

**Upscaling says NOT AVAILABLE**  
Read the note at the bottom of the GRAPHICS page. Often the DLSS file is missing, or FSR is chosen without DirectX 12.

**Upscaling says PAUSED**  
It does not work in split screen and comes back afterwards.

**The mod says that a part of Windows is missing**  
Install "Microsoft Visual C++ 2015-2022 Redistributable (x64)" from Microsoft and restart the game.

**Frame generation stays off**  
It needs DirectX 12 and upscaling. It also pauses in menus and while loading.

**Tell us about a problem**  
Choose **MOD > Report a problem**. The mod writes a text file and opens the folder. Add what happened at the top and attach the file to your report at `https://github.com/BASTARD07/xf-mod/issues`. Names, folders, account numbers and addresses are left out. Nothing is sent automatically.

<a id="s11"></a>

## 11. Update, switch off or remove

**Update**  
Close the game and make a fresh backup (section 1). Then copy the new version over the old one. Your campaigns, ghosts and settings stay.

**Switch off for a while**  
Close the game and rename `winhttp.dll` to `winhttp.off`. To turn the mod on again, close the game and change the name back. If you have other mods that use BepInEx, they are off then too. Without the mod you play the campaign you used last.

**Remove**  
Close the game and make a fresh backup. Then double-click `XF mod - UNINSTALL.cmd` in the game's folder, type `Y` and press Enter. This works on Windows only. For everything else, see "Remove it by hand" below.

- It copies your save first. If that fails, it removes nothing.
- It never changes the save in the game. The campaign you played last stays there.
- It deletes only files of this mod, each by its name.
- Your problem reports stay in `XF mod reports`.
- Your campaigns, save points, ghosts, sections and settings move to the folder `XF mod - my data` next to the game. If you install the mod again, it finds them there.

> **Before you delete the whole game folder,** copy `XF mod - my data` somewhere else. Your other campaigns are only in there.

Your graphics settings stay as well. High ones may run slower without the mod.

### Remove it by hand

You can do this if the uninstaller does not work for you, or on Linux.

1. Close the game and make a fresh backup (section 1).
2. Look into `BepInEx\Campaigns`. Is there a file called `switching.txt`? Then start the game once with the mod and close it again, so that it can finish changing the campaign.
3. In the game's folder, make a new folder called `XF mod - my data`.
4. Move these from the `BepInEx` folder into it. Some may not be there:
   - `Campaigns`
   - `Ghosts`
   - `LapTimes`
   - `Sections`
   - `StoryDays`
   - `local.xf.perffix.cfg`, from the folder `config`
5. Delete the folder `BepInEx`.
6. Delete these three files next to `XF ExtremeFormula.exe`:
   - `winhttp.dll`
   - `doorstop_config.ini`
   - `.doorstop_version`
7. Open `XF ExtremeFormula_Data\Plugins\x86_64` and delete `xfup12.dll`. Delete nothing else in there.
8. Delete the folder `XF mod - licenses` and the files whose names start with `XF mod -`.

Keep `XF mod - my data`. If you install the mod again, it finds your things there.

> **Never delete `XF ExtremeFormula_Data`.** That is the game itself, and your save is in there.

**Do you use other mods with BepInEx?** Then leave out steps 5 and 6, and delete only these:

- In `BepInEx\plugins`: `XFPerfFix.dll`, `xfupscale.dll`, `xfstats.dll`, `xfmusic.dll`, `xflatency.dll`, `libxess.dll`, `libxess_dx11.dll`, `libxess_fg.dll`, `libxell.dll`, `amd_fidelityfx_loader_dx12.dll`, `amd_fidelityfx_upscaler_dx12.dll` and the two OpenDyslexic files in `fonts`
- The NVIDIA files there too, if you added them: `nvngx_dlss.dll`, `nvngx_dlssg.dll` and the five that start with `sl.`
- In `BepInEx\patchers`: `XFEarly.dll` and `xfframes.dll`
- In `BepInEx\config`: `local.xf.gate.cfg`
- In `BepInEx\cache`: the folder `cars`

<a id="s12"></a>

## 12. Files, privacy and license

**Where your things are**

- Copies of your save: Documents, `XF mod save backups`
- Your own music: `My Music` in the game's folder
- Problem reports: `XF mod reports` in the game's folder
- Campaigns: choose **SAVES > Open save folder**

**Privacy**  
The mod has no server of its own, collects nothing and downloads nothing. Online play runs through Steam, and players do not see each other's internet address.

**License**  
The mod is open source under the MIT License. You may use, change and share it, as long as the license text stays with it. It comes without any warranty. The license covers the mod's own code, not the game and not the parts made by others. Their licenses are in the folder `XF mod - licenses`. The source code is at `https://github.com/BASTARD07/xf-mod`.
