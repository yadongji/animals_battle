using UnityEngine;

namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName = "ArenaAnimals/Combat Tuning")]
    public sealed class ArenaTuning : ScriptableObject
    {
        [Header("Physics / movement")]
        public float Acceleration = 20f;
        public float AirAcceleration = 1.5f;
        public float TurnSpeed = 720f;
        [Tooltip("越界保护只复位角色，不扣血、不淘汰。")]
        public float RecoveryHeight = -3f;
        public float RecoveryMargin = 1.2f;
        public float KnockbackControlDelay = .3f;
        [Range(0,1.5f)]public float KnockbackUpwardLift=.62f;
        [Header("Stamina / melee")]
        public int StaminaSegments = 3;
        public float StaminaDelay = .8f;
        public float StaminaRecovery = 2.8f;
        public float ExhaustDuration = .8f;
        [HideInInspector]public float AttackCooldown = .32f; // Serialized legacy fallback; the five species use AnimalCombatRhythms.
        [HideInInspector]public float ComboReset = 1f;
        public float MeleeReach = 2f;
        public float GetMeleeReach(int animalId)
        {
            var row=GetCombatRhythm(animalId);
            float reach=row!=null&&row.MeleeReach>0?row.MeleeReach:animalId==1001?2.35f:animalId==1004?2.05f:1.8f;
            return reach*Mathf.Max(0,MeleeReach)/2f; // Preserve the legacy global tuning knob and generated binding.
        }
        public float MeleeHalfAngle = 70f;
        public float ThirdHitMultiplier = 1.5f;
        [Min(.1f)]public float ComboGrace=1.1f;
        [Header("Per-animal melee / item throw rhythm")]
        public AnimalCombatRhythm[] AnimalCombatRhythms={
            new(){AnimalConfigId=1001,MeleeAttackCooldown=2f,ItemThrowCooldown=2.6f,MeleeDamageMultiplier=1.25f},
            new(){AnimalConfigId=1002,MeleeAttackCooldown=1.75f,ItemThrowCooldown=2.4f,MeleeDamageMultiplier=1.4f},
            new(){AnimalConfigId=1003,MeleeAttackCooldown=1f,ItemThrowCooldown=1.9f,MeleeDamageMultiplier=1.2f},
            new(){AnimalConfigId=1004,MeleeAttackCooldown=1.35f,ItemThrowCooldown=2.2f,MeleeDamageMultiplier=1f},
            new(){AnimalConfigId=1005,MeleeAttackCooldown=1.3f,ItemThrowCooldown=2.2f,MeleeDamageMultiplier=1.25f}};
        public float ThirdHitStun = 1f;
        [Header("Carry / throw")]
        public float PickupReach = 2.1f;
        public float CarryHeight = 2.3f;
        public float CarryMoveMultiplier = .65f;
        public float ThrowSpeed = 12f;
        public float ThrowLift = 6f;
        public float ThrowChargeTime = .8f;
        [HideInInspector]public float ChargedThrowMultiplier = 1.35f;
        public float SoftAimHalfAngle = 18f;
        public float SoftAimRange = 16f;
        public float ThrowOwnerImmunity = .4f;
        [Header("Charged item throw (opponent throws keep their own solver)")]
        [Range(0,90)]public float ItemSoftAimHalfAngle=45;
        [Min(.1f)]public float ChargeLightRange=6,ChargeFullRange=14.5f,ChargeReferenceSpeed=12;
        [Min(.01f)]public float ChargeLightLiftMultiplier=1.45f,ChargeFullLiftMultiplier=.25f;
        public Vector3 ChargePowerMultipliers=new(.75f,1,1.45f);
        [Min(.1f)]public float ItemReleaseHeight=1,ItemReleaseForward=1.2f;
        [Min(.01f)]public float ItemGroundClearance=.2f,ItemSpawnClearance=.6f;
        [Header("Whole-food morph (presentation only)")]
        [Min(.1f)]public float FoodMorphDuration=2.5f;
        [Min(0)]public float FeedingBurpKnockback=2.4f;
        [Header("v1.1 / opponent carry")]
        [Min(.1f)] public float MaxHoldOpponentDuration = 1f;
        [Min(.1f)] public float MinThrowDist = 2.2f;
        [Min(.1f)] public float MaxThrowDist = 12f;
        [Tooltip("扔人抛物线竖直初速度；水平速度按有限距离反解，道具投掷不受影响。")]
        public float OpponentThrowLift = 5f;
        public float ThrowFlightGrace = .3f;
        public float CarryDropClearance = .15f;
        [Tooltip("0 表示使用 animals.json 的角色数值／全局默认。")]
        public AnimalThrowOverride[] AnimalThrowOverrides = {
            new() { AnimalConfigId = 1001 }, new() { AnimalConfigId = 1002 },
            new() { AnimalConfigId = 1003 }, new() { AnimalConfigId = 1004 }, new() { AnimalConfigId = 1005 }
        };
        [Header("v1.1 / arena wall")]
        [Range(16, 128)] public int WallSegments = 64;
        [Min(.1f)] public float WallThickness = .65f;
        [Min(1f)] public float WallHeight = 5.5f;
        [Min(.1f)] public float WallVisualHeight = 1f;
        [Range(0f, 1f)] public float WallBounciness = .65f;
        [Range(0f, 1f)] public float WallFriction = .15f;
        public float WallJointOverlap = .08f;
        [Header("v1.1 / wall-slam & body-slam")]
        public float WallSlamDamage = 28f;
        public float WallSlamStun = .9f;
        public float WallSlamMinSpeed = 1f;
        public float WallReboundMultiplier = .45f;
        public float WallReboundMinSpeed = 3f;
        public float WallReboundMaxSpeed = 8f;
        public float WallReboundTangentRetention = .3f;
        public float BodySlamDamage = 18f;
        public float BodySlamReboundSpeed = 4f;
        public float BodySlamStun = .35f;
        [Header("v1.1 / local impact presentation")]
        public float SlamHitStopDuration = .055f;
        [Range(.01f, 1f)] public float SlamHitStopTimeScale = .1f;
        public float SlamShakeDuration = .16f;
        public float SlamShakeAmplitude = .12f;
        [Header("Panda / rat")]
        public float SleepGaugeRate = 7f;
        public float AttackSleepGauge = 9f;
        public float PandaSleepDuration = 3f;
        public float WakeRadius = 3.8f;
        public float WakeForce = 21f;
        public float DodgeSpeed = 13f;
        public float DodgeDuration = .28f;
        public float RatInvulnerability = .18f;
        public float DodgeCooldown = .8f;
        [Header("Items")]
        public float ChairReach = 2.8f;
        public float ChairHalfAngle = 105f;
        public float ChairStun = .65f;
        public float BlockDuration = .45f;
        public float BlockHalfAngle = 75f;
        public float BananaSpeedMultiplier = 3f;
        public float BananaSlipDuration = 1f;
        public float GasDuration = 4f;
        public float GasRadius = 2.2f;
        public float GasTickInterval = .8f;
        public float GasDamage = 3f;
        public float DebtDuration = 4f;
        public float DebtSpeedMultiplier = .55f;
        public float DebtTransferCooldown = .7f;
        public float ItemLifetime = 40f;
        public float SpawnInterval = 3f;
        public float SpawnTelegraph = 1.5f;
        [Header("Round")]
        public float RoundDuration = 120f;
        public float AiDecisionInterval = .13f;
        public float EmoteCooldown = 2.5f;

        public AnimalThrowOverride GetThrowOverride(int animalId)
        {
            if (AnimalThrowOverrides != null)
                foreach (var entry in AnimalThrowOverrides) if (entry != null && entry.AnimalConfigId == animalId) return entry;
            return null;
        }
        public AnimalCombatRhythm GetCombatRhythm(int id)
        {if(AnimalCombatRhythms!=null)foreach(var row in AnimalCombatRhythms)if(row!=null&&row.AnimalConfigId==id)return row;return null;}
        public float PowerForTier(int tier)=>Mathf.Max(0,tier<=1?ChargePowerMultipliers.x:tier==2?ChargePowerMultipliers.y:ChargePowerMultipliers.z);
    }

    [System.Serializable]public sealed class AnimalCombatRhythm
    {
        public int AnimalConfigId;
        [Min(0),Tooltip("0 uses species default; scaled by the legacy global MeleeReach / 2")]public float MeleeReach;
        [Min(.05f)]public float MeleeAttackCooldown=1,ItemThrowCooldown=2;
        [Min(.1f)]public float MeleeDamageMultiplier=1;
    }

    [System.Serializable]
    public sealed class AnimalThrowOverride
    {
        public int AnimalConfigId;
        [Min(0f), Tooltip("0 = 使用角色配置中的 throw_power")]
        public float ThrowPowerOverride;
        [Min(0f), Tooltip("0 = 使用角色配置／全局 MaxHoldOpponentDuration")]
        public float MaxHoldDurationOverride;
    }
}
