using UnityEngine;

namespace ArenaAnimals.Combat
{
    [DisallowMultipleComponent]
    public sealed class AnimalMovementProfile : MonoBehaviour
    {
        [Header("Ground response (m/s²)")]
        [Min(1)] public float Acceleration = 48;
        [Min(1)] public float Braking = 72;
        [Min(1)] public float TurnAcceleration = 80;
        [Min(1)] public float RotationSpeed = 720;
        [Header("Heavy turn drift (off for light animals)")]
        public bool EnableHeavyTurnDrift;
        [Range(.1f, 1)] public float DriftSpeedFraction = .75f;
        [Range(45, 180)] public float DriftTurnAngle = 95;
        [Range(.05f, 1)] public float DriftDuration = .35f;
        [Range(0, 2)] public float DriftCooldown = .65f;
        [Min(0)] public float DriftSteeringAcceleration = 4;
        [Min(0)] public float DriftDrag = 2;
        [Header("Panda banana comedy")]
        [Min(.25f)] public float PandaBananaStunDuration = 1;
        [Range(0, 1)] public float PandaBananaVelocityRetention = .35f;
        [Range(0, .5f)] public float PandaBananaMotionLock = .18f;
        public void ConfigureDefaults(bool heavy)
        {
            EnableHeavyTurnDrift = heavy;
            Acceleration = heavy ? 22 : 48; Braking = heavy ? 30 : 72;
            TurnAcceleration = heavy ? 24 : 80; RotationSpeed = heavy ? 320 : 720;
        }
    }
}
