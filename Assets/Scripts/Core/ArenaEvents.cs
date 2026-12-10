using ArenaAnimals.Combat;
using UnityEngine;

namespace ArenaAnimals.Core
{
    internal static class ComedyCueKinds
    {internal const int ChairLaydown=60,StandardCrush=61,ChestnutSlip=62,KoKillSlowMo=141,KoFinalSlowMo=142;}
    public enum EComedyMetric{PandaRollHit,BeetleRapidPush,CatBuried,DurianRebound,ChairFlatten,ChairFrame,Frisbee,BurpHit,ChairHeal,ChairInterrupted,IronMiracle,WallBounce,PaintPalette}
    public struct ArenaMapSelectionRequest{public int MapId;}
    public struct ArenaMapPresentationEvent{public int MapId;public string Name;public bool CanChange;}
    public struct AnimalComedyMetricEvent{public int EntityId,TargetId;public EComedyMetric Kind;public float Value;}
    public struct ArenaMatchLifecycleEvent{public bool Starting;public int Round;}
    public struct CosmeticAppearanceEvent{public int EntityId;public ArenaAnimals.Network.CosmeticLoadout Loadout;public bool PlayBreak;public Vector3 Direction;} public struct ActorFinalAppearanceEvent{public int EntityId,AdditionalFlags;}
    public struct BossAccessoryChangedEvent{public int EntityId;public byte State;public bool PlayBreakFeedback;public Vector3 Position;}
    public struct AchievementChangedEvent{public int Index,UnlockedCount;public bool Unlocked;}
    public struct PodiumPresentationEvent{public bool Active;}
    public struct ArenaMusicMoodEvent{public int State;public bool Warm,Shattered;}
    public struct AnimalStatusEvent { public int EntityId; public EAnimalStatus Status; }
    public struct FoodMorphEvent{public int EntityId,FoodId;public float Duration;}
    public struct AnimalAbilityCue{public int EntityId,Kind;public string Text;public float Duration;public Vector3 Position;}
    public struct WallBouncePresentationEvent{public int EntityId,Count;public Vector3 Position;}
    public struct InteractionPromptSnapshot{public bool Visible;public string Text;public Vector3 Position;public Vector3 PlayerHeadPosition;public bool IsPickupCandidate;}
    public struct AnimalEliminatedEvent { public int EntityId; public string Reason;public Vector3 ArenaPosition; }
    public struct AnimalEmoteEvent { public int EntityId, EmoteId; }
    public struct AnimalAttackEvent { public int EntityId,ComboIndex;public Vector3 AttackDirection;public float Reach;public bool IsWeapon; }
    public struct DamageResolvedEvent { public int TargetId, AttackerId; public float Damage, Healing; public EDamageTag Tags; public Vector3 Position; public bool HasHitFeedback; }
    public struct HitFeedbackEvent
    {
        public int TargetId,AttackerId,ComboIndex;
        public EHitFeedbackKind Kind;
        public float Damage,TargetHealing,AttackerHealing;
        public Vector3 Position,Direction,AttackerPosition;
        public bool PhysicalContact;
        public bool HasImpact=>PhysicalContact||Damage>0||Kind==EHitFeedbackKind.WallSlam||Kind==EHitFeedbackKind.BodySlam;
    }
    public struct WorldActorPresentationEvent
    {
        public int EntityId,RoundId;public string Name;public float Hp,MaxHp;
        public Vector3 HeadPosition;public bool Alive,LastHpBadge;
        public bool ChargeActive;public float Charge,ChargeCap;public int ChargeTier;
        public byte StoredNuts;
    }
    public struct WorldPresentationResetEvent{public int RoundId;}
    public struct SpectatorSnapshot
    {
        public bool Active,Overview,CanSkip;public int TargetId;public string TargetName;public float Hp,MaxHp;
    }
    public struct CardTriggeredEvent{public int EntityId,CardId,OriginEntityId;public string ShortText;public bool TextOnly;}
    public struct CardAuraEvent{public int EntityId,EffectId;public bool Active;}
    public struct OpponentThrownEvent { public int ThrowerId, TargetId; public Vector3 Origin, Velocity; }
    public struct ItemThrownEvent { public int ThrowerId, ItemConfigId; public Vector3 Position; }
    public struct CameraUiFocusEvent { public int SourceId; public bool IsOpen; }
    public struct PandaBananaFallEvent { public int EntityId; public float Duration; public Vector3 Position; }
    public struct PaperImpactEvent { public int EntityId; public Vector3 Position; public float Duration, Amplitude; }
    public struct CarryWindowEvent
    {
        public int HolderId;
        public Vector3 WorldPosition;
        public float Remaining, Duration;
        public bool Active;
    }
    public struct WallSlamFeedbackEvent { public int EntityId; public Vector3 Position; }
    public struct ArenaControlRequest { public int AnimalId, OpponentCount; public bool Restart,NextRound; }
    public struct DraftSnapshot
    {
        public int DraftId,Round,OfferA,OfferB,OfferC,OfferD,OfferE,PreviousA,PreviousB,PreviousC;
        public float Remaining;public bool Active;public int Rerolls;
    }
    public struct BiteEscapePromptSnapshot
    {public int EntityId,BiterId,Clicks,Required;public bool Visible;public Vector3 HeadPosition;}
    public struct AirdropSnapshot { public int EventId;public float Remaining,EffectRemaining;public bool Warning,Visible; }
    public struct EquippedCardsEvent { public int A,B,C; }
    public struct ActivePropHudSnapshot{public bool Visible;public int ItemId,Uses;public float Cooldown,MaximumCooldown;}
    public struct SessionScoreEvent { public int Round,TotalRounds,Phase;public string Standings; }
    public struct HudSnapshot
    {
        public bool LocalRestingChair,LocalLifted,ThreatActive;public float LocalPddWindow;public Vector3 LocalPosition;
        public int AnimalConfigId;
        public float Hp, MaxHp, Stamina, Gauge, Remaining;
        public float AttackCooldownRemaining,ItemThrowCooldownRemaining;
        public int Alive, Total, HeldItemId, Durability, WinnerId;
        public int Status, Phase;
        public bool IsCarrying;
        public int Round,TotalRounds,LocalPoints,CardA,CardB,CardC;
        public int OverloadStacks;
        public float ArenaRadius,BuffRemaining,HoldDuration;
        public bool InfiniteStamina;
        public int Score1,Score2,Score3,Score4,Score5,Rank1,Rank2,Rank3,Rank4,Rank5;
    }
}
