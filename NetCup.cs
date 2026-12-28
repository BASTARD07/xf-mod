using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What is raced next: one track or a whole cup with points; who has reached which track in their story, so nobody is shown something too early; and everything unlocked for one evening.
public partial class XFPerfFix
{
    // ------------------------------------------------------------ cups: the game's own, read from its cup menu, and one with random tracks
    class NetCupInfo { public string name; public List<string> tracks; } static readonly List<NetCupInfo> gameCups = new List<NetCupInfo>(); static bool cupsAsked;
    static readonly int[] cupPoints = { 10, 7, 5, 3 }; const int RandomTracks = 4;
    static NetCupInfo cup; static int cupAt; static bool cupDone;   // cupAt: races started so far. The host's own, or on a guest what the host has said
    static bool CupRuns { get { return cup != null && cupAt > 0 && !cupDone; } }
    static void AskCups() { if (cupsAsked) return; cupsAsked = true; I.StartCoroutine(I.FetchCups()); }
    IEnumerator FetchCups()
    {
        int at = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("MENU - CUP SELECT"); yield return ReadScene(at >= 0 ? at : 3, scene =>
        {
            var m = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CupSelectMenu>(true)).FirstOrDefault(); gameCups.Clear(); if (m == null || m.Tournaments == null) { W("cups: menu not found"); return; }
            foreach (var t in m.Tournaments) { if (t == null || t.CurrentTournament == null || t.CurrentTournament.RaceTracks == null) continue; var l = t.CurrentTournament.RaceTracks.Where(tracks.Contains).ToList(); string n = Short((string.IsNullOrEmpty(t.TourneyName) ? t.CurrentTournament.Name : t.TourneyName) ?? "", 40).Trim(); if (n == "") n = PlanetOf(l.FirstOrDefault() ?? "") + " CUP"; if (l.Count > 1 && !gameCups.Any(q => q.name == n)) gameCups.Add(new NetCupInfo { name = n, tracks = l }); }
        });
        W("cups: " + gameCups.Count + " with " + gameCups.Sum(q => q.tracks.Count) + " tracks");
    }
    static List<NetCupInfo> OpenCups { get { var l = NetTracks; return gameCups.Where(q => q.tracks.All(l.Contains)).ToList(); } }
    static NetCupInfo RandomCup() { var l = NetTracks.Where(t => netPlayers.All(p => !p.known || Has(p.reached, t))).ToList(); if (l.Count < 2) l = NetTracks.ToList(); return new NetCupInfo { name = "RANDOM CUP", tracks = l.OrderBy(q => netLuck.Next()).Take(RandomTracks).ToList() }; }
    static void PickCup(int d)
    {
        var l = CupChoices; TakeCup(l[(CupNow(l) + d + l.Count) % l.Count]);
    }
    static void ClearPoints() { foreach (var q in goneScore.Values) q[1] = 0; foreach (var q in goneIn) q.points = 0; myPoints = 0; foreach (var p in netPlayers) p.points = 0; }
    static string NextTrack { get { return !NetHost ? hostTrack : cup == null || trainPick ? NetTrackNow : cup.tracks[cupDone ? 0 : Mathf.Min(cupAt, cup.tracks.Count - 1)]; } }
    static List<string> NextTracks { get { return cup != null && !(NetHost ? trainPick : hostTrain) ? cup.tracks.Skip(cupDone ? 0 : cupAt).ToList() : NextTrack == null ? new List<string>() : new List<string> { NextTrack }; } }
    // Places of a finished race, counted once by the host: a win, and in a cup points for everybody who came home.
    static NetCupInfo raceCup;   // the cup the race on the track belongs to: one that is chosen while others still drive has nothing to do with it
    static void CountPoints() { if (cup == null || raceCup != cup) return; var l = netPlayers.Where(q => q.finish > 0 && !IsOut(q.finish)).Select(q => new KeyValuePair<float, NetPlayer>(q.finish, q)).ToList(); if (myFinish > 0 && !IsOut(myFinish)) l.Add(new KeyValuePair<float, NetPlayer>(myFinish, null)); foreach (var q in goneIn) l.Add(new KeyValuePair<float, NetPlayer>(q.finish, q)); l = l.OrderBy(q => q.Key).ToList(); for (int i = 0; i < l.Count && i < cupPoints.Length; i++) { if (l[i].Value == null) myPoints += cupPoints[i]; else l[i].Value.points += cupPoints[i]; } if (cupAt >= cup.tracks.Count) cupDone = true; }

    // ------------------------------------------------------------ spoilers
    static bool netUnlock; static readonly HashSet<string> trackOk = new HashSet<string>(), trackNo = new HashSet<string>();
    static bool RoomOpen { get { return netUnlock && net != null; } } static bool Unlocked { get { return RoomOpen || tempAll; } }   // for this room, or from the cheats
    static bool NetKnows(string t) { return HideSpoilers == null || !HideSpoilers.Value || Unlocked || trackOk.Contains(t) || TrackSeen(t); }
    static List<string> NetTracks { get { if (Unlocked) return tracks; var l = tracks.Where(TrackSeen).ToList(); return l.Count == 0 ? tracks.Take(1).ToList() : l; } }   // the host can only choose what is open in the own story, even with spoilers shown
    static List<string> NetPlaces { get { return net != null && NetHost && trainPick || net != null && !NetHost && hostTrain ? NetTracks.Concat(roamMaps.Where(q => Unlocked || TrackSeen(q))).ToList() : NetTracks; } }   // the free roam maps only for practising together: there is nothing to race round
    static ulong Mask(Func<string, bool> yes) { ulong m = 0; var l = WorldPlaces; for (int i = 0; i < l.Count && i < 64; i++) if (yes(l[i])) m |= 1UL << i; return m; }
    static bool Has(ulong m, string t) { int i = WorldPlaces.IndexOf(t); return i >= 0 && i < 64 && (m >> i & 1) != 0; }
    static List<string> Unknown { get { return NetHost ? new List<string>() : NextTracks.Where(q => !NetKnows(q)).ToList(); } }
    static bool Refuses(NetPlayer p) { return NextTracks.Any(q => Has(p.refused, q)); } static bool Undecided(NetPlayer p) { return p.known && !Refuses(p) && NextTracks.Any(q => !Has(p.reached, q)); }
    static bool Going(NetPlayer p) { return p.known && (p.ready || cntGo && p.place == 0) && !(cntGo && cntOut.Contains(p.id)) && !Undecided(p) && !Refuses(p); }   // ready, and nothing they still have to say about the track
    static void ForgetRoom() { netUnlock = false; trackOk.Clear(); trackNo.Clear(); cup = null; cupAt = 0; cupDone = false; myPoints = 0; }
    static int myPoints;
}
