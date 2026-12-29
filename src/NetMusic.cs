using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// The same music for everybody in the room. Only the number of a song and the moment it began are sent: everybody has the game's songs, and all share the clock of the race. The host picks whose playlist is played; own files stay at home, because the others do not have them.
public partial class XFPerfFix
{
    class NetList { public string name = ""; public ulong a, b; } static ConfigEntry<bool> NetListen; const int MostLists = 8;
    static bool nmLive, nmWasOn, nmBusy; static int nmSong = -1, nmWanted = -1, hostSong = -1; static double nmStart, nmWantedStart, nmEnd; static float nmNext, nmLists, nmCheck, nmFetch; static string hostMusic = "";
    static ulong nmSourceId; static string nmSource = "";   // host: "" nothing, "*" all songs, otherwise the name of a player's list
    static readonly List<int> nmSet = new List<int>(), nmPlayed = new List<int>();   // nmSet: what comes next, fetched by everybody while nobody is driving
    static bool Bit(ulong a, ulong b, int i) { return i < 64 ? (a >> i & 1) != 0 : (b >> (i - 64) & 1) != 0; }
    static NetList Pack(string name, Func<Song, bool> yes) { var l = new NetList { name = name }; for (int i = 0; i < gameSongs.Length && i < 128; i++) if (yes(gameSongs[i])) if (i < 64) l.a |= 1UL << i; else l.b |= 1UL << (i - 64); return l; }
    static List<NetList> MyLists { get { return songLists.Select(q => { var k = new HashSet<string>(q.keys.Split('|')); return Pack(Short(q.name, 24), s => k.Contains(s.loop) || s.group == "RACES" && k.Contains("pair:" + s.loop)); }).Where(q => (q.a | q.b) != 0).Take(MostLists).ToList(); } }
    static NetList MyKnown { get { return Pack("", s => RoomOpen || SongShown(s)); } }

    // What the host can choose: nothing, everything, and the lists of all players in the room.
    class NetOffer { public ulong id; public string source, title; public ulong a, b; }
    static List<NetOffer> Offers
    {
        get
        {
            var l = new List<NetOffer> { new NetOffer { source = "", title = "OFF" }, new NetOffer { source = "*", title = "ALL GAME SONGS", a = ulong.MaxValue, b = ulong.MaxValue } }; foreach (var q in MyLists) l.Add(new NetOffer { id = net.Me, source = q.name, title = "MINE: " + q.name.ToUpperInvariant(), a = q.a, b = q.b });
            foreach (var p in netPlayers) foreach (var q in p.lists) l.Add(new NetOffer { id = p.id, source = q.name, title = p.name.ToUpperInvariant() + ": " + q.name.ToUpperInvariant(), a = q.a, b = q.b }); return l;
        }
    }
    static NetOffer OfferNow { get { var l = Offers; return l.FirstOrDefault(q => q.source == nmSource && (q.source == "" || q.source == "*" || q.id == nmSourceId)) ?? l[nmSource == "" ? 0 : 1]; } }
    static void PickOffer(int d) { var l = Offers; var now = OfferNow; int i = l.FindIndex(q => q.source == now.source && q.id == now.id); var o = l[((i < 0 ? 0 : i) + d + l.Count) % l.Count]; nmSource = o.source; nmSourceId = o.id; nmSet.Clear(); nmPlayed.Clear(); nmEnd = 0; nmNext = 0; nmPick = Time.unscaledTime + 0.8f; if (nmSource == "") { hostSong = -1; StopRoomMusic(); } }   // a moment to go on choosing before anything starts
    // Only songs everybody who listens has already heard in the own story, unless they have unlocked everything.
    static List<int> Pool { get { var o = OfferNow; var me = MyKnown; return Enumerable.Range(0, Mathf.Min(128, gameSongs.Length)).Where(i => !gameSongs[i].missing && Bit(o.a, o.b, i) && Bit(me.a, me.b, i) && netPlayers.All(p => !p.listens || Bit(p.knownA, p.knownB, i))).ToList(); } }

