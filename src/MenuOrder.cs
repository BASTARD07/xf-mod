using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Where everything stands in the menu, in one place. The parts of the mod add their entries in any order; this puts them on their page, in their section and in line.
public partial class XFPerfFix
{
    // The page numbers never change, because other code and saved keys use them. The order of the tabs is separate.
    const int PracticePage = 6, SavesPage = 7; static readonly int[] tabs = { 0, 3, SavesPage, PracticePage, 1, 4, 5, 2 };
    static readonly string[] menuPlan = {   // with ">" the section is a category that opens
        "0 GENERAL: Preset, DirectX version, Test graphics options",
        "0>SCREEN: Screen resolution, 3D resolution, Render scale, Aspect ratio, All aspect ratios, Window mode",
        "0>UPSCALING: Upscaling, Upscaling quality, Custom size, Sharpness, Full-size reflections, DLSS model, Upscaling by place, On foot, In races, Single tracks",
        "0>FRAME RATE: FPS limit, Frame generation, Low latency",
        "0>LIGHT: Bounced light, Bounced light strength, Reflections, Corner shading, Corner shading strength, Light haze",
        "0>SHADOWS: Shadows, Shadow sharpness, Indoor shadows",
        "0>DETAIL: Textures, Texture filtering, Distant detail, Texture memory limit",
        "0>EFFECTS: Edge smoothing, Bloom, Bloom strength, Motion blur, Dark screen edges, Color fringes",
        "3 PRACTICE: Pick a track, Proving grounds",
        "3 WHERE YOU ARE NOW: Reset position, Restart, Quit to main menu",
        "3 STORY: Story calendar, Hide spoilers, Restore my story",
        "3>GAME MODES: Single race, Time trial, Cups",
        "3>COMPUTER DRIVERS: Driving style, Rubber banding",
        "7 MY GAME: My campaigns, Save now, Save points",
        "7 SAVING: Save messages, Open save folder",
        "6 CAR AND START: Start practice, Change car, Back to the start line, After every lap",
        "6>GHOST: Ghost car, Best lap with, Ghost color, Ghost marker, Nearby ghost",
        "6>LAP TIMES: Lap time difference, Lap list, Best lap color, Delete my best laps, Restore my best laps",
        "6>SECTIONS: Mark a section, Back to section start, Choose a section, When a section ends, Delete this section",
        "6>REWIND: Rewind, Pause after rewind, Stick shortcuts",
        "1 UNLOCK: Unlock all for now, Unlock all in this save",
        "1 IN THE CAR AND ON FOOT: No boundaries",
        "1>IN THE CAR: Autopilot, Autopilot skill, Infinite hull, Infinite fuel, Infinite O2, Full RAM, Overdrive everywhere, Top speed, IN THE CAR/Acceleration, Fixed speed, Reset car settings",
        "1>ON FOOT: Run speed, ON FOOT/Acceleration, Air control, Jump strength, Gravity, Dash speed, Infinite jump, Infinite energy, Reset on-foot settings",
        "4 MUSIC PLAYER: Play, Now playing, Next song, Previous song, Volume",
        "4>SONGS: Song list, Music source, Add to playlist, Shuffle, Plays per song, Hide song spoilers, My music folder",
        "4>PLAYLISTS: New playlist, Rename playlist, Delete playlist",
        "4>SONG PAIRS AND FINAL LAP: Follow the race, Songs in races, Play pairs together, Song pairs",
        "4>PLAYER OPTIONS: Where it plays, Game sounds",
        "4>NOW PLAYING BAR: Show the bar, Bar position, Bar size",
        "4>GAME VOLUME: Music, Music in races, Cars, Effects, Even out volume",
        "5 ROOM: Open a room, Join a friend, Join with a code, Room page, Room code, Invite a friend, Leave the room",
        "5 RACE: Track, Laps, Your car, My Kestrel, My cups, Start the race",
        "5>ON THE TRACK: Short name, Names over cars, Player trails, Room sign, Connection display, Share my playlists",
        "2 THIS MENU: Menu look",
        "2 HELP: Report a problem",
        "2 STARTUP: Skip the intro",
        "2 FIXES AND CHANGES: Fixes and changes, See every change",
        "2>PERFORMANCE DISPLAY: On-screen numbers, Position, Display size, Display background, Frame time graph, Graph length, Reset the numbers",
        "2>INPUT DISPLAY: Show my inputs, Input display size" };
    // Entries that had another name in an older version: keys saved for them stay.
    static readonly Dictionary<string, string> newNames = new Dictionary<string, string> { { "All fixes", "Fixes and changes" }, { "See every fix", "See every change" }, { "Resolution", "Screen resolution" }, { "Ghost colour", "Ghost color" }, { "Best lap colour", "Best lap color" }, { "Colour", "Color" }, { "Colour fringes", "Color fringes" }, { "Measure the costs", "Test graphics options" }, { "Undo going back", "Restore my story" }, { "Put me back", "Reset position" }, { "How they drive", "Driving style" }, { "When the ghost is close", "Nearby ghost" }, { "Pause after going back", "Pause after rewind" }, { "Plays from", "Music source" }, { "Even out all sound", "Even out volume" }, { "Players in the room", "Room page" }, { "Restart the measurement", "Reset the numbers" }, { "Change the look", "Menu look" }, { "Show when saved", "Save messages" }, { "Back to its start", "Back to section start" }, { "At the end of it", "When a section ends" }, { "Forget the section", "Delete this section" }, { "Use the sticks", "Stick shortcuts" }, { "Get ready", "Pause after rewind" }, { "Best lap of", "Best lap with" }, { "Ghost close to you", "Nearby ghost" }, { "Marker over the ghost", "Ghost marker" }, { "How it plays", "Game sounds" }, { "Times through", "Plays per song" }, { "Song list and playlist", "Song list" }, { "In the room", "Room page" }, { "Allow every screen shape", "All aspect ratios" }, { "Rebuilt OVERKILL lighting", "Faster bounced light" }, { "Working ambient occlusion", "Working corner shading" }, { "Real shadow sharpness levels", "Real shadow sharpness" }, { "Lighter OVERKILL reflections", "Faster reflections" }, { "Small faults", "Small fixes" }, { "Show", "On-screen numbers" }, { "Reset my best lap", "Delete my best laps" }, { "Bring back my best lap", "Restore my best laps" }, { "Full songs", "Play pairs together" }, { "Time won or lost", "Lap time difference" }, { "Sticks as buttons", "Stick shortcuts" }, { "Side of the screen", "Menu position" }, { "Back to the normal look", "Reset the menu look" }, { "Reset character to normal", "Reset on-foot settings" }, { "Reset car to normal", "Reset car settings" } };
    static readonly List<string> orderFaults = new List<string>();
    static bool TopPage(int p) { return p < pages.Length; }
    static void OrderMenu()
    {
        var left = rows.Where(q => TopPage(q.page)).ToList(); var sorted = new List<Row>(); var closed = new HashSet<string>();
        foreach (var part in menuPlan)
        {
            int p = part[0] - '0', colon = part.IndexOf(':'); string sec = part.Substring(2, colon - 2); if (part[1] == '>') closed.Add(part[0] + sec);
            foreach (var name in part.Substring(colon + 1).Split(',').Select(q => q.Trim()))
            {
                int slash = name.IndexOf('/'); string label = name.Substring(slash + 1), from = slash > 0 ? name.Substring(0, slash) : null; var r = left.FirstOrDefault(q => q.label.Trim() == label && (from == null || q.section == from)) ?? rows.FirstOrDefault(q => q.page == LookPage && q.label == label);
                if (r == null) { orderFaults.Add("no entry " + name); continue; } left.Remove(r); r.page = p; r.section = sec; sorted.Add(r);
            }
        }
        foreach (var r in left) { orderFaults.Add("no place for " + r.label + " (" + r.section + ")"); int at = sorted.FindLastIndex(q => q.page == r.page); sorted.Insert(at < 0 ? sorted.Count : at + 1, r); }   // never lost: at the end of its page
        foreach (var r in sorted.Where(q => q.section == "GHOST" || q.section == "LAP TIMES")) { var hid = r.hide; r.hide = () => roamOn || hid != null && hid(); }   // free roam has no laps
        MakeFolders(sorted, closed);
        rows.RemoveAll(q => TopPage(q.page)); rows.InsertRange(0, sorted);
        // every entry of the graphics page says where it comes from
        foreach (var r in rows.Where(q => q.page == 0 && q.folder == null && q.defaultName == null)) { var me = r; string first = me.value == null ? "" : me.value(); me.defaultName = () => me.label == "All aspect ratios" ? "OFF" : first; if (string.IsNullOrEmpty(me.tag)) { me.tag = "NEW"; me.origin = "Added by this mod."; } }
        // what does nothing while upscaling is off is not shown then
        foreach (var name in new[] { "Custom size", "Sharpness", "Full-size reflections", "DLSS model" }) { var r = rows.FirstOrDefault(q => q.page == 0 && q.label == name); if (r == null) continue; var before = r.hide; r.hide = () => UpscalerKind.Value == 0 || before != null && before(); }
    }
    // The first entry of a page that can be seen: in an online room, for example, the first ones are hidden.
    static int FirstOn(int p) { int i = rows.FindIndex(q => q.page == p && (q.hide == null || !q.hide()) && (p != 0 || filter == 0 || InCosts(q))); return i >= 0 ? i : Mathf.Max(0, rows.FindIndex(q => q.page == p)); }
    static int NextTab(int d) { int i = Mathf.Max(0, Array.IndexOf(tabs, page)); for (int k = 0; k < tabs.Length; k++) { i = (i + d + tabs.Length) % tabs.Length; int to = tabs[i]; if (rows.Any(q => q.page == to)) break; } return tabs[i]; }   // a page whose setup failed is left out
    // A key saved by an older version may name another page, section or label.
    static Row RowOfOldId(string id)
    {
        var part = id.Substring(4).Split('/'); if (part.Length < 3) return null; string label = part[part.Length - 1], sec = string.Join("/", part.Skip(1).Take(part.Length - 2).ToArray()), now; if (newNames.TryGetValue(label.Trim(), out now)) label = now;
        var l = rows.Where(q => q.page != ShortPage && q.label.Trim() == label.Trim()).ToList(); return l.FirstOrDefault(q => q.section == sec) ?? l.FirstOrDefault();
    }
}
