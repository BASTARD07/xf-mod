using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

// Computer drivers in an online race. They really drive on the host's PC only, as in any race of the game; the others see them the way they see players: as cars that follow what they are told. So everybody races against the same ones.
public partial class XFPerfFix
{
    const int MostBots = 12; static ConfigEntry<int> NetBots; static int hostBots, netBots; static float nextBots, nextBotList; static readonly List<NetBot> bots = new List<NetBot>(); static readonly Dictionary<string, string> carKeys = new Dictionary<string, string>();
    class NetBot { public Dress dress; public string name = ""; public CarObjectInteraction real; public FarCar far = new FarCar { behind = 0.1f }; public NetCar body; public Trace now; public float progress, steer, strafe, hull = 1, finish = -1, heard, saidAt = -99; public bool moving, building; public float Ahead { get { var m = RaceManager.CurrentRaceManager; if (real != null || finish > 0 || m == null || m.CenterSpline == null || raceGo <= 0 || far.LastTime <= 0) return progress; return progress + Mathf.Clamp((float)(NetNow - raceGo) - far.LastTime, 0f, 3f) * far.LastSpeed / Mathf.Max(1f, m.CenterSpline.Length); } } }
    static int DriversHere { get { return roamOn ? 0 : netRace ? NetHost ? netBots : 0 : PracticeRacers.Value; } }   // how many the game itself has to put on the track of this PC
    // Where the host has not picked anybody, the game would send the same car again and again. So the makes are mixed, only from those that everybody in the room has met already.
    static readonly List<int[]> botCars = new List<int[]>(); static ulong MyMakes { get { ulong m = 0; foreach (int x in OpenCars) if (x < 64) m |= 1UL << x; return m; } }
    static void MixBots() { botCars.Clear(); if (!NetHost || netBots == 0) return; ulong all = MyMakes; foreach (var p in netPlayers) if (!p.sitting) all &= p.makes; var l = new List<int[]>(); for (int x = 0; x < carNames.Length; x++) if ((all >> x & 1) != 0) for (int y = 0; y < carNames[x].Length; y++) if (!(x == 0 && y == 5)) l.Add(new[] { x, y }); if (l.Count == 0) return; while (botCars.Count < netBots) botCars.AddRange(l.OrderBy(q => dice.Next())); }
    static string BotCar(int i) { var s = slots[i]; return s.x >= 0 ? CarOpen(s.x) ? s.x + "," + s.y : null : netRace && i < botCars.Count ? botCars[i][0] + "," + botCars[i][1] : null; }
    static void ForgetBots() { foreach (var b in bots) if (b.body != null) b.body.Free(); bots.Clear(); nextBots = nextBotList = 0; }

    // Host: which cars the game has put there. What the others need to build the same ones: make, paint and parts.
    IEnumerator CollectBots(RaceManager m, int no)
    {
        ForgetBots(); if (!NetHost || netBots == 0) yield break; for (float w = Time.unscaledTime; Time.unscaledTime - w < 12f && m != null && (m.CurrentCars == null || m.CurrentCars.Count(q => q.CarInteraction != null) <= netBots);) yield return null; if (m == null || raceNo != no || m.CurrentCars == null) yield break;
        if (carKeys.Count == 0) yield return FetchPrefabs(new List<string> { "0,0" }); foreach (var c in m.CurrentCars) { var o = c.CarInteraction; if (o == null || o == m.PlayerCar1 || o.Car == null || o.Inp == null || !o.Inp.IsAi) continue; o.MaxLaps = raceLaps; string key, plain = o.name.Replace("(Clone)", "").Trim(); if (!carKeys.TryGetValue(plain, out key)) key = KeyByName(c.CarName, c.PilotName); var d = MyDress(o); d.key = key; bots.Add(new NetBot { real = o, dress = d, name = c.CarName, now = Trace.Of(o.Car, 0) }); if (bots.Count == MostBots) break; }
        W("online: computer drivers " + bots.Count + " of " + netBots + ": " + string.Join(", ", bots.Select(b => b.dress.key + " " + b.name).ToArray()));
    }
    static string KeyByName(string car, string pilot) { string best = "1,0"; for (int x = 0; x < carNames.Length; x++) for (int y = 0; y < carNames[x].Length; y++) { if (x == 0 && y == 5) continue; bool a = string.Equals(CarPart(x, y, 0).Trim(), (car ?? "").Trim(), StringComparison.OrdinalIgnoreCase), b = string.Equals(CarPart(x, y, 1).Trim(), (pilot ?? "").Trim(), StringComparison.OrdinalIgnoreCase); if (a && b) return x + "," + y; if (a) best = x + "," + y; } return best; }

