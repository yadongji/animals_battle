using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
namespace ArenaAnimals.Combat
{
    // Authority-only motors; the client consumes these values without simulating them.
    public sealed class ItemBattleBatch2Actor:MonoBehaviour
    {
        private AnimalEntity _owner;private Collider[] _colliders;private bool[] _enabled;private bool _savedKinematic,_savedGravity,_captured;
        private readonly float[] _carHitUntil=new float[6];private float _clock;private bool _hidVisual,_visualWasActive;
        public float NettedRemaining{get;private set;}public Vector3 NetCenter{get;private set;}
        public float CarRemaining{get;private set;}public Vector3 DriveDirection{get;private set;}=Vector3.forward;
        public int SnowDriverId{get;private set;}public float SnowRemaining{get;private set;}
        public bool IsConfined=>NettedRemaining>0||SnowDriverId!=0;
        public float SnowRadius=>Mathf.Lerp(ItemBattleTuning.Current.SnowMinRadius,ItemBattleTuning.Current.SnowMaxRadius,1-SnowRemaining/Mathf.Max(.1f,ItemBattleTuning.Current.SnowDuration));
        public void Initialize(AnimalEntity owner){_owner=owner;_colliders=GetComponents<Collider>();_enabled=new bool[_colliders.Length];}
        internal void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative)return;_clock+=dt;NettedRemaining=Mathf.Max(0,NettedRemaining-dt);
            if(!_owner.IsAlive||_owner.IsCarried){CarRemaining=0;ReleaseSnow();return;}
            if(CarRemaining>0){if(CarRemaining<=dt)BreakCar();else CarRemaining-=dt;}
        }
        internal void BindNet(Vector3 center,float remaining)
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.IsAlive||_owner.IsCarried||_owner.IsInvulnerable||SnowDriverId!=0)return;
            bool entering=NettedRemaining<=0;BreakCar();NettedRemaining=Mathf.Max(NettedRemaining,remaining);NetCenter=center;
            if(entering){_owner.Carry.InterruptCharge();_owner.Movement.ResetControl();AnimalBeetlePassiveComp.DetachFor(_owner,false);_owner.Cat?.InterruptMotion();_owner.Seagull?.Cancel();}
        }
        internal bool BeginCar(Vector3 direction)
        {if(IsConfined||CarRemaining>0)return false;_owner.Carry.DropAll();DriveDirection=direction;CarRemaining=ItemBattleTuning.Current.CarDuration;_owner.Movement.ResetControl();return true;}
        internal void BreakCar()
        {
            if(CarRemaining<=0)return;CarRemaining=0;_owner.Movement.ResetControl();
            if(_owner.IsAlive){AnimalEffects.Cue(_owner,112,"翻车啦!",.65f);ItemBattleWorldController.FindHost()?.CarDebris(_owner.transform.position);}
        }
        // true consumes a frontal melee contact before damage/control reaches any hooks.
        internal bool BeforeHit(DamageContext hit)
        {
            if(CarRemaining<=0||hit.RawDamage<=0&&hit.KnockbackForce<=0&&hit.StatusToApply==EAnimalStatus.Normal)return false;
            if(hit.IsMelee&&hit.Attacker)
            {
                var to=Vector3.ProjectOnPlane(hit.Attacker.transform.position-_owner.transform.position,Vector3.up).normalized;
                if(Vector3.Dot(to,DriveDirection)>=Mathf.Cos(ItemBattleTuning.Current.CarFrontHalfAngle*Mathf.Deg2Rad))return true;
            }
            // Floor/wall environmental contacts do not count as projectile counters.
            if(hit.IsMelee||hit.ItemConfigId!=0||hit.FeedbackKind==EHitFeedbackKind.Item)BreakCar();return false;
        }
        internal bool BeginSnow(int driverId,float remaining)
        {
            if(_captured||!_owner.IsAlive||_owner.IsCarried||_owner.IsInvulnerable)return false;
            BreakCar();NettedRemaining=0;_owner.Carry.DropAll();AnimalBeetlePassiveComp.DetachFor(_owner,false);_owner.Cat?.InterruptMotion();_owner.Seagull?.Cancel();_owner.RestChair?.Leave();
            SnowDriverId=driverId;SnowRemaining=remaining;_savedKinematic=_owner.Body.isKinematic;_savedGravity=_owner.Body.useGravity;
            if(!_owner.Body.isKinematic){_owner.Body.linearVelocity=Vector3.zero;_owner.Body.angularVelocity=Vector3.zero;}
            _owner.Body.isKinematic=true;_owner.Body.useGravity=false;
            for(int i=0;i<_colliders.Length;i++){_enabled[i]=_colliders[i].enabled;_colliders[i].enabled=false;}_captured=true;return true;
        }
        internal void MoveSnow(Vector3 point,float remaining){SnowRemaining=remaining;_owner.Body.position=point;_owner.transform.position=point;}
        internal void ReleaseSnow()
        {
            SnowDriverId=0;SnowRemaining=0;if(!_captured)return;_captured=false;
            if(_owner&&_owner.IsAlive&&!_owner.IsRestingSpectator&&!_owner.IsCarried){_owner.Body.isKinematic=_savedKinematic;_owner.Body.useGravity=_savedGravity;for(int i=0;i<_colliders.Length;i++)if(_colliders[i])_colliders[i].enabled=_enabled[i];_owner.Movement.ResetControl();}
        }
        internal void SetDirection(Vector3 direction)=>DriveDirection=direction;
        internal bool PhysicsDrive(Vector2 input,float dt)
        {
            if(!ArenaWorld.IsAuthoritative)return false;
            if(NettedRemaining>0)
            {
                var goal=NetCenter+new Vector3(Mathf.Sin(_owner.EntityId*2.4f),0,Mathf.Cos(_owner.EntityId*2.4f))*.26f;
                var delta=Vector3.ProjectOnPlane(goal-_owner.transform.position,Vector3.up);
                if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=Vector3.ClampMagnitude(delta*6,ItemBattleTuning.Current.NetPullSpeed)+Vector3.up*_owner.Body.linearVelocity.y;return true;
            }
            if(SnowDriverId!=0){if(SnowDriverId==_owner.EntityId)Steer(input,ItemBattleTuning.Current.SnowTurnRate,dt);return true;}
            if(CarRemaining<=0)return false;var t=ItemBattleTuning.Current;Steer(input,t.CarTurnRate,dt);
            _owner.transform.rotation=Quaternion.LookRotation(DriveDirection);
            if(!_owner.Body.isKinematic)_owner.Body.linearVelocity=DriveDirection*t.CarSpeed*_owner.ActiveProp.SpeedMultiplier+Vector3.up*_owner.Body.linearVelocity.y;
            foreach(var other in ArenaWorld.Instance.Animals)
            {
                if(!other||other==_owner||!other.IsAlive||other.IsCarried||other.IsInvulnerable||other.EntityId>5||other.EntityId<1||_carHitUntil[other.EntityId]>_clock)continue;
                var delta=other.transform.position-_owner.transform.position;
                if(Mathf.Abs(delta.y)>1.7f||Vector3.ProjectOnPlane(delta,Vector3.up).magnitude>_owner.CollisionRadius+other.CollisionRadius+.55f||Vector3.Dot(delta.normalized,DriveDirection)<.25f)continue;
                _carHitUntil[other.EntityId]=_clock+t.CarHitCooldown;other.ActiveProp.ResolveHit(_owner,2508,t.CarDamage,t.CarForce,delta);
            }
            return true;
        }
        private void Steer(Vector2 input,float rate,float dt)
        {if(input.sqrMagnitude>.01f){float yaw=Mathf.Atan2(DriveDirection.x,DriveDirection.z)*Mathf.Rad2Deg;float target=Mathf.Atan2(input.x,input.y)*Mathf.Rad2Deg;DriveDirection=Quaternion.Euler(0,Mathf.MoveTowardsAngle(yaw,target,Mathf.Max(0,rate)*dt),0)*Vector3.forward;}}
        internal void WriteSnapshot(ref EntitySnapshot s){s.NettedRemaining=NettedRemaining;s.NetCenter=NetCenter;s.BumperRemaining=CarRemaining;s.PropDriveDirection=DriveDirection;s.SnowDriverId=SnowDriverId;s.SnowRemaining=SnowRemaining;}
        internal void ApplyRemote(EntitySnapshot s){NettedRemaining=s.NettedRemaining;NetCenter=s.NetCenter;CarRemaining=s.BumperRemaining;DriveDirection=s.PropDriveDirection;SnowDriverId=s.SnowDriverId;SnowRemaining=s.SnowRemaining;}
        private void LateUpdate(){if(_owner&&_owner.VisualRig&&_owner.VisualRig.VisualRoot){var visual=_owner.VisualRig.VisualRoot.gameObject;if(SnowDriverId!=0&&!_hidVisual){_visualWasActive=visual.activeSelf;_hidVisual=true;visual.SetActive(false);}else if(SnowDriverId==0&&_hidVisual){_hidVisual=false;visual.SetActive(_visualWasActive);}}}
        private void OnDisable(){if(ArenaWorld.IsAuthoritative)ReleaseSnow();}
    }
}
