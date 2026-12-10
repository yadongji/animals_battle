using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;
namespace ArenaAnimals.Combat
{
    // The historical component name/API remains for generated xLua wrappers.
    public sealed partial class AnimalBeetlePassiveComp:MonoBehaviour
    {
        private AnimalEntity _owner;private float _cooldown,_noCooldown,_smirk,_rocketDelay=-1;private int _activations;
        public float InflateRemaining=>0;public float CooldownRemaining=>Mathf.Max(0,_cooldown);
        public float SmirkRemaining=>Mathf.Max(0,_smirk);public bool IsInflated=>false;
        public float RocketPending=>Mathf.Max(0,_rocketDelay);public int RocketsFired{get;private set;}
        public float VisualScale=>1;
        public float NoCooldownRemaining=>Mathf.Max(0,_noCooldown);
        public BeetleBall Ball=>null;public float RebuildRemaining=>0;public bool IsRebuilding=>false;public bool HasBall()=>false;
        private static readonly AnimalBeetlePassiveComp[] Biters=new AnimalBeetlePassiveComp[6];
        private AnimalEntity _biteTarget;private float _biteAge,_biteTick,_struggle,_biteShake;private bool _wasKinematic,_hadGravity,_pairIgnored;
        private Collider _biteCollider,_targetCollider;private ArenaAnimals.AI.ArenaAIController _targetAi;
        private readonly DamageContext _biteHit=new(),_releaseHit=new();
        public AnimalEntity BiteTarget=>_biteTarget;public bool IsBiting=>_biteTarget&&BiteTimer>0;
        public float BiteTimer{get;private set;}public int BiteEscapeClicks{get;private set;}public int BiteEscapeRequired{get;private set;}=1;
        private Vector3 _biteLocalDir;private float _biteLocalHeight;
        internal float BiteShake=>_biteShake;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetBiters()=>System.Array.Clear(Biters,0,Biters.Length);
        public void Initialize(AnimalEntity owner){_owner=owner;_biteCollider=owner.GetComponent<Collider>();if(owner.EntityId>0&&owner.EntityId<Biters.Length)Biters[owner.EntityId]=this;gameObject.AddComponent<ArenaAnimals.Presentation.ShibaPouncePresentation>().Initialize(owner);}
        internal static AnimalBeetlePassiveComp FindBiter(AnimalEntity victim)
        {for(int i=1;i<Biters.Length;i++){var b=Biters[i];if(b&&b.IsBiting&&b._biteTarget==victim)return b;}return null;}
        internal static bool ConsumeEscape(AnimalEntity victim,bool countClick=true)
        {bool found=false;for(int i=1;i<Biters.Length;i++){var b=Biters[i];if(!b||!b.IsBiting||b._biteTarget!=victim)continue;found=true;if(countClick&&!(b._targetAi&&b._targetAi.enabled))b.RegisterEscapeClick();}return found;}
        internal static void DetachFor(AnimalEntity actor,bool recoil)
        {for(int i=1;i<Biters.Length;i++){var b=Biters[i];if(b&&b.IsBiting&&(b._owner==actor||b._biteTarget==actor))b.ReleaseBite(recoil);}}
        internal static bool GlueHolds(AnimalEntity actor)
        {for(int i=1;i<Biters.Length;i++){var b=Biters[i];if(b&&b.IsBiting&&b._owner.ActiveProp&&b._owner.ActiveProp.GlueRemaining>0&&(b._owner==actor||b._biteTarget==actor))return true;}return false;}
        internal static void OnResolvedContact(DamageContext hit)
        {
            if(hit.FinalDamage<=0&&hit.KnockbackForce<=0&&!hit.HasVelocityOverride&&hit.StatusToApply==EAnimalStatus.Normal&&!(hit.RawDamage>0&&hit.FeedbackKind!=EHitFeedbackKind.None))return;
            for(int i=1;i<Biters.Length;i++)
            {var b=Biters[i];if(!b||!b.IsBiting||(b._owner.ActiveProp&&b._owner.ActiveProp.GlueRemaining>0))continue;if(hit.Target==b._owner||(hit.Target==b._biteTarget&&hit.Attacker!=b._biteTarget&&!(hit.Attacker==b._owner&&hit.ActionId==16)))b.ReleaseBite(true);}
        }
        internal bool TryBeginBite(AnimalEntity target)
        {
            bool pounceContact=IsPounceDashing&&(_owner.CurrentStatus==EAnimalStatus.Normal||_owner.CurrentStatus==EAnimalStatus.Crushed||_owner.CurrentStatus==EAnimalStatus.Exhausted);
            if(!ArenaWorld.IsAuthoritative||(!_owner.CanAct&&!pounceContact)||IsBiting||!target||target==_owner||!target.IsAlive||target.IsCarried||target.IsRestingAtChair||target.IsRestingSpectator||target.Body.isKinematic)return false;
            _owner.Carry.InterruptCharge();var t=AllStarCombatTuning.Current;_biteTarget=target;_biteAge=_biteTick=_struggle=_biteShake=0;
            BiteTimer=Mathf.Max(.1f,t.BiteDuration);BiteEscapeClicks=0;BiteEscapeRequired=Mathf.Clamp(t.BiteEscapeRequired,1,12);_targetAi=target.GetComponent<ArenaAnimals.AI.ArenaAIController>();
            var contactOffset=_owner.Body.position-target.Body.position;
            var contact=Vector3.ProjectOnPlane(contactOffset,Vector3.up);
            if(contact.sqrMagnitude<.001f)contact=-target.transform.forward;
            _biteLocalDir=Quaternion.Inverse(target.Body.rotation)*contact.normalized;
            _biteLocalHeight=contactOffset.y;
            _wasKinematic=_owner.Body.isKinematic;_hadGravity=_owner.Body.useGravity;_owner.Body.linearVelocity=Vector3.zero;_owner.Body.angularVelocity=Vector3.zero;_owner.Body.isKinematic=true;_owner.Body.useGravity=false;
            _targetCollider=target.GetComponent<Collider>();if(_biteCollider&&_targetCollider){_pairIgnored=Physics.GetIgnoreCollision(_biteCollider,_targetCollider);Physics.IgnoreCollision(_biteCollider,_targetCollider,true);}
            RefreshGlueRequirement();AnimalEffects.Cue(_owner,58,"咬住不放!",.45f);FollowBite();return true;
        }
        private void FollowBite()
        {
            var side=_biteTarget.Body.rotation*_biteLocalDir;float distance=_biteTarget.CollisionRadius+_owner.CollisionRadius*.65f;
            var position=_biteTarget.Body.position+side*distance;position.y=_biteTarget.Body.position.y+_biteLocalHeight;
            if(ArenaWorld.Instance){float radius=Mathf.Max(.5f,ArenaWorld.Instance.Radius-_owner.CollisionRadius-.1f);var flat=Vector3.ProjectOnPlane(position,Vector3.up);if(flat.sqrMagnitude>radius*radius){flat=flat.normalized*radius;position.x=flat.x;position.z=flat.z;}}
            var facing=Vector3.ProjectOnPlane(_biteTarget.Body.position-position,Vector3.up);
            _owner.Body.MovePosition(position);if(facing.sqrMagnitude>.001f)_owner.Body.MoveRotation(Quaternion.LookRotation(facing));
        }
        private void TickBite(float dt)
        {
            RefreshGlueRequirement();
            if(IsBiting&&BiteEscapeClicks>=BiteEscapeRequired){ReleaseBite(true);return;}
            _biteShake=Mathf.Max(0,_biteShake-dt);
            if(!_biteTarget){if(BiteTimer>0)ReleaseBite(false);return;}
            if(!_owner.IsAlive||!_biteTarget.IsAlive||!_biteTarget.isActiveAndEnabled||_owner.IsCarried||_biteTarget.IsCarried||_owner.IsRestingAtChair||_biteTarget.IsRestingAtChair||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat){ReleaseBite(false);return;}
            float elapsed=Mathf.Min(Mathf.Max(0,dt),Mathf.Max(0,AllStarCombatTuning.Current.BiteDuration-_biteAge));_biteAge+=elapsed;
            FollowBite();_struggle+=dt;if(_targetAi&&_targetAi.enabled&&_struggle>=AllStarCombatTuning.Current.BiteAiStruggleInterval){_struggle=0;RegisterEscapeClick();if(!IsBiting)return;}
            var tuning=AllStarCombatTuning.Current;float interval=Mathf.Max(.05f,tuning.BiteTickInterval);_biteTick+=elapsed;
            while(_biteTick+0.00001f>=interval&&IsBiting)
            {
                _biteTick=Mathf.Max(0,_biteTick-interval);var c=_biteHit;
                c.Reset(_owner,_biteTarget,0,tuning.BiteDamageFor(_biteTarget.AnimalConfigId,_biteTarget.Mass),EDamageTag.Physical,_biteTarget.transform.position-_owner.transform.position,0);
                c.ActionId=16;c.CanBeBlocked=false;c.HitPoint=_biteTarget.transform.position;DamagePipeline.Resolve(c);
            }
            if(!IsBiting)return;BiteTimer=Mathf.Max(0,tuning.BiteDuration-_biteAge);if(BiteTimer<=0)ReleaseBite(true);
        }
        private void RegisterEscapeClick()
        {if(!ArenaWorld.IsAuthoritative||!IsBiting)return;RefreshGlueRequirement();BiteEscapeClicks++;_biteShake=.14f;if(BiteEscapeClicks>=BiteEscapeRequired){AnimalEffects.Cue(_biteTarget,59,"甩开狗子!",.5f);ReleaseBite(true);}}
        internal void RefreshGlueRequirement(){if(!ArenaWorld.IsAuthoritative)return;var t=AllStarCombatTuning.Current;BiteEscapeRequired=_owner&&_owner.ActiveProp&&_owner.ActiveProp.GlueRemaining>0?Mathf.Clamp(t.GlueBiteEscapeRequired,3,12):Mathf.Clamp(t.BiteEscapeRequired,1,12);}
        internal void ReleaseBite(bool recoil)
        {
            var target=_biteTarget;bool attached=BiteTimer>0||!ReferenceEquals(target,null);_biteTarget=null;BiteTimer=0;_targetAi=null;
            if(!attached)return;
            if(_biteCollider&&_targetCollider)Physics.IgnoreCollision(_biteCollider,_targetCollider,_pairIgnored);_targetCollider=null;
            if(!_owner||!ArenaWorld.IsAuthoritative)return;
            if(_owner.IsAlive&&!_owner.IsCarried&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator){_owner.Body.isKinematic=_wasKinematic;_owner.Body.useGravity=_hadGravity;
                if(recoil&&target){var c=_releaseHit;c.Reset(target,_owner,0,0,EDamageTag.Physical,_owner.transform.position-target.transform.position,AllStarCombatTuning.Current.BiteReleaseForce);c.ActionId=17;c.CanBeBlocked=false;c.StatusToApply=EAnimalStatus.Stun;c.StatusDuration=AllStarCombatTuning.Current.BiteReleaseStun;DamagePipeline.Resolve(c);}}
        }
        internal void ApplyRemoteBite(AnimalEntity target,float remaining,int clicks,int required)
        {if(ArenaWorld.IsAuthoritative)return;if(clicks!=BiteEscapeClicks)_biteShake=.14f;_biteTarget=target;BiteTimer=Mathf.Max(0,remaining);BiteEscapeClicks=clicks;BiteEscapeRequired=Mathf.Max(1,required);_biteShake=Mathf.Max(0,_biteShake-Time.deltaTime);}
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable(){EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);ReleaseBite(false);CancelPounce();if(_owner&&_owner.EntityId>0&&_owner.EntityId<Biters.Length&&Biters[_owner.EntityId]==this)Biters[_owner.EntityId]=null;}
        private void OnCue(AnimalAbilityCue cue){if(_owner&&cue.EntityId==_owner.EntityId&&cue.Kind==57)ScheduleBambooRocket();}
        public void GrantNoCooldown(float duration){if(!ArenaWorld.IsAuthoritative)return;_noCooldown=Mathf.Max(_noCooldown,duration);_cooldown=0;}
        public void GrowBall(float amount){if(ArenaWorld.IsAuthoritative)_owner.SpecialGauge=Mathf.Min(100,_owner.SpecialGauge+amount*100);}
        public void BreakBall(){} // Retained ABI; the dog never owns or spawns a dung ball.
        public void TickTimers(float dt){_cooldown=Mathf.Max(0,_cooldown-dt);_noCooldown=Mathf.Max(0,_noCooldown-dt);_smirk=Mathf.Max(0,_smirk-dt);}
        public void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative)return;TickBite(dt);TickTimers(dt);TickPounce(dt);
            if(_rocketDelay>=0){_rocketDelay-=dt;if(_rocketDelay<=0){_rocketDelay=-1;FireRocket();}}
        }
        public bool TryAbility()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct||_owner.CarriedOpponent||_cooldown>0||!_owner.Stamina.TrySpend(1))return false;
            BeginPounce();EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=_owner.EntityId,Kind=EComedyMetric.BeetleRapidPush,Value=++_activations});return true;
        }
        public void OnHeavyHit(){if(!ArenaWorld.IsAuthoritative)return;_smirk=AllStarCombatTuning.Current.SmirkDuration;AnimalEffects.Cue(_owner,52,"一点也不疼!",_smirk);}
        public void ScheduleBambooRocket(){if(!ArenaWorld.IsAuthoritative||!_owner.IsAlive)return;_rocketDelay=AllStarCombatTuning.Current.RocketDelay;}
        private void FireRocket()
        {
            if(!_owner.IsAlive||_owner.IsCarried||_owner.Body.isKinematic)return;
            var t=AllStarCombatTuning.Current;var c=_rocketHit;c.Reset(_owner,_owner,2201,0,EDamageTag.Physical,_owner.transform.forward,0);c.CanBeBlocked=false;c.FeedbackKind=EHitFeedbackKind.None;c.HasVelocityOverride=true;c.VelocityOverride=_owner.transform.forward*t.RocketSpeed+Vector3.up*t.RocketUp;c.MotionLockDuration=t.RocketControlLock;DamagePipeline.Resolve(c);RocketsFired++;AnimalEffects.Cue(_owner,53,"",.65f);
        }
        private readonly DamageContext _rocketHit=new();
        public bool TryDemolishNearby()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct)return false;RestChairInteractable nearest=null;float best=AllStarCombatTuning.Current.DemolishReach*AllStarCombatTuning.Current.DemolishReach;
            foreach(var obj in SceneInteractions.Objects)if(obj is RestChairInteractable chair&&chair.CanDemolish){float distance=Vector3.ProjectOnPlane(chair.transform.position-_owner.transform.position,Vector3.up).sqrMagnitude;if(distance<=best){nearest=chair;best=distance;}}
            return nearest&&nearest.Demolish(_owner);
        }
        public void ApplyRemote(float remaining,float smirk,float deflate){_smirk=smirk;}
        public float DeflateRemaining=>0;
        internal void CancelTransientState(){ReleaseBite(false);_noCooldown=_smirk=0;_rocketDelay=-1;CancelPounce();}
        private void LateUpdate(){if(_owner&&_owner.VisualRig)_owner.VisualRig.SetGameplayScale(_owner.GameplayScale*VisualScale);}
        private void FixedUpdate(){if(ArenaWorld.IsAuthoritative&&IsBiting&&(!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat))ReleaseBite(false);}
    }
    public sealed class BeetleBall:MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<BeetleBall> Active=new(32);private static int _nextId;private int _runtimeId;
        private void OnEnable()=>Active.Add(this);private void OnDisable()=>Active.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetActive()=>Active.Clear();
        public static void AppendSnapshots(System.Collections.Generic.List<ArenaAnimals.Network.BeetleBallSnapshot> snapshots)
        {foreach(var ball in Active)if(ball&&ball.Owner&&ball.Owner.IsAlive)snapshots.Add(new ArenaAnimals.Network.BeetleBallSnapshot{RuntimeId=ball._runtimeId,Position=ball.transform.position,Rotation=ball.transform.rotation,Size=ball.Size,Rapid=ball.Owner.Beetle&&ball.Owner.Beetle.NoCooldownRemaining>0});}
        public AnimalEntity Owner{get;private set;}public bool Launched{get;private set;}public float Size{get;private set;}=1;
        public Rigidbody Body{get;private set;}private SphereCollider _collider;private float _life=5;private readonly float[] _hitUntil=new float[6];
        private readonly DamageContext _hit=new();
        public static BeetleBall Create(AnimalEntity owner)
        {
            if(!ArenaWorld.IsAuthoritative)return null; // Client actors never create an independent physical ball.
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="BeetleBall · 立体粪球";ArenaSceneLayers.StampInteractable(go);go.transform.SetParent(ArenaWorld.Instance.InteractableGroup);
            var ball=go.AddComponent<BeetleBall>();ball._runtimeId=++_nextId;ball.Owner=owner;ball._collider=go.GetComponent<SphereCollider>();ball.Body=go.AddComponent<Rigidbody>();ball.Body.mass=6;ball.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;ball.Body.interpolation=RigidbodyInterpolation.Interpolate;
            go.GetComponent<Renderer>().enabled=false;go.AddComponent<ArenaAnimals.Presentation.BeetleBallVisual>().Initialize(owner);
            go.transform.position=owner.transform.position+owner.transform.forward*(owner.CollisionRadius+.8f);ball.Grow(0);
            Physics.IgnoreCollision(ball._collider,owner.GetComponent<Collider>(),true);
            return ball;
        }
        public void Grow(float amount){Size=Mathf.Clamp(Size+amount,1,P0BGameplayTuning.Current.BallMaxScale);transform.localScale=Vector3.one*(1.3f*Size);Body.mass=6*Size;}
        public void Launch(){Launched=true;_life=5;Body.linearVelocity=Owner.transform.forward*P0BGameplayTuning.Current.BallSpeed+Vector3.up*1.5f;AnimalEffects.Cue(Owner,4,"KPI 猛推!",.5f);}
        private void FixedUpdate()
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat)return;
            if(!Owner||!Owner.IsAlive){Break();return;}if(Body.isKinematic)return;
            if(Launched){_life-=Time.fixedDeltaTime;if(_life<=0)Break();return;}
            if(Owner.IsCarried){Break();return;}
            var forward=Owner.Movement.IsMoving?Vector3.ProjectOnPlane(Owner.Body.linearVelocity,Vector3.up).normalized:Owner.transform.forward;
            var desired=Owner.transform.position+forward*(Owner.CollisionRadius+.65f*Size+.15f);desired.y=.65f*Size;
            var v=Vector3.ClampMagnitude((desired-Body.position)*8,15);v.y=Body.linearVelocity.y;Body.linearVelocity=Vector3.Lerp(Body.linearVelocity,v,.4f);
            if(Owner.HasStatus(EAnimalStatus.Slipping))Body.AddForce(Owner.Body.linearVelocity*1.2f,ForceMode.Acceleration);
        }
        private void OnCollisionEnter(Collision collision)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat)return;
            if(collision.collider.CompareTag(ArenaBoundaryComp.WallTag)){Break();return;}
            var item=collision.gameObject.GetComponent<ThrowableItemBase>();if(item&&item.IsFlying){if(item.StaminaThrowCost>=2)Break();return;}
            var target=collision.gameObject.GetComponent<AnimalEntity>();
            if(!target||target==Owner||!target.IsAlive||Time.time<_hitUntil[target.EntityId]||collision.relativeVelocity.magnitude<2)return;
            _hitUntil[target.EntityId]=Time.time+.5f;var t=P0BGameplayTuning.Current;
            _hit.Reset(Owner,target,0,t.BallDamage*Size,EDamageTag.Physical,target.transform.position-transform.position,t.BallKnockback);_hit.HitPoint=collision.GetContact(0).point;DamagePipeline.Resolve(_hit);
        }
        public void Break(){if(!gameObject.activeSelf)return;ArenaVisuals.Ring(transform.position,1.5f,new Color(.9f,.7f,.2f),.3f);gameObject.SetActive(false);Destroy(gameObject);}
    }
}
