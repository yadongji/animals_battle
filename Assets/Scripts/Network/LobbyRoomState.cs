namespace ArenaAnimals.Network
{
    /// <summary>Room validation and ownership, independent of Mirror, Steam, physics and views.</summary>
    public sealed class LobbyRoomState
    {
        public LobbyState State{get;private set;}
        private static readonly string[] Names={"","房主","玩家 2","玩家 3","玩家 4","玩家 5"};
        public void Create(string address,bool inLobby)
        {
            var state=new LobbyState{InLobby=inLobby,SelectedMapId=1,RoomCodeOrAddress=address,Revision=1};
            for(int id=1;id<=5;id++)state.SetSlot(id,new LobbySlot{AnimalConfigId=1000+id,IsHuman=id==1,IsReady=true,ConnectionId=id==1?0:-1,DisplayName=id==1?Names[1]:"AI 补位"});
            State=state;
        }
        public void ApplyRemote(LobbyState state)=>State=state;
        private void Save(LobbyState state){state.Revision++;State=state;}
        public bool Connect(int id,int connectionId)
        {
            if(id<1||id>5)return false;var state=State;var slot=state.GetSlot(id);
            slot.IsHuman=true;slot.IsReady=id==1;slot.DisplayName=Names[id];slot.ConnectionId=connectionId;state.SetSlot(id,slot);Save(state);return true;
        }
        public bool Disconnect(int id)
        {
            if(id<2||id>5)return false;var state=State;var slot=state.GetSlot(id);if(!slot.IsHuman)return false;
            slot.IsHuman=false;slot.IsReady=true;slot.Cosmetics=default;slot.CatSkinId=0;slot.ConnectionId=-1;slot.DisplayName="AI 补位";state.SetSlot(id,slot);Save(state);return true;
        }
        public bool Pick(int id,int animalId)
        {
            if(!State.InLobby||id<1||id>5||animalId<1001||animalId>1005)return false;
            var state=State;var slot=state.GetSlot(id);if(!slot.IsHuman||slot.AnimalConfigId==animalId)return false;
            slot.AnimalConfigId=animalId;slot.IsReady=id==1;state.SetSlot(id,slot);Save(state);return true;
        }
        public bool PickCatSkin(int id,byte skin){if(id<1||id>5||skin>1)return false;var state=State;var slot=state.GetSlot(id);if(!slot.IsHuman||slot.CatSkinId==skin)return false;slot.CatSkinId=skin;state.SetSlot(id,slot);Save(state);return true;}
        public bool PickCosmetics(int id,CosmeticLoadout cosmetics){if(id<1||id>5||!cosmetics.IsValidSelection)return false;var state=State;var slot=state.GetSlot(id);if(!slot.IsHuman||slot.Cosmetics.Equals(cosmetics))return false;slot.Cosmetics=cosmetics;state.SetSlot(id,slot);Save(state);return true;} public bool PickHat(int id,byte hat){if(id<1||id>5||hat>4)return false;var state=State;var slot=state.GetSlot(id);if(!slot.IsHuman||slot.HatId==hat)return false;slot.HatId=hat;state.SetSlot(id,slot);Save(state);return true;}
        public bool Ready(int id,bool ready)
        {
            if(!State.InLobby||id<2||id>5)return false;var state=State;var slot=state.GetSlot(id);
            if(!slot.IsHuman||slot.IsReady==ready)return false;slot.IsReady=ready;state.SetSlot(id,slot);Save(state);return true;
        }
        public bool SelectMap(int mapId)
        {
            if(!State.InLobby||mapId<1||mapId>2||State.SelectedMapId==mapId)return false;var state=State;state.SelectedMapId=mapId;
            ResetReady(ref state);Save(state);return true;
        }
        private static void ResetReady(ref LobbyState state){for(int id=1;id<=5;id++){var slot=state.GetSlot(id);slot.IsReady=!slot.IsHuman||id==1;state.SetSlot(id,slot);}}
        public bool StartMatch(){if(!State.CanStart)return false;var state=State;state.InLobby=false;state.MatchId++;Save(state);return true;}
        public bool SetAddress(string address){if(string.IsNullOrWhiteSpace(address)||address.Length>256||address==State.RoomCodeOrAddress)return false;var state=State;state.RoomCodeOrAddress=address;Save(state);return true;}
        public bool SetDisplayName(int id,string name)
        {
            if(id<1||id>5||string.IsNullOrWhiteSpace(name))return false;
            var slot=State.GetSlot(id);if(!slot.IsHuman)return false;
            // Rich text/control characters must not enter UGUI or alter another slot's layout.
            name=name.Trim();if(name.Length>40){int length=char.IsHighSurrogate(name[39])?39:40;name=name.Substring(0,length);}
            for(int i=0;i<name.Length;i++)if(char.IsControl(name[i])||name[i]=='<'||name[i]=='>')return false;
            if(slot.DisplayName==name)return false;
            var state=State;slot.DisplayName=name;state.SetSlot(id,slot);Save(state);return true;
        }
        public bool Return(){if(State.InLobby)return false;var state=State;state.InLobby=true;ResetReady(ref state);Save(state);return true;}
    }
}
