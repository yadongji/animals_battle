using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Chaos Prop Tuning")]
    public sealed class ChaosPropTuning:ScriptableObject
    {
        private static ChaosPropTuning _current;
        public static ChaosPropTuning Current=>_current?_current:_current=Resources.Load<ChaosPropTuning>("ChaosPropTuning")??CreateInstance<ChaosPropTuning>();
        [Min(.1f)]public float BalloonFuse=6,MagneticRange=2.6f,BlastRadius=3.6f;
        [Min(0)]public float BlastDamage=4,BlastImpulse=20,MagneticAcceleration=1.7f;
        [Min(.1f)]public float FaceDuration=2.6f,DragDuration=1,DragDistance=1.35f,DragBreakDistance=5;
        [Header("Head suction handle spring (presentation only)")]
        [Range(1,8)]public float HandleSpringFrequency=2.8f;
        [Range(.1f,1)]public float HandleSpringDamping=.30f;
        [Range(20,60)]public float HandleMaxLean=52;
        public float HandleVelocityGain=6,HandleAccelerationGain=.22f;
        [Range(.1f,1)]public float FaceMoveMultiplier=.85f;
        [Min(0)]public float DragSpring=11,DragMaxSpeed=13,ReleaseImpulse=15;
        [Range(-1,1)]public float BackSideDot=.35f;
        [Header("Laser pointer battery")]
        [Min(.1f)]public float LaserMaxDuration=3f;
    }
}
