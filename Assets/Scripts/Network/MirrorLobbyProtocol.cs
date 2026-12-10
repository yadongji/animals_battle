using System;
using UnityEngine;
#if ENABLE_MIRROR
using Mirror;
#endif
namespace ArenaAnimals.Network
{
#if ENABLE_MIRROR
    public struct ClientLobbyPickMsg:NetworkMessage{public int AnimalConfigId;}
    public struct ClientLobbyReadyMsg:NetworkMessage{public bool IsReady;}
    public struct HostLobbyStateMsg:NetworkMessage{public LobbyState State;}
    public struct HostStartMatchMsg:NetworkMessage{public LobbyState State;}
    public struct HostReturnLobbyMsg:NetworkMessage{public LobbyState State;}
#endif
    public sealed partial class MirrorSteamNetService
    {
        private readonly LobbyRoomState _room=new();
#if ENABLE_MIRROR
        private bool _stopping,_waitingForStart;
#endif
        public bool DirectBattleCompatibility{get;set;}=NetworkStartupOptions.DirectBattleCompatibility;
        public LobbyState Lobby=>_room.State;
        public int CurrentPingMs
        {
            get
            {
#if ENABLE_MIRROR
                if(IsMultiplayerSession&&IsConnected&&!IsHost)return Mathf.Max(0,Mathf.RoundToInt((float)(NetworkTime.rtt*1000.0)));
#endif
                return 0;
            }
        }
        public event Action<LobbyState> OnLobbyStateChanged,OnLobbyMatchStarted,OnLobbyReturned;
        public event Action<string> OnDisconnected;
        public void PickLobbyAnimal(int animalConfigId)
        {
            if(IsHost){if(_room.Pick(LocalEntityId,animalConfigId))BroadcastLobby();return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected&&Lobby.InLobby)NetworkClient.Send(new ClientLobbyPickMsg{AnimalConfigId=animalConfigId},Channels.Reliable);
#endif
        }
        public void SetLobbyReady(bool ready)
        {
            if(IsHost){if(_room.Ready(LocalEntityId,ready))BroadcastLobby();return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected&&Lobby.InLobby)NetworkClient.Send(new ClientLobbyReadyMsg{IsReady=ready},Channels.Reliable);
#endif
        }
        public bool SelectLobbyMap(int mapId){if(!IsHost||!IsMultiplayerSession||!_room.SelectMap(mapId))return false;BroadcastLobby();return true;}
        public bool UpdateAdvertisedRoomAddress(string address){if(!IsHost||!IsMultiplayerSession||!_room.SetAddress(address))return false;BroadcastLobby();return true;}
        public bool StartLobbyMatch()
        {
            if(!IsHost||!IsConnected||!IsMultiplayerSession||!_room.StartMatch())return false;
            BroadcastLobby();
#if ENABLE_MIRROR
            if(NetworkServer.active)NetworkServer.SendToAll(new HostStartMatchMsg{State=Lobby},Channels.Reliable);
#endif
            OnLobbyMatchStarted?.Invoke(Lobby);return true;
        }
        public bool ReturnToLobby()
        {
            if(!IsHost||!IsMultiplayerSession||!_room.Return())return false;
#if ENABLE_MIRROR
            if(NetworkServer.active)NetworkServer.SendToAll(new HostReturnLobbyMsg{State=Lobby},Channels.Reliable);
#endif
            OnLobbyReturned?.Invoke(Lobby);BroadcastLobby();return true;
        }
        private void BroadcastLobby()
        {
            OnLobbyStateChanged?.Invoke(Lobby);
#if ENABLE_MIRROR
            if(NetworkServer.active)NetworkServer.SendToAll(new HostLobbyStateMsg{State=Lobby},Channels.Reliable);
#endif
        }
#if ENABLE_MIRROR
        private void RegisterLobbyServerHandlers()
        {
            NetworkServer.RegisterHandler<ClientCatSkinMsg>((conn,msg)=>{if(_connToEntity.TryGetValue(conn.connectionId,out int slot))ApplyLobbyCatSkin(slot,msg.SkinId);},false);
            NetworkServer.RegisterHandler<ClientLobbyCosmeticsMsg>((conn,msg)=>{if(_connToEntity.TryGetValue(conn.connectionId,out int slot))ApplyLobbyCosmetics(slot,msg.Cosmetics);},false);
            NetworkServer.RegisterHandler<ClientLobbyHatMsg>((conn,msg)=>{if(_connToEntity.TryGetValue(conn.connectionId,out int slot))ApplyLobbyHat(slot,msg.HatId);},false);
            NetworkServer.RegisterHandler<ClientLobbyPickMsg>((conn,msg)=>{if(_connToEntity.TryGetValue(conn.connectionId,out int slot)&&_room.Pick(slot,msg.AnimalConfigId))BroadcastLobby();},false);
            NetworkServer.RegisterHandler<ClientLobbyReadyMsg>((conn,msg)=>{if(_connToEntity.TryGetValue(conn.connectionId,out int slot)&&_room.Ready(slot,msg.IsReady))BroadcastLobby();},false);
        }
        private void RegisterLobbyClientHandlers()
        {
            NetworkClient.RegisterHandler<HostLobbyStateMsg>(msg=>{if(!IsHost)ApplyLobby(msg.State);},false);
            NetworkClient.RegisterHandler<HostStartMatchMsg>(msg=>{if(IsHost)return;ApplyLobby(msg.State);_waitingForStart=false;OnLobbyMatchStarted?.Invoke(Lobby);},false);
            NetworkClient.RegisterHandler<HostReturnLobbyMsg>(msg=>{if(IsHost)return;_waitingForStart=true;ApplyLobby(msg.State);OnLobbyReturned?.Invoke(Lobby);},false);
        }
        private void ApplyLobby(LobbyState state)
        {
            if(state.Revision<Lobby.Revision)return;
            _room.ApplyRemote(state);_humanSlots.Clear();for(int id=1;id<=5;id++)if(state.GetSlot(id).IsHuman)_humanSlots.Add(id);
            // Legacy hosts have session zero and no explicit start packet.
            if(!state.InLobby&&state.MatchId==0)_waitingForStart=false;
            OnLobbyStateChanged?.Invoke(state);
        }
#endif
    }
}
