using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
namespace ArenaAnimals.Combat
{
    // Q inventory and physical statuses. Selection rules stay in Lua; only the host
    // spends charges, resolves damage or drives the rocket's protected flight.
    public sealed class AnimalActivePropComp:MonoBehaviour
    {
        private AnimalEntity _owner,_rocketAttacker;private bool _rocketKinematic,_rocketGravity;private Vector3 _rocketStart;
        internal ArenaAnimals.Presentation.ItemBattleActorPresentation Presentation;
        public ItemBattleBatch2Actor Batch2{get;private set;}
        private readonly DamageContext _hit=new();
        private float _glueExposure,_glueClean;
        public float GlueProtectionRemaining{get;private set;}
        public float GlueExposure=>_glueExposure;
        public int ItemId{get;private set;}public int UsesRemaining{get;private set;}
        public float CooldownRemaining{get;private set;}public float GlueRemaining{get;private set;}
        public float CharredRemaining{get;private set;}public float FrizzedRemaining{get;private set;}
        public float RootedRemaining{get;private set;}public float GlueSlowRemaining{get;private set;}
        public float TaserRemaining{get;private set;}public float RocketRemaining{get;private set;}
        public float WetRemaining{get;private set;}
        public bool IsRocketRiding=>RocketRemaining>0;
        public bool BlocksDodge=>RootedRemaining>0||GlueSlowRemaining>0||IsRocketRiding||(Batch2&&Batch2.IsConfined);
        public bool BlocksMovement=>RootedRemaining>0||IsRocketRiding||(Batch2&&Batch2.IsConfined);
        public float SpeedMultiplier=>BlocksMovement?0:GlueSlowRemaining>0?ItemBattleTuning.Current.GlueSpeedFor(_owner.AnimalConfigId):1;
        public int ActivationCount{get;private set;}
        public void Initialize(AnimalEntity owner){_owner=owner;Batch2=gameObject.AddComponent<ItemBattleBatch2Actor>();Batch2.Initialize(owner);}
        public bool Equip(int itemId)
        {
            if(!ArenaWorld.IsAuthoritative||!_owner||!_owner.IsAlive||!ItemBattleRules.IsProp(itemId))return false;
            ItemId=itemId;UsesRemaining=Mathf.Max(1,ItemBattleTuning.Current.Uses(itemId));CooldownRemaining=0;return true;
        }
        public bool TryUse(Vector3 aim)
            =>TryUseCore(aim,false,default);
        internal bool TryUse(PlayerInputCommand input)=>TryUseCore(input.AimDirection,input.HasAimPoint,input.AimWorldPoint);
        private bool TryUseCore(Vector3 aim,bool hasPoint,Vector3 aimPoint)
        {
            var world=ArenaWorld.Instance;
            bool gluedBite=_owner&&_owner.Beetle&&_owner.Beetle.IsBiting&&ItemId==2501;
            if(!ArenaWorld.IsAuthoritative||!world||!world.InCombat||!_owner||!_owner.IsAlive||_owner.IsCarried||_owner.IsRestingAtChair||IsRocketRiding||(!_owner.CanAct&&!gluedBite)||UsesRemaining<=0||CooldownRemaining>0)return false;
            if(!float.IsFinite(aim.x)||!float.IsFinite(aim.y)||!float.IsFinite(aim.z))return false;
            aim=Vector3.ProjectOnPlane(aim,Vector3.up).normalized;if(aim.sqrMagnitude<.01f)aim=Vector3.ProjectOnPlane(_owner.transform.forward,Vector3.up).normalized;
            if(hasPoint&&(!float.IsFinite(aimPoint.x)||!float.IsFinite(aimPoint.y)||!float.IsFinite(aimPoint.z)))return false;
            var system=ItemBattleWorldController.FindHost();if(!system||!system.TryUse(_owner,ItemId,aim,hasPoint,aimPoint))return false;
            ItemBattleWorldController.RevealFromBush(_owner.EntityId);
            UsesRemaining--;CooldownRemaining=ItemBattleTuning.Current.Cooldown(ItemId);ActivationCount++;return true;
        }
        public void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative)return;
            Batch2.Tick(dt);
            CooldownRemaining=Mathf.Max(0,CooldownRemaining-dt);GlueRemaining=Mathf.Max(0,GlueRemaining-dt);
            CharredRemaining=Mathf.Max(0,CharredRemaining-dt);FrizzedRemaining=Mathf.Max(0,FrizzedRemaining-dt);
            RootedRemaining=Mathf.Max(0,RootedRemaining-dt);TickAdhesion(dt);TaserRemaining=Mathf.Max(0,TaserRemaining-dt);WetRemaining=Mathf.Max(0,WetRemaining-dt);
            if(!_owner.IsAlive||_owner.IsCarried){CancelRocket();return;}
            if(GlueRemaining>0)TickContactGlue();
            if(IsRocketRiding)
            {
                RocketRemaining=Mathf.Max(0,RocketRemaining-dt);var t=ItemBattleTuning.Current;
                float p=1-RocketRemaining/Mathf.Max(.05f,t.RocketLiftDuration);
                var point=_rocketStart+Vector3.up*(Mathf.Sin(p*Mathf.PI*.5f)*t.RocketHeight);
                _owner.Body.position=point;_owner.transform.position=point;
                if(RocketRemaining<=0)
                {
                    var apex=_owner.Body.position; // HP may seat a lethal victim on the bench.
                    RestoreRocketBody();ApplyCharred(t.RocketCharredDuration);ResolveHit(_rocketAttacker,2503,t.RocketDamage,0,Vector3.up);
                    ItemBattleWorldController.FindHost()?.PlayFirework(apex,_rocketAttacker);
                    EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=103,Position=apex,Duration=.75f,Text=""});
                    if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.down*2;
                }
            }
        }
        public void ApplyGlue(){GlueRemaining=ItemBattleTuning.Current.GlueDuration;_owner.Beetle?.RefreshGlueRequirement();}
        public void ApplySlow(float seconds)
        {
            if(!ArenaWorld.IsAuthoritative||seconds<=0||GlueProtectionRemaining>0)return;
            float budget=Mathf.Max(0,ItemBattleTuning.Current.GlueSlowMaxDuration-_glueExposure);
            GlueSlowRemaining=Mathf.Max(GlueSlowRemaining,Mathf.Min(seconds,budget));_glueClean=0;
        }
        private void TickAdhesion(float dt)
        {
            if(GlueProtectionRemaining>0){GlueProtectionRemaining=Mathf.Max(0,GlueProtectionRemaining-dt);GlueSlowRemaining=0;if(GlueProtectionRemaining<=0){_glueExposure=0;_glueClean=0;}return;}
            var t=ItemBattleTuning.Current;float active=Mathf.Min(Mathf.Max(0,dt),GlueSlowRemaining);_glueExposure+=active;GlueSlowRemaining=Mathf.Max(0,GlueSlowRemaining-dt);
            if(_glueExposure>=Mathf.Max(.01f,t.GlueSlowMaxDuration)-.0001f){_glueExposure=t.GlueSlowMaxDuration;GlueSlowRemaining=0;GlueProtectionRemaining=Mathf.Max(0,t.GlueUnstickDuration-Mathf.Max(0,dt-active));_glueClean=0;if(GlueProtectionRemaining<=0)_glueExposure=0;}
            else if(GlueSlowRemaining<=0){_glueClean+=Mathf.Max(0,dt-active);if(_glueClean>=t.GlueUnstickDuration)_glueExposure=0;}
        }
        private void TickContactGlue()
        {
            var world=ArenaWorld.Instance;if(!world||!world.InCombat)return;var t=ItemBattleTuning.Current;
            foreach(var other in world.Animals){if(!other||other==_owner||!other.IsAlive||other.IsCarried||other.IsRestingAtChair)continue;var delta=other.transform.position-_owner.transform.position;float reach=_owner.CollisionRadius+other.CollisionRadius+t.GlueContactPadding;if(Mathf.Abs(delta.y)<=t.GlueContactHeight&&Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude<=reach*reach)other.ActiveProp.ApplySlow(t.GlueSlowPulse);}
        }
        public void ApplyRoot(float seconds){RootedRemaining=Mathf.Max(RootedRemaining,seconds);_owner.Carry.InterruptCharge();_owner.Movement.ResetControl();if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.up*_owner.Body.linearVelocity.y;}
        public void ApplyCharred(float seconds){CharredRemaining=Mathf.Max(CharredRemaining,seconds);FrizzedRemaining=Mathf.Max(FrizzedRemaining,seconds);}
        public void ApplyWet(float seconds)
        {
            if(!ArenaWorld.IsAuthoritative||seconds<=0||!_owner||!_owner.IsAlive)return;
            bool fresh=WetRemaining<=.35f;
            WetRemaining=Mathf.Max(WetRemaining,seconds);
            if(fresh)AnimalEffects.Cue(_owner,116,"湿漉漉!",seconds);
        }
        public void ApplyTaser(float seconds){TaserRemaining=Mathf.Max(TaserRemaining,seconds);_owner.Carry.InterruptCharge();_owner.Movement.StopVoluntaryMotion();if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.up*_owner.Body.linearVelocity.y;}
        public bool BeginRocket(AnimalEntity attacker=null)
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.IsAlive||_owner.IsCarried||IsRocketRiding)return false;
            Batch2.BreakCar();Batch2.ReleaseSnow();
            AnimalBeetlePassiveComp.DetachFor(_owner,false);_owner.RestChair?.Leave();_owner.Carry.InterruptCharge();
            _rocketAttacker=attacker;
            _rocketStart=_owner.Body.position;var flat=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(_rocketStart,Vector3.up),Mathf.Max(1,ArenaWorld.Instance.Radius-_owner.CollisionRadius-1));
            _rocketStart=new Vector3(flat.x,Mathf.Max(_owner.StandingHeight,_rocketStart.y),flat.z);
            _rocketKinematic=_owner.Body.isKinematic;_rocketGravity=_owner.Body.useGravity;
            if(!_rocketKinematic){_owner.Body.linearVelocity=Vector3.zero;_owner.Body.angularVelocity=Vector3.zero;}
            _owner.Body.isKinematic=true;_owner.Body.useGravity=false;RocketRemaining=ItemBattleTuning.Current.RocketLiftDuration;
            AnimalEffects.Cue(_owner,102,"",RocketRemaining);return true;
        }
        private void RestoreRocketBody(){_owner.Body.isKinematic=_rocketKinematic;_owner.Body.useGravity=_rocketGravity;}
        private void CancelRocket(){if(!IsRocketRiding)return;RocketRemaining=0;if(_owner&&_owner.IsAlive&&!_owner.IsRestingSpectator)RestoreRocketBody();}
        internal void ResolveHit(AnimalEntity attacker,int id,float damage,float force,Vector3 direction,EAnimalStatus status=EAnimalStatus.Normal,float duration=0)
        {
            _hit.Reset(attacker,_owner,id,damage,EDamageTag.Physical,direction,force);_hit.ActionId=18;_hit.CanBeBlocked=false;
            _hit.FeedbackKind=EHitFeedbackKind.Item;_hit.HitPoint=_owner.VisualRig.HeadAnchor.position;_hit.StatusToApply=status;_hit.StatusDuration=duration;DamagePipeline.Resolve(_hit);
        }
        internal void WriteSnapshot(ref EntitySnapshot s)
        {
            s.ActivePropId=ItemId;s.ActivePropUses=(byte)Mathf.Clamp(UsesRemaining,0,255);s.ActivePropCooldown=CooldownRemaining;
            s.CharredRemaining=CharredRemaining;s.FrizzedRemaining=FrizzedRemaining;s.RootedRemaining=RootedRemaining;s.GlueRemaining=GlueRemaining;s.GlueSlowRemaining=GlueSlowRemaining;s.TaserRemaining=TaserRemaining;s.RocketRemaining=RocketRemaining;
            Batch2.WriteSnapshot(ref s);
        }
        internal void ApplyRemote(EntitySnapshot s)
        {
            ItemId=s.ActivePropId;UsesRemaining=s.ActivePropUses;CooldownRemaining=s.ActivePropCooldown;CharredRemaining=s.CharredRemaining;FrizzedRemaining=s.FrizzedRemaining;
            RootedRemaining=s.RootedRemaining;GlueRemaining=s.GlueRemaining;GlueSlowRemaining=s.GlueSlowRemaining;TaserRemaining=s.TaserRemaining;RocketRemaining=s.RocketRemaining;
            Batch2.ApplyRemote(s);
        }
        private void OnDisable(){if(ArenaWorld.IsAuthoritative)CancelRocket();}
        private void OnDestroy(){if(Presentation)Destroy(Presentation.gameObject);}
    }
}
