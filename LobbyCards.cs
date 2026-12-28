using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The boxes of the players at the top of the room page can be chosen like everything else: an open one invites a friend, a player can be made host or sent out, and the own one changes the car.
public partial class XFPerfFix
{
    static int boxAt = -1; static List<NetPlayer> lobbyCards = new List<NetPlayer>();   // -1: down in the options. In the list null is oneself; behind its end are the open places
    static string CardHint { get { return boxAt >= lobbyCards.Count ? "invite a friend" : lobbyCards[boxAt] == null ? "change car" : NetHost ? "make host or remove" : ""; } }
    static string CardNote { get { if (boxAt >= lobbyCards.Count) return "Opens your Steam friends list. Everyone needs the same mod version."; var p = lobbyCards[boxAt]; return p == null ? "This is you. Choose another car here." : NetHost ? "Make this player the host, or remove them from the room." : "Only the host can remove players or hand over the room."; } }
    static void UpdateCards(int sx, int sy, bool ok, int options) { if (sx != 0) { boxAt = (boxAt + sx + 4) % 4; shelfAsk = null; } if (sy != 0) { boxAt = -1; lobbyRow = sy > 0 ? 0 : options - 1; shelfAsk = null; return; } if (ok) PressCard(); }
    static void PressCard()
    {
        if (boxAt < 0) return; if (boxAt >= lobbyCards.Count) { SteamInvite(); return; } var p = lobbyCards[boxAt]; if (p == null) { OpenCarAlone(); return; } if (!NetHost) { Bubble(Tell.No, "NOT POSSIBLE", "Only the host can remove players or hand over the room.", 3f); return; }
        ulong id = p.id; string name = p.name.ToUpperInvariant(); OpenLobbyList(p.name, new[] { "MAKE HOST", "REMOVE FROM THE ROOM" }, -1, k => { if (k == 0) { if (!MayGive()) return; Sure2("MAKE " + name + " THE HOST?", "YES, HAND OVER", "They can then change everything here. The current settings stay.", () => GiveHost(id)); } else Sure2("REMOVE " + name + "?", "YES, REMOVE", "They cannot come back into this room.", () => KickPlayer(id)); }); if (lobbyPop != null) lobbyPop.notes = new List<string> { "They can then change everything here. The current settings stay.", "They cannot come back into this room." };
    }
    // A second list instead of a second press: the same button twice by mistake must not send anybody away.
    static void Sure2(string title, string yes, string note, Action go) { OpenLobbyList(title, new[] { "NO, GO BACK", yes }, -1, k => { if (k == 1) go(); }); if (lobbyPop != null) lobbyPop.notes = new List<string> { note, note }; }
    static bool MayGive() { if (netRace && (netState != NetState.Done || netPlayers.Any(q => q.Racing && q.finish < 0))) { Bubble(Tell.No, "NOT YET", "Wait until the race is over.", 3f); return false; } return true; }
    static void GiveHost(ulong id) { if (net == null || !NetHost || !netPlayers.Any(q => q.id == id) || !MayGive()) return; if (cntState > 0) StopCount(null); if (netRace) CountWin(); net.Give(id); lobbyRow = 0; boxAt = -1; }
    static void KickPlayer(ulong id) { if (net == null || !NetHost || !netPlayers.Any(q => q.id == id)) return; netOut[id] = 1; nextOut = 0; boxAt = -1; }

    IEnumerator CardsTest()
    {
        NetBegin(1); yield return NetWait(8, () => netPlayers.Any(q => q.known)); OpenLobby(); yield return new WaitForSecondsRealtime(1.5f); int n = LobbyShown().Count; W("  CARDS start in the options=" + (boxAt == -1)); lobbyRow = 0; Action<float, float, bool, bool> key = (x, y, ok, back) => { HoldStep(navX, 0); HoldStep(navY, 0); UpdateLobby(x, y, ok, back); }; key(0, -1, false, false); W("  CARDS up from the first option leads to the boxes=" + (boxAt == 0)); key(1, 0, false, false); W("  CARDS right: the friend=" + (boxAt == 1 && lobbyCards.Count == 2 && lobbyCards[1] != null)); yield return StyleShot("cards_friend"); key(0, 0, true, false); W("  CARDS A opens a list=" + (lobbyPop != null) + ": " + (lobbyPop == null ? "" : string.Join(", ", lobbyPop.names.ToArray()))); yield return StyleShot("cards_list");
        lobbyPop.at = 1; UpdateLobbyList(0, true, false); W("  CARDS asks once more=" + (lobbyPop != null && lobbyPop.names[0].StartsWith("NO")) + ": " + (lobbyPop == null ? "" : lobbyPop.title)); yield return StyleShot("cards_sure"); UpdateLobbyList(0, true, false); W("  CARDS NO keeps them=" + (netOut.Count == 0 && lobbyPop == null)); key(1, 0, false, false); W("  CARDS an open place=" + (boxAt == 2) + ", hint " + CardHint); yield return StyleShot("cards_open"); key(0, 1, false, false); W("  CARDS down leads back=" + (boxAt == -1 && lobbyRow == 0)); key(0, -1, false, false); key(0, -1, false, false); W("  CARDS up twice: the last option=" + (boxAt == -1 && lobbyRow == n - 1));
        boxAt = 1; PressCard(); lobbyPop.at = 1; UpdateLobbyList(0, true, false); lobbyPop.at = 1; UpdateLobbyList(0, true, false); yield return NetWait(5, () => netPlayers.Count == 0 && friend == null); W("  CARDS removed: players left " + netPlayers.Count + ", they were told=" + (friend == null)); NetEnd(); yield return new WaitForSecondsRealtime(0.5f);
        NetBegin(1); yield return NetWait(8, () => netPlayers.Any(q => q.known)); OpenLobby(); yield return new WaitForSecondsRealtime(1f); boxAt = 1; PressCard(); lobbyPop.at = 0; UpdateLobbyList(0, true, false); lobbyPop.at = 1; UpdateLobbyList(0, true, false); yield return new WaitForSecondsRealtime(0.6f); W("  CARDS handed over: I am the host=" + NetHost + ", in the options again=" + (boxAt == -1)); boxAt = 1; PressCard(); W("  CARDS a guest gets no such list=" + (lobbyPop == null) + ": " + tellText); NetEnd(); OpenMenu(false);
    }
}
