using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Which song turns into which on the final lap: one list with every pair, which starts as the game's own. Also listening to songs from the lists.
public partial class XFPerfFix
{
    class SongPair { public Song a, b; Song item; public Song Item { get { if (item == null) item = new Song { group = "PAIRS", scene = -1, pr = this }; item.title = a.title; item.loop = "pair:" + a.loop; return item; } } }   // Item: the pair as one entry of the song list
    static string PairTitle(SongPair p) { return p.a.title + "  >  " + (p.b.title == p.a.title ? "final lap" : SongName(p.b)); }
    static void ShowPairs() { if (songColumns != null && songColumns.Count > 0 && songGroups[0] == "PAIRS") songColumns[0] = ShownPairs.Select(q => q.Item).ToList(); }
    static readonly List<SongPair> pairs = new List<SongPair>(); static ConfigEntry<string> PairStore;
    static bool pairGrid, hearing, wasPlaying, hearingPair; static int pairX, pairY, pairTop, pairStep; static Song pairFirst; static SongPair pairEdit; static string pairSaid; static float pairSaidAt, pairSure = -10;   // pairStep: 1 choosing the song, 2 choosing what it turns into
    static readonly string[] pairExtra = { "ADD A PAIR", "GO BACK TO THE GAME'S OWN PAIRS" };
    static readonly List<string> pairAway = new List<string>();   // pairs with an own song that is not in the folder right now: kept for when it is back
    static List<SongPair> GamePairs() { return gameSongs.Where(q => q.group == "RACES").Select(q => new SongPair { a = q, b = gameSongs.FirstOrDefault(z => z.group == "FINAL LAPS" && z.title == q.title) }).Where(q => q.b != null).ToList(); }
    static string PairText(IEnumerable<SongPair> l) { return string.Join("|", l.Select(q => q.a.loop + ">" + q.b.loop)); }
    static void SetupPairs(ConfigFile cfg) { PairStore = cfg.Bind("Music player", "SongPairs", "", "Written by the mod: which song turns into which on the final lap. Empty means the game's own pairs."); }
    static void LoadPairs()
    {
        pairs.Clear(); pairAway.Clear(); if (PairStore.Value == "") { pairs.AddRange(GamePairs()); return; } if (PairStore.Value == "none") return;
        foreach (var part in PairStore.Value.Split('|')) { var p = part.Split('>'); if (p.Length != 2) continue; var a = songs.FirstOrDefault(q => q.loop == p[0]); var b = songs.FirstOrDefault(q => q.loop == p[1]); if (a != null && b != null && a != b && !pairs.Any(q => q.a == a)) pairs.Add(new SongPair { a = a, b = b }); else if (a == null && p[0].StartsWith("my music/") || b == null && p[1].StartsWith("my music/")) pairAway.Add(part); }
    }
    static void SavePairs() { ShowPairs(); pairAway.RemoveAll(q => pairs.Any(z => q.StartsWith(z.a.loop + ">"))); PairStore.Value = pairAway.Count > 0 ? string.Join("|", pairs.Select(q => q.a.loop + ">" + q.b.loop).Concat(pairAway)) : pairs.Count == 0 ? "none" : PairText(pairs) == PairText(GamePairs()) ? "" : PairText(pairs); if (!hearing && jukeOn) I.StartCoroutine(I.RefreshTail()); }
    static void SayPair(string s) { pairSaid = s; pairSaidAt = Time.unscaledTime; Bubble(Tell.Done, "SONG PAIRS", s, 4.5f); }

    // A song can turn into one other song only, so the list never contradicts itself.
    static bool SetPair(SongPair edit, Song a, Song b)
    {
        if (a == b) { SayPair("A song can't switch to itself. Pick another one."); return false; } var other = pairs.FirstOrDefault(q => q.a == a && q != edit); if (other != null) { SayPair(SongName(a) + " already turns into " + SongName(other.b) + ". Change that pair instead."); return false; }
        if (edit == null) { edit = new SongPair(); pairs.Add(edit); } string oldKey = edit.a == null ? null : edit.Item.loop; edit.a = a; edit.b = b; if (oldKey != null && oldKey != edit.Item.loop) SwapKey(oldKey, edit.Item.loop); SavePairs(); SayPair("Saved: " + SongName(a) + " turns into " + SongName(b) + "."); return true;
    }
    static void SwapPair(SongPair p) { SetPair(p, p.b, p.a); }
    static void DropPair(SongPair p) { pairs.Remove(p); SwapKey(p.Item.loop, p.a.loop); SavePairs(); SayPair("Removed: " + SongName(p.a) + " no longer switches to another song."); }

