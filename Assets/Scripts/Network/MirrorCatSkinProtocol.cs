using ArenaAnimals.GameMode;
#if ENABLE_MIRROR
using Mirror;
#endif
namespace ArenaAnimals.Network
{
    public interface ICatSkinNetService{void PickLobbyCatSkin(byte skinId);}
#if ENABLE_MIRROR
    public struct ClientCatSkinMsg:NetworkMessage{public byte SkinId;}
#endif
    public sealed partial class MirrorSteamNetService:ICatSkinNetService
    {
        public void PickLobbyCatSkin(byte skinId)
        {
            if(skinId>1)return;if(IsHost){ApplyLobbyCatSkin(LocalEntityId,skinId);return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected)NetworkClient.Send(new ClientCatSkinMsg{SkinId=skinId},Channels.Reliable);
#endif
        }
        private void ApplyLobbyCatSkin(int slot,byte skinId)
        {if(!_room.PickCatSkin(slot,skinId))return;if(ArenaWorld.Instance)foreach(var actor in ArenaWorld.Instance.Animals)if(actor&&actor.EntityId==slot)actor.SetCatSkin(skinId);BroadcastLobby();}
    }
}
