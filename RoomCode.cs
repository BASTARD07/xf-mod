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

    // Codes there and back, slips when typing, and somebody the host does not know at the door.
    IEnumerator CodeTest()
    {
        var luck = new System.Random(5); int bad = 0, slips = 0, caught = 0, swaps = 0, swapCaught = 0; for (int i = 0; i < 3000; i++) { ulong id = RoomHead << 32 | (uint)(luck.NextDouble() * 4294967295.0); string c = CodeOf(id); if (c.Length != CodeLong || RoomOf(CodeText(c).ToLowerInvariant()) != id) bad++; var v = c.ToCharArray(); int at = luck.Next(CodeLong); char was = v[at]; v[at] = CodeSigns[luck.Next(CodeSigns.Length)]; if (v[at] != was) { slips++; if (RoomOf(new string(v)) != id && RoomOf(new string(v)) == 0) caught++; } v = c.ToCharArray(); at = luck.Next(CodeLong - 1); if (v[at] != v[at + 1]) { var z = v[at]; v[at] = v[at + 1]; v[at + 1] = z; swaps++; if (RoomOf(new string(v)) == 0) swapCaught++; } }
        W("  CODE 3000 there and back, wrong=" + bad + ", one wrong sign noticed " + 100 * caught / slips + "%, two swapped " + 100 * swapCaught / swaps + "%"); string real = CodeOf(109775241904810161UL); W("  CODE a real room=" + CodeText(real) + ", back=" + (RoomOf(real) == 109775241904810161UL) + ", other numbers have none=" + (CodeOf(76561197960265729UL) == null) + ", nonsense refused=" + (RoomOf("HELLO") == 0 && RoomOf("") == 0 && RoomOf(null) == 0 && RoomOf("AAAAAAAA") == 0 && RoomOf("ZZZZZZZZ") == 0));
        OpenMenu(true); page = OnlinePage; selected = rows.FindIndex(q => q.label == "Join with a code"); PageChanged(); ShowSelected(); yield return new WaitForSecondsRealtime(0.5f); yield return StyleShot("code_page"); rows[selected].press(); namePad = true; yield return null; foreach (char c in "o7i-u b") NameType(c); W("  CODE typed o7i-u b=" + nameText); yield return StyleShot("code_type"); NameOver(true); yield return null; W("  CODE a slip asks again, empty=" + (naming && nameCode && nameText == "")); yield return StyleShot("code_wrong"); PasteCode("  " + CodeText(real).ToLowerInvariant() + "\r\n"); W("  CODE pasted=" + (RoomOf(nameText) != 0)); NameOver(false); W("  CODE closed=" + !naming + ", every letter is on the screen=" + CodeSigns.All(q => padKeys.Any(z => z.c == q)));
        testCode = real; for (int round = 0; round < 4; round++)
        {
            NetBegin(1); NetWho.Value = round == 3 ? 0 : round == 2 ? 1 : 2; ((PretendNet)net).Strange(2); OpenLobby(); lobbyRow = 0; yield return NetWait(5, () => round == 3 ? friend == null : AtTheDoor.Count == 1); if (round == 3) { W("  CODE only friends of the host: sent away without asking=" + (friend == null)); NetEnd(); continue; }
            yield return new WaitForSecondsRealtime(1.5f); W("  CODE stranger, who may join " + NetWho.Value + ": waits=" + (AtTheDoor.Count == 1) + ", not in the room=" + (netPlayers.Count == 0) + ", they were told=" + friend.waits + ", first row " + LobbyRows()[0].label + ": " + LobbyRows()[0].value); if (round == 0) yield return StyleShot("code_door"); LobbyRows()[0].press(); if (round == 0) yield return StyleShot("code_ask"); bool no0 = lobbyPop.names[lobbyPop.at].StartsWith("NO"); lobbyPop.at = round == 1 ? 0 : 1; UpdateLobbyList(0, true, false); yield return NetWait(5, () => round == 1 ? friend == null : netPlayers.Any(q => q.known)); W("  CODE " + (round == 1 ? "no: gone=" + (friend == null) + ", nobody in=" + (netPlayers.Count == 0) : "yes: in the room=" + netPlayers.Any(q => q.known) + ", nobody waits=" + (AtTheDoor.Count == 0)) + ", NO is chosen at first=" + no0); if (round == 0) yield return StyleShot("code_room"); NetEnd(); yield return new WaitForSecondsRealtime(0.3f);
        }
        NetBegin(2); OpenLobby(); yield return NetWait(5, () => netPlayers.Any(q => q.known)); netPlayers[0].known = false; friend.TellOut(net.Me, 3); yield return new WaitForSecondsRealtime(0.25f); W("  CODE as the one who waits: told=" + (toast ?? tellText)); friend.TellOut(net.Me, 5); yield return NetWait(3, () => net == null); W("  CODE turned down: out=" + (net == null) + ": " + toast); testCode = null; NetEnd(); OpenMenu(false);
    }
}
