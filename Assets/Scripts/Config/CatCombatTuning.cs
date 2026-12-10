using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Commercial Cat Combat")]
    public sealed class CatCombatTuning:ScriptableObject
    {
        private static CatCombatTuning _current;
        public static CatCombatTuning Current=>_current?_current:_current=Resources.Load<CatCombatTuning>("CatCombatTuning")??CreateInstance<CatCombatTuning>();
        [Header("Empty-paw slap / overload")]
        [Min(.05f)]public float SlapDebounce=.11f,OverloadWindow=1.2f,OverloadDuration=1.8f;
        [Tooltip("保留旧配置；自动巴掌使用实际 MeleeReach × InstinctReachMultiplier。")]
        [Min(.1f)]public float InstinctRange=1.55f;
        public float InstinctReachMultiplier=.95f,InstinctHeightTolerance=1.8f;
        public bool EnableInstinctSlaps=true;
        [Header("Face-kick escape (range = actual melee reach x 2)")]
        public float KickCooldown=3.5f,EmptyHopCooldown=1.2f,KickApproachDuration=.22f,KickReboundDuration=.32f;
        public float KickDamage=7,KickForce=10,KickStun=.35f,KickSpeed=22,KickUpSpeed=5,ReboundSpeed=11,ReboundUpSpeed=7;
        [Header("Laser hypnosis")]
        public float LaserRange=7.5f,LaserWindup=.15f,LaserSpeedMultiplier=1.35f,LaserTurnAngle=75,LaserSkidDuration=.25f;
        [Header("Presentation")]
        public float SlapPoseDuration=.14f,LoafLegScale=.15f;
        [Header("Stroll / wheel sprint / voluntary braking")]
        [Min(0)]public float FastGearDelay=.45f,FastGearRamp=.14f;
        [Range(1,2)]public float FastSpeedMultiplier=1.22f;
        [Range(30,180)]public float RunTurnAngle=85;
        [Min(.05f)]public float RunSkidDuration=.26f;
        [Range(0,1)]public float SkidEndSpeed=.12f;
        [Header("Comic motion")]
        public float SmugDuration=1.2f,WheelRadius=.22f,WheelSpinSpeed=34,WheelSmokeInterval=.09f,TailWaveAmplitude=.035f;
        [Header("High-speed real legs / pooled afterimages (visual only)")]
        [Range(2.6f,3)]public float SprintLegFrequency=2.8f;
        public float SprintForelegAngle=30,SprintHindlegAngle=38,SprintBodyLean=7,SprintBodyLowering=.035f;
        [Min(.02f)]public float AfterimageInterval=.045f,AfterimageLifetime=.17f,AfterimageSpacing=.055f;
        [Range(0,.5f)]public float AfterimageAlpha=.20f;
        [Min(.1f)]public float SpeedLineLength=.55f;
        [Header("Curled rest ball breathing")]
        public float RestBallBreathFrequency=1.55f;
        [Range(0,.1f)]public float RestBallBreathAmount=.025f;
    }
}
