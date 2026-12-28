using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Tests for LobbyCards.cs. Not part of the download.
public partial class XFPerfFix
{
    IEnumerator CardsTest()
    {
        NetBegin(1); yield return NetWait(8, () => netPlayers.Any(q => q.known)); OpenLobby(); yield return new WaitForSecondsRealtime(1.5f); int n = LobbyShown().Count; W("  CARDS start in the options=" + (boxAt == -1)); lobbyRow = 0; Action<float, float, bool, bool> key = (x, y, ok, back) => { HoldStep(navX, 0); HoldStep(navY, 0); UpdateLobby(x, y, ok, back); }; key(0, -1, false, false); W("  CARDS up from the first option leads to the boxes=" + (boxAt == 0)); key(1, 0, false, false); W("  CARDS right: the friend=" + (boxAt == 1 && lobbyCards.Count == 2 && lobbyCards[1] != null)); yield return StyleShot("cards_friend"); key(0, 0, true, false); W("  CARDS A opens a list=" + (lobbyPop != null) + ": " + (lobbyPop == null ? "" : string.Join(", ", lobbyPop.names.ToArray()))); yield return StyleShot("cards_list");
        lobbyPop.at = 1; UpdateLobbyList(0, true, false); W("  CARDS asks once more=" + (lobbyPop != null && lobbyPop.names[0].StartsWith("NO")) + ": " + (lobbyPop == null ? "" : lobbyPop.title)); yield return StyleShot("cards_sure"); UpdateLobbyList(0, true, false); W("  CARDS NO keeps them=" + (netOut.Count == 0 && lobbyPop == null)); key(1, 0, false, false); W("  CARDS an open place=" + (boxAt == 2) + ", hint " + CardHint); yield return StyleShot("cards_open"); key(0, 1, false, false); W("  CARDS down leads back=" + (boxAt == -1 && lobbyRow == 0)); key(0, -1, false, false); key(0, -1, false, false); W("  CARDS up twice: the last option=" + (boxAt == -1 && lobbyRow == n - 1));
        boxAt = 1; PressCard(); lobbyPop.at = 1; UpdateLobbyList(0, true, false); lobbyPop.at = 1; UpdateLobbyList(0, true, false); yield return NetWait(5, () => netPlayers.Count == 0 && friend == null); W("  CARDS removed: players left " + netPlayers.Count + ", they were told=" + (friend == null)); NetEnd(); yield return new WaitForSecondsRealtime(0.5f);
        NetBegin(1); yield return NetWait(8, () => netPlayers.Any(q => q.known)); OpenLobby(); yield return new WaitForSecondsRealtime(1f); boxAt = 1; PressCard(); lobbyPop.at = 0; UpdateLobbyList(0, true, false); lobbyPop.at = 1; UpdateLobbyList(0, true, false); yield return new WaitForSecondsRealtime(0.6f); W("  CARDS handed over: I am the host=" + NetHost + ", in the options again=" + (boxAt == -1)); boxAt = 1; PressCard(); W("  CARDS a guest gets no such list=" + (lobbyPop == null) + ": " + tellText); NetEnd(); OpenMenu(false);
    }
}
