using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;
namespace ArenaAnimals.Combat
{
    public sealed partial class AnimalCatPassiveComp:MonoBehaviour
    {
        private AnimalEntity _owner;private float _cooldown;private readonly DamageContext _pulse=new();
        public int Bursts{get;private set;}
        private float _slapWindow,_overload,_kickCooldown,_emptyHopCooldown,_actionAge,_motionSuppression;
        private int _slaps;private byte _action;private Vector3 _focus,_chaseDirection,_skidVelocity,_kickDirection;private AnimalEntity _kickTarget;
        private readonly DamageContext _kick=new();
        public int SlapsInWindow=>_slaps;
        public float OverloadRemaining=>_overload;
        public bool IsOverloaded=>_overload>0;
        public bool IsKicking=>_action==4||_action==5;
        public bool IsLaserChasing=>_action>=1&&_action<=3;
        public bool IsLaserSkidding=>_action==3;
        public byte ActionState=>IsOverloaded?(byte)6:_action;
        public float ActionAge=>_actionAge;
        public Vector3 ActionFocus=>_focus;
        public float KickCooldownRemaining=>Mathf.Max(0,_kickCooldown);
        public int KickHits{get;private set;}public int LaserSkids{get;private set;}
        private bool DisabledByStatus=>!_owner||!_owner.IsAlive||_owner.IsCarried||_owner.IsRestingAtChair||_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Sleep)||_owner.HasStatus(EAnimalStatus.Crushed)||_owner.HasStatus(EAnimalStatus.Stuck)||_owner.HasStatus(EAnimalStatus.Thrown)||_owner.HasStatus(EAnimalStatus.Slipping);
        public void RecordSlap()
        {
            if(!ArenaWorld.IsAuthoritative)return;if(_slapWindow<=0){_slaps=0;_slapWindow=CatCombatTuning.Current.OverloadWindow;}_slaps++;
            if(_slaps<3)return;_slaps=0;_slapWindow=0;_overload=CatCombatTuning.Current.OverloadDuration;_smugRemaining=0;_action=0;_actionAge=0;
            _owner.SetStatus(EAnimalStatus.Exhausted,_overload);_owner.Movement.StopVoluntaryMotion();
            if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.up*_owner.Body.linearVelocity.y;
            AnimalEffects.Cue(_owner,29,null,_overload);
        }
        internal void ApplyRemote(byte action,float age,Vector3 focus,float overload)
        {_action=action==6?(byte)0:action;_actionAge=age;_focus=focus;_overload=overload;}
        private void TickState(float dt)
        {
            TickTrick(dt);_kickCooldown=Mathf.Max(0,_kickCooldown-dt);_emptyHopCooldown=Mathf.Max(0,_emptyHopCooldown-dt);
            _slapWindow-=dt;if(_slapWindow<=0)_slaps=0;_overload=Mathf.Max(0,_overload-dt);_actionAge+=dt;
            _motionSuppression=Mathf.Max(0,_motionSuppression-dt);if(_motionSuppression>0){_action=0;_kickTarget=null;return;}
            if(DisabledByStatus||IsOverloaded||IsBurying){_action=0;_kickTarget=null;return;}
            if(IsKicking)return;
            if(!_owner.HasStatus(EAnimalStatus.Exhausted)&&LaserPointerItem.TryFindPoint(_owner,CatCombatTuning.Current.LaserRange,out var point))
            {
                _focus=point;var direction=Vector3.ProjectOnPlane(point-transform.position,Vector3.up).normalized;
                if(!IsLaserChasing){_action=1;_actionAge=0;_chaseDirection=direction;}
                else if(_action==1&&_actionAge>=CatCombatTuning.Current.LaserWindup){_action=2;_actionAge=0;}
                else if(_action==2&&direction.sqrMagnitude>.01f&&_chaseDirection.sqrMagnitude>.01f&&Vector3.Angle(_chaseDirection,direction)>CatCombatTuning.Current.LaserTurnAngle)
                {_action=3;_actionAge=0;_skidVelocity=Vector3.ProjectOnPlane(_owner.Body.linearVelocity,Vector3.up);LaserSkids++;AnimalEffects.Cue(_owner,30,null,CatCombatTuning.Current.LaserSkidDuration);}
                else if(_action==3&&_actionAge>=CatCombatTuning.Current.LaserSkidDuration){_action=2;_actionAge=0;_chaseDirection=direction;}
                if(_action==2&&direction.sqrMagnitude>.01f)_chaseDirection=direction;
            }
            else if(IsLaserChasing){_action=0;_actionAge=0;}
        }
        internal void TickLab(float dt){TickState(dt);if(IsBurying)TickBury(dt);}
        internal void ResetCombatState(){ResetLocomotion();_slapWindow=_overload=_kickCooldown=_emptyHopCooldown=_actionAge=_motionSuppression=0;_slaps=0;_action=0;_kickTarget=null;}
        internal void InterruptMotion(){ResetLocomotion();_action=0;_kickTarget=null;_motionSuppression=.3f;}
        public bool PhysicsAbility(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||DisabledByStatus||_owner.Body.isKinematic||IsOverloaded)return false;
            var body=_owner.Body;var t=CatCombatTuning.Current;
            if(IsKicking)
            {
                if(_action==4)
                {
                    var delta=_kickTarget?Vector3.ProjectOnPlane(_kickTarget.transform.position-transform.position,Vector3.up):_kickDirection;
                    if((_kickTarget&&delta.magnitude<1.15f)||_actionAge>=t.KickApproachDuration)
                    {
                        if(_kickTarget&&_kickTarget.IsAlive&&!_kickTarget.IsCarried&&delta.magnitude<1.8f)
                        {_kick.Reset(_owner,_kickTarget,0,t.KickDamage,EDamageTag.Physical,_kickDirection,t.KickForce,true);_kick.StatusToApply=EAnimalStatus.Stun;_kick.StatusDuration=t.KickStun;_kick.CanBeBlocked=true;_kick.HitPoint=_kickTarget.VisualRig.HeadAnchor.position;DamagePipeline.Resolve(_kick);if(_kick.WasResolved&&!_kick.IsBlocked){_kickAwaitLanding=true;_kickLandingAge=0;KickHits++;EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=31,Position=_kick.HitPoint,Duration=.35f});}}
                        _action=5;_actionAge=0;body.linearVelocity=-_kickDirection*t.ReboundSpeed+Vector3.up*t.ReboundUpSpeed;AnimalEffects.Cue(_owner,28,null,t.KickReboundDuration);
                    }
                    else body.linearVelocity=_kickDirection*t.KickSpeed+Vector3.up*Mathf.Max(body.linearVelocity.y,t.KickUpSpeed*.35f);
                }
                else if(_actionAge>=t.KickReboundDuration){_action=0;_owner.Movement.LoseControl(.12f);}
                return true;
            }
            if(!IsLaserChasing)return false;
            var toward=Vector3.ProjectOnPlane(_focus-transform.position,Vector3.up);float vertical=body.linearVelocity.y;
            Vector3 flat=_action==1?Vector3.zero:_action==3?_skidVelocity*Mathf.Lerp(1,.25f,Mathf.Clamp01(_actionAge/Mathf.Max(.01f,t.LaserSkidDuration))):toward.sqrMagnitude<.12f?Vector3.zero:toward.normalized*_owner.EffectiveSpeed*t.LaserSpeedMultiplier;
            body.linearVelocity=flat+Vector3.up*vertical;if(toward.sqrMagnitude>.001f)body.MoveRotation(Quaternion.LookRotation(toward));return true;
        }
        private bool TryFaceKick()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct||_owner.CarriedOpponent||IsKicking||_kickCooldown>0)return false;
            var t=CatCombatTuning.Current;AnimalEntity nearest=null;float best=_owner.MeleeReach*_owner.MeleeReach*4;
            foreach(var other in ArenaWorld.Instance.Animals){if(other==_owner||!other.IsAlive||other.IsCarried)continue;float d=(other.transform.position-transform.position).sqrMagnitude;if(d<=best){best=d;nearest=other;}}
            if(!nearest)
            {
                if(_emptyHopCooldown>0)return false;_emptyHopCooldown=t.EmptyHopCooldown;Bursts++;_owner.Movement.Hop(AnimalComedyMotionTuning.Current.CatHopSpeed);AnimalEffects.Cue(_owner,2,null,.45f);return true;
            }
            if(!_owner.Stamina.TrySpend(1))return false;
            _kickCooldown=t.KickCooldown;_kickTarget=nearest;_focus=nearest.transform.position;_kickDirection=Vector3.ProjectOnPlane(_focus-transform.position,Vector3.up).normalized;
            if(_kickDirection.sqrMagnitude<.001f)_kickDirection=transform.forward;
            _action=4;_actionAge=0;_owner.Movement.StopVoluntaryMotion();_owner.Body.linearVelocity=_kickDirection*t.KickSpeed+Vector3.up*t.KickUpSpeed;
            AnimalEffects.Cue(_owner,28,null,t.KickApproachDuration+t.KickReboundDuration);return true;
        }
        private SmellZone _buryZone;private Vector3 _buryPoint;private float _buryRemaining;private bool _listening;
        public bool IsBurying=>_buryRemaining>0;
        public float BuryRemaining=>Mathf.Max(0,_buryRemaining);
        public Vector3 BuryPoint=>_buryPoint;
        public int BuryStarts{get;private set;}public int BuryCompletions{get;private set;}public int BuryInterruptions{get;private set;}
        public void Initialize(AnimalEntity owner){_owner=owner;Listen();}
        private void Listen(){if(!_listening&&_owner){EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);_listening=true;}}
        private void OnEnable()=>Listen();
        private void OnDisable(){CancelBury(false);if(_listening){EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);_listening=false;}}
        private void OnCue(AnimalAbilityCue cue)
        {
            if(!_owner||cue.EntityId!=_owner.EntityId||ArenaWorld.IsAuthoritative)return;
            if(cue.Kind==45){_smugRemaining=cue.Duration;}else if(cue.Kind==16){_buryRemaining=Mathf.Max(.05f,cue.Duration);_buryPoint=cue.Position;}
            else if(cue.Kind==17||cue.Kind==18){_buryRemaining=0;_buryZone=null;}
        }
        public bool TryBeginBury(SmellZone zone,Vector3 point)
        {
            if(!ArenaWorld.IsAuthoritative||!_owner||!_owner.IsAlive||_owner.IsCarried)return false;
            if(IsBurying){if(!_buryZone&&zone){_buryZone=zone;_buryPoint=zone.transform.position;}zone?.MarkCatTriggered(_owner);return true;}
            if(_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Sleep)||_owner.HasStatus(EAnimalStatus.Stuck)||_owner.HasStatus(EAnimalStatus.Thrown)||_owner.HasStatus(EAnimalStatus.Slipping))return false;
            _buryZone=zone?zone:SmellZone.FindAt(_owner.transform.position);_buryPoint=_buryZone?_buryZone.transform.position:point;
            if(_buryZone)_buryZone.MarkCatTriggered(_owner);
            _owner.RestChair?.Leave();_owner.Carry.InterruptCharge();_owner.Carry.ReleaseOpponent();_owner.Movement.StopVoluntaryMotion();
            _buryRemaining=P0BGameplayTuning.Current.CatBuryDuration;BuryStarts++;FaceSource();
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=16,Position=_buryPoint,Duration=_buryRemaining});return true;
        }
        private void FaceSource()
        {
            if(!_owner.Body||_owner.Body.isKinematic)return;var direction=Vector3.ProjectOnPlane(_buryPoint-transform.position,Vector3.up);
            if(direction.sqrMagnitude>.001f)_owner.Body.MoveRotation(Quaternion.LookRotation(direction));
        }
        public void TickBury(float dt)
        {
            if(!IsBurying)return;
            if(!_owner.IsAlive||_owner.IsCarried||_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Sleep)||_owner.HasStatus(EAnimalStatus.Stuck)||_owner.HasStatus(EAnimalStatus.Thrown)||_owner.HasStatus(EAnimalStatus.Slipping))
            {CancelBury();return;}
            _buryRemaining=Mathf.Max(0,_buryRemaining-dt);FaceSource();
            if(_buryRemaining>.00001f)return;
            _buryRemaining=0;var point=_buryPoint;bool buriedRealZone=_buryZone;if(_buryZone){point=_buryZone.transform.position;_buryZone.Bury();}_buryZone=null;BuryCompletions++;
            if(buriedRealZone)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=_owner.EntityId,Kind=EComedyMetric.CatBuried,Value=1});
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=18,Position=point,Duration=P0BGameplayTuning.Current.CatLitterMoundDuration});
        }
        public void CancelBury()=>CancelBury(true);
        private void CancelBury(bool cue)
        {
            if(!IsBurying)return;_buryRemaining=0;_buryZone=null;BuryInterruptions++;
            if(cue&&_owner)EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=17,Position=transform.position});
        }
        private void Update(){if(!ArenaWorld.IsAuthoritative){_runSkid=Mathf.Max(0,_runSkid-Time.deltaTime);_smugRemaining=Mathf.Max(0,_smugRemaining-Time.deltaTime);_actionAge+=Time.deltaTime;_overload=Mathf.Max(0,_overload-Time.deltaTime);if(IsBurying)_buryRemaining=Mathf.Max(0,_buryRemaining-Time.deltaTime);}}
        public void OnHurt(){_smugRemaining=0;_kickAwaitLanding=false;_owner.SpecialGauge=Mathf.Min(100,_owner.SpecialGauge+P0BGameplayTuning.Current.CatHitGauge);}
        public void StabilizeMotion(){_owner.Movement.ResetControl();if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.up*_owner.Body.linearVelocity.y;}
        public void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!_owner)return;
            TickState(dt);_cooldown-=dt;if(IsBurying){TickBury(dt);return;}var t=P0BGameplayTuning.Current;
            foreach(var other in ArenaWorld.Instance.Animals)if(other!=_owner&&other.IsAlive&&(other.transform.position-transform.position).sqrMagnitude<t.CatThreatRadius*t.CatThreatRadius)
            {_owner.SpecialGauge=Mathf.Min(100,_owner.SpecialGauge+t.CatGaugeRate*dt);break;}
            if(_owner.SpecialGauge>=100&&_owner.CanAct)TryAbility(true);
            if(CatCombatTuning.Current.EnableInstinctSlaps&&_owner.CanAct&&!IsOverloaded&&!IsBurying&&!IsKicking&&!IsLaserChasing&&!_owner.CarriedOpponent&&_owner.HeldItem==null&&_owner.Attack.RemainingCooldown<=0)
            {
                var tune=CatCombatTuning.Current;float reach=_owner.MeleeReach*tune.InstinctReachMultiplier,best=reach*reach;AnimalEntity nearest=null;
                foreach(var other in ArenaWorld.Instance.Animals)
                {
                    if(other==_owner||!other.IsAlive||other.IsCarried||other.IsRestingAtChair)continue;
                    var delta=other.transform.position-transform.position;if(Mathf.Abs(delta.y)>tune.InstinctHeightTolerance)continue;delta.y=0;
                    if(delta.sqrMagnitude>best)continue;best=delta.sqrMagnitude;nearest=other;
                }
                if(nearest){var d=Vector3.ProjectOnPlane(nearest.transform.position-transform.position,Vector3.up);if(d.sqrMagnitude>.001f){transform.rotation=Quaternion.LookRotation(d);_owner.Body.rotation=transform.rotation;}_owner.Attack.TryAttack();}
            }
        }
        public bool TryAbility(bool automatic=false)
        {return automatic?TryHiss():TryFaceKick();}
        private bool TryHiss()
        {
            if(!ArenaWorld.IsAuthoritative)return false;
            if(!_owner.CanAct||_cooldown>0)return false;
            var t=P0BGameplayTuning.Current;_cooldown=t.CatCooldown;_owner.SpecialGauge=0;Bursts++;
            foreach(var other in ArenaWorld.Instance.Animals)
            {
                if(other==_owner||!other.IsAlive||other.IsCarried||(other.transform.position-transform.position).sqrMagnitude>t.CatPulseRadius*t.CatPulseRadius)continue;
                _pulse.Reset(_owner,other,0,0,EDamageTag.Physical|EDamageTag.CardEffect,other.transform.position-transform.position,t.CatPulseForce);_pulse.StatusToApply=EAnimalStatus.Stun;_pulse.StatusDuration=t.CatPulseStun;_pulse.CanBeBlocked=false;DamagePipeline.Resolve(_pulse);
            }
            foreach(var item in ArenaWorld.Instance.Items)if(item&&item.IsFlying&&(item.transform.position-transform.position).sqrMagnitude<t.CatPulseRadius*t.CatPulseRadius)
            {var outwards=(item.transform.position-transform.position).normalized;if(Vector3.Dot(item.Body.linearVelocity,outwards)<0)item.LaunchCharged(_owner,outwards*Mathf.Max(12,item.Body.linearVelocity.magnitude)+Vector3.up*2,item.ChargeTier,item.ChargePowerMultiplier);}
            _owner.Body.AddForce(-transform.forward*t.CatRecoil,ForceMode.Impulse);_owner.Movement.Hop(AnimalComedyMotionTuning.Current.CatHopSpeed);_owner.Movement.LoseControl(.2f);
            ArenaVisuals.Ring(transform.position,t.CatPulseRadius,Color.cyan,.3f);AnimalEffects.Cue(_owner,2,"哈——!",.5f);return true;
        }
    }
}