    static void RunBots(float t, RaceManager m, CarObjectInteraction me, Vector3 eye)
    {
        if (netBots == 0) return; if (NetHost && bots.Count > 0 && bots[0].real != null)
        {
            if (netState >= NetState.Ready && t >= nextBotList) { nextBotList = t + (netState == NetState.Ready ? 1f : 4f); ToAll(Note(Msg.Bots, w => { w.Write(raceNo); w.Write((byte)bots.Count); foreach (var b in bots) { var p = b.real.Car.transform; w.Write(b.dress.key); w.Write(b.dress.parts); w.Write((sbyte)Mathf.Clamp(b.dress.paint, -1, 100)); w.Write(p.position.x); w.Write(p.position.y); w.Write(p.position.z); Turn(w, p.rotation); } }), true); }
            if (t < nextBots || raceGo <= 0 || netState < NetState.Ready) return; nextBots = t + TraceEvery; float clock = (float)(NetNow - raceGo), step = Mathf.Max(0.001f, Time.fixedDeltaTime);
            foreach (var b in bots) { if (b.real == null || b.real.Car == null) continue; if (m.CenterSpline != null) { float tf = m.CenterSpline.TFToDistance(m.CenterSpline.GetNearestPointTF(b.real.Car.transform.position)) / Mathf.Max(1f, m.CenterSpline.Length); b.progress = b.real.Race_Lap + (tf > 0.9f && b.real.Race_CurrentCheckpoint <= 1 && b.real.Race_Lap == 0 ? tf - 1f : tf); } BotDone(b); }
            ToAll(Note(Msg.BotPlace, w => { w.Write(raceNo); w.Write(clock); w.Write((byte)bots.Count); foreach (var b in bots) { if (b.real == null || b.real.Car == null) { w.Write((byte)0); continue; } var c = b.real.Car; w.Write((byte)1); var p = c.transform.position; var v = Time.timeScale > 0 ? c.rigid.linearVelocity : Vector3.zero; w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(Mathf.FloatToHalf(v.x)); w.Write(Mathf.FloatToHalf(v.y)); w.Write(Mathf.FloatToHalf(v.z)); Turn(w, c.transform.rotation); w.Write((byte)DriveFlags(b.real)); w.Write(netTrain ? Mathf.Repeat(b.progress, 1f) : b.progress); w.Write(Mathf.FloatToHalf(c.CurrentTurning / step)); w.Write((byte)(Mathf.Clamp01(c.Hull) * 255)); w.Write(b.finish); } }), false); return;
        }
        if (NetHost) return; foreach (var b in bots)
        {
            if (b.real != null) continue;   // my own drivers from before the room was handed over
            if (b.body == null) { if (!b.building) I.StartCoroutine(I.BuildBot(b, raceNo)); continue; } Trace s; float clock = (float)(NetNow - raceGo); if (raceGo > 0 && (netContact && !watching ? b.far.Ahead(clock, me.Car.CollisionLayer, out s) : b.far.Now(clock, out s))) { b.now = s; b.moving = true; } b.body.Place(b.now, eye, b.steer, b.strafe, b.hull, b.moving);
            if (!b.moving) b.body.safe = true; if (b.moving || raceGo > 0 && clock > 8f) { float quiet = t - b.heard; if (quiet > 0.8f) b.body.safe = true; b.body.Silent(quiet > 4f); }   // no word from the host: gone until there is one again, but not for good. A silence of four seconds had taken them all away for the rest of the race
        }
    }
    static void BotDone(NetBot b) { if (!netTrain && b.finish < 0 && b.progress >= raceLaps && raceGo > 0) b.finish = (float)(myStart > 0 ? NetNow - myStart : NetNow - raceGo - 3.4); }   // from the same moment as the time of the host
    static void Turn(BinaryWriter w, Quaternion q) { w.Write((short)(q.x * 32767)); w.Write((short)(q.y * 32767)); w.Write((short)(q.z * 32767)); w.Write((short)(q.w * 32767)); }
    static Quaternion Turn(BinaryReader r) { var q = new Quaternion(r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f); return q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0 ? Quaternion.identity : Quaternion.Normalize(q); }
    static bool Sane(Vector3 v, float most) { return v.sqrMagnitude < most * most; }   // false for anything that is not a number, too

