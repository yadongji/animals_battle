using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed partial class AnimalBeetlePassiveComp
    {
        public const int PounceWindupCue=117,PounceLaunchCue=118,PounceMissCue=119;
        private byte _pouncePhase;private float _pounceRemaining;private Vector3 _pounceDirection;
        private readonly DamageContext _pounceHit=new();
        public bool IsPouncing=>_pouncePhase!=0;
        public bool IsPounceDashing=>_pouncePhase==2;
        public byte PouncePhase=>_pouncePhase;
        public float PounceRemaining=>Mathf.Max(0,_pounceRemaining);
        public Vector3 PounceDirection=>_pounceDirection;
        private void BeginPounce()
        {
            var t=AllStarCombatTuning.Current;_owner.Carry.InterruptCharge();_owner.Movement.StopVoluntaryMotion();
            _pounceDirection=Vector3.ProjectOnPlane(_owner.transform.forward,Vector3.up).normalized;
            if(_pounceDirection.sqrMagnitude<.01f)_pounceDirection=Vector3.forward;
            _cooldown=t.PounceCooldown;_pouncePhase=1;_pounceRemaining=t.PounceWindup;
            AnimalEffects.Cue(_owner,PounceWindupCue,"",_pounceRemaining);
        }
        private void TickPounce(float dt)
        {
            if(!IsPouncing)return;
            if(!_owner.IsAlive||_owner.IsCarried||_owner.IsRestingAtChair||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Sleep)||_owner.HasStatus(EAnimalStatus.Thrown)||_owner.HasStatus(EAnimalStatus.Slipping)||_owner.ActiveProp.BlocksMovement||_owner.ActiveProp.TaserRemaining>0){CancelPounce();return;}
            _pounceRemaining=Mathf.Max(0,_pounceRemaining-dt);if(_pounceRemaining>0)return;
            if(_pouncePhase==1)
            {
                _pouncePhase=2;_pounceRemaining=AllStarCombatTuning.Current.PounceDuration;
                if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=_pounceDirection*AllStarCombatTuning.Current.PounceSpeed+Vector3.up*AllStarCombatTuning.Current.PounceJumpLift;
                AnimalEffects.Cue(_owner,PounceLaunchCue,"",_pounceRemaining);
            }
            else if(_pouncePhase==2)MissPounce();else CancelPounce();
        }
        internal bool PhysicsPounce(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||!IsPouncing)return false;
            if(_owner.Body.isKinematic){CancelPounce();return false;}
            _owner.Body.rotation=Quaternion.LookRotation(_pounceDirection);
            if(_pouncePhase!=2){_owner.Body.linearVelocity=Vector3.up*Mathf.Min(0,_owner.Body.linearVelocity.y);return true;}
            var t=AllStarCombatTuning.Current;float speed=t.PounceSpeed*_owner.ActiveProp.SpeedMultiplier;
            var start=_owner.Body.position;float step=Mathf.Max(0,speed*dt);
            float wallDistance=step;
            bool wall=Physics.SphereCast(start,_owner.CollisionRadius,_pounceDirection,out var hit,step+.025f,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore);
            if(wall)wallDistance=Mathf.Max(0,hit.distance);
            AnimalEntity target=null;float best=wallDistance;
            // Swept horizontal capsules, including initial overlap, ordered before the wall.
            foreach(var other in ArenaWorld.Instance.Animals)
            {
                if(!other||other==_owner||!other.IsAlive||other.IsCarried||other.IsRestingAtChair||other.IsRestingSpectator)continue;
                var delta=other.Body.position-start;if(Mathf.Abs(delta.y)>t.PounceHitHeight)continue;
                var flat=Vector3.ProjectOnPlane(delta,Vector3.up);float along=Vector3.Dot(flat,_pounceDirection);
                float radius=_owner.CollisionRadius+other.CollisionRadius+t.PounceHitPadding;
                float lateral=flat.sqrMagnitude-along*along;
                if(lateral>radius*radius||along<-.15f)continue;
                float entry=Mathf.Max(0,along-Mathf.Sqrt(Mathf.Max(0,radius*radius-lateral)));
                if(entry>best)continue;best=entry;target=other;
            }
            if(target)
            {
                _owner.Body.linearVelocity=Vector3.zero;
                _pounceHit.Reset(_owner,target,0,t.PounceImpactDamage,EDamageTag.Physical,_pounceDirection,0,true);
                _pounceHit.ActionId=21;_pounceHit.FeedbackKind=EHitFeedbackKind.LightMelee;DamagePipeline.Resolve(_pounceHit);
                if(_pounceHit.WasResolved&&!_pounceHit.IsBlocked&&target.IsAlive&&TryBeginBite(target)){CancelPounce();return true;}
                MissPounce();return true;
            }
            if(wall){MissPounce();return true;}
            _owner.Body.linearVelocity=_pounceDirection*speed+Vector3.up*_owner.Body.linearVelocity.y;return true;
        }
        private void MissPounce()
        {
            _pouncePhase=3;_pounceRemaining=AllStarCombatTuning.Current.PounceMissRecovery;
            if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.zero;
            _owner.Movement.LoseControl(_pounceRemaining);AnimalEffects.Cue(_owner,PounceMissCue,"",_pounceRemaining);
        }
        private void CancelPounce(){_pouncePhase=0;_pounceRemaining=0;}
        internal void ApplyRemotePounce(byte phase,float remaining,Vector3 direction)
        {if(ArenaWorld.IsAuthoritative)return;_pouncePhase=phase;_pounceRemaining=remaining;_pounceDirection=direction;}
    }
}
