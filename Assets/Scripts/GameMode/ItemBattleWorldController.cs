using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.GameMode
{
    // Round-owned, bounded pool. Only Host advances physical gameplay. The client
    // consumes the append-only value snapshot and runs the same visual pool.
    public sealed partial class ItemBattleWorldController:MonoBehaviour
    {
        private sealed class Slot
        {
            public bool Active;public ActivePropSnapshot State;public AnimalEntity Owner;
            public GameObject Root;public Rigidbody Body;public Collider Collider;public ItemBattlePropVisual Visual;
            public Vector3 RemoteTarget;public Quaternion RemoteRotation;
            public float Pulse,ElectricRemaining;public ItemBattleBatch2Visual Batch2Visual;
            public AnimalEntity BallTarget;public int BallStage;public Vector3 BallStart;public float BallDistance;public BasketballProjectileVisual BasketballVisual;
            public Vector3 GrenadeStart,GrenadeVelocity;public float GrenadeFlight;
        }
        private readonly Slot[] _slots=new Slot[32];private bool _visualOnly;private int _nextId;
        private static ItemBattleWorldController _host;
        public int ActiveCount{get{int n=0;for(int i=0;i<_slots.Length;i++)if(_slots[i]!=null&&_slots[i].Active&&_slots[i].State.Kind!=27)n++;return n;}}
        public bool HasActiveTnt{get{for(int i=0;i<_slots.Length;i++)if(_slots[i]!=null&&_slots[i].Active&&_slots[i].State.Kind==4)return true;return false;}}
        internal static bool TntReserved()
        {
            var world=ArenaWorld.Instance;if(world)foreach(var item in world.Items)if(item&&item.ItemConfigId==2504&&item.IsAvailable)return true;
            return false;
        }
        public static ItemBattleWorldController FindHost()=>_host&&_host.gameObject.activeInHierarchy&&ArenaWorld.IsAuthoritative?_host:null;
        public static ItemBattleWorldController Create(Transform parent,bool visualOnly=false)
        {
            var node=new GameObject(visualOnly?"ItemBattle_ClientPool":"ItemBattle_HostPool");node.transform.SetParent(parent,false);ArenaSceneLayers.StampInteractable(node);
            var system=node.AddComponent<ItemBattleWorldController>();system._visualOnly=visualOnly;if(!visualOnly)_host=system;else _client=system;system.Build();return system;
        }
        private void Build()
        {
            var catalog=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
            for(int i=0;i<_slots.Length;i++)
            {
                var go=new GameObject("ActiveProp_Pooled_"+i);go.transform.SetParent(transform,false);ArenaSceneLayers.StampInteractable(go);
                var body=go.AddComponent<Rigidbody>();body.isKinematic=true;body.mass=.7f;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                var col=go.AddComponent<SphereCollider>();col.radius=.27f;col.enabled=false;
                var visual=go.AddComponent<ItemBattlePropVisual>();visual.Initialize(catalog);go.SetActive(false);
                var batch2=go.AddComponent<ItemBattleBatch2Visual>();batch2.Initialize(catalog);
                var basketball=go.AddComponent<BasketballProjectileVisual>();basketball.Initialize();
                _slots[i]=new Slot{Root=go,Body=body,Collider=col,Visual=visual,Batch2Visual=batch2,BasketballVisual=basketball};
            }
            BuildBushes();
        }
        private Slot Rent(int itemId,byte kind,AnimalEntity owner,Vector3 point,Vector3 direction,float duration)
        {
            // Keep legacy gameplay slots at the front; the final three are reserved
            // for persistent bush descriptors and cannot starve gameplay rentals.
            for(int i=kind==27?_slots.Length-3:0;i<(kind==27?_slots.Length:_slots.Length-3);i++)if(!_slots[i].Active)
            {
                var s=_slots[i];s.Active=true;s.Owner=owner;s.Pulse=0;s.ElectricRemaining=0;s.State=new ActivePropSnapshot{RuntimeId=++_nextId,ItemId=itemId,Kind=kind,OwnerId=owner?owner.EntityId:0,Position=point,Direction=direction,Rotation=Quaternion.identity,Remaining=duration};
                s.Body.isKinematic=true;s.Collider.enabled=false;s.Root.transform.SetPositionAndRotation(point,Quaternion.identity);s.Root.SetActive(true);s.Visual.Configure(s.State);return s;
            }
            return null;
        }
        private static void Return(Slot s){s.Active=false;if(!s.Body.isKinematic){s.Body.linearVelocity=Vector3.zero;s.Body.angularVelocity=Vector3.zero;}s.Body.isKinematic=true;s.Collider.enabled=false;s.Root.SetActive(false);s.Owner=null;}
        internal bool TryUse(AnimalEntity owner,int id,Vector3 aim)
            =>TryUse(owner,id,aim,false,default);
        internal bool TryUse(AnimalEntity owner,int id,Vector3 aim,bool hasPoint,Vector3 aimPoint)
        {
            if(_visualOnly||!ArenaWorld.IsAuthoritative||!owner||!owner.IsAlive)return false;
            var t=ItemBattleTuning.Current;var origin=owner.transform.position;
            if(id==2504)return ThrowGrenade(owner,aim,hasPoint,aimPoint);
            if(id==2502||id==2503||id==2507||id==2509)aim=ScatterLaunch(aim);
            if(id>=2506)return TryUseBatch2(owner,id,aim);
            if(id==2501)
            {
                var point=SafeGround(origin+aim*.7f,.08f);if(Rent(id,1,owner,point,aim,t.GluePoolDuration)==null)return false;
                owner.ActiveProp.ApplyGlue();AnimalEffects.Cue(owner,100,"502上胶!",t.GlueDuration);return true;
            }
            if(id==2502)
            {
                var target=AimTarget(owner,aim,t.TaserRange,t.TaserSoftAngle);var endpoint=target?target.VisualRig.HeadAnchor.position:origin+aim*t.TaserRange;
                if(Rent(id,6,owner,origin+Vector3.up*.4f,endpoint,.2f)==null)return false;
                if(target)
                {
                    bool wet=target.ActiveProp.WetRemaining>0f;
                    float dmg=t.TaserDamage*(wet?1f+t.WetTaserDamageBonus:1f);
                    target.ActiveProp.ResolveHit(owner,id,dmg,0,aim,EAnimalStatus.Stun,t.TaserStun);
                    target.ActiveProp.ApplyTaser(t.TaserStun);target.ActiveProp.ApplyCharred(t.TaserCharredDuration);
                    AnimalEffects.Cue(target,101,wet?"湿身导电 +20%!":"滋啦——炸毛了!",t.TaserStun);
                }ConductWater(owner,origin,aim,target);return true;
            }
            if(id==2503)
            {return Rent(id,3,owner,origin+Vector3.up*.4f+aim*(owner.CollisionRadius+.4f),aim,t.RocketRange/Mathf.Max(1,t.RocketSpeed))!=null;}
            if(id==2505)return Rent(id,5,owner,SafeGround(origin+aim*t.TrapPlaceDistance,.08f),aim,t.TrapLifetime)!=null;
            return false;
        }
        private static Vector3 SafeGround(Vector3 p,float height)
        {var flat=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(p,Vector3.up),Mathf.Max(1,ArenaWorld.Instance.Radius-1));return new Vector3(flat.x,height,flat.z);}
        private static AnimalEntity AimTarget(AnimalEntity owner,Vector3 aim,float range,float angle)
        {
            AnimalEntity best=null;float score=float.MaxValue;
            foreach(var a in ArenaWorld.Instance.Animals)
            {
                if(!a||a==owner||!a.IsAlive||a.IsCarried||a.IsRestingAtChair||a.IsInvulnerable||IsHiddenInBush(a.EntityId))continue;
                var delta=Vector3.ProjectOnPlane(a.transform.position-owner.transform.position,Vector3.up);float distance=delta.magnitude;if(distance>range||Mathf.Abs(a.transform.position.y-owner.transform.position.y)>2)continue;
                float turn=Vector3.Angle(aim,delta);if(turn>angle||Physics.Linecast(owner.transform.position,a.transform.position,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore))continue;
                float rank=turn+distance*.2f;if(rank<score){score=rank;best=a;}
            }
            return best;
        }
        private void FixedUpdate(){if(!_visualOnly&&ArenaWorld.IsAuthoritative&&ArenaWorld.Instance)TickWorld(Time.fixedDeltaTime);}
        public void TickWorld(float dt)
        {
            if(_visualOnly||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance)return;
            if(!ArenaWorld.Instance.InCombat){ClearBasketballShots();ClearBushConcealment();return;}var t=ItemBattleTuning.Current;TickBushes(dt);
            for(int i=0;i<_slots.Length;i++)
            {
                var s=_slots[i];if(!s.Active||s.State.Kind==27)continue;var state=s.State;state.Age+=dt;state.Remaining-=dt;
                if(state.Kind>=20&&state.Kind<=26){TickBasketball(s,ref state,dt);if(s.Active)s.State=state;continue;}
                if(state.Kind>=10){if(!TickBatch2(s,ref state,dt))continue;s.State=state;if(state.Remaining<=0)Return(s);continue;}
                if(state.Kind==1)
                {
                    foreach(var a in ArenaWorld.Instance.Animals)if(a&&a!=s.Owner&&a.IsAlive&&!a.IsCarried&&Mathf.Abs(a.transform.position.y-state.Position.y)<1.8f&&Vector3.ProjectOnPlane(a.transform.position-state.Position,Vector3.up).sqrMagnitude<t.GlueRadius*t.GlueRadius)a.ActiveProp.ApplySlow(t.GlueSlowPulse);
                }
                else if(state.Kind==3)
                {
                    float step=t.RocketSpeed*dt;var next=state.Position+state.Direction*step;float best=1;AnimalEntity victim=null;
                    bool wall=Physics.Raycast(state.Position,state.Direction,out var wallHit,step,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore);if(wall)best=wallHit.distance/Mathf.Max(.001f,step);
                    foreach(var a in ArenaWorld.Instance.Animals)
                    {
                        if(!a||a==s.Owner||!a.IsAlive||a.IsCarried||a.IsInvulnerable)continue;
                        var delta=a.transform.position-state.Position;float fraction=Mathf.Clamp01(Vector3.Dot(delta,state.Direction)/Mathf.Max(.001f,step));
                        if(fraction<=best&&(a.transform.position-Vector3.Lerp(state.Position,next,fraction)).sqrMagnitude<Mathf.Pow(a.CollisionRadius+t.RocketHitRadius,2)){best=fraction;victim=a;}
                    }
                    if(victim){victim.ActiveProp.Batch2.BreakCar();victim.ActiveProp.BeginRocket(s.Owner);Return(s);continue;}
                    if(wall){Rent(2503,7,s.Owner,wallHit.point,Vector3.zero,.6f);Return(s);continue;}
                    state.Position=next;s.Root.transform.position=next;
                }
                else if(state.Kind==4)
                {
                    TickGrenade(s,ref state,dt);
                }
                else if(state.Kind==5&&state.Age>=t.TrapArmDelay)
                {
                    AnimalEntity victim=null;foreach(var a in ArenaWorld.Instance.Animals)if(a&&a.IsAlive&&!a.IsCarried&&!a.IsInvulnerable&&Mathf.Abs(a.transform.position.y-state.Position.y)<1.8f&&Vector3.ProjectOnPlane(a.transform.position-state.Position,Vector3.up).sqrMagnitude<=t.TrapRadius*t.TrapRadius){victim=a;break;}
                    if(victim){victim.ActiveProp.ResolveHit(s.Owner,2505,t.TrapDamage,0,Vector3.zero);victim.ActiveProp.ApplyRoot(t.TrapRootDuration);AnimalEffects.Cue(victim,105,"咔嚓！夹住啦!",t.TrapRootDuration);Rent(2505,9,s.Owner,state.Position,state.Direction,.22f);Return(s);continue;}
                }
                s.State=state;if(state.Remaining<=0)Return(s);
            }
        }
        private void Explode(AnimalEntity owner,Vector3 point)
        {
            var t=ItemBattleTuning.Current;
            foreach(var a in ArenaWorld.Instance.Animals)if(a&&a.IsAlive&&!a.IsCarried&&Mathf.Abs(a.transform.position.y-point.y)<2.2f&&Vector3.ProjectOnPlane(a.transform.position-point,Vector3.up).sqrMagnitude<=t.TntRadius*t.TntRadius)
            {a.ActiveProp.ResolveHit(owner,2504,t.TntDamage,t.TntForce,a.transform.position-point);a.ActiveProp.ApplyCharred(t.TntCharredDuration);}
            BurnBushes(point,t.TntRadius);
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=owner?owner.EntityId:0,Kind=104,Position=point,Duration=.95f,Text=""});
        }
        internal void PlayFirework(Vector3 point,AnimalEntity owner){if(!_visualOnly&&ArenaWorld.IsAuthoritative)Rent(2503,7,owner,point,Vector3.zero,.75f);}
        public ActivePropSet Snapshot()
        {
            var set=new ActivePropSet();for(int i=0;i<_slots.Length;i++)if(_slots[i].Active){var state=_slots[i].State;if(state.Kind==4){state.Position=_slots[i].Root.transform.position;state.Rotation=_slots[i].Root.transform.rotation;}set.Set(set.Count++,state);}return set;
        }
        public void ApplyRemote(ActivePropSet set)
        {
            if(!_visualOnly||ArenaWorld.IsAuthoritative)return;
            for(int i=0;i<_slots.Length;i++)
            {
                var s=_slots[i];if(i>=set.Count){if(s.Active)Return(s);continue;}var state=set.Get(i);
                bool changed=!s.Active||s.State.RuntimeId!=state.RuntimeId;s.Active=true;s.State=state;s.Body.isKinematic=true;s.Collider.enabled=false;
                s.RemoteTarget=state.Position;s.RemoteRotation=state.Rotation;if(changed){s.Root.transform.SetPositionAndRotation(state.Position,state.Rotation);s.Root.SetActive(true);s.Visual.Configure(state);}
            }
            ApplyRemoteBushes(set);
        }
        private void LateUpdate(){for(int i=0;i<_slots.Length;i++)if(_slots[i]!=null&&_slots[i].Active){var slot=_slots[i];var s=slot.State;if(_visualOnly){float blend=1-Mathf.Exp(-24*Time.unscaledDeltaTime);slot.Root.transform.SetPositionAndRotation(Vector3.Lerp(slot.Root.transform.position,slot.RemoteTarget,blend),Quaternion.Slerp(slot.Root.transform.rotation,slot.RemoteRotation,blend));s.Position=slot.Root.transform.position;}slot.Visual.TickPresentation(s);slot.Batch2Visual.TickPresentation(s);slot.BasketballVisual.TickPresentation(s);}PresentBushes(Time.unscaledDeltaTime);}
        private void OnDestroy(){if(_host==this)_host=null;if(_client==this)_client=null;}
    }
}
