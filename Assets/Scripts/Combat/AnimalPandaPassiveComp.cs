using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalPandaPassiveComp : MonoBehaviour
    {
        private AnimalEntity _owner;
        private float _healTimer;
        internal const int SpinCueKind=49;
        private float _spinUntil;
        public int SpinCombo{get;private set;}
        public float SpinAttackRemaining=>CanPresentSpin?Mathf.Max(0,_spinUntil-Time.unscaledTime):0;
        public bool IsSpinAttacking=>SpinAttackRemaining>0;
        private bool CanPresentSpin=>_owner&&_owner.IsAlive&&!_owner.IsCarried&&_owner.HeldItem==null&&!IsRolling&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator&&(_owner.CurrentStatus==EAnimalStatus.Normal||_owner.CurrentStatus==EAnimalStatus.Exhausted||_owner.CurrentStatus==EAnimalStatus.Crushed);
        public void TriggerSpinAttack(int combo)
        {
            if(!ArenaWorld.IsAuthoritative||!CanPresentSpin)return;
            var t=AllStarCombatTuning.Current;float duration=combo==3?t.PandaHeavySpinDuration:t.PandaSpinDuration;
            ApplySpinCue(combo,duration);AnimalEffects.Cue(_owner,SpinCueKind,SpinCombo==3?"老板旋风!":"",duration);
        }
        internal void ApplySpinCue(int combo,float duration){SpinCombo=Mathf.Clamp(combo,1,3);_spinUntil=Time.unscaledTime+Mathf.Max(.01f,duration);}
        internal void CancelSpinCue()=>_spinUntil=0;
        private float _rollRemaining,_rollCooldown;private Vector3 _rollDirection;private int _rollHitMask;
        private readonly DamageContext _rollHit=new();
        public bool IsRolling=>_rollRemaining>0;public int RollHitCount{get;private set;}
        public bool TryRoll()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct||_owner.HasStatus(EAnimalStatus.Crushed)||_rollCooldown>0||!_owner.Stamina.TrySpend(1))return false;
            _spinUntil=0;var t=AnimalComedyMotionTuning.Current;_rollRemaining=t.PandaRollDuration;_rollCooldown=t.PandaRollCooldown;_rollDirection=transform.forward;_rollHitMask=0;RollHitCount=0;
            _owner.Carry.InterruptCharge();AnimalEffects.Cue(_owner,23,"",_rollRemaining);ArenaAnimals.LuaBridge.LuaCombatBridge.OnDodgeOrKnockback(_owner,0);return true;
        }
        public void TickRoll(float dt)
        {
            if(!CanPresentSpin)_spinUntil=0;
            _rollCooldown=Mathf.Max(0,_rollCooldown-dt);if(!IsRolling)return;
            if(!_owner.IsAlive||_owner.IsCarried||_owner.CurrentStatus!=EAnimalStatus.Normal&&_owner.CurrentStatus!=EAnimalStatus.Exhausted){_rollRemaining=0;return;}
            _rollRemaining=Mathf.Max(0,_rollRemaining-dt);if(!ArenaWorld.IsAuthoritative)return;
            foreach(var other in ArenaWorld.Instance.Animals)
            {
                if(other==_owner||!other.IsAlive||other.IsCarried||(_rollHitMask&(1<<other.EntityId))!=0)continue;
                var offset=other.transform.position-transform.position;if(Mathf.Abs(offset.y)>1.8f||Vector3.ProjectOnPlane(offset,Vector3.up).sqrMagnitude>Mathf.Pow(_owner.CollisionRadius+other.CollisionRadius+.55f,2))continue;
                var t=AnimalComedyMotionTuning.Current;_rollHit.Reset(_owner,other,0,t.PandaRollDamage,EDamageTag.Physical,offset.sqrMagnitude>.01f?offset:_rollDirection,t.PandaRollKnockback);_rollHit.CanBeBlocked=false;
                DamagePipeline.Resolve(_rollHit);_rollHitMask|=1<<other.EntityId;if(_rollHit.WasResolved&&_rollHit.KnockbackForce>0&&!(other.Roguelike&&other.Roguelike.PreventKnockback)){RollHitCount++;EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=_owner.EntityId,TargetId=other.EntityId,Kind=EComedyMetric.PandaRollHit,Value=RollHitCount});}
            }
        }
        public void PhysicsRoll(){if(IsRolling&&!_owner.Body.isKinematic)_owner.Body.linearVelocity=_rollDirection*AnimalComedyMotionTuning.Current.PandaRollSpeed*(_owner.ActiveProp?_owner.ActiveProp.SpeedMultiplier:1)+Vector3.up*_owner.Body.linearVelocity.y;}
        private void OnCollisionEnter(Collision collision){if(IsRolling&&collision.collider.CompareTag(ArenaBoundaryComp.WallTag)&&collision.contactCount>0)_rollDirection=Vector3.ProjectOnPlane(Vector3.Reflect(_rollDirection,collision.GetContact(0).normal),Vector3.up).normalized;}
        public void Initialize(AnimalEntity owner) => _owner = owner;
        public void Tick(float dt)
        {
            if(_owner.HasStatus(EAnimalStatus.Sleep)&&!_owner.IsCarried)
            {
                _healTimer+=dt;var interval=Mathf.Max(.05f,P0BGameplayTuning.Current.SleepHealInterval);
                while(_healTimer+.00001f>=interval){_healTimer-=interval;AnimalEffects.Action(_owner,1);AnimalEffects.Cue(_owner,1,"· zZ ·",.5f);}
            }
            else _healTimer=0;
            if (_owner.CanAct && _owner.Movement.IsMoving) AddGauge(ConfigTables.Tuning.SleepGaugeRate * dt);
        }
        public void AddGauge(float value)
        {
            if (_owner.HasStatus(EAnimalStatus.Sleep)) return;
            _owner.SpecialGauge += value;
            if (_owner.SpecialGauge >= _owner.Definition.special_gauge_max)
            {
                _spinUntil=0;
                _owner.SpecialGauge = 0;
                _owner.SetStatus(EAnimalStatus.Sleep, ConfigTables.Tuning.PandaSleepDuration);
            }
        }
        public void Wake(bool melee)
        {
            if (!_owner.HasStatus(EAnimalStatus.Sleep)) return;
            _owner.ClearStatus(EAnimalStatus.Sleep);
            _healTimer=0;
            if (!melee || !ArenaWorld.Instance) return;
            var tuning = ConfigTables.Tuning;
            foreach (var other in ArenaWorld.Instance.Animals)
                if (other != _owner && (other.transform.position - transform.position).sqrMagnitude < tuning.WakeRadius * tuning.WakeRadius)
                    other.ApplyKnockback(other.transform.position - transform.position, tuning.WakeForce);
            ArenaVisuals.Ring(transform.position, tuning.WakeRadius, Color.white, .5f);
        }
    }
}
