using System;
using UnityEngine;

namespace ArenaAnimals.Combat
{
    public enum EHitFeedbackKind { None,LightMelee,HeavyMelee,Weapon,Item,WallSlam,BodySlam }
    public enum EMatchPhase
    {
        Boot = 0,
        Lobby = 1,
        CardDraft = 2,
        Combat = 3,
        RoundEnd = 4,
        MatchSummary = 5
    }

    public enum EItemCategory
    {
        Throwable = 1,
        Weapon = 2
    }

    [Flags]
    public enum EDamageTag
    {
        None = 0,
        Physical = 1 << 0,
        Smelly = 1 << 1,   // 榴莲臭气
        Debt = 1 << 2,     // 红色超额花呗
        Fear = 1 << 3,     // 五年高考三年模拟
        Water = 1 << 4,    // 冰美式/水渍
        Food = 1 << 5,     // 黄金薯条
        CyberLag = 1 << 6, // 460 信号
        Slip = 1 << 7,     // 香蕉皮
        WallSlam = 1 << 8,
        BodySlam = 1 << 9,
        CardEffect = 1 << 10
    }

    public enum EAnimalStatus
    {
        Normal = 0,
        Stun = 1,       // 眩晕（可被举起扔出）
        Sleep = 2,      // 熊猫打瞌睡自禁锢（可被举起/远程砸）
        Crushed = 3,    // 被红色超额花呗/重物压趴（可被举起）
        Stuck = 4,      // 海鸥俯冲扑空嘴插地板（可被举起）
        Exhausted = 5,  // 3 格体力耗空喘气 0.8s
        Fear = 6,       // 做题 PTSD 惊恐乱窜
        Lag460 = 7,     // 赛博掉帧瞬移
        Slipping = 8,   // 香蕉皮惯性打滑
        Thrown = 9      // 只有抓扔产生此状态；普通走路／近战击退不触发砸墙
    }

    /// <summary>
    /// 统一输入指令结构：本地玩家、远端客户端、单人吃鸡 AI 均产出同一份结构喂给权威端。
    /// </summary>
    [Serializable]
    public struct PlayerInputCommand
    {
        public int EntityId;
        public Vector2 MoveAxis;
        public Vector3 AimDirection;
        public bool AttackPressed;
        public bool AttackHeld,HasAimPoint;
        public Vector3 AimWorldPoint;
        public bool InteractPressed;
        public bool InteractOrThrowPressed;
        public bool InteractOrThrowHeld;
        public bool InteractOrThrowReleased;
        public float ThrowChargeNormalized;
        public bool DodgeOrBlockPressed;
        public int RequestedEmoteId; // 0 表示未发送表情
        public bool UseActivePropPressed;
    }

    /// <summary>
    /// 可被 C# 与 xLua 共同读写的战斗结算上下文。
    /// </summary>
    public sealed class DamageContext
    {
        public AnimalEntity Attacker;
        public AnimalEntity Target;
        public int ItemConfigId; // 0 表示空手近战
        public EDamageTag Tags;

        public float RawDamage;
        public float FinalDamage;
        public float HealTargetAmount;   // 如：榴莲奶鼠鼠
        public float HealAttackerAmount; // 如：脆皮吸血鬼
        public float LifeStealRatio;
        public float ActualDamage,ActualTargetHealing,ActualAttackerHealing;
        public EHitFeedbackKind FeedbackKind;
        public int ComboIndex;
        public int ActionId;
        public bool FoodOverride;
        public bool FoodAccepted;
        public int FoodPhase,FoodMorphItemId,ChargeTier;
        public float FoodMorphDuration,ChargePowerMultiplier=1;
        public float RestoreTargetStamina;
        public bool SuppressDebt,WasResolved;

        public Vector3 KnockbackDirection;
        public float KnockbackForce;
        // Kept internal: a pipeline-owned lift, never a new generated Lua binding.
        internal float AdditionalUpwardVelocity;

        public EAnimalStatus StatusToApply = EAnimalStatus.Normal;
        public float StatusDuration;

        public bool IsBlocked;
        public bool IsParried; // 平底锅精准弹反
        public float TargetScaleDelta; // 如：拼多多触发体型缩小
        public bool IsMelee;
        public bool WakeTarget;
        public float SpeedMultiplier = 1f;
        public float SpeedDuration;
        public bool CanBeBlocked = true;
        public bool HasVelocityOverride;
        public Vector3 VelocityOverride;
        public Vector3 HitPoint;
        public float MotionLockDuration;
        public bool HasTag(EDamageTag tag) => (Tags & tag) != 0;

        public void Reset(AnimalEntity attacker, AnimalEntity target, int itemId, float damage,
            EDamageTag tags, Vector3 direction, float force, bool melee = false)
        {
            Attacker = attacker; Target = target; ItemConfigId = itemId;
            RawDamage = FinalDamage = damage; Tags = tags;
            KnockbackDirection = direction; KnockbackForce = force;
            AdditionalUpwardVelocity=0;
            HealTargetAmount = HealAttackerAmount = TargetScaleDelta = StatusDuration = SpeedDuration = 0f;
            LifeStealRatio=RestoreTargetStamina=0;SuppressDebt=WasResolved=false;
            ActualDamage=ActualTargetHealing=ActualAttackerHealing=0;ComboIndex=0;
            ActionId=0;
            FoodOverride=false;
            FoodAccepted=false;FoodPhase=FoodMorphItemId=0;ChargeTier=1;FoodMorphDuration=0;ChargePowerMultiplier=1;
            FeedbackKind=(tags&EDamageTag.WallSlam)!=0?EHitFeedbackKind.WallSlam:(tags&EDamageTag.BodySlam)!=0?EHitFeedbackKind.BodySlam:
                melee?(itemId!=0?EHitFeedbackKind.Weapon:EHitFeedbackKind.LightMelee):itemId!=0?EHitFeedbackKind.Item:
                damage>0&&(tags&EDamageTag.Physical)!=0?EHitFeedbackKind.LightMelee:EHitFeedbackKind.None;
            StatusToApply = EAnimalStatus.Normal;
            IsBlocked = IsParried = WakeTarget = false;
            IsMelee = melee; SpeedMultiplier = 1f;
            CanBeBlocked = true; HasVelocityOverride = false;
            VelocityOverride = HitPoint = Vector3.zero; MotionLockDuration = 0f;
        }
    }
}