    static void PickFor(int step, SongPair edit, Song first) { pairStep = step; pairEdit = edit; pairFirst = first; pairSaid = null; ShowSong(step == 1 ? first : edit != null ? edit.b : first); if (step == 2 && edit == null) { songX = Array.IndexOf(songGroups, "FINAL LAPS"); songY = 0; } songGrid = true; }
    static void ShowSong(Song s) { if (s == null || !songColumns.Any(q => q.Contains(s))) { songX = pairStep == 0 ? 0 : 1; songY = 0; return; } songX = songColumns.FindIndex(q => q.Contains(s)); songY = songColumns[songX].IndexOf(s); }
    static void EndPick() { var first = pairFirst; pairStep = 0; pairEdit = null; if (pairGrid) songGrid = false; else ShowSong(first); }
    static void PairFromList(Song s) { if (s.pr != null) { PickFor(2, s.pr, s.pr.a); return; } PickFor(2, pairs.FirstOrDefault(q => q.a == s), s); }
    static void ChoosePick(Song s)
    {
        if (pairStep == 1 && pairEdit == null) { PickFor(2, pairs.FirstOrDefault(q => q.a == s), s); return; }   // a new pair: next, what it turns into
        if (!(pairStep == 1 ? SetPair(pairEdit, s, pairEdit.b) : SetPair(pairEdit, pairFirst, s))) return; var made = ShownPairs.FindIndex(q => q.a == (pairStep == 1 ? s : pairFirst)); if (made >= 0) pairY = made; EndPick();
    }
    static void PairPress(int y, int side)
    {
        var pairs = ShownPairs;         if (y < pairs.Count) { if (side == 0) PickFor(1, pairs[y], pairs[y].a); else PickFor(2, pairs[y], pairs[y].a); return; } if (y == pairs.Count) { PickFor(1, null, null); return; }
        if (PairStore.Value == "") { SayPair("These are already the game's own pairs."); return; } if (Time.unscaledTime - pairSure > 4f) { pairSure = Time.unscaledTime; SayPair("This removes your own pairs. Press again to confirm."); return; } pairSure = -10; PairStore.Value = ""; LoadPairs(); SavePairs(); pairY = ShownPairs.Count; SayPair("Back to the game's own pairs.");
    }

