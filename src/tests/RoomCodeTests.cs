using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Tests for RoomCode.cs. Not part of the download.
public partial class XFPerfFix
{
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
