using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// A room can be joined with a short code: Steam's own number of the room, of which only the last half ever changes, written in eight letters. No digits: the letters on the screen for the controller have none.
// It works although the game is private in Steam. Knowing it is never enough: whoever is no Steam friend of the host has to be let in by them.
public partial class XFPerfFix
{
    const string CodeSigns = "ABCDEFGHJKLMNPQRSTUVWXYZ"; const ulong RoomHead = 0x01860000, CodeCheck = 23; const int CodeLong = 8;   // no I and O: too easily taken for L and Q
    static bool nameCode, byCode, waitLet;
    static string CodeOf(ulong room) { if (room >> 32 != RoomHead) return null; ulong n = room & 0xFFFFFFFF, v = n * CodeCheck + n % CodeCheck, of = (ulong)CodeSigns.Length; var c = new char[CodeLong]; for (int i = CodeLong - 1; i >= 0; i--) { c[i] = CodeSigns[(int)(v % of)]; v /= of; } return new string(c); }
    static char CodeSign(char c) { c = char.ToUpperInvariant(c); if (c == 'O') c = 'Q'; else if (c == 'I') c = 'L'; return CodeSigns.IndexOf(c) >= 0 ? c : '\0'; }
    // The room a code stands for, or 0 if it is not complete or has a slip in it: a part of the number only checks the rest.
    static ulong RoomOf(string code) { var s = (code ?? "").Select(CodeSign).Where(q => q != '\0').ToArray(); if (s.Length != CodeLong) return 0; ulong v = 0; foreach (var c in s) v = v * (ulong)CodeSigns.Length + (ulong)CodeSigns.IndexOf(c); ulong n = v / CodeCheck; return n != 0 && n <= 0xFFFFFFFF && n % CodeCheck == v % CodeCheck ? RoomHead << 32 | n : 0; }
    static string CodeText(string c) { return c == null ? "" : c.Length > 4 ? c.Substring(0, 4) + " " + c.Substring(4) : c; }
    static string testCode; static string MyCode { get { var s = net as SteamNet; return s != null ? CodeOf(s.room.m_SteamID) : testCode; } }
    static void CopyCode() { var c = MyCode; if (c == null) return; GUIUtility.systemCopyBuffer = CodeText(c); if (netGrid) Bubble(Tell.Done, "COPIED", "Send " + CodeText(c) + " to your friend.", 4f); else Toast("ONLINE", "Copied. Send " + CodeText(c) + " to your friend."); }
    static void AskCode() { StartName("", JoinCode, CodeLong, "ROOM CODE"); nameCode = true; }
    static void JoinCode(string s) { ulong id = RoomOf(s); if (id == 0) { AskCode(); codeWrong = Time.unscaledTime; return; }   // behind the stars nobody can find a slip, so from the start
        byCode = true; SteamJoin(id); }
    static float codeWrong = -99;
    static void PasteCode(string s) { s = s ?? ""; if (s.Length > 40) s = s.Substring(0, 40); nameText = ""; foreach (char c in s) NameType(c); }

    // ------------------------------------------------------------ letting somebody in
    const float KnockFor = 120f; static readonly Dictionary<ulong, float> knocks = new Dictionary<ulong, float>(), stays = new Dictionary<ulong, float>();
    // netOut also says why: 3 waits for the host's answer, 4 got none, 5 was turned down.
    static void WatchDoor(float t)
    {
        var there = net.Others; foreach (var id in netOut.Where(q => (q.Value == 3 || q.Value == 4) && !there.Contains(q.Key)).Select(q => q.Key).ToList()) { netOut.Remove(id); knocks.Remove(id); }
        foreach (var id in there)
        {
            byte why; bool known = netOut.TryGetValue(id, out why); if (known && why != 3) { float since; if (!stays.TryGetValue(id, out since)) stays[id] = t; else if (since > 0 && t - since > 12f) { stays[id] = -1; Toast("ONLINE", Short(net.NameOf(id), 24) + " was sent out but does not leave. Nobody hears them, but they take up a place. A new room has a new code."); toastUntil = t + 9f; } } if (!known && (letIn.Contains(id) || net.Friend(id))) continue; if (known && why != 3) continue;
            if (NetWho.Value == 0) { if (why != 2) { netOut[id] = 2; nextOut = 0; } continue; }
            float at; if (!known || !knocks.TryGetValue(id, out at)) { netOut[id] = 3; knocks[id] = at = t; nextOut = 0; Toast("ONLINE", Short(net.NameOf(id), 24) + " would like to join, but is not your Steam friend. Answer " + (netGrid ? "in the list." : "on the room page.")); toastUntil = t + 8f; }
            if (netRace && netState != NetState.Done) knocks[id] = Mathf.Max(at, t - KnockFor + 30f);   // nobody can answer in the middle of a race
            else if (t - at > KnockFor) { netOut[id] = 4; nextOut = 0; }
        }
    }
    static List<ulong> AtTheDoor { get { return netOut.Where(q => q.Value == 3).Select(q => q.Key).ToList(); } }
    static void OpenDoor(ulong id)
    {
        if (net == null || !NetHost || !netOut.ContainsKey(id)) return; string n = Short(net.NameOf(id), 24); OpenLobbyList("LET " + n + " IN?", new[] { "NO, KEEP THEM OUT", "YES, LET THEM IN" }, -1, k => { byte why; if (net == null || !NetHost || !netOut.TryGetValue(id, out why) || why != 3) return; knocks.Remove(id); if (k == 1) { letIn.Add(id); netOut.Remove(id); nextHello = 0; } else { netOut[id] = 5; nextOut = 0; } });
        if (lobbyPop != null) lobbyPop.notes = new List<string> { "They leave and cannot come back into this room.", "Only say yes if you know who this is." };
    }
    static void DoorRows(List<LobbyRow> l)
    {
        if (NetHost) foreach (var id in AtTheDoor) { ulong who = id; l.Insert(0, new LobbyRow { label = "LET SOMEBODY IN?", value = Short(net.NameOf(id), 24).ToUpperInvariant(), note = "They know the room code or were invited, but are not your Steam friend. Nobody hears or sees them until you say yes.", press = () => OpenDoor(who) }); }
        else if (waitLet) l.Insert(0, new LobbyRow { label = "WAITING FOR THE HOST", value = "", note = "You are not a Steam friend of the host, so they are asked first.", press = () => { } });
    }
    static string OutWords(byte why) { return why == 2 ? "Only friends of the host can be in this room." : why == 4 ? "The host has not answered." : why == 5 ? "The host did not let you in." : "The host removed you from the room."; }
}
