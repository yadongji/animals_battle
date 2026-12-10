using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Network
{
    [Serializable]public struct LobbySlot
    {
        public bool IsHuman,IsReady;
        public string DisplayName;
        public int AnimalConfigId,ConnectionId;public CosmeticLoadout Cosmetics;public byte HatId{get=>CosmeticLoadout.Id(Cosmetics.HeadTopSlot);set=>Cosmetics.HeadTopSlot=value;}public byte CatSkinId;
    }
    /// <summary>Transport-independent, fixed-size five-seat room contract. Map IDs here are 1/2.</summary>
    [Serializable]public struct LobbyState
    {
        public LobbySlot Slot1,Slot2,Slot3,Slot4,Slot5;
        public int SelectedMapId;
        public bool InLobby;
        public string RoomCodeOrAddress;
        public uint Revision,MatchId;
        public LobbySlot GetSlot(int id)=>id switch{1=>Slot1,2=>Slot2,3=>Slot3,4=>Slot4,5=>Slot5,_=>default};
        public void SetSlot(int id,LobbySlot slot){switch(id){case 1:Slot1=slot;break;case 2:Slot2=slot;break;case 3:Slot3=slot;break;case 4:Slot4=slot;break;case 5:Slot5=slot;break;}}
        public int HumanCount{get{int count=0;for(int i=1;i<=5;i++)if(GetSlot(i).IsHuman)count++;return count;}}
        public bool CanStart{get{if(!InLobby)return false;for(int i=2;i<=5;i++){var slot=GetSlot(i);if(slot.IsHuman&&!slot.IsReady)return false;}return true;}}
    }
    [Serializable]public struct PodiumRemainsSnapshot{public int EntityId,AnimalId,Flags,Expression,Award,FoodId,StainMask;public float Scale,EraseRemaining;public byte BossState,CatSkinId;public CosmeticLoadout Cosmetics;public byte HatId{get=>CosmeticLoadout.Id(Cosmetics.HeadTopSlot);set=>Cosmetics.HeadTopSlot=value;}}
    [Serializable]public struct StudyDeskSnapshot{public int HitsA,HitsB;public float AgeA,AgeB;public Vector3 DirectionA,DirectionB;}
    [Serializable]public struct MatchScoreSet{public int A,B,C,D,E;public int Get(int id)=>id switch{1=>A,2=>B,3=>C,4=>D,5=>E,_=>0};}
    [Serializable]public struct PodiumRemainsSet
    {
        public bool Ready;public PodiumRemainsSnapshot A,B,C,D,E;
        public PodiumRemainsSnapshot Get(int id)=>id switch{1=>A,2=>B,3=>C,4=>D,5=>E,_=>default};
        public void Set(int id,PodiumRemainsSnapshot s){switch(id){case 1:A=s;break;case 2:B=s;break;case 3:C=s;break;case 4:D=s;break;case 5:E=s;break;}}
    }
    [Serializable]
    public struct ItemSnapshot
    {
        public int ItemRuntimeId;
        public int ItemConfigId;
        public Vector3 Position;
        public Quaternion Rotation;
        public int HeldByEntityId;
        public int Durability;
        public byte BasketballBounces;
        public bool IsFlying;
        public int PinnedToEntityId;
        public float HeadUnlockRemaining;
        public float HeadPinnedAge;
        public bool BalloonArmed,BalloonWarning;public float BalloonFuse;
        public bool IsLaserActive;
        public Vector3 LaserPoint;
    }
    [Serializable]public struct SmellZoneSnapshot{public int RuntimeId;public Vector3 Position;public float Remaining;}
    [Serializable]public struct BeetleBallSnapshot{public int RuntimeId;public Vector3 Position;public Quaternion Rotation;public float Size;public bool Rapid;}

    [Serializable]
    public struct EntitySnapshot
    {
        public float ShibaInflate,ShibaSmirk,ShibaDeflate,RoosterKick,RoosterDash,RoosterSlam,RoosterCooldown;
        public byte StoredNuts;
        public float GameplayScale;
        public CosmeticLoadout Cosmetics;public byte HatId{get=>CosmeticLoadout.Id(Cosmetics.HeadTopSlot);set=>Cosmetics.HeadTopSlot=value;}public byte CatSkinId;
        public float PlungerFaceRemaining,PlungerDragRemaining;public int PlungerDragSourceId;
        public float CatRunBlend,CatRunSkid,CatSmug;public Vector3 CatRunFacing;
        public byte CatAction;public float CatActionAge,CatOverloadRemaining;public Vector3 CatFocus;
        public int StainMask;public float EraseRemaining,WeakRemaining;public byte BossState;
        public Vector3 Velocity;
        public bool IsCarried;public int CarriedOpponentId;public float PddLockRemaining,CarnivalBuffRemaining;
        public float BandageRemaining;
        public int EntityId;
        public int AnimalConfigId;
        public int CardA, CardB, CardC, OverloadStacks;
        public float SpecialGauge;
        public bool IsRestingChair;
        public int FoodMorphItemId;
        public float FoodMorphRemaining, Charge, ChargeCap;
        public bool IsCharging;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Hp;
        public float MaxHp;
        public float Stamina;
        public EAnimalStatus Status;
        public bool IsRestingSpectator;
        public int RestSeatIndex;
        public float BrokenChairRemaining;
        // Append-only: existing names, field types and order remain intact.
        public int BiteTargetId;
        public float BiteRemaining;
        public byte BiteEscapeClicks,BiteEscapeRequired;
        public int ActivePropId;public byte ActivePropUses;public float ActivePropCooldown;
        public float CharredRemaining,FrizzedRemaining,RootedRemaining,GlueRemaining,GlueSlowRemaining,TaserRemaining,RocketRemaining;
        public float NettedRemaining;public Vector3 NetCenter;public float BumperRemaining;public Vector3 PropDriveDirection;public int SnowDriverId;public float SnowRemaining;
        // Append-only: old inflate and bite fields retain their names/types/order.
        public byte ShibaPouncePhase;public float ShibaPounceRemaining;public Vector3 ShibaPounceDirection;
    }

    [Serializable]
    public struct WorldSnapshot
    {
        public float ChairDestroyedRemaining;public Vector3 ChairPosition;
        public uint SessionId;
        public int MapId;public StudyDeskSnapshot StudyDesk;
        public PodiumRemainsSet Remains;
        public MatchScoreSet Scores;
        public uint Tick;
        public EMatchPhase Phase;
        public int Round, TotalRounds, WinnerId, DraftId;
        public float PhaseTimer, ArenaRadius;
        public List<EntitySnapshot> Entities;
        public List<ItemSnapshot> Items;
        public List<SmellZoneSnapshot> SmellZones;
        public List<BeetleBallSnapshot> BeetleBalls;
        public ActivePropSet ActiveProps;
    }

    [Serializable]
    public struct EmoteBroadcastPacket
    {
        public int EntityId;
        public int EmoteId;
    }

    [Serializable]
    public struct CardDraftSelectionPacket
    {
        public int EntityId;
        public int DraftId;
        public int[] SelectedCardIds; // One choice per round; duplicates across rounds increase the card level.
    }

    [Serializable]
    public struct DraftRerollRequestPacket
    {
        public int EntityId;
        public int DraftId;
    }

    public enum ECombatCueType : byte
    {
        None = 0,
        HitFeedback = 1,
        AttackSwing = 2,
        CardTriggered = 3,
        FoodMorph = 4,
        DraftOffer = 5,
        RoundReset = 6,
        AbilityReaction = 7,
        ComedyMetric = 8, CosmeticBreak = 9
    }

    /// <summary>
    /// Host -> Client 低频可靠表现事件包（顿帧红闪、挥掌弧光、肉鸽飘字、奶酪变形、发牌通知、重置）。
    /// </summary>
    [Serializable]
    public struct CombatCuePacket
    {
        public ECombatCueType CueType;
        public int EntityId;
        public int OtherEntityId;
        public int IntA, IntB, IntC;
        public float FloatA, FloatB;
        public bool BoolA;
        public Vector3 Position;
        public Vector3 Direction;
        public string Text;
    }

    /// <summary>
    /// 通信层统一抽象接口：屏蔽 Mirror / Steam P2P / 本地回环 / 未来手游 KCP 差异。
    /// </summary>
    public interface INetService
    {
        bool IsHost { get; }
        bool IsConnected { get; }
        bool IsMultiplayerSession { get; }
        int LocalEntityId { get; }
        int ConnectedHumanCount { get; }
        string StatusLabel { get; }
        int CurrentPingMs { get; }
        LobbyState Lobby { get; }
        event Action<LobbyState> OnLobbyStateChanged;
        event Action<LobbyState> OnLobbyMatchStarted;
        event Action<LobbyState> OnLobbyReturned;
        event Action<string> OnDisconnected;
        void PickLobbyAnimal(int animalConfigId);
        void SetLobbyReady(bool ready);
        bool SelectLobbyMap(int mapId);
        bool StartLobbyMatch();
        bool ReturnToLobby();
        bool UpdateAdvertisedRoomAddress(string address);

        event Action<PlayerInputCommand> OnHostReceiveInput;
        event Action<WorldSnapshot> OnClientReceiveSnapshot;
        event Action<EmoteBroadcastPacket> OnEmoteBroadcastReceived;
        event Action<CardDraftSelectionPacket> OnCardDraftSubmitted;
        event Action<DraftRerollRequestPacket> OnCardDraftRerollRequested;
        event Action<CombatCuePacket> OnCombatCueReceived;
        event Action<int> OnLocalSlotAssigned;
        event Action<int, bool> OnHumanSlotChanged; // (entityId, isHuman)

        bool IsHumanSlot(int entityId);

        void Initialize();
        void StartSoloHost();
        void StartListenServer(int maxPlayers = 5);
        void JoinRoom(string roomAddressOrSteamId);
        void Tick(float deltaTime);
        void Shutdown();

        void SendInputToHost(PlayerInputCommand input);
        void BroadcastWorldSnapshot(WorldSnapshot snapshot);
        void BroadcastCombatCue(CombatCuePacket cue, int targetEntityId = 0);
        void RequestEmote(int emoteId);
        void SubmitCardDraft(int[] selectedCardIds);
        void SubmitCardDraft(int draftId, int[] selectedCardIds);
        void RequestDraftReroll(int draftId);
        void ReportSteamMatchResult(bool wonMatch, bool gotChickenDinner);
    }
}
