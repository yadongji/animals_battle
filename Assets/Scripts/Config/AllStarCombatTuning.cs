using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/All Star Combat Tuning")]
    public sealed class AllStarCombatTuning:ScriptableObject
    {
        private static AllStarCombatTuning _current;
        public static AllStarCombatTuning Current=>_current?_current:_current=Resources.Load<AllStarCombatTuning>("AllStarCombatTuning")??CreateInstance<AllStarCombatTuning>();
        [Header("1001 老板旋风 / 空手，不影响武器与滚球")]
        public float PandaSpinDuration=.28f,PandaHeavySpinDuration=.38f,PandaSpinReachMultiplier=1.18f,PandaHeavySpinReachMultiplier=1.28f;
        [Header("1002 嘴硬柴柴")]
        public float InflateDuration=3,InflateScale=1.35f,InflateCooldown=8,InflateDamage=1.3f,InflateKnockback=1.4f,DeflateDuration=.45f,SmirkDuration=1.2f;
        public float ChairDisableDuration=120,DemolishReach=2.1f,RocketDelay=.5f,RocketSpeed=21,RocketUp=9,RocketControlLock=.65f;
        [Header("1002 死咬与挣脱 / 主机权威")]
        public float BiteDuration=4.5f,BiteTickInterval=1f,BiteDamage=3,BiteDragMultiplier=.78f,BiteAiStruggleInterval=.52f,BiteReleaseForce=7,BiteReleaseStun=.45f;
        [Range(1,12)]public int BiteEscapeRequired=1;
        [Range(3,12)]public int GlueBiteEscapeRequired=5;
        public float BiteSquirrelDamage=10,BiteRoosterDamage=9,BiteCatDamage=8,BiteShibaDamage=6,BitePandaDamage=4;
        public float BiteFallbackMinMass=.75f,BiteFallbackMaxMass=3f;
        public float BiteDamageFor(int animalId,float mass)=>animalId switch{1003=>BiteSquirrelDamage,1005=>BiteRoosterDamage,1004=>BiteCatDamage,1002=>BiteShibaDamage,1001=>BitePandaDamage,_=>Mathf.Clamp(Mathf.Lerp(BiteSquirrelDamage,BitePandaDamage,Mathf.InverseLerp(BiteFallbackMinMass,BiteFallbackMaxMass,mass)),4,10)};
        [Header("1002 前扑 / 旧膨胀字段仅保留兼容")]
        public float PounceCooldown=4.2f,PounceWindup=.10f,PounceDuration=.34f,PounceSpeed=18.5f,PounceJumpLift=4.2f;
        public float PounceImpactDamage=6,PounceMissRecovery=.35f,PounceHitPadding=.35f,PounceHitHeight=1.8f;
        [Header("1003 冰河松鼠")]
        public int MaxNuts=5;public float HeadGrowthPerNut=.055f,NutSpillSpeed=3.5f;
        [Header("1003 E 吞下全部板栗 / 不影响拾取与撒落")]
        public float NutSwallowHeal1=4,NutSwallowHeal2=10,NutSwallowHeal3=16,NutSwallowHeal4=22,NutSwallowHeal5=30;
        [Range(1,5)]public int NutAlarmThreshold=4;
        [Range(.5f,1)]public float NutAiTargetWeight=.75f;
        [Header("折凳放平瞪眼 / 只改变表现，不改变 Crushed 战斗状态")]
        public float ChairLayDuration=.8f,ChairLayAngle=84,ChairLayReturn=.14f;
        [Header("板栗生态 / 独立配额与地面判定")]
        public int ChestnutInitialCount=3,ChestnutInitialWithSquirrel=4,ChestnutGroundCap=7;
        public float ChestnutInitialDelay=.65f,ChestnutSpawnInterval=5.2f,ChestnutClusterChance=.55f,ChestnutGroundMaxY=.65f,ChestnutPickupExtraRadius=.8f;
        public int ChestnutSpawnMin=1,ChestnutSpawnMax=1,ChestnutSlipCount=3;
        [Header("自然补给 / 只约束新刷物品，不改投掷和撞墙弹性")]
        public float SupplyDropHeight=.85f,ChestnutMinSpacing=.38f,ChestnutItemSpacing=1.15f;
        public float ChestnutSlipRadius=1.45f,ChestnutScatterRadius=1.65f,ChestnutScatterCooldown=.85f,ChestnutSlipMinSpeed=1.2f;
        public Vector2 ChestnutScatterSpeed=new(6,9),ChestnutScatterLift=new(2.6f,4.2f);
        public float ChestnutStuffDuration=.34f;
        [Header("1005 篮球鸡哥")]
        public float BallWaistRight=.44f,BallWaistForward=.14f,BallWaistHeight=.56f;
        public float BallDribbleGroundHeight=.27f,BallDribbleHandHeight=.80f,BallDribbleFrequency=3.2f,BallDribbleSpeedThreshold=.35f,BallDribbleVolume=.10f;
        public float RoosterLightShoulderSpeed=4.6f,RoosterHeavyShoulderSpeed=6.8f,RoosterLightShoulderLock=.12f,RoosterHeavyShoulderLock=.18f;
        public float RoosterSweepReachMultiplier=1.28f,RoosterSweepKnockbackMultiplier=1.8f,RoosterSweepUpwardVelocity=5.2f,RoosterSweepLeftBias=.25f;
        [Range(-1,1)]public float RoosterSweepMinDot=-.15f;
        public float RoosterAfterimageInterval=.018f,RoosterAfterimageSpacing=.12f,RoosterAfterimageLifetime=.2f,RoosterAfterimageAlpha=.32f;
        public float BallDamage=14,BallReach=2.15f,BallKnockback=12.5f,BallHeadDamage=16,BallHeadForce=13.5f,BallHeadLift=7.2f;
        public int BallBounces=3;public float BallBounceLift=5.8f,BallSummonCooldown=3.2f,ShoulderCooldown=2.8f,ShoulderDuration=.34f,ShoulderSpeed=15.5f,ShoulderDamage=14,ShoulderForce=14.5f;
        [Header("1005 篮球远程法师 / 旧近战字段仅留兼容")]
        public float BallShotRange=8.5f,BallShotSpeed=16,BallShotRadius=.42f,BallShotCooldown=.45f,BallShotDamage=9,BallShotForce=9.5f;
        public int BallShotStaminaCost=1;
        public float BallComboSpeed1=18,BallComboSpeed2=20,BallComboSpeed3=22,BallComboDamage1=9,BallComboDamage2=12,BallComboDamage3=18;
        public float BallComboForce=8.5f,BallComboFinisherForce=14,BallComboFinisherStun=.45f,BallComboReturnDuration=.30f;
        public float BallAutoRefillDelay=.08f,BallSignatureFlightLife=5.5f,BallShotBurstDuration=.24f;
    }
}
