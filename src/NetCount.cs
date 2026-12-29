using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// Waiting in a room while doing something else: a small sign that says so, and five seconds of warning before a race that everybody can stop with two buttons. Nobody is ever taken out of the story, a cup or a race of the game, where something could be lost: those sit the race out.
public partial class XFPerfFix
{
    const float CountFor = 5f; static int cntState; static float cntLeft, cntHeard, cntFirst, cntSend; static double cntEnd; static ulong cntBy; static readonly HashSet<ulong> cntOut = new HashSet<ulong>(); static bool iHold, cntGo, cntAsk, testBusy, testStory; static float nudgeAt; static ConfigEntry<bool> RoomShow;   // cntState 0 none, 1 running, 2 stopped by somebody
    // Menus in which nothing is under way. Not the page between two races of a cup, not the results, not the story.
    static readonly HashSet<string> freeMenus = new HashSet<string> { "MENU - MAIN MENU", "MENU - CAR SELECT", "MENU - CUP SELECT", "MENU - SINGLE RACE", "MENU - GALLERY" };
    static byte MyPlace { get { return (byte)(LobbyPlace ? 0 : testStory ? 1 : StoryData.Instance != null && StoryData.Instance.StoryMode ? 1 : 2); } } static byte toldPlace;   // 0 free to come along, 1 in the story, 2 in a race or cup of the game
    static float CountLeft { get { return cntState == 1 ? Mathf.Max(0, (float)(cntEnd - Time.unscaledTimeAsDouble)) : cntLeft; } }
    static bool WouldCome(NetPlayer p) { return p.known && p.version == Version && !Undecided(p) && !Refuses(p) && !cntOut.Contains(p.id) && (p.ready || p.place == 0); }
    // What still stands in the way of the countdown. Unlike StartProblem it does not mind that somebody has not said READY: they are asked by the countdown itself.
    static string CountProblem { get { cntAsk = true; try { return StartProblem; } finally { cntAsk = false; } } }
    static string Names(IEnumerable<NetPlayer> l) { return string.Join(", ", l.Select(q => q.name).ToArray()); }
    static string NameOfPlayer(ulong id) { if (net != null && id == net.Me) return "YOU"; var p = netPlayers.FirstOrDefault(q => q.id == id); return p == null ? "Somebody" : p.name; }
    static readonly List<ulong> holders = new List<ulong>();   // everybody who asked for a moment: it goes on when the last one is ready
    static void ClearCount() { holders.Clear(); cntState = 0; cntLeft = cntFirst = 0; cntBy = 0; iHold = false; cntOut.Clear(); }

