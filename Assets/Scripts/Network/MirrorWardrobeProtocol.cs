using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
#if ENABLE_MIRROR
using Mirror;
#endif
namespace ArenaAnimals.Network
{
    public interface IWardrobeNetService{void PickLobbyHat(byte hatId);void PickLobbyCosmetics(CosmeticLoadout loadout);}
#if ENABLE_MIRROR
    public struct ClientLobbyHatMsg:NetworkMessage{public byte HatId;}
    public struct ClientLobbyCosmeticsMsg:NetworkMessage{public CosmeticLoadout Cosmetics;}
#endif
    public sealed partial class MirrorSteamNetService:IWardrobeNetService
    {
        public void PickLobbyHat(byte hatId)
        {
            if(hatId>4)return;
            if(IsHost){ApplyLobbyHat(LocalEntityId,hatId);return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected)NetworkClient.Send(new ClientLobbyHatMsg{HatId=hatId},Channels.Reliable);
#endif
        }
        private void ApplyLobbyHat(int slot,byte hatId)
        {
            if(!_room.PickHat(slot,hatId))return;
            if(ArenaWorld.Instance)foreach(var actor in ArenaWorld.Instance.Animals)if(actor&&actor.EntityId==slot)actor.Hat?.EquipSelection(_room.State.GetSlot(slot).Cosmetics);
            BroadcastLobby();
        }
        public void PickLobbyCosmetics(CosmeticLoadout loadout)
        {
            if(!loadout.IsValidSelection)return;
            if(IsHost){ApplyLobbyCosmetics(LocalEntityId,loadout);return;}
#if ENABLE_MIRROR
            if(NetworkClient.isConnected)NetworkClient.Send(new ClientLobbyCosmeticsMsg{Cosmetics=loadout},Channels.Reliable);
#endif
        }
        private void ApplyLobbyCosmetics(int slot,CosmeticLoadout loadout)
        {
            if(!_room.PickCosmetics(slot,loadout))return;
            if(ArenaWorld.Instance)foreach(var actor in ArenaWorld.Instance.Animals)if(actor&&actor.EntityId==slot)actor.Hat?.EquipSelection(loadout);
            BroadcastLobby();
        }
    }
}