    // Fetching a song opens another track for a moment. Never while a race is loading or driven: it once held up the start of one player by 15 seconds.
    static bool MayFetch { get { return CalmMoment && !travelling && !sceneBusy && !swapping && !songBusy && (netState == NetState.Room || netState == NetState.Done); } } static bool HaveSong(int i) { return i >= 0 && i < gameSongs.Length && gameSongs[i].b != null; }
    static void WatchRoomMusic(float t)
    {
        if (t >= nmLists) { nmLists = t + 6f; var mine2 = NetShareLists.Value ? MyLists : new List<NetList>(); var kn = MyKnown; bool hear = NetListen.Value; ToAll(Note(Msg.Lists, w => { w.Write(hear); w.Write(kn.a); w.Write(kn.b); w.Write(MyMakes); w.Write((byte)mine2.Count); foreach (var q in mine2) { w.Write(q.name); w.Write(q.a); w.Write(q.b); } }), true); }
        if (NetHost)
        {
            nmWanted = nmSource == "" ? -1 : hostSong; nmWantedStart = nmStartHost; if (nmSource != "" && !nmBusy && t > nmPick)
            {
                if (nmSet.Count < 4 && (MayFetch || nmSet.Count == 0)) { var pool = Pool; if (pool.Count == 0) { Toast("ONLINE", "Every song in this list would be a spoiler for someone here."); nmSource = ""; StopRoomMusic(); nmNext = 0; return; } var fresh = pool.Where(q => !nmSet.Contains(q) && !nmPlayed.Contains(q)).ToList(); if (fresh.Count == 0) { nmPlayed.Clear(); fresh = pool.Where(q => !nmSet.Contains(q) && (q != hostSong || pool.Count == 1)).ToList(); } foreach (int q in fresh.OrderBy(q => dice.Next()).Take(4 - nmSet.Count)) nmSet.Add(q); nmNext = 0; }
                if (NetNow > nmEnd - 2.5 && nmSet.Count > 0) { int next = nmSet.FirstOrDefault(q => gameSongs[q].b != null && (MayFetch || gameSongs[q].b.loadState == AudioDataLoadState.Loaded)); if (gameSongs[next].b == null || !nmSet.Contains(next)) next = MayFetch ? nmSet[0] : -1; if (next < 0) { if (hostSong >= 0) nmEnd = NetNow + 20; } else I.StartCoroutine(I.NextRoomSong(next)); }   // while driving only a song that is already there: fetching one makes the picture hitch
            }
            if (t >= nmNext) { nmNext = t + 1.5f; string title = hostMusic = OfferNow.title; if (!NetShareLists.Value && nmSourceId == net.Me && title.StartsWith("MINE: ")) title = "MINE: PLAYLIST";   /* names of playlists that are not shared stay here */ ToAll(Note(Msg.Music, w => { w.Write(title); w.Write((byte)(nmSource == "" || hostSong < 0 ? 255 : hostSong)); w.Write(nmStartHost); w.Write((byte)nmSet.Count); foreach (int q in nmSet) w.Write((byte)q); }), true); }
        }
        if (nmWanted >= 0 && !RoomOpen && !SongShown(gameSongs[nmWanted])) nmWanted = -1;   // and in any case nobody hears here what their own story has not reached
        // everybody, the host too: fetch what comes next in a calm moment, start what is wanted, and stay in step
        if (NetListen.Value && nmSet.Count > 0 && t >= nmFetch && MayFetch) { nmFetch = t + 1f; int q = nmSet.FirstOrDefault(z => gameSongs[z].b == null && !gameSongs[z].missing); if (nmSet.Contains(q) && gameSongs[q].b == null && !gameSongs[q].missing) I.StartCoroutine(I.FetchSong(gameSongs[q])); }
        if (NetListen.Value && nmWanted >= 0 && (nmWanted != nmSong || Math.Abs(nmWantedStart - nmStart) > 0.3) && !nmBusy && !travelling && (HaveSong(nmWanted) || MayFetch)) I.StartCoroutine(I.PlayRoomSong(nmWanted, nmWantedStart)); if (nmLive && (!NetListen.Value || nmWanted < 0)) StopRoomMusic();
        if (nmLive && t >= nmCheck) { nmCheck = t + 4f; var s = gameSongs[nmSong]; double at = NetNow - nmStart - IntroOf(s); if (at > 1 && juke[1] != null && juke[1].isPlaying && s.b != null) { double len = LoopOf(s), should = at % len, off = juke[1].time - should; if (off > len / 2) off -= len; if (off < -len / 2) off += len; nmOff = off; if (Math.Abs(off) > 0.12) { juke[1].time = (float)should; nmFixed++; } } }
    }
    static float nmPick; static double nmStartHost, nmOff; static int nmFixed;
    IEnumerator NextRoomSong(int i) { nmBusy = true; string from = nmSource + nmSourceId; try { yield return FetchSong(gameSongs[i]); if (from != nmSource + nmSourceId) yield break; nmSet.Remove(i); if (gameSongs[i].b == null) yield break; nmPlayed.Add(i); hostSong = i; nmStartHost = NetNow + 2.0; nmEnd = nmStartHost + IntroOf(gameSongs[i]) + LoopOf(gameSongs[i]) * Mathf.Max(1, JukeRepeats.Value); nmWanted = i; nmWantedStart = nmStartHost; nmNext = 0; } finally { nmBusy = false; } }
    IEnumerator PlayRoomSong(int i, double start)
    {
        nmBusy = true; try
        {
            var s = gameSongs[i]; yield return FetchSong(s); while (songBusy) yield return null; if (s.b == null) { nmSong = i; nmStart = start; yield break; } Ready(s.a); Ready(s.b); for (float w = Time.unscaledTime; Time.unscaledTime - w < 6f && (s.b.loadState == AudioDataLoadState.Loading || s.a != null && s.a.loadState == AudioDataLoadState.Loading);) yield return null; if (nmWanted != i || net == null || !NetListen.Value) yield break;
            if (!nmLive) { nmWasOn = jukeOn; nmLive = true; } MakeDecks(); StopJuke(); RouteJuke(); jukeOn = true; jukeResting = following = inTail = false; tail = null; nowSong = nowItem = s; songEnd = double.MaxValue; nmSong = i; nmStart = start; double pos = NetNow - start, dsp = AudioSettings.dspTime, intro = IntroOf(s); var a = juke[0]; var b = juke[1];
            if (pos < -0.05) { StartDeck(0, s, dsp - pos); b.loop = true; } else { const double lead = 0.12; pos += lead; a.clip = s.a; b.clip = s.b; b.loop = true; if (s.a != null && pos < intro) { a.time = (float)pos; a.PlayScheduled(dsp + lead); b.time = 0; b.PlayScheduled(dsp + lead + intro - pos); } else { b.time = (float)((pos - intro) % LoopOf(s)); b.PlayScheduled(dsp + lead); } }   // somebody who comes later starts in the middle, where the others are
            songStart = start; nmCheck = Time.unscaledTime + 1.5f; MusicApply(); W("room music: " + SongName(s) + ", " + pos.ToString("F1") + " s in");
        }
        finally { nmBusy = false; }
    }
    // On the loading screen, once the track is there: the song that plays now and the next two, so that the race has music without a hitch.
    IEnumerator FetchForRace(int no) { if (net == null || !NetListen.Value) yield break; if (NetHost && nmSource != "") { nmPick = 0; for (float w = Time.unscaledTime; nmSet.Count == 0 && hostSong < 0 && nmSource != "" && Time.unscaledTime - w < 2f;) yield return null; } while (songBusy || sceneBusy) yield return null; foreach (int i in new[] { nmWanted }.Concat(nmSet).Where(q => q >= 0 && !HaveSong(q) && !gameSongs[q].missing).Distinct().Take(3).ToList()) { if (raceNo != no || !netRace) yield break; yield return FetchSong(gameSongs[i]); } foreach (int i in new[] { nmWanted }.Concat(nmSet).Where(HaveSong).Take(4)) { Ready(gameSongs[i].a); Ready(gameSongs[i].b); } }
    static void StopRoomMusic() { nmWanted = nmSong = -1; if (!nmLive) return; nmLive = false; StopJuke(); jukeOn = false; nowSong = nowItem = null; MusicApply(); if (nmWasOn) JukeSwitch(true); }
    static void ForgetMusic() { nmSource = hostMusic = ""; nmSourceId = 0; hostSong = -1; nmSet.Clear(); nmPlayed.Clear(); nmEnd = nmLists = nmNext = 0; StopRoomMusic(); }
    static void HeardLists(NetPlayer p, System.IO.BinaryReader r) { p.listens = r.ReadBoolean(); p.knownA = r.ReadUInt64(); p.knownB = r.ReadUInt64(); p.makes = r.ReadUInt64(); int n = r.ReadByte(); var l = new List<NetList>(); for (int i = 0; i < n && i < MostLists; i++) l.Add(new NetList { name = Short(Str(r), 24), a = r.ReadUInt64(), b = r.ReadUInt64() }); p.lists = l; if (!NetHost || nmSource == "") return; var fit = Pool; nmSet.RemoveAll(q => !fit.Contains(q)); if (hostSong >= 0 && fit.Count > 0 && !fit.Contains(hostSong)) nmEnd = 0; }   // somebody new: what they have not heard in their story yet goes
    static void HeardMusic(System.IO.BinaryReader r) { string title = Short(Str(r), 60); int i = r.ReadByte(); double start = r.ReadDouble(); int n = r.ReadByte(); var set = new List<int>(); for (int k = 0; k < n && k < 8; k++) { int q = r.ReadByte(); if (q < gameSongs.Length) set.Add(q); } hostMusic = title; nmSet.Clear(); nmSet.AddRange(set); if (i >= gameSongs.Length || double.IsNaN(start) || double.IsInfinity(start) || Math.Abs(start - NetNow) > 7200) nmWanted = -1; else if (clockKnown) { nmWanted = i; nmWantedStart = start; } }
    static string RoomSong { get { return nmLive && nmSong >= 0 ? SongName(gameSongs[nmSong]) : ""; } }
}