    // The host's button on the room page.
    static void PressStart()
    {
        if (net == null || !NetHost) return; if (cntState == 1) { StopCount("The countdown was stopped."); return; }
        if (cntState == 2) { if (cntBy == net.Me) { iHold = false; LetGo(net.Me); return; } if (!ShelfAsked("netgo")) { shelfAsk = "netgo"; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, "START WITHOUT THEM?", NameOfPlayer(cntBy) + " needs a moment and would miss this race. Press again to start.", 5f); return; } shelfAsk = null; foreach (var h in holders) if (h != net.Me) cntOut.Add(h); cntOut.Add(cntBy); if (netPlayers.Any(WouldCome)) StartCount(); else { StopCount(null); startAlone = true; try { HostRace(); } finally { startAlone = false; } } return; }
        string no = CountProblem; if (no != null) { var busy = netPlayers.Where(q => q.known && q.version == Version && q.place > 0).ToList(); if (busy.Count > 0 && LobbyPlace && (!netRace || netState == NetState.Done) && !netPlayers.Any(WouldCome)) { if (Time.unscaledTime > nudgeAt) { nudgeAt = Time.unscaledTime + 5f; foreach (var q in busy) net.Send(q.id, Note(Msg.Count, w => { w.Write((byte)3); w.Write(0f); w.Write(0UL); w.Write((byte)0); }), true); } Bubble(Tell.No, "NOBODY CAN JOIN YET", Names(busy) + (busy.Count == 1 ? " is" : " are") + " busy in the story or in another race and has been told that you'd like to start.".Replace("has been", busy.Count == 1 ? "has been" : "have been"), 6f); return; } Bubble(Tell.No, "NOT YET", no, 3f); return; } if (netPlayers.Count == 0) { HostRace(); return; }
        var slow = netPlayers.Where(q => WouldCome(q) && !q.ready).ToList(); var not = netPlayers.Where(q => !WouldCome(q)).ToList();
        if ((slow.Count > 0 || not.Count > 0) && !ShelfAsked("netstart")) { shelfAsk = "netstart"; shelfAskAt = Time.unscaledTime; Bubble(Tell.Ask, "NOT EVERYONE IS READY", (slow.Count > 0 ? Names(slow) + (slow.Count == 1 ? " has" : " have") + " " + CountFor + " seconds to pause it, or joins automatically. " : "") + (not.Count > 0 ? Names(not) + " will miss this race. " : "") + "Press again to start.", 6f); return; }
        shelfAsk = null; cntOut.Clear(); StartCount();
    }
    static void LetGo(ulong who) { holders.Remove(who); if (cntState != 2 || cntBy != who) return; if (holders.Count == 0) StartCount(); else { cntBy = holders[0]; cntSend = 0; Toast("ONLINE", NameOfPlayer(cntBy) + " needs a moment too."); } }
    static void StartCount() { holders.Clear(); tellText = null; cntState = 1; cntEnd = Time.unscaledTimeAsDouble + CountFor; cntBy = 0; cntSend = 0; I.W("online: countdown, left out " + cntOut.Count); }
    static void StopCount(string why) { ClearCount(); cntSend = 0; TellCount(); if (why != null) Toast("ONLINE", why); I.W("online: countdown over: " + why); }
    static void TellCount() { int st = cntState; float left = CountLeft; ulong by = cntBy; var no = cntOut.ToList(); ToAll(Note(Msg.Count, w => { w.Write((byte)st); w.Write(left); w.Write(by); w.Write((byte)no.Count); foreach (var q in no) w.Write(q); }), true); }
    static void HoldCount(ulong who) { if (cntState == 0 || cntOut.Contains(who)) return; if (!holders.Contains(who) && holders.Count < 8) holders.Add(who); if (cntState != 1) return; cntLeft = CountLeft; cntState = 2; cntBy = who; cntSend = 0; var p = netPlayers.FirstOrDefault(q => q.id == who); Toast("ONLINE", who == net.Me ? "Paused. Press the same buttons when you are ready." : NameOfPlayer(who) + (p != null && p.place == 1 ? " is in the story and needs a moment." : p != null && p.place == 2 ? " is in another race and needs a moment." : " needs a moment.")); }
    // The game's own list of results opens at the finish. It stays empty online, so only its gray background was left on the screen.
    static void HideFinish() { if (!netRace || myFinish <= 0) return; var cam = CarCamera.MainCamera; if (cam != null && cam.Finish != null && cam.Finish.gameObject.activeSelf) cam.Finish.gameObject.SetActive(false); }
    static void RunCount(float t)
    {
        HideFinish(); if (net == null) return; if (MyPlace != toldPlace) { toldPlace = MyPlace; nextHello = 0; } if (cntState == 0) return;
        if (!NetHost) { if (t - cntHeard > 3f) ClearCount(); else if (cntState == 1 && !iHold && (naming || typing != null) && !cntOut.Contains(net.Me) && CountLeft > 0.5f) PressReady(); return; }   // whoever is typing something is not taken away in the middle of it
        for (int h = holders.Count - 1; h >= 0; h--) if (holders[h] != net.Me && !netPlayers.Any(q => q.id == holders[h])) LetGo(holders[h]); if (cntState == 2 && cntBy != net.Me && !netPlayers.Any(q => q.id == cntBy)) StartCount();   // whoever it was has left
        string no = CountProblem; if (no != null && cntState > 0) { StopCount("The start was canceled. " + no); return; }
        if (cntState == 1 && CountLeft <= 0) { cntGo = true; try { HostRace(); } finally { cntGo = false; } if (!netRace) StopCount(null); return; }
        if (t >= cntSend) { cntSend = t + 0.5f; TellCount(); }
    }
    static void HeardCount(BinaryReader r)
    {
        int st = r.ReadByte(); float left = r.ReadSingle(); ulong by = r.ReadUInt64(); int n = r.ReadByte(); var no = new List<ulong>(); for (int i = 0; i < n && i < 8; i++) no.Add(r.ReadUInt64()); if (st == 3) { if (!LobbyPlace) { Toast("ONLINE", "The host wants to start. " + BusyWords); toastUntil = Time.unscaledTime + 8f; } return; } if (st > 2 || float.IsNaN(left) || left < 0 || left > 30) return; if (st == 0) { if (cntState != 0) { bool mine = iHold; ClearCount(); if (!mine) Toast("ONLINE", "The host stopped the countdown."); } return; }
        float t = Time.unscaledTime; cntHeard = t; if (st == 1 && iHold && !no.Contains(net.Me)) { if (cntState == 2 && t < holdUntil) return; /* my own word is still on its way */ iHold = false; } if (st == 1 && cntState != 1) cntFirst = t; cntOut.Clear(); foreach (var q in no) cntOut.Add(q); if (st == 2 && cntState != 2 && by != net.Me) Toast("ONLINE", NameOfPlayer(by) + " needs a moment."); cntState = st; cntBy = by; cntLeft = left; cntEnd = Time.unscaledTimeAsDouble + left;
    }
    static string BusyWords { get { return MyPlace == 1 ? "Leave the story to join them." : "Finish or leave this race to join them."; } }
    static float holdUntil;
    // May the host take me along although I have not pressed READY? Only after I could see the countdown for a while and let it run.
    static bool Counted { get { return cntFirst > 0 && Time.unscaledTime - cntFirst >= 3f && Time.unscaledTime - cntHeard < 3f && !iHold && !cntOut.Contains(net.Me); } }

    // One pair of buttons for everything: stop the countdown, go on, or without one simply say READY.
    static void PressReady()
    {
        if (net == null) { Toast("NOT POSSIBLE", "Open or join a room first."); return; } if (RealRace && netState != NetState.Done) return;
        if (cntState == 1) { if (cntOut.Contains(net.Me)) { Toast("ONLINE", "The host is starting without you this time. Nothing here is interrupted."); return; } if (CountLeft < 0.3f) return; iHold = true; if (NetHost) { HoldCount(net.Me); return; } netReady = false; holdUntil = Time.unscaledTime + 1.5f; cntLeft = CountLeft; cntState = 2; cntBy = net.Me; nextHello = 0; net.Send(net.Host, Note(Msg.Hold, w => w.Write(true)), true); Toast("ONLINE", LobbyPlace ? "Paused. Press the same buttons when you are ready." : (MyPlace == 1 ? "Paused. Leave the story first, then press the same buttons." : "Paused. Finish or leave this race first, then press the same buttons.")); toastUntil = Time.unscaledTime + 7f; return; }
        if (cntState == 2) { if (cntBy != net.Me) { Toast("ONLINE", NameOfPlayer(cntBy) + " has paused it already."); return; } iHold = false; if (NetHost) { LetGo(net.Me); return; } netReady = LobbyPlace && Unknown.Count == 0; nextHello = 0; net.Send(net.Host, Note(Msg.Hold, w => w.Write(false)), true); return; }
        if (NetHost) { OpenLobby(); openedByKey = true; return; } if (!LobbyPlace) { Toast("NOT POSSIBLE", BusyWords + " You stay in the room."); return; } if (Unknown.Count > 0) { OpenLobby(); openedByKey = true; return; }
        netReady = !netReady; nextHello = 0; if (!menuOpen) Toast("ONLINE", netReady ? "You are ready for the next race." : "You are not ready.");
    }
    static Quick ReadyQuick { get { return quicks.FirstOrDefault(q => q.id == "ready"); } }
    static void SetupCount(ConfigFile cfg)
    {
        RoomShow = cfg.Bind("Online", "RoomSign", true, "A small reminder that you're in a room while you do something else."); int at = rows.FindIndex(q => q.label == "Connection display"); rows.Insert(at < 0 ? rows.Count : at, new Row { page = OnlinePage, section = "ON THE TRACK", label = "Room sign", help = "Shows a small reminder that you're in a room while you do something else.", value = () => RoomShow.Value ? "ON" : "OFF", change = d => RoomShow.Value = d > 0, press = () => RoomShow.Value = !RoomShow.Value, reset = () => RoomShow.Value = true });
    }
    // Given once, on buttons that are still free. Whoever takes them away keeps it that way.
    static void GiveReadyKey(ConfigFile cfg) { var given = cfg.Bind("Mod menu", "ReadyButtonGiven", false, "Written by the mod."); if (given.Value) return; given.Value = true; var q = ReadyQuick; if (q == null) return; foreach (var pad in new[] { "Select+D_Down", "Select+D_Up", "Select+D_Left", "Select+D_Right" }) if (q.pad == "" && !quicks.Any(z => z.pad == pad)) q.pad = pad; foreach (var k in new[] { KeyCode.N, KeyCode.J, KeyCode.K, KeyCode.F9 }) if (q.key == KeyCode.None && !Reserved(k) && !quicks.Any(z => z.key == k) && !GameUses(k)) q.key = k; SaveShortcuts(); }

    static bool RoomSign { get { return net != null && !netRace && !menuOpen && RoomShow != null && RoomShow.Value && !travelling; } }
    // In the place where the list of players stands during a race.
    void DrawRoomSign()
    {
        float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), w = 300 * u, line = 30 * u, x = 24 * u, y = Mathf.Max(Screen.height * 0.42f, boardEnd + 6 * u); bool free = LobbyPlace, spoil = !NetHost && Unknown.Count > 0, keys = free && !NetHost && !spoil && ReadyQuick != null && (ReadyQuick.pad != "" || ReadyQuick.key != KeyCode.None); float h = line * (keys || !free ? 3 : 2) + 16 * u; netEnd = y + h; var font = rowStyle.font; bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false;
        Fill(new Rect(x, y, w, h), new Color(0.05f, 0.06f, 0.08f, 0.78f)); Flat(new Rect(x, y, 3 * u, h), Accent); var r = new Rect(x + 14 * u, y + 6 * u, w - 28 * u, line); Draw(r, "ONLINE ROOM", Accent, TextAnchor.MiddleLeft, 17 * u, true); int n = netPlayers.Count + 1; Draw(r, n + (n == 1 ? " PLAYER" : " PLAYERS"), Color.white, TextAnchor.MiddleRight, 16 * u); r.y += line; Color yes = new Color(0.45f, 0.9f, 0.55f), no = new Color(1f, 0.8f, 0.35f);
        int ready = netPlayers.Count(q => q.ready); string says = !free ? "NOT READY" : NetHost ? netPlayers.Count == 0 ? "WAITING FOR PLAYERS" : ready + " OF " + netPlayers.Count + " READY" : spoil ? "ANSWER ON THE ROOM PAGE" : netReady ? "READY" : "NOT READY"; Draw(r, says, free && (NetHost ? netPlayers.Count > 0 && ready == netPlayers.Count : netReady) ? yes : no, TextAnchor.MiddleLeft, 17 * u, true);
        if (!free) { r.y += line; Draw(r, MyPlace == 1 ? "leave the story to join races" : "finish or leave here to join", Color.white, TextAnchor.MiddleLeft, 18 * u); }
        if (keys) { r.y += line; LookAtPad(); float iw = KeyIcons(ReadyQuick, r.x, r.center.y, 24 * u, true, false); Draw(new Rect(r.x + iw + 9 * u, r.y, w, line), netReady ? "not ready" : "ready", new Color(0.86f, 0.88f, 0.92f), TextAnchor.MiddleLeft, 18 * u); } rowStyle.font = font; rowStyle.wordWrap = wrap;
    }
    // Over everything, also over the menu.
    void DrawCount()
    {
        if (cntState == 0 || net == null || RealRace && netState != NetState.Done || Event.current.type != EventType.Repaint) return; if (rowStyle == null) return; UseFont(); StyleOn(true); if (slantL == null) { slantL = Slant(false); slantR = Slant(true); } float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), h = 74 * u, w = 380 * u, x = (Screen.width - w) / 2f, y = (menuOpen ? 6 : 164) * u; bool left_ = cntOut.Contains(net.Me), busy = !LobbyPlace, out_ = left_ || busy, held = cntState == 2; Color back = new Color(0.05f, 0.06f, 0.08f, 0.92f), tone = held ? new Color(1f, 0.8f, 0.35f) : Accent; bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; LookAtPad();
        if (styling) Panel(x - h * 0.5f, y, w + h, h, back, true); else Fill(new Rect(x, y, w, h), back); Flat(new Rect(styling ? x - h * 0.5f : x, y, styling ? w + h : w, 3 * u), tone); string head = held ? cntBy == net.Me ? "PAUSED BY YOU" : NameOfPlayer(cntBy).ToUpperInvariant() + " NEEDS A MOMENT" : out_ ? "THE OTHERS START IN" : trainPick && NetHost || hostTrain && !NetHost ? "PRACTICE STARTS IN" : "THE RACE STARTS IN"; Draw(new Rect(x, y + 7 * u, w, 22 * u), head, tone, TextAnchor.MiddleCenter, 15 * u, true); Draw(new Rect(x, y + 27 * u, w, 42 * u), held ? "PAUSED" : Mathf.Max(1, Mathf.CeilToInt(CountLeft)).ToString(), Color.white, TextAnchor.MiddleCenter, (held ? 24 : 32) * u, true);
        // what can be pressed, and for whoever is busy a line that says how to be part of it
        string says = left_ ? "The host is starting without you this time." : held && cntBy != net.Me ? null : held ? busy ? "Go on without me" : "I am ready" : busy ? "Wait for me" : "I need a moment"; float by = y + h + 5 * u;
        if (says != null) { var q = ReadyQuick; bool icons = !left_ && q != null && (q.key != KeyCode.None || q.pad != ""); if (!left_ && !icons) says = "Room page: " + says; float s = 27 * u, iw = icons ? KeyIcons(q, 0, 0, s, false, false) + 9 * u : 0, tw = TextWidth(says, 20 * u, false), bw = iw + tw + 32 * u, bx = (Screen.width - bw) / 2f; Flat(new Rect(bx, by, bw, 40 * u), back); if (icons) KeyIcons(q, bx + 16 * u, by + 20 * u, s, true, false); Draw(new Rect(bx + 16 * u + iw, by, tw + 20 * u, 40 * u), says, Color.white, TextAnchor.MiddleLeft, 20 * u); by += 45 * u; }
        if (busy && !left_) { string how = BusyWords; Face(false); float tw = TextWidth(how, 17 * u, false); Face(true); float bw = tw + 32 * u, bx = (Screen.width - bw) / 2f; Flat(new Rect(bx, by, bw, 36 * u), back); Draw(new Rect(bx + 16 * u, by, tw + 20 * u, 36 * u), how, Color.white, TextAnchor.MiddleLeft, 17 * u); }
        rowStyle.wordWrap = wrap; StyleOn(false);
    }
}