    // ------------------------------------------------------------ listening
    // Listening plays a song at once. When the lists close, the player goes back to how it was: off, or playing on.
    static void StartHearing() { if (!hearing) { hearing = true; wasPlaying = jukeOn; } jukeOn = true; jukeResting = false; }
    static void EndHearing() { if (!hearing) return; hearing = hearingPair = false; if (!wasPlaying) JukeSwitch(false); else if (FollowNow) PlaySong(nowItem); else I.StartCoroutine(I.RefreshTail()); }
    static bool Heard(Song s) { return hearing && !hearingPair && nowSong == s; }
    static bool HeardPair(SongPair p) { return hearing && hearingPair && nowSong == p.a && tail == p.b; }
    static void StopHearing() { hearing = hearingPair = false; if (!wasPlaying) JukeSwitch(false); else JukeSkip(true); }
    static bool RoomPlays { get { if (nmLive) Toast("ONLINE", "Not possible while the room's music is playing."); return nmLive; } }
    static void Hear(Song s) { if (songBusy || RoomPlays) return; if (Heard(s)) { StopHearing(); return; } StartHearing(); hearingPair = false; PlaySong(s); }
    static void HearPair(SongPair p) { if (songBusy || RoomPlays) return; if (HeardPair(p)) { StopHearing(); return; } StartHearing(); hearingPair = true; I.StartCoroutine(I.PlayChange(p.a, p.b)); }
    // The last seconds of the first song and then the second, to hear how well they follow each other.
    IEnumerator PlayChange(Song a, Song b)
    {
        songBusy = true; MakeDecks(); yield return FetchSong(a); yield return FetchSong(b); if (a.b != null && b.b != null) { Ready(a.b); Ready(b.a); Ready(b.b); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 4f && (a.b.loadState == AudioDataLoadState.Loading || b.b.loadState == AudioDataLoadState.Loading)) yield return null; }
        songBusy = false; if (!jukeOn) yield break; if (a.b == null || b.b == null) { SayPair("One of these songs couldn't be found."); yield break; }
        StopJuke(); RouteJuke(); following = false; nowSong = a; tail = b; var known = pairs.FirstOrDefault(q => q.a == a && q.b == b); nowItem = known == null ? a : known.Item; double at = AudioSettings.dspTime + 0.2, len = LoopOf(a), lead = Math.Min(6, len / 2); juke[1].clip = a.b; juke[1].timeSamples = (int)((len - lead) * a.b.frequency); juke[1].PlayScheduled(at); tailAt = at + lead; juke[1].SetScheduledEndTime(tailAt); songStart = tailAt - len * Rounds(a); songEnd = StartDeck(1, b, tailAt) + LoopOf(b) * Rounds(b); MusicApply();
    }
    // A changed pair counts for the song that is playing too, unless it has already turned.
    IEnumerator RefreshTail()
    {
        if (!jukeOn || songBusy || nowSong == null || inTail) yield break; var want = nowItem != null && nowItem.pr != null && pairs.Any(q => q.a == nowItem.pr.a) ? Pair(nowSong) : null; if (want == tail) yield break; var song = nowSong; songBusy = true; if (want != null) yield return FetchSong(want); songBusy = false; if (!jukeOn || inTail || nowSong != song) yield break;
        tail = want != null && want.b != null ? want : null; if (tail != null) { Ready(tail.a); Ready(tail.b); } juke[2].Stop(); juke[3].Stop(); juke[1].SetScheduledEndTime(AudioSettings.dspTime + 1e7); SetSongEnd();
    }

    // ------------------------------------------------------------ the list
    static bool UpdatePairs(float x, float y, bool ok, bool back, bool hear, bool swap, bool drop)
    {
        if (back) { pairGrid = false; return true; } var pairs = ShownPairs; int n = pairs.Count + pairExtra.Length, dy = HoldStep(navY, y) + (Input.mouseScrollDelta.y > 0 ? -1 : Input.mouseScrollDelta.y < 0 ? 1 : 0); pairY = (Mathf.Min(pairY, n - 1) + dy + n) % n; if (HoldStep(navX, Mathf.Abs(y) > 0.7f ? 0 : x) != 0) pairX = 1 - pairX;
        if (ok) { PairPress(pairY, pairX); return true; } if (pairY >= pairs.Count) return true; var p = pairs[pairY]; if (hear) HearPair(p); else if (swap) SwapPair(p); else if (drop) DropPair(p); return true;
    }
    void DrawPairs(float u, Color accent, Color dim)
    {
        var pairs = ShownPairs; int n = pairs.Count + pairExtra.Length, fit = Mathf.Clamp((int)((Screen.height / u - (InMainMenu ? 380 : 226)) / 31), 6, n); pairY = Mathf.Min(pairY, n - 1); pairTop = Mathf.Clamp(pairTop, Mathf.Max(0, pairY - fit + 1), Mathf.Min(pairY, n - fit));
        float w = Mathf.Min(Screen.width - 48 * u, 1120 * u), left = (Screen.width - w) / 2f, line = 31 * u, h = 186 * u + fit * line, top = Mathf.Max(8 * u, (Screen.height - h) / 2f), tools = 232 * u, side = (w - 32 * u - tools - 44 * u) / 2f;
        Fill(new Rect(left, top, w, h), Back(0.95f)); Fill(new Rect(left, top, w, 4 * u), accent); Draw(new Rect(left + 24 * u, top + 12 * u, w, 32 * u), "SONG PAIRS", Color.white, TextAnchor.MiddleLeft, 21 * u, true); Draw(new Rect(left, top + 12 * u, w - 24 * u, 32 * u), (PairStore.Value == "" ? "The game's own pairs" : "Your own pairs") + (fit < n ? "     " + (pairTop + 1) + " to " + (pairTop + fit) + " of " + n : ""), dim, TextAnchor.MiddleRight, 16 * u);
        float x0 = left + 16 * u, x1 = x0 + side + 44 * u; Draw(new Rect(x0 + 10 * u, top + 50 * u, side, 26 * u), "THIS SONG", accent, TextAnchor.MiddleLeft, 15 * u, true); Draw(new Rect(x1 + 10 * u, top + 50 * u, side, 26 * u), "BECOMES THIS ON THE FINAL LAP", accent, TextAnchor.MiddleLeft, 15 * u, true);
        for (int i = 0; i < fit; i++)
        {
            int y = pairTop + i; bool me = y == pairY; float ry = top + 80 * u + i * line, rh = line - 4 * u; if (me) tellBy = new Rect(left + 24 * u, ry, w - 48 * u, rh);
            if (y >= pairs.Count) { var r = new Rect(x0, ry, w - 32 * u, rh); Fill(r, me ? Chosen(0.34f) : new Color(1, 1, 1, 0.09f)); Draw(new Rect(r.x + 10 * u, ry, r.width, rh), pairExtra[y - pairs.Count], me ? Color.white : accent, TextAnchor.MiddleLeft, 15 * u, true); Hot(r, () => pairY = y, () => PairPress(y, 0)); continue; }
            var p = pairs[y]; bool on = HeardPair(p); Draw(new Rect(x0 + side, ry, 44 * u, rh), ">", me ? Color.white : dim, TextAnchor.MiddleCenter, 18 * u, true);
            for (int k = 0; k < 2; k++) { int sideNo = k; bool here = me && pairX == k; var s = k == 0 ? p.a : p.b; var r = new Rect(k == 0 ? x0 : x1, ry, side, rh); Fill(r, here ? Chosen(0.34f) : on && inTail == (k == 1) ? new Color(0.26f, 0.46f, 0.82f, 0.6f) : new Color(1, 1, 1, me ? 0.12f : 0.05f)); Draw(new Rect(r.x + 10 * u, ry, side - 14 * u, rh), SongName(s), here ? Color.white : new Color(0.84f, 0.86f, 0.9f), TextAnchor.MiddleLeft, 15 * u, here); Hot(r, () => { pairY = y; pairX = sideNo; }, () => PairPress(y, sideNo)); }
            if (!me) { Hot(new Rect(x1 + side, ry, tools, rh), () => pairY = y, null); continue; } string[] names = { on ? "STOP" : "LISTEN", "SWAP", "REMOVE" }; Action[] acts = { () => HearPair(p), () => SwapPair(p), () => DropPair(p) };
            for (int k = 0; k < 3; k++) { var b = new Rect(x1 + side + 8 * u + k * 75 * u, ry, 70 * u, rh); Fill(b, new Color(1, 1, 1, 0.2f)); Draw(b, names[k], Color.white, TextAnchor.MiddleCenter, 13 * u, true); Hot(b, null, acts[k]); }
        }
        bool idle = JukeSource.Value != 1 && !JukeJoin.Value && !JukeFollow.Value; float fy = top + h - 86 * u; Fill(new Rect(left + 24 * u, fy, w - 48 * u, 1 * u), new Color(1, 1, 1, 0.25f));
        Draw(new Rect(left + 24 * u, fy + 8 * u, w - 48 * u, 26 * u), pairSaid != null && Time.unscaledTime - pairSaidAt < 5f ? pairSaid : idle ? "Pairs aren't used right now: \"Play pairs together\" and \"Follow the race\" are both off." : "Add pairs to your playlist from the song list. Any song can switch to any other.", idle ? new Color(1f, 0.8f, 0.4f) : Color.white, TextAnchor.MiddleLeft, 15 * u);
        Keys(new Rect(left + 24 * u, fy + 46 * u, w - 48 * u, 24 * u), "A / Enter: choose the song    X / C: listen to the change    Y / R: swap    R2 / F: remove    B / Esc: back", dim, TextAnchor.MiddleLeft, 14 * u);
    }
}
