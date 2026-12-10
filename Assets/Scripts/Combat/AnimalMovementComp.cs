using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalMovementComp : MonoBehaviour
    {
        private AnimalEntity _owner;
        private Vector2 _axis;
        private Vector3 _aim = Vector3.forward, _dodgeDirection;
        private float _controlTimer, _dodgeTimer, _invulnerability, _dodgeCooldown;
        private float _driftRemaining, _driftCooldown;
        private bool _newInputDirection;
        public AnimalMovementProfile Profile { get; private set; }
        public bool IsHeavyDrifting => _driftRemaining > 0;
        public float DriftRemaining => _driftRemaining;
        public Vector3 DriftDirection { get; private set; }
        public Vector2 InputAxis => _axis;
        public bool IsInvulnerable => _invulnerability > 0;
        public bool IsMoving => _axis.sqrMagnitude > .01f;
        private float _abilityHop;
        public bool IsAbilityHopping=>_abilityHop>0&&transform.position.y>_owner.StandingHeight+.15f;
        public void Hop(float velocity){if(!ArenaWorld.IsAuthoritative||!_owner.IsAlive||_owner.IsCarried||_owner.Body.isKinematic)return;_abilityHop=.75f;var v=_owner.Body.linearVelocity;v.y=Mathf.Max(v.y,velocity);_owner.Body.linearVelocity=v;}
        public bool IsGrounded => Physics.Raycast(transform.position, Vector3.down, 1.15f * _owner.GameplayScale, 1 << 0, QueryTriggerInteraction.Ignore);
        public void Initialize(AnimalEntity owner)
        {
            _owner = owner; Profile = GetComponent<AnimalMovementProfile>();
            if (!Profile) { Profile = gameObject.AddComponent<AnimalMovementProfile>(); Profile.ConfigureDefaults(owner.AnimalConfigId == 1001); }
        }
        public void SetInput(Vector2 axis, Vector3 aim)
        {
            axis = Vector2.ClampMagnitude(axis, 1f);
            _newInputDirection |= axis.sqrMagnitude > .01f && (_axis.sqrMagnitude < .01f || Vector2.Angle(_axis, axis) > 10);
            _axis = axis;
            if (aim.sqrMagnitude > .01f) _aim = Vector3.ProjectOnPlane(aim, Vector3.up).normalized;
        }
        public void TickTimers(float dt)
        {
            _abilityHop=Mathf.Max(0,_abilityHop-dt);
            _controlTimer -= dt; _invulnerability -= dt; _dodgeTimer -= dt; _dodgeCooldown -= dt;
            _driftRemaining = Mathf.Max(0, _driftRemaining - dt); _driftCooldown -= dt;
            if (!_owner.CanAct || _owner.HasStatus(EAnimalStatus.Slipping) || _owner.HasStatus(EAnimalStatus.Thrown)) _driftRemaining = 0;
        }
        public void LoseControl(float seconds){_controlTimer=Mathf.Max(_controlTimer,seconds);_owner.Cat?.CancelLocomotion();}
        public void ResetControl() {_owner.Cat?.CancelLocomotion(); _controlTimer = _dodgeTimer = _invulnerability = _driftRemaining = 0f; _newInputDirection = false; }
        public void StopVoluntaryMotion(){_owner.Cat?.CancelLocomotion();_axis=Vector2.zero;_dodgeTimer=_invulnerability=_driftRemaining=0;_newInputDirection=false;}
        public bool TryDodge()
        {
            if(_owner.ActiveProp&&_owner.ActiveProp.BlocksDodge)return false;
            if (_dodgeCooldown > 0 || !_owner.Stamina.TrySpend(1)) return false;
            var tuning = ConfigTables.Tuning;
            _dodgeDirection = _axis.sqrMagnitude > .01f ? new Vector3(_axis.x, 0, _axis.y).normalized : _aim;
            _dodgeTimer = tuning.DodgeDuration; _dodgeCooldown = tuning.DodgeCooldown;
            _invulnerability = _owner.AnimalConfigId == 1003 ? tuning.RatInvulnerability : 0;
            ArenaAnimals.LuaBridge.LuaCombatBridge.OnDodgeOrKnockback(_owner,0);
            ArenaAnimals.Combat.AnimalEffects.Cue(_owner,25,"",tuning.DodgeDuration);
            return true;
        }
        public void Slip(Vector3 direction, float speed)
        {
            var tuning = ConfigTables.Tuning;
            _driftRemaining = 0;
            _owner.SetStatus(EAnimalStatus.Slipping, tuning.BananaSlipDuration);
            _owner.Body.linearVelocity = direction.normalized * speed * tuning.BananaSpeedMultiplier;
            LoseControl(tuning.BananaSlipDuration);
        }
        public void PhysicsTick(float dt)
        {
            var tuning = ConfigTables.Tuning;
            var body = _owner.Body;
            var velocity = body.linearVelocity;
            if(_owner.ActiveProp&&_owner.ActiveProp.RootedRemaining>0&&_controlTimer<=0){_dodgeTimer=0;body.linearVelocity=Vector3.up*velocity.y;return;}
            if (_owner.HasStatus(EAnimalStatus.Thrown)) { _driftRemaining = 0; _newInputDirection = false; return; } // Never steer a ballistic throw.
            if (_dodgeTimer > 0)
                body.linearVelocity = _dodgeDirection * tuning.DodgeSpeed + Vector3.up * velocity.y;
            else if (_controlTimer <= 0 && !_owner.HasStatus(EAnimalStatus.Slipping))
            {
                var desired = _owner.CanAct&&!(_owner.ActiveProp&&_owner.ActiveProp.BlocksMovement) ? new Vector3(_axis.x, 0, _axis.y) * _owner.EffectiveSpeed : Vector3.zero;
                var flat = new Vector3(velocity.x, 0, velocity.z);
                bool grounded = IsGrounded;Vector3 slide=flat;bool catSkid=_owner.Cat&&_owner.Cat.TickLocomotion(_axis,flat,dt,grounded,out slide);if(_owner.Cat){desired*=_owner.Cat.RunSpeedMultiplier;if(catSkid)flat=slide;}
                if (_newInputDirection && Profile.EnableHeavyTurnDrift && _driftCooldown <= 0 && grounded && _owner.CanAct &&
                    desired.sqrMagnitude > .01f && flat.magnitude > _owner.MoveSpeed * Profile.DriftSpeedFraction && Vector3.Angle(flat, desired) > Profile.DriftTurnAngle)
                {
                    _driftRemaining = Profile.DriftDuration; _driftCooldown = Profile.DriftDuration + Profile.DriftCooldown;
                    DriftDirection = flat.normalized;
                }
                if(catSkid){}else if (IsHeavyDrifting && _owner.CanAct)
                {
                    flat = Vector3.MoveTowards(flat, Vector3.zero, Profile.DriftDrag * dt);
                    flat = Vector3.MoveTowards(flat, desired, Profile.DriftSteeringAcceleration * dt);
                }
                else
                {
                    float acceleration = !grounded ? tuning.AirAcceleration : desired.sqrMagnitude < .001f ? Profile.Braking :
                        Vector3.Dot(flat, desired) < flat.sqrMagnitude * .5f ? Profile.TurnAcceleration : Profile.Acceleration;
                    flat = Vector3.MoveTowards(flat, desired, acceleration * dt);
                }
                body.linearVelocity = flat + Vector3.up * velocity.y;
            }
            _newInputDirection = false;
            if (_owner.CanAct && _aim.sqrMagnitude > .01f)
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(_aim), Profile.RotationSpeed * dt));
            if (ArenaWorld.Instance && (transform.position.y < tuning.RecoveryHeight ||
                (transform.position.y < -.6f && new Vector2(transform.position.x, transform.position.z).magnitude > ArenaWorld.Instance.Radius + tuning.RecoveryMargin)))
            {
                // A safety net for teleports/extreme impulses. Leaving the arena never kills an animal.
                _owner.Flight.CancelFlight();
                var direction = Vector3.ProjectOnPlane(transform.position, Vector3.up).normalized;
                var safe = direction * Mathf.Max(0, ArenaWorld.Instance.Radius - _owner.CollisionRadius - 2f);
                safe.y = _owner.StandingHeight; body.position = safe; transform.position = safe;
                body.linearVelocity = Vector3.zero; ResetControl();
            }
        }
    }
}
