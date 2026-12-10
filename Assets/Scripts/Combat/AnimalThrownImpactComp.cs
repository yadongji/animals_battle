using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalThrownImpactComp : MonoBehaviour
    {
        public bool IsInFlight { get; private set; }
        private AnimalEntity _thrower, _animal;
        private float _immunity, _remaining;
        private bool _impactConsumed;
        private Collider _ownCollider, _throwerCollider;
        private readonly DamageContext _wallContext = new(), _otherContext = new(), _selfContext = new();
        public void Initialize(AnimalEntity animal) { _animal = animal; _ownCollider = GetComponent<Collider>(); }
        public void Begin(AnimalEntity thrower, float flightDuration)
        {
            CancelFlight(); _thrower = thrower;
            _throwerCollider = thrower.GetComponent<Collider>();
            Physics.IgnoreCollision(_ownCollider, _throwerCollider, true);
            _immunity = ConfigTables.Tuning.ThrowOwnerImmunity;
            _remaining = flightDuration + ConfigTables.Tuning.ThrowFlightGrace;
            _impactConsumed = false; IsInFlight = true;
            _animal.SetStatus(EAnimalStatus.Thrown, _remaining);
        }
        public void Tick(float dt)
        {
            if (!IsInFlight) return;
            _remaining -= dt; _immunity -= dt;
            if (_immunity <= 0) RestoreCollision();
            if (_remaining <= 0 || !_animal.IsAlive || !_animal.HasStatus(EAnimalStatus.Thrown)) CancelFlight();
        }
        public void CancelFlight()
        {
            IsInFlight = false; _remaining = 0; RestoreCollision();
            if (_animal) _animal.ClearStatus(EAnimalStatus.Thrown);
        }
        private void OnCollisionEnter(Collision collision)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat ||
                !IsInFlight || _impactConsumed || !_animal || !_animal.IsAlive || !_animal.HasStatus(EAnimalStatus.Thrown)) return;
            if (collision.collider.CompareTag(ArenaBoundaryComp.WallTag))
            {
                ResolveWall(collision); return;
            }
            var target = collision.gameObject.GetComponent<AnimalEntity>();
            if (target)
            {
                if (target == _thrower || !target.IsAlive || target.IsCarried) return;
                ResolveBody(target, collision); return;
            }
            // Landing short does not cause wall damage and immediately returns control.
            if (collision.gameObject.layer == 0 && collision.GetContact(0).normal.y > .5f)
            {
                var velocity = _animal.Body.linearVelocity;
                _animal.Body.linearVelocity = new Vector3(0, Mathf.Min(0, velocity.y), 0);
                CancelFlight();
            }
        }
        private void ResolveWall(Collision collision)
        {
            var tuning = ConfigTables.Tuning;
            Vector3 normal = Vector3.ProjectOnPlane(collision.GetContact(0).normal, Vector3.up).normalized;
            float normalSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            if (normalSpeed < tuning.WallSlamMinSpeed) { CancelFlight(); return; }
            _impactConsumed = true; // Adjacent wall segments must never apply multiple damage events.
            float speed = Mathf.Clamp(normalSpeed * tuning.WallReboundMultiplier, tuning.WallReboundMinSpeed, tuning.WallReboundMaxSpeed);
            Vector3 tangent = Vector3.ProjectOnPlane(collision.relativeVelocity, normal);
            tangent.y = 0;
            _wallContext.Reset(_thrower, _animal, 0, tuning.WallSlamDamage, EDamageTag.Physical | EDamageTag.WallSlam, normal, 0);
            _wallContext.CanBeBlocked = false;
            _wallContext.StatusToApply = EAnimalStatus.Stun; _wallContext.StatusDuration = tuning.WallSlamStun;
            _wallContext.HasVelocityOverride = true;
            _wallContext.VelocityOverride = normal * speed + tangent * tuning.WallReboundTangentRetention + Vector3.up;
            _wallContext.MotionLockDuration = tuning.WallSlamStun;
            _wallContext.HitPoint = collision.GetContact(0).point;
            DamagePipeline.Resolve(_wallContext);
            CancelFlight();
        }
        private void ResolveBody(AnimalEntity target, Collision collision)
        {
            _impactConsumed = true;
            var otherFlight = target.Flight;
            if (otherFlight && otherFlight.IsInFlight) otherFlight._impactConsumed = true;
            var tuning = ConfigTables.Tuning;
            var direction = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
            if (direction.sqrMagnitude < .001f) direction = -Vector3.ProjectOnPlane(collision.GetContact(0).normal, Vector3.up).normalized;
            PrepareBodyContext(_otherContext, target, direction, collision.GetContact(0).point);
            PrepareBodyContext(_selfContext, _animal, -direction, collision.GetContact(0).point);
            // Separate, cached contexts preserve both Lua OnDealDamage/OnTakeDamage calls and both HP outcomes.
            DamagePipeline.Resolve(_otherContext);
            DamagePipeline.Resolve(_selfContext);
            if (otherFlight) otherFlight.CancelFlight();
            CancelFlight();
        }
        private void PrepareBodyContext(DamageContext context, AnimalEntity target, Vector3 direction, Vector3 point)
        {
            var tuning = ConfigTables.Tuning;
            context.Reset(_thrower, target, 0, tuning.BodySlamDamage, EDamageTag.Physical | EDamageTag.BodySlam, direction, 0);
            context.CanBeBlocked = false; context.HasVelocityOverride = true;
            context.VelocityOverride = direction * tuning.BodySlamReboundSpeed + Vector3.up;
            context.MotionLockDuration = tuning.BodySlamStun;
            context.StatusToApply = EAnimalStatus.Stun; context.StatusDuration = tuning.BodySlamStun; context.HitPoint = point;
        }
        private void RestoreCollision()
        {
            if (_ownCollider && _throwerCollider) Physics.IgnoreCollision(_ownCollider, _throwerCollider, false);
            _throwerCollider = null;
        }
        private void OnDisable() => CancelFlight();
        private void OnDestroy() => RestoreCollision();
    }
}
