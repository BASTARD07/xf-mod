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
        ulong id = p.id; string name = p.name.ToUpperInvariant(); OpenLobbyList(p.name, new[] { "MAKE HOST", "REMOVE FROM THE ROOM" }, -1, k => { if (k == 0) { if (!MayGive()) return; Sure2("MAKE " + name + " THE HOST?", "YES, HAND OVER", "They can then change everything here. The current settings are kept.", () => GiveHost(id)); } else Sure2("REMOVE " + name + "?", "YES, REMOVE", "They can't come back to this room.", () => KickPlayer(id)); }); if (lobbyPop != null) lobbyPop.notes = new List<string> { "They can then change everything here. The current settings are kept.", "They can't come back to this room." };
    }
    // A second list instead of a second press: the same button twice by mistake must not send anybody away.
    static void Sure2(string title, string yes, string note, Action go) { OpenLobbyList(title, new[] { "NO, GO BACK", yes }, -1, k => { if (k == 1) go(); }); if (lobbyPop != null) lobbyPop.notes = new List<string> { note, note }; }
    static bool MayGive() { if (netRace && (netState != NetState.Done || netPlayers.Any(q => q.Racing && q.finish < 0))) { Bubble(Tell.No, "NOT YET", "Wait until the race is over.", 3f); return false; } return true; }
    static void GiveHost(ulong id) { if (net == null || !NetHost || !netPlayers.Any(q => q.id == id) || !MayGive()) return; if (cntState > 0) StopCount(null); if (netRace) CountWin(); net.Give(id); lobbyRow = 0; boxAt = -1; }
    static void KickPlayer(ulong id) { if (net == null || !NetHost || !netPlayers.Any(q => q.id == id)) return; netOut[id] = 1; nextOut = 0; boxAt = -1; }
}
