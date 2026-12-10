using System;
using UnityEngine;
#if ENABLE_MIRROR
using Mirror;
#endif

namespace ArenaAnimals.Network
{
#if ENABLE_MIRROR
    public struct ClientLobbyIdentityMsg : NetworkMessage { public string DisplayName; }
#endif
    public sealed partial class MirrorSteamNetService : ISteamLobbyService
    {
        private SteamRuntimeContext _steam;
        private SteamLobbyCoordinator _steamLobby;
        private bool _usingSteam;
        public bool SteamAvailable
        {
            get
            {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
                return _steam && _steam.IsInitialized;
#else
                return false;
#endif
            }
        }
        public bool SteamRoomActive => _usingSteam && _steamLobby && _steamLobby.IsActive;
        public bool PreferSteam
        {
            get
            {
#if ENABLE_MIRROR
                return _bootstrap && _bootstrap.PreferSteam;
#else
                return false;
#endif
            }
        }
        public string TransportLabel => _usingSteam ? "Steam P2P" : "KCP";
        public event Action OnSteamStateChanged;
        public void SetPreferSteam(bool prefer)
        {
#if ENABLE_MIRROR
            // Never swap a live transport. The selection applies to the next room.
            _bootstrap.PreferSteam = prefer;
#endif
            OnSteamStateChanged?.Invoke();
        }
        public bool InviteSteamFriends() => SteamRoomActive && IsHost && _steamLobby.InviteFriends();
        private void InitializeSteam()
        {
            _steam=GetComponent<SteamRuntimeContext>()??gameObject.AddComponent<SteamRuntimeContext>();
            _steam.Initialize(); _steam.PersonaChanged+=PublishLocalIdentity;
            _steamLobby=GetComponent<SteamLobbyCoordinator>()??gameObject.AddComponent<SteamLobbyCoordinator>();
            _steamLobby.Initialize(_steam,this);_steamLobby.Changed+=SteamStateChanged;
        }
        private void SteamStateChanged()=>OnSteamStateChanged?.Invoke();
        private void PublishLocalIdentity()
        {
            if(!_steam || !_steam.IsInitialized || !IsMultiplayerSession || !IsConnected)return;
            if(IsHost){if(_room.SetDisplayName(LocalEntityId,_steam.PersonaName))BroadcastLobby();return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected)NetworkClient.Send(new ClientLobbyIdentityMsg{DisplayName=_steam.PersonaName},Channels.Reliable);
#endif
        }
#if ENABLE_MIRROR
        private void OnServerLobbyIdentity(NetworkConnectionToClient conn,ClientLobbyIdentityMsg msg)
        {
            // Identity is bound to the authenticated transport connection, never a caller supplied slot.
            if(_connToEntity.TryGetValue(conn.connectionId,out int slot)&&_room.SetDisplayName(slot,msg.DisplayName))BroadcastLobby();
        }
        private void SelectTransport(bool steam)
        {
            _activeTransport=_bootstrap.Select(_manager.gameObject,steam,_steam);
            _manager.transport=_activeTransport;Transport.active=_activeTransport;
            _usingSteam=steam&&SteamAvailable;OnSteamStateChanged?.Invoke();
        }
        private void StartMirrorHost(string address,int maxPlayers)
        {
            IsHost=IsConnected=IsMultiplayerSession=true;LocalEntityId=1;
            _humanSlots.Clear();_humanSlots.Add(1);
            _room.Create(address,!DirectBattleCompatibility);_waitingForStart=false;
            _manager.maxConnections=Mathf.Clamp(maxPlayers,1,5);_manager.StartHost();
            PublishLocalIdentity();BroadcastLobby();
            StatusLabel=$"{TransportLabel} 房主 · 真人 {_humanSlots.Count}/5";
            OnLocalSlotAssigned?.Invoke(1);
        }
        private void StartMirrorClient(string hostAddress,string roomCode)
        {
            IsHost=IsConnected=false;IsMultiplayerSession=true;LocalEntityId=2;
            _humanSlots.Clear();_room.Create(roomCode,true);_waitingForStart=true;
            _manager.networkAddress=_bootstrap.ClientAddress(_activeTransport,hostAddress);
            StatusLabel=$"正在连接 {TransportLabel} 房间…";
            OnLobbyStateChanged?.Invoke(Lobby);
            _manager.StartClient();
        }
#endif
        internal void StartSteamHost(string lobbyCode)
        {
#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
            SelectTransport(true);StartMirrorHost(lobbyCode,5);
            if(!NetworkServer.active||!_activeTransport.ServerActive())
            {StopExistingSession();SteamOperationFailed("Steam 传输启动失败，已回退 KCP。",true);}
#endif
        }
        internal void StartSteamClient(string hostSteamId,string lobbyCode)
        {
#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
            SelectTransport(true);StartMirrorClient(hostSteamId,lobbyCode);
#endif
        }
        internal void SteamOperationFailed(string reason,bool fallbackHost)
        {
#if ENABLE_MIRROR
            if(fallbackHost){SelectTransport(false);StartMirrorHost(_bootstrap.ServerAddress(_activeTransport),5);StatusLabel=reason;return;}
#endif
            _steamLobby?.Leave();IsConnected=false;IsMultiplayerSession=false;StatusLabel=reason;
            OnDisconnected?.Invoke(reason);OnSteamStateChanged?.Invoke();
        }
    }
}
