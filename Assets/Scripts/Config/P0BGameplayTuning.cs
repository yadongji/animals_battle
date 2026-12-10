using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/P0B Gameplay Tuning")]
    public sealed class P0BGameplayTuning:ScriptableObject
    {
        private static P0BGameplayTuning _current;
        public static P0BGameplayTuning Current=>_current?_current:_current=Resources.Load<P0BGameplayTuning>("P0BGameplayTuning")??CreateInstance<P0BGameplayTuning>();
        [Header("Panda sleep healing")][Min(.05f)]public float SleepHealInterval=.5f;
        [Range(0,1)]public float SleepHealFraction=.2f;
        [Header("Beetle ball")]
        public float BallMaxScale=1.6f,BallGrowthRate=.055f,BallSpeed=17,BallDamage=14,BallKnockback=13,BallRebuildTime=1.2f,BeetleExposedDamage=1.25f;
        [Header("Cat stress / hiss")]
        public float CatThreatRadius=3.5f,CatGaugeRate=34,CatHitGauge=25,CatPulseRadius=3.2f,CatPulseForce=15,CatRecoil=6,CatCooldown=2;
        public float CatPulseStun=.25f;
        [Header("Cat litter instinct: zone immunity lasts for the zone lifetime")]
        [Min(.1f)]public float CatBuryDuration=1.5f;
        [Min(.1f)]public float CatLitterMoundDuration=3;
        [Header("Seagull glide")]
        public float GullDuration=.45f,GullSpeed=13,GullHeight=.65f,GullCooldown=4,GullMissStuck=.8f;
        public float GullImpactDamage=6,GullImpactForce=3;
        [Header("Independent food quota")]
        public int FoodGroundCap=2;public float FoodInterval=11,FoodTelegraph=1.5f;
        [Header("Preferred food: hands-free host pickup")]
        [Min(0)]public float AutoFoodExtraRadius=.78f,AutoFoodHeightTolerance=1.6f,SpilledFoodOwnerGrace=1.2f;
        [Header("Rest chair")]
        public float ChairHealInterval=.5f,ChairHealPerSecond=6,ChairStaminaPerTick=1,ChairStun=.8f,ChairCooldown=5;
    }
}
