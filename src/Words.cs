using System;
using System.Collections.Generic;
using System.Linq;

// The word library of the menu search: what somebody might type for each entry when they do not know its name. Nothing from the game is used here, so it can be tried out on its own (tools/wordtest).
public static class WordBook
{
    static readonly Dictionary<string, string> book = Read(@"
Screen resolution: pixels 4k window monitor screen size menu text sharp
3D resolution: internal render pixels 4k 1440p 1080p 720p blurry sharp quality faster performance slow world game
Custom size: resolution pixels own ultrawide width height
Aspect ratio: ultrawide wide widescreen 16:9 21:9 16:10 stretched black bars shape
Window mode: fullscreen full screen borderless windowed alt tab second monitor display minimize
DirectX version: dx dx11 dx12 d3d api directx11 directx12 renderer graphics engine
FPS limit: vsync v-sync sync tearing cap framerate frames hz hertz refresh rate 60 120 144 240 maximum lock battery heat fan noise
Render scale: resolution blurry sharper supersampling ssaa downscale internal pixels faster performance slow
Upscaling: dlss xess fsr ai faster performance boost fps framerate frames slow laggy smoother speed nvidia intel
Upscaling quality: dlss xess fsr performance balanced ultra faster blurry fps frames
Upscaling by place: dlss xess per track separate different automatic
DLSS model: transformer cnn preset version ghosting nvidia
Sharpness: sharpen blurry blur soft crisp clear fuzzy
Frame generation: framegen fg fake frames extra pictures smoother smooth multi mfg fps doubling dlss3 dlss4 dlssg dlss xess nvidia intel
Low latency: reflex input lag delay latency response responsive controls slow sluggish nvidia boost
Preset: low medium high ultra overall quality everything quick faster potato best performance
Bounced light: gi global illumination raytracing ray tracing rt indirect lighting dark overkill brightness lights
Bounced light strength: gi global illumination dark bright brighter brightness lights lighting darker
Bounced light version: gi global illumination overkill lighting original
Corner shading: ssao ao hbao ambient occlusion contact shadows dark corners depth
Corner shading strength: ssao ao ambient occlusion dark corners darker
Light haze: fog volumetric god rays sun shafts mist smoke atmosphere aura foggy
Reflections: ssr mirror shiny wet puddles water road glossy
Full-size reflections: ssr mirror sharp shiny wet puddles
Shadows: shade dark performance
Shadow sharpness: shadow quality resolution blurry jagged shade
Indoor shadows: inside tunnel building shade
Distant detail: lod draw distance view far pop-in popin popping popup objects background
Texture filtering: anisotropic af blurry road ground surface angle
Texture memory limit: vram video memory gpu stutter full
Textures: texture quality blurry surface resolution materials
Edge smoothing: aa antialiasing anti-aliasing anti aliasing jaggies jagged edges fxaa smaa taa msaa stairs pixelated shimmer flicker
Bloom: glow glowing bright neon shine lights blinding
Bloom strength: glow glowing bright neon shine lights blinding intensity
Motion blur: blurry smear speed dizzy motion sickness nausea sick moving
Color fringes: chromatic aberration color rainbow edges lens distortion
Dark screen edges: vignette corners black border dark
Rewind: undo go back time mistake crash again reverse retry redo last seconds
Restore my story: rewind redo cancel mistake
Reset position: respawn reset stuck fell off track recover flipped lost return
Back to the start line: restart retry again beginning reset lap start over new
After every lap: reset restart lap start line equal same speed fair standing flying rolling grid sync match ghost loop repeat automatically
Mark a section: checkpoint save spot point practice corner turn part segment place savestate state
Choose a section: checkpoint load saved spot corner part segment savestate state list
Back to section start: section checkpoint retry repeat again corner
Delete this section: delete remove checkpoint clear saved
Ghost car: replay best lap race against myself shadow opponent personal record pb transparent time attack
Best lap with: ghost which car any vehicle record
Ghost color: color paint tint
Nearby ghost: transparent hide disappear vanish see through invisible distracting
Ghost marker: label name tag arrow distance text icon distracting hide
Lap time difference: delta split time difference faster slower gap compare best lap timer sector live plus minus card window
Best lap color: color gold purple rainbow personal record pb paint window new
Delete my best laps: *delete *remove *clear *erase forget record personal pb time times ghost records start over new
Restore my best laps: undo restore record personal pb ghost
When a section ends: repeat loop again automatic checkpoint
Pause after rewind: countdown wait delay ready rewind freeze
Game sounds: engine effects quieter duck background louder music volume
Plays per song: repeat loop times often twice
All aspect ratios: ultrawide 16:10 4:3 widescreen shape black bars
Where it plays: menu races everywhere on foot music
Music source: playlist songs folder all own
Follow the race: final lap music change last intense
Play pairs together: whole complete both pair
On foot: upscaling dlss walking
In races: upscaling dlss
Single tracks: upscaling dlss per track
Start practice: begin track training train go drive free play
Lap list: *records leaderboard record table times standings best laps list left pb personal hide standing flying
Test graphics options: *cost *costs performance expensive heavy slow fps impact benchmark test sort order most biggest optimize optimise
Hide spoilers: *spoiler *spoilers censor secret surprise unlocked locked story future days tracks cars vehicles
Show my inputs: *input *inputs *controller viewer reader overlay buttons pressed keys keyboard gamepad stick autopilot display
Input display size: controller overlay bigger smaller
Save now: *save *saves *saving *savegame *progress quicksave keep checkpoint point store backup copy
Save points: *save *saves load reload *checkpoint *checkpoints restore back earlier point backup history
Open save folder: *save *saves *folder *explorer *files file location where windows directory open
My campaigns: *save *saves *saving *slot *slots *campaign load game profile profiles file files manage new start over delete backup story folder explorer plus
Save messages: autosave saving notice icon message indicator
Track: map level course stage circuit place planet world location choose select
Pick a track: ai bots opponents enemies rivals racers computer number map level course stage circuit planet world choose select practice training train free play
Laps: rounds race length how many long short endless

Short name: tag letters initials nickname shorthand abbreviation
Names over cars: tag label nameplate hide player name text
Player trails: trail line streak ribbon colour color marker
My Kestrel: paint colour color parts customize customise upgrade wings spoiler garage livery tune own white
Your car: vehicle ship machine choose select pick garage
Change car: vehicle ship machine swap switch other different select pick garage
Autopilot: self driving ai drives auto drive bot automatic itself computer demo watch
Autopilot skill: ai difficulty level better
Unlock all for now: everything cars cups tracks open temporary cheat locked
Unlock all in this save: everything cars cups tracks open permanent forever cheat locked
Infinite hull: god mode invincible health damage hp life immortal armor unbreakable cheat unlimited never die explode
Infinite fuel: gas energy tank cheat unlimited never empty petrol
Infinite O2: oxygen air breath boost nitro cheat unlimited
Full RAM: ram ramming boost meter cheat unlimited charge
Overdrive everywhere: boost turbo nitro speed cheat unlimited always
No boundaries: noclip out of bounds explore leave track walls invisible limits free roam outside barrier
Top speed: *faster *fast maximum max speed velocity quick cheat slower
Acceleration: *faster *fast pickup quick torque power speed
Fixed speed: cruise control constant same kmh kph speedhack velocity
Reset car settings: default original undo cheats car stock
Run speed: walk faster sprint walking character move movement
Air control: jump steer flying midair character
Jump strength: height higher jump leap
Gravity: float fall falling floating moon weight heavy light
Dash speed: dodge dash roll faster
Infinite jump: double jump fly flying multi unlimited cheat
Infinite energy: stamina power unlimited cheat tired
Reset on-foot settings: default original undo cheats player stock
On-screen numbers: *fps counter *framerate *frames performance display overlay monitor stats gpu cpu temperature temp usage hud benchmark afterburner numbers
Frame time graph: stutter line chart fps performance frametime spikes overlay
Graph length: seconds time chart frametime
Position: corner side where place overlay display fps
Display size: fps overlay bigger smaller scale text performance
Display background: fps overlay transparent dark box opacity performance
Reset the numbers: reset average benchmark low lows clear fps
Volume: loud quiet sound audio music louder quieter mute song
Music: volume loud quiet sound audio soundtrack louder quieter mute
Cars: engine volume loud quiet sound audio louder quieter mute noise motor
Effects: sfx volume loud quiet sound audio louder quieter mute noise
Even out volume: volume normalize loudness level equal same loud quiet compressor
Songs in races: music soundtrack playlist own spotify custom radio ost bgm
Music in races: soundtrack own bgm radio play custom
My music folder: mp3 own custom import add files songs spotify wav ogg soundtrack
Shuffle: random mix order songs music
Next song: skip track music forward
Previous song: back last track music
Now playing: song title current name music what
Play: pause stop start music resume song
New playlist: create make add songs music
Rename playlist: name call title
Delete playlist: remove trash erase
Add to playlist: song favourite favorite music
Hide song spoilers: *spoiler *spoilers unheard unknown new surprise music track locked encountered
Song list: songs all music tracks browse soundtrack ost
Song pairs: transition intro main mix combine crossfade
Show the bar: now playing song title music popup hide notification
Bar position: now playing song music where place
Bar size: now playing song music bigger smaller
Shortcuts: keybind keybinds keybinding binding bind keys key hotkey hotkeys buttons button mapping controls controller gamepad remap assign keyboard
Stick shortcuts: controller open menu gamepad button thumbstick
Font: text letters typeface writing dyslexia readable easier read
Size: text bigger smaller larger menu scale ui small big readable zoom
Color: *color *theme accent menu skin paint
Background: transparent opacity dark menu see through
Menu position: left right menu move position place
Reset the menu look: default reset menu theme original
Style: theme skin look design game basic plain fancy simple old new
Menu look: theme menu skin colour color font style appearance customize
Skip the intro: startup logo logos video splash faster loading start boot opening
Protect my progress: save saves backup lose lost corrupt safe
Safe saves: save backup corrupt lost lose progress file
Missing rewards: prize unlock money bug fix not getting
See every change: fix fixes bugs patch list changes repaired broken
Fixes and changes: all fixes bugs patch disable off original vanilla
Open a room: multiplayer online coop co-op friends host lobby server together versus pvp create play with
Invite a friend: multiplayer online coop steam lobby send together friends
Join a friend: multiplayer online coop steam lobby connect together friends
Start the race: online multiplayer go begin host
Leave the room: online multiplayer quit exit disconnect lobby
My cups: custom cup tournament own make create playlist of races tracks favorite series championship
Room sign: online lobby status waiting reminder indicator hud
Connection display: ping lag latency ms network internet signal bars wifi connection warning
Share my playlists: music songs playlist friends host room together
Driving style: ai bots computer opponents rivals racers difficulty smarter better npc drivers
Rubber banding: ai bots catch up cheating fair opponents rivals speed difficulty rubberband
Room page: online multiplayer players who lobby
Single race: play quick one normal race
Time trial: time attack record solo alone clock best lap
Cups: tournament championship grand prix league gp series
Proving grounds: fight fighting combat arena training on foot battle
Story calendar: burn burnday skip notes summary what happens day date chapter mission replay earlier campaign visit save progress
Restart: again retry reset start over
Quit to main menu: exit leave close stop back end
Hold to scroll: scrolling fast menu
");
    // A star marks what the word means first of all: the fps display is the first thing for fps.
    // Words that say nothing about what is meant. They only help when they are part of a name.
    static readonly HashSet<string> filler = new HashSet<string>("a an the i im see go up down low high one all my me mine you your it its is are be of for to do does how can could would should make makes making want wanna need get gets getting turn turning switch set setting settings option options change changing in into on off with without while when where what which that this there please find show enable disable activate adjust edit so too very more less lower higher increase decrease reduce raise and or at by from game games menu stuff thing things have has don't dont not no".Split(' '));
    static readonly char[] cuts = { '*', ' ', '-', '/', '(', ')', ',', '.', ':', '"', '\'', '?', '!' };
    static Dictionary<string, string> Read(string text) { var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var l in text.Split('\n')) { int i = l.IndexOf(':'); if (i > 0) d.Add(l.Substring(0, i).Trim(), l.Substring(i + 1).Trim()); } return d; }
    public static IEnumerable<string> Names { get { return book.Keys; } }

