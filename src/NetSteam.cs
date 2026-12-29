using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;

// The road between two players: a Steam room for friends only, and Steam's own messages, which travel over Valve's servers so nobody sees the other's internet address.
public partial class XFPerfFix
{
    const string RoomKey = "xfmod", RoomValue = "1"; const int NetChannel = 71; static int steamTicket; static bool OldTicket(int my, bool failed, ulong id) { if (my == steamTicket) return false; if (!failed && id != 0) SteamMatchmaking.LeaveLobby(new CSteamID(id)); return true; }   // an answer that comes after another wish
    static float steamAsked; static void SteamWait() { if (steamBusy && Time.unscaledTime - steamAsked > 20f) steamBusy = false; }   // without a connection Steam never answers
    static bool steamReady, steamTried, steamBusy; static Callback<GameLobbyJoinRequested_t> onInvite; static Callback<GameRichPresenceJoinRequested_t> onJoinGame; static Callback<SteamNetworkingMessagesSessionRequest_t> onKnock; static CallResult<LobbyCreated_t> onMade; static CallResult<LobbyEnter_t> onEnter;
    static bool SteamOn()
    {
#if !RELEASE
        if (monkeyOn) return false;
#endif
        // random presses never reach real people
        if (steamReady) return true; if (steamTried) return false; steamTried = true;
        try
        {
            bool before = UnityEngine.Object.FindAnyObjectByType<SteamManager>() != null; steamReady = SteamManager.Initialized; I.W("steam ready=" + steamReady + " started by the game itself=" + before); if (!steamReady) return false; RelayOnly(); SteamNetworkingUtils.InitRelayNetworkAccess();
            onInvite = Callback<GameLobbyJoinRequested_t>.Create(q => SteamJoin(q.m_steamIDLobby.m_SteamID));
            onJoinGame = Callback<GameRichPresenceJoinRequested_t>.Create(q => SteamJoin(RoomIn(q.m_rgchConnect)));   // "Join game" in the Steam friends list
            onKnock = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(q => { var id = q.m_identityRemote; var s = net as SteamNet; if (s != null && s.Members().Contains(id.GetSteamID64())) SteamNetworkingMessages.AcceptSessionWithUser(ref id); });   // strangers are never answered
            onMade = CallResult<LobbyCreated_t>.Create(); onEnter = CallResult<LobbyEnter_t>.Create();
        }
        catch (Exception e) { I.Logger.LogError("Steam: " + e.Message); steamReady = false; } return steamReady;
    }
    // Steam may connect two players directly if their Steam settings allow it, and then each could see the other's internet address. Always over Valve's servers instead.
    static void RelayOnly()
    {
        var v = Marshal.AllocHGlobal(4); try { Marshal.WriteInt32(v, Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_Disable); bool ok = SteamNetworkingUtils.SetConfigValue(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, v); I.W("online: only over Valve's servers=" + ok); if (!ok) Toast("CAREFUL", "Steam couldn't hide your IP address from the other players in the room."); } catch (Exception e) { I.Logger.LogError("Online, address: " + e.Message); Toast("CAREFUL", "Steam couldn't hide your IP address from the other players in the room."); } finally { Marshal.FreeHGlobal(v); }
    }
    // Somebody who is invisible or offline in Steam has a room nobody can find.
    static bool Unseen { get { try { var q = SteamFriends.GetPersonaState(); return q == EPersonaState.k_EPersonaStateInvisible || q == EPersonaState.k_EPersonaStateOffline; } catch { return false; } } }
    static void NoSteam() { Toast("NOT POSSIBLE", "Steam isn't running, or the game wasn't started from Steam."); }
    static void SteamOpenRoom(bool hidden)
    {
        steamTried = steamReady;   /* asked for by the player: Steam may have been started since */ if (!SteamOn()) { NoSteam(); return; } SteamWait(); if (steamBusy || net != null) return; steamBusy = true; steamAsked = Time.unscaledTime; int my = ++steamTicket; onMade.Set(SteamMatchmaking.CreateLobby(hidden ? ELobbyType.k_ELobbyTypePrivate : ELobbyType.k_ELobbyTypeFriendsOnly, 4), (r, failed) =>
        {
            if (OldTicket(my, failed || r.m_eResult != EResult.k_EResultOK, r.m_ulSteamIDLobby)) return; steamBusy = false; if (failed || r.m_eResult != EResult.k_EResultOK) { Toast("NOT POSSIBLE", "Steam couldn't open a room: " + (failed ? "no answer" : r.m_eResult.ToString().Replace("k_EResult", ""))); I.W("room failed " + failed + " " + r.m_eResult); return; }
            var room = new CSteamID(r.m_ulSteamIDLobby); SteamMatchmaking.SetLobbyData(room, RoomKey, RoomValue); SteamMatchmaking.SetLobbyData(room, "version", Version); NetOpen(new SteamNet(room)); net.Who(hidden ? 2 : NetWho.Value); Toast("ONLINE", hidden || NetWho.Value == 2 ? "Your room is open, but invite-only. Friends can't find it by themselves." : Unseen ? "Your room is open, but friends can't see it while you're invisible on Steam. Invite them, or go online there." : "Your room is open. Friends can join it now."); I.W("room open, hidden=" + hidden + ", Steam shows me as " + SteamFriends.GetPersonaState());
        });
    }
    static void SteamJoin(ulong id)
    {
        bool code = byCode; byCode = false; steamTried = steamReady; if (!SteamOn()) { NoSteam(); return; } SteamWait(); if (steamBusy || id == 0) return; if (net != null) LeaveRoom(false); steamBusy = true; steamAsked = Time.unscaledTime; int my = ++steamTicket; onEnter.Set(SteamMatchmaking.JoinLobby(new CSteamID(id)), (r, failed) =>
        {
            if (OldTicket(my, failed, r.m_ulSteamIDLobby)) return; steamBusy = false; if (failed || r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) { Toast("NOT POSSIBLE", code ? "There's no open room with this code, or it's full." : "Couldn't join: the room is full, closed or not open to you."); return; } var room = new CSteamID(r.m_ulSteamIDLobby);
            if (SteamMatchmaking.GetLobbyData(room, RoomKey) != RoomValue) { SteamMatchmaking.LeaveLobby(room); Toast("NOT POSSIBLE", "That room doesn't belong to this mod."); return; } string has = SteamMatchmaking.GetLobbyData(room, "version"); if (has != "" && has != Version) { SteamMatchmaking.LeaveLobby(room); Toast("NOT POSSIBLE", "That room uses version " + Short(has, 12) + " of the mod, you have " + Version + ". Everyone needs the same one."); return; } NetOpen(new SteamNet(room)); Toast("ONLINE", "You're in the room. The host starts the race."); I.W("joined a room");
        });
    }
    static void SteamInvite() {
#if !RELEASE
        if (monkeyOn) return;
#endif
        var s = net as SteamNet; if (s == null) { Toast("NOT POSSIBLE", "Open a room first."); return; } SteamFriends.ActivateGameOverlayInviteDialog(s.room); }
    // A room is shown to friends in two ways: Steam's own mark that somebody is in a room, and the line in the status friends can see, which also gives them "Join game".
    const string RoomLine = "+connect_lobby "; static ulong RoomIn(string s) { ulong id; return s != null && s.StartsWith(RoomLine) && ulong.TryParse(s.Substring(RoomLine.Length).Trim(), out id) ? id : 0; }
    static List<KeyValuePair<ulong, string>> rooms = new List<KeyValuePair<ulong, string>>(); static float roomsAt = -9, statusAsked = -99; static int friendsHere, roomsByMark, roomsByStatus;
    static List<KeyValuePair<ulong, string>> SteamRooms()
    {
        if (Time.unscaledTime - roomsAt < 2f) return rooms; roomsAt = Time.unscaledTime; rooms = new List<KeyValuePair<ulong, string>>(); friendsHere = roomsByMark = roomsByStatus = 0; if (!SteamOn()) return rooms;
        uint app = SteamUtils.GetAppID().m_AppId; int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate); bool ask = Time.unscaledTime - statusAsked > 10f; if (ask) statusAsked = Time.unscaledTime;
        for (int i = 0; i < n; i++)
        {
            var f = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate); FriendGameInfo_t g; if (!SteamFriends.GetFriendGamePlayed(f, out g) || g.m_gameID.AppID().m_AppId != app) continue; friendsHere++;
            ulong mark = g.m_steamIDLobby.IsValid() ? g.m_steamIDLobby.m_SteamID : 0, line = RoomIn(SteamFriends.GetFriendRichPresence(f, "connect")); if (mark != 0) roomsByMark++; if (line != 0) roomsByStatus++; if (ask) SteamFriends.RequestFriendRichPresence(f);
            ulong id = mark != 0 ? mark : line; if (id != 0 && !rooms.Any(q => q.Key == id)) rooms.Add(new KeyValuePair<ulong, string>(id, Short(SteamFriends.GetFriendPersonaName(f), 24)));
        }
        return rooms;
    }
    // An invitation accepted while the game was closed arrives as a start option.
    static bool inviteRead; static void WatchInvite() { if (inviteRead || SceneManager.GetActiveScene().name != "MENU - MAIN MENU" || travelling) return; inviteRead = true; SteamOn(); var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "+connect_lobby"); ulong id; if (i >= 0 && i + 1 < a.Length && ulong.TryParse(a[i + 1], out id)) SteamJoin(id); }

    class SteamNet : INet
    {
        public readonly CSteamID room; readonly ulong me; List<ulong> members = new List<ulong>(); float asked = -9; ulong host; readonly IntPtr[] got = new IntPtr[32]; readonly Queue<KeyValuePair<ulong, byte[]>> inbox = new Queue<KeyValuePair<ulong, byte[]>>(); public int sent, refused; public string lastRefusal = "";
        public SteamNet(CSteamID r) { room = r; me = SteamUser.GetSteamID().m_SteamID; Ask(); }
        public List<ulong> Members() { asked = -9; Ask(); return members; }
        void Ask() { if (Time.unscaledTime - asked < 0.25f) return; asked = Time.unscaledTime; var l = new List<ulong>(); int n = SteamMatchmaking.GetNumLobbyMembers(room); for (int i = 0; i < n; i++) l.Add(SteamMatchmaking.GetLobbyMemberByIndex(room, i).m_SteamID); foreach (var gone in members.Where(q => q != me && !l.Contains(q))) { var id = new SteamNetworkingIdentity(); id.SetSteamID64(gone); SteamNetworkingMessages.CloseSessionWithUser(ref id); } members = l; host = SteamMatchmaking.GetLobbyOwner(room).m_SteamID; Show(host == me && members.Contains(me) && SteamMatchmaking.GetLobbyData(room, "open") == "1"); }
        // Only the host shows the room, and never one that is for invited players only.
        bool shown; public void Show(bool on) { if (on == shown) return; shown = on; bool ok = SteamFriends.SetRichPresence("connect", on ? RoomLine + room.m_SteamID : ""); I.W("online: room in my Steam status=" + on + ", taken=" + ok); }
        public ulong Me { get { return me; } } public ulong Host { get { return host; } } public bool Open { get { return members.Contains(me); } } public List<ulong> Others { get { Ask(); return members.Where(q => q != me).ToList(); } }
        public bool Friend(ulong id) { return SteamFriends.HasFriend(new CSteamID(id), EFriendFlags.k_EFriendFlagImmediate); } public void Who(int kind) { if (Host != me) return; SteamMatchmaking.SetLobbyType(room, kind == 2 ? ELobbyType.k_ELobbyTypePrivate : ELobbyType.k_ELobbyTypeFriendsOnly); SteamMatchmaking.SetLobbyData(room, "open", kind == 2 ? "0" : "1"); asked = -9; Ask(); if (kind == 2) Show(false); }
        public string NameOf(ulong id) { return id == me ? SteamFriends.GetPersonaName() : SteamFriends.GetFriendPersonaName(new CSteamID(id)); }
        public void Give(ulong to) { if (Host == me) SteamMatchmaking.SetLobbyOwner(room, new CSteamID(to)); }
        public void Send(ulong to, byte[] b, bool sure)
        {
            var id = new SteamNetworkingIdentity(); id.SetSteamID64(to); var pin = GCHandle.Alloc(b, GCHandleType.Pinned); try { var r = SteamNetworkingMessages.SendMessageToUser(ref id, pin.AddrOfPinnedObject(), (uint)b.Length, (sure ? Constants.k_nSteamNetworkingSend_Reliable : Constants.k_nSteamNetworkingSend_UnreliableNoDelay) | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession, NetChannel); sent++; if (r != EResult.k_EResultOK) { refused++; lastRefusal = r.ToString(); } } finally { pin.Free(); }
        }
        public void Poll()
        {
            for (int round = 0; round < 8; round++) { int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(NetChannel, got, got.Length); for (int i = 0; i < n; i++) { try { var m = SteamNetworkingMessage_t.FromIntPtr(got[i]); if (m.m_cbSize > 0 && m.m_cbSize <= 1200) { var b = new byte[m.m_cbSize]; Marshal.Copy(m.m_pData, b, 0, b.Length); inbox.Enqueue(new KeyValuePair<ulong, byte[]>(m.m_identityPeer.GetSteamID64(), b)); } } finally { SteamNetworkingMessage_t.Release(got[i]); } } if (n < got.Length) break; }
        }
        public bool Take(out ulong from, out byte[] b) { if (inbox.Count == 0) { from = 0; b = null; return false; } var q = inbox.Dequeue(); from = q.Key; b = q.Value; return true; }
        public void Leave() { Show(false); foreach (var q in members.Where(z => z != me)) { var id = new SteamNetworkingIdentity(); id.SetSteamID64(q); SteamNetworkingMessages.CloseSessionWithUser(ref id); } SteamMatchmaking.LeaveLobby(room); }
    }
}
