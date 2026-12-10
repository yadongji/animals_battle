using UnityEngine;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class BananaPeelItem : ThrowableItemBase
    {
        private bool _armed, _triggered;
        public bool IsArmed => _armed && !_triggered && !IsHeld;
        protected override void OnLanded() => _armed = true;
        public override void OnPickedUp(AnimalEntity holder) { if(!ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;base.OnPickedUp(holder); _armed = false; }
        public override void OnThrown(AnimalEntity thrower, Vector3 velocity) { _armed = false; base.OnThrown(thrower, velocity); }
        private void OnTriggerEnter(Collider other) => CheckTrap(other);
        private void OnTriggerStay(Collider other) => CheckTrap(other);
        private void CheckTrap(Collider other)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat || !_armed || _triggered || IsHeld) return;
            var animal = other.GetComponent<AnimalEntity>();
            if (!animal || !animal.IsAlive || animal.IsCarried || IsOwnerImmune(animal)) return;
            if((animal.Seagull&&animal.Seagull.IsGliding)||animal.Movement.IsAbilityHopping)return;
            var velocity = Vector3.ProjectOnPlane(animal.Body.linearVelocity, Vector3.up);
            if (velocity.sqrMagnitude < .1f) return;
            _triggered = true;
            ApplySlip(Thrower,animal,velocity,Context,ItemConfigId);
            Destroy(gameObject);
        }
        internal static bool ApplySlip(AnimalEntity source,AnimalEntity animal,Vector3 velocity,DamageContext context,int itemId)
        {
            if(!ArenaWorld.IsAuthoritative||!animal||!animal.IsAlive||animal.IsCarried||animal.Body.isKinematic)return false;
            if (animal.AnimalConfigId == 1001)
            {
                var profile = animal.Movement.Profile;
                animal.Movement.ResetControl();
                context.Reset(source, animal, itemId, 0, EDamageTag.Physical, velocity.normalized, 0);
                context.CanBeBlocked = false; context.StatusToApply = EAnimalStatus.Stun; context.StatusDuration = profile.PandaBananaStunDuration;
                context.HasVelocityOverride = true; context.VelocityOverride = velocity * profile.PandaBananaVelocityRetention;
                context.MotionLockDuration = profile.PandaBananaMotionLock;
                DamagePipeline.Resolve(context);
                if (animal.HasStatus(EAnimalStatus.Stun))
                    EventBus.Instance.Publish(new PandaBananaFallEvent { EntityId = animal.EntityId, Duration = context.StatusDuration, Position = animal.transform.position });
            }
            else animal.Movement.Slip(velocity, velocity.magnitude);
            return animal.HasStatus(EAnimalStatus.Slipping)||animal.HasStatus(EAnimalStatus.Stun);
        }
    }
}