    // 0: does not fit, 10: exactly this word.
    public static int Fits(string word, string text, bool strict)
    {
        if (string.IsNullOrEmpty(text)) return 0; int best = 0; var known = Take(text); string stem = StemOf(word); for (int i = 0; i < known.words.Length; i++) { string w = known.words[i]; if (w == word) return 10; if (known.stems[i] == stem) best = Math.Max(best, 9); else if (w.StartsWith(word)) best = Math.Max(best, 8); else if (!strict && word.Length >= 3 && w.Contains(word)) best = Math.Max(best, 5); else if (!strict && word.Length >= 4 && w[0] == word[0] && Near(word, w)) best = Math.Max(best, Off(word, w) <= 1 ? 4 : 3); } return best;
    }
    // Taking a text apart is the slow part, so it is done once for each: the menu's texts hardly ever change.
    class Text { public string[] words, stems; } static readonly Dictionary<string, Text> texts = new Dictionary<string, Text>(); static readonly Dictionary<string, string> stemmed = new Dictionary<string, string>();
    static Text Take(string text) { Text t; if (texts.TryGetValue(text, out t)) return t; if (texts.Count > 3000) texts.Clear(); var w = text.ToLowerInvariant().Split(cuts, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray(); return texts[text] = new Text { words = w, stems = w.Select(Stem).ToArray() }; }
    static string StemOf(string w) { string s; if (stemmed.TryGetValue(w, out s)) return s; if (stemmed.Count > 500) stemmed.Clear(); return stemmed[w] = Stem(w); }
    // Plain English endings: friends, driving, jumped and faster are friend, drive, jump and fast.
    static string Stem(string w)
    {
        if (w.Length > 5 && w.EndsWith("ing")) w = w.Substring(0, w.Length - 3); else if (w.Length > 4 && w.EndsWith("ed")) w = w.Substring(0, w.Length - 2); else if (w.Length > 5 && w.EndsWith("er")) w = w.Substring(0, w.Length - 2); else if (w.Length > 3 && w.EndsWith("s") && !w.EndsWith("ss")) w = w.Substring(0, w.Length - 1); if (w.Length > 3 && w[w.Length - 1] == w[w.Length - 2]) w = w.Substring(0, w.Length - 1); if (w.Length > 3 && w.EndsWith("e")) w = w.Substring(0, w.Length - 1); return w;
    }
    // One mistake is forgiven, at the beginning of a word of any length: "ghst" and "gost" are both ghost.
    static bool Near(string word, string w) { if (w.Length < word.Length - 1) return false; for (int n = word.Length - 1; n <= word.Length + 1; n++) if (n > 2 && n <= w.Length && Off(word, w.Substring(0, n)) <= 1) return true; return false; }
    // How many letters are wrong, missing, too many or swapped.
    public static int Off(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1]; for (int i = 0; i <= a.Length; i++) d[i, 0] = i; for (int j = 0; j <= b.Length; j++) d[0, j] = j; for (int i = 1; i <= a.Length; i++) for (int j = 1; j <= b.Length; j++) { int c = a[i - 1] == b[j - 1] ? 0 : 1; d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + c); if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1); } return d[a.Length, b.Length];
    }
    static bool Close(string a, string b) { return b.Length >= 4 && Math.Abs(a.Length - b.Length) <= 2 && Off(a, b) <= 2; }
    // The words that matter, in small letters. If there are only fillers, they are what is meant.
    public static string[] Words(string text) { return text.ToLowerInvariant().Split(cuts, StringSplitOptions.RemoveEmptyEntries); }

    // How well an entry fits. sure: every word that matters was found. Otherwise it is only a suggestion.
    public static int Score(string[] words, string label, string section, string page, string help, out bool sure)
    {
        string more; label = label.Trim(); book.TryGetValue(label, out more); int all = 0, hit = 0, need = 0, strong = 0; bool onlyFiller = words.All(q => filler.Contains(q));
        foreach (var w in words)
        {
            int name = Fits(w, label, false) * 10; if (!onlyFiller && filler.Contains(w)) { all += name >= 80 ? name / 5 : 0; continue; } need++;
            int lib = more == null ? 0 : Fits(w, more, true); if (lib == 0 && more != null && w.Length >= 4 && Fits(w, more, false) >= 4) lib = 3; int one = Math.Max(Math.Max(name, more != null && (" " + more + " ").Contains(" *" + w + " ") ? 95 : lib * 7), Math.Max(Fits(w, section, true) * 4, Math.Max(Fits(w, page, true) * 2, w.Length >= 4 ? Fits(w, help, true) : 0)));
            if (one > 0) { hit++; all += one; strong = Math.Max(strong, one); }
            else if (w.Length >= 5) { if (Take(label).words.Any(q => Close(w, q)) || more != null && Take(more).words.Any(q => Close(w, q))) { all += 12; strong = Math.Max(strong, 40); } }   // two mistakes: good enough for a suggestion
        }
        sure = need > 0 && hit == need; return sure ? all : strong >= 40 ? all * Math.Max(1, hit) / Math.Max(1, need) : 0;
    }
}