    static float botsHeard; static void HeardBots(BinaryReader r)
    {
        if (!netRace || r.ReadInt32() != raceNo || netState == NetState.Loading) return; int n = r.ReadByte(); if (n > MostBots || bots.Count == n || Time.unscaledTime < botsHeard) return; botsHeard = Time.unscaledTime + 2f; var l = new List<NetBot>(); for (int i = 0; i < n; i++) { var b = new NetBot { dress = new Dress { key = RealCar(Str(r)), parts = r.ReadUInt64(), paint = r.ReadSByte() } }; b.now.pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); b.now.rot = Turn(r); if (!Sane(b.now.pos, 1e6f)) return; b.heard = Time.unscaledTime; l.Add(b); } ForgetBots(); bots.AddRange(l); netBots = n; I.W("online: computer drivers of the host: " + string.Join(", ", bots.Select(b => b.dress.key).ToArray()));
    }
    static void HeardBotPlace(BinaryReader r)
    {
        if (!netRace || r.ReadInt32() != raceNo || raceGo <= 0) return; float at = r.ReadSingle(), clock = (float)(NetNow - raceGo); int n = r.ReadByte(); if (n != bots.Count || !(Mathf.Abs(at) < 1e5f)) return;
        foreach (var b in bots) { if (r.ReadByte() == 0) continue; var s = new Trace { t = at, pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), speed = new Vector3(Mathf.HalfToFloat(r.ReadUInt16()), Mathf.HalfToFloat(r.ReadUInt16()), Mathf.HalfToFloat(r.ReadUInt16())), rot = Turn(r), flags = r.ReadByte() }; float pr = r.ReadSingle(), st = Mathf.HalfToFloat(r.ReadUInt16()); byte hu = r.ReadByte(); float fin = r.ReadSingle(); if (!Sane(s.pos, 1e6f) || !Sane(s.speed, 2000f) || !(Mathf.Abs(pr) < 60f) || !(Mathf.Abs(st) < 1e4f)) continue; if (at >= b.saidAt) { b.saidAt = at; b.progress = pr; b.steer = st; b.hull = hu / 255f; }   /* an older word may arrive after a newer one */ b.heard = Time.unscaledTime; b.far.Got(s, clock); if (b.finish < 0 && fin > 1 && fin < 36000) b.finish = fin; }
    }
    IEnumerator BuildBot(NetBot b, int no)
    {
        b.building = true; yield return FetchPrefabs(bots.Select(q => q.dress.key).Distinct().ToList()); GameObject pre; if (no != raceNo || !netRace || b.body != null || !bots.Contains(b)) { b.building = false; yield break; } if (!netPrefabs.TryGetValue(b.dress.key, out pre) || pre == null) { yield return new WaitForSecondsRealtime(1f); b.building = false; yield break; } b.body = NetCar.Of(pre, b.now, b.dress); b.building = false; if (b.body == null) { W("online: a computer driver's car could not be built"); b.building = true; }
    }
    // The place among everybody, computer drivers included, at the moment somebody came in.
    static int Overall(float finish) { return 1 + netPlayers.Count(q => q.Racing && q.finish > 0 && q.finish < finish) + goneTimes.Count(q => q < finish) + (myFinish > 0 && myFinish < finish ? 1 : 0) + bots.Count(q => q.finish > 0 && q.finish < finish); }
    static string PlaceWord(int n) { return n + (n % 100 >= 11 && n % 100 <= 13 ? "TH" : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH"); }

    // ------------------------------------------------------------ handing over the room
    static int giveAt; static ulong lastHost;
    // The new host goes on with what the old one had chosen.
    static Action mineBack; static void MineBack() { if (whoMine >= 0) { NetWho.Value = whoMine; whoMine = -1; } var b = mineBack; mineBack = null; if (b != null) b(); }   // my own choices for my own rooms, once the room of the other one is left
    static void TakeOver()
    {
        if (hostTrack == null) return; if (mineBack == null) { string tr = NetTrack.Value; int la = NetLaps.Value, li = NetLimit.Value, bo = NetBots.Value; bool co = NetContact.Value, fi = NetIntro.Value, wr = NetWreck.Value; mineBack = () => { NetTrack.Value = tr; NetLaps.Value = la; NetLimit.Value = li; NetBots.Value = bo; NetContact.Value = co; NetIntro.Value = fi; NetWreck.Value = wr; }; } if (IsPlace(hostTrack)) NetTrack.Value = hostTrack; if (hostLaps >= 1) NetLaps.Value = Mathf.Clamp(hostLaps, 1, 20); NetContact.Value = hostContact; NetIntro.Value = hostIntro; NetWreck.Value = hostWreck; NetLimit.Value = Mathf.Clamp(hostLimit, 0, 120); if (whoMine < 0) whoMine = NetWho.Value; NetWho.Value = Mathf.Clamp(hostWho, 0, 2); trainPick = hostTrain; NetBots.Value = Mathf.Clamp(hostBots, 0, MostBots);
        nmSource = ""; if (hostMusic == "ALL GAME SONGS") nmSource = "*"; else if (hostMusic.StartsWith("MINE: ")) { var o = Offers.FirstOrDefault(q => q.id == lastHost && q.source.ToUpperInvariant() == hostMusic.Substring(6)); if (o != null) { nmSource = o.source; nmSourceId = o.id; } } hostSong = nmWanted; nmStartHost = nmWantedStart; nmEnd = NetNow + 5; net.Who(NetWho.Value); nextHello = 0; Toast("ONLINE", "You are the host now."); I.W("online: I am the host now");
    }
}
