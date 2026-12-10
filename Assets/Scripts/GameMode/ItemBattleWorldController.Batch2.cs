using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
namespace ArenaAnimals.GameMode
{
    public sealed partial class ItemBattleWorldController
    {
        private static ItemBattleWorldController _client;
        public static bool SmokeActive
        {
            get{var system=ArenaWorld.IsAuthoritative?FindHost():_client;if(!system||!system.gameObject.activeInHierarchy)return false;for(int i=0;i<system._slots.Length;i++)if(system._slots[i].Active&&system._slots[i].State.Kind==10)return true;return false;}
        }
        // Invoke once at launch, after aim assistance. Natural supply drops never call it.
        public static Vector3 ScatterLaunch(Vector3 velocity)
        {if(!ArenaWorld.IsAuthoritative||!SmokeActive)return velocity;var t=ItemBattleTuning.Current;float angle=Random.Range(t.SmokeMinAngle,t.SmokeMaxAngle)*(Random.value<.5f?-1:1);return Quaternion.AngleAxis(angle,Vector3.up)*velocity;}
        private bool TryUseBatch2(AnimalEntity owner,int id,Vector3 aim)
        {
            var t=ItemBattleTuning.Current;var point=owner.transform.position;Slot slot;
            switch(id)
            {
                case 2506:
                    slot=Rent(id,10,owner,SafeGround(point+aim*2.2f,.2f),aim,t.SmokeDuration);if(slot==null)return false;
                    foreach(var a in ArenaWorld.Instance.Animals)if(a)a.Carry.HideTrajectoryVisuals();AnimalEffects.Cue(owner,110,"浓烟弥漫·瞎胡投!",t.SmokeDuration);return true;
                case 2507:return Rent(id,11,owner,point+aim*(owner.CollisionRadius+.35f),aim,t.NetRange/Mathf.Max(1,t.NetSpeed))!=null;
                case 2508:
                    slot=Rent(id,13,owner,point,aim,t.CarDuration);if(slot==null)return false;
                    if(!owner.ActiveProp.Batch2.BeginCar(aim)){Return(slot);return false;}return true;
                case 2509:
                    if(ActiveCount>30)return false;
                    if(Rent(id,14,owner,point,aim,t.WaterDuration)==null)return false;
                    Rent(id,15,owner,SafeGround(point+aim*(t.WaterRange*.43f),.045f),aim,t.WaterPoolDuration);return true;
                case 2510:
                    slot=Rent(id,16,owner,SafeGround(point,t.SnowMinRadius),aim,t.SnowDuration);if(slot==null)return false;
                    if(!owner.ActiveProp.Batch2.BeginSnow(owner.EntityId,t.SnowDuration)){Return(slot);return false;}
                    owner.ActiveProp.Batch2.SetDirection(aim);return true;
            }
            return false;
        }
        internal void CarDebris(Vector3 point)=>Rent(2508,18,null,point,Vector3.zero,.65f);
        private void NetGroup(Vector3 center,float remaining)
        {
            var t=ItemBattleTuning.Current;
            foreach(var a in ArenaWorld.Instance.Animals)if(a&&a.IsAlive&&!a.IsCarried&&Mathf.Abs(a.transform.position.y-center.y)<2&&Vector3.ProjectOnPlane(a.transform.position-center,Vector3.up).sqrMagnitude<=t.NetRadius*t.NetRadius)a.ActiveProp.Batch2.BindNet(center,remaining);
        }
        private bool TickBatch2(Slot slot,ref ActivePropSnapshot s,float dt)
        {
            var t=ItemBattleTuning.Current;var world=ArenaWorld.Instance;
            if(s.Kind==11)
            {
                float step=t.NetSpeed*dt;var next=s.Position+s.Direction*step;AnimalEntity target=null;float best=1;
                bool wall=Physics.Raycast(s.Position,s.Direction,out var hit,step,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore);if(wall)best=hit.distance/Mathf.Max(.001f,step);
                foreach(var a in world.Animals)
                {
                    if(!a||a==slot.Owner||!a.IsAlive||a.IsCarried||a.IsInvulnerable)continue;
                    var delta=a.transform.position-s.Position;float f=Mathf.Clamp01(Vector3.Dot(delta,s.Direction)/Mathf.Max(.001f,step));
                    if(f<=best&&Vector3.ProjectOnPlane(a.transform.position-Vector3.Lerp(s.Position,next,f),Vector3.up).sqrMagnitude<(a.CollisionRadius+.35f)*(a.CollisionRadius+.35f)&&Mathf.Abs(delta.y)<2){best=f;target=a;}
                }
                s.Position=next;
                if(target||wall||s.Remaining<=0){s.Position=SafeGround(target?target.transform.position:wall?hit.point:next,.10f);s.Kind=12;s.Age=0;s.Remaining=t.NetDuration;NetGroup(s.Position,s.Remaining);AnimalEffects.Cue(slot.Owner,111,"",t.NetDuration);}
            }
            else if(s.Kind==12)NetGroup(s.Position,Mathf.Max(0,s.Remaining));
            else if(s.Kind==13)
            {
                if(!slot.Owner||!slot.Owner.IsAlive||slot.Owner.ActiveProp.Batch2.CarRemaining<=0){Return(slot);return false;}
                s.Position=slot.Owner.transform.position-Vector3.up*slot.Owner.StandingHeight+Vector3.up*.36f;s.Direction=slot.Owner.ActiveProp.Batch2.DriveDirection;s.Rotation=Quaternion.LookRotation(s.Direction);
            }
            else if(s.Kind==14)
            {
                if(!slot.Owner||!slot.Owner.IsAlive||slot.Owner.ActiveProp.Batch2.IsConfined||slot.Owner.HasStatus(EAnimalStatus.Stun)){Return(slot);return false;}
                s.Position=slot.Owner.transform.position;float liveDt=Mathf.Min(dt,Mathf.Max(0,t.WaterDuration-(s.Age-dt)));slot.Pulse+=liveDt;
                // Fixed damage budget even when a slow frame crosses the end of the jet.
                foreach(var a in world.Animals)
                {
                    if(!a||a==slot.Owner||!a.IsAlive||a.IsCarried||a.IsInvulnerable)continue;
                    var delta=a.transform.position-s.Position;var flat=Vector3.ProjectOnPlane(delta,Vector3.up);if(flat.magnitude>t.WaterRange||Mathf.Abs(delta.y)>2||Vector3.Angle(flat,s.Direction)>t.WaterHalfAngle||Physics.Linecast(s.Position,a.transform.position,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore))continue;
                    a.ActiveProp.Batch2.BreakCar();a.ActiveProp.ApplyWet(t.WaterWetDuration);if(!a.Body.isKinematic){a.Movement.LoseControl(t.WaterTick+.04f);a.Body.AddForce(s.Direction*(t.WaterPush*liveDt),ForceMode.VelocityChange);}
                    if(slot.Pulse>=t.WaterTick||s.Remaining<=0)a.ActiveProp.ResolveHit(slot.Owner,2509,t.WaterDamage*Mathf.Min(slot.Pulse,t.WaterDuration)/Mathf.Max(.01f,t.WaterDuration),0,s.Direction);
                }
                if(slot.Pulse>=t.WaterTick||s.Remaining<=0)slot.Pulse=0;
            }
            else if(s.Kind==15)
            {
                foreach(var a in world.Animals)if(a&&a.IsAlive&&!a.IsCarried&&Mathf.Abs(a.transform.position.y-s.Position.y)<1.8f&&Vector3.ProjectOnPlane(a.transform.position-s.Position,Vector3.up).sqrMagnitude<=t.WaterRadius*t.WaterRadius)a.ActiveProp.ApplyWet(t.WaterWetDuration);
            }
            else if(s.Kind==19){slot.ElectricRemaining-=dt;if(slot.ElectricRemaining<=0)s.Kind=15;}
            else if(s.Kind==16)
            {
                if(!slot.Owner||!slot.Owner.IsAlive||slot.Owner.IsCarried||slot.Owner.ActiveProp.Batch2.SnowDriverId!=slot.Owner.EntityId){ExplodeSnow(slot,s,false);Return(slot);return false;}
                var driver=slot.Owner.ActiveProp.Batch2;float radius=Mathf.Lerp(t.SnowMinRadius,t.SnowMaxRadius,Mathf.Clamp01(s.Age/t.SnowDuration));s.Direction=driver.DriveDirection;
                var effects=slot.Owner.ActiveProp;float mobility=effects.RootedRemaining>0||effects.TaserRemaining>0?0:effects.GlueSlowRemaining>0?t.GlueSpeedFor(slot.Owner.AnimalConfigId):1;float distance=t.SnowSpeed*mobility*dt;
                var next=s.Position+s.Direction*distance;next.y=radius;
                bool wall=Physics.SphereCast(new Vector3(s.Position.x,radius,s.Position.z),radius,s.Direction,out _,distance+.025f,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore)||Vector3.ProjectOnPlane(next,Vector3.up).magnitude>world.Radius-radius-.12f;
                if(wall||s.Remaining<=0){ExplodeSnow(slot,s,wall);Return(slot);return false;}
                s.Position=next;s.Rotation=Quaternion.AngleAxis((distance/Mathf.Max(.1f,radius))*Mathf.Rad2Deg*1.65f,Vector3.Cross(Vector3.up,s.Direction))*s.Rotation;
                foreach(var a in world.Animals)
                {
                    if(!a||!a.IsAlive||a.IsCarried)continue;
                    var actor=a.ActiveProp.Batch2;
                    if(actor.SnowDriverId==0&&a!=slot.Owner&&Mathf.Abs(a.transform.position.y-next.y)<radius+1&&Vector3.ProjectOnPlane(a.transform.position-next,Vector3.up).magnitude<=radius+a.CollisionRadius)actor.BeginSnow(slot.Owner.EntityId,s.Remaining);
                    if(actor.SnowDriverId==slot.Owner.EntityId)actor.MoveSnow(next,s.Remaining);
                }
            }
            slot.Root.transform.SetPositionAndRotation(s.Position,s.Rotation);return true;
        }
        private void ExplodeSnow(Slot slot,ActivePropSnapshot s,bool wall)
        {
            var t=ItemBattleTuning.Current;
            foreach(var a in ArenaWorld.Instance.Animals)
            {
                if(!a)continue;bool inside=a.ActiveProp.Batch2.SnowDriverId==s.OwnerId;
                bool nearby=a.IsAlive&&!a.IsCarried&&(a.transform.position-s.Position).sqrMagnitude<=t.SnowBlastRadius*t.SnowBlastRadius;
                if(!inside&&!nearby)continue;
                if(inside){a.ActiveProp.Batch2.ReleaseSnow();if(a.IsAlive){var radial=new Vector3(Mathf.Sin(a.EntityId*2.4f),0,Mathf.Cos(a.EntityId*2.4f));var p=SafeGround(s.Position+radial*1.3f,a.StandingHeight);a.Body.position=p;a.transform.position=p;}}
                if(a.IsAlive)a.ActiveProp.ResolveHit(slot.Owner,2510,t.SnowDamage+t.SnowTimeDamageBonus*Mathf.Clamp01(s.Age/t.SnowDuration)+(wall?t.SnowWallDamageBonus:0),t.SnowForce,a.transform.position-s.Position);
            }
            Rent(2510,17,slot.Owner,s.Position,Vector3.zero,.75f);AnimalEffects.Cue(slot.Owner,114,"",.75f);
        }
        private void ConductWater(AnimalEntity source,Vector3 start,Vector3 direction,AnimalEntity target)
        {
            var t=ItemBattleTuning.Current;float range=target?Vector3.ProjectOnPlane(target.transform.position-start,Vector3.up).magnitude:t.TaserRange;
            if(Physics.Raycast(start,direction,out var wall,range,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore))range=wall.distance;
            for(int i=0;i<_slots.Length;i++)
            {
                var pool=_slots[i];if(!pool.Active||(pool.State.Kind!=15&&pool.State.Kind!=19))continue;
                var center=pool.State.Position;float along=Mathf.Clamp(Vector3.Dot(center-start,direction),0,range);
                bool touched=Vector3.ProjectOnPlane(center-(start+direction*along),Vector3.up).sqrMagnitude<=t.WaterRadius*t.WaterRadius;
                if(target)touched|=Vector3.ProjectOnPlane(target.transform.position-center,Vector3.up).sqrMagnitude<=t.WaterRadius*t.WaterRadius;
                if(!touched||!LuaCombatBridge.ShouldConductItemBattleWater(2502,true))continue;
                pool.State.Kind=19;pool.ElectricRemaining=t.WaterElectricDuration;
                foreach(var a in ArenaWorld.Instance.Animals)if(a&&a.IsAlive&&!a.IsCarried&&!a.IsInvulnerable&&Mathf.Abs(a.transform.position.y-center.y)<2&&Vector3.ProjectOnPlane(a.transform.position-center,Vector3.up).sqrMagnitude<=t.WaterRadius*t.WaterRadius)
                {
                    a.ActiveProp.Batch2.BreakCar();a.ActiveProp.ApplyWet(t.WaterWetDuration);
                    float bonusDmg=t.TaserDamage*(1f+t.WetTaserDamageBonus);
                    if(a!=target)a.ActiveProp.ResolveHit(source,2502,bonusDmg,0,Vector3.zero,EAnimalStatus.Stun,t.WaterElectricDuration);
                    else a.SetStatus(EAnimalStatus.Stun,t.WaterElectricDuration);
                    a.ActiveProp.ApplyTaser(t.WaterElectricDuration);a.ActiveProp.ApplyCharred(t.WaterCharredDuration);
                    AnimalEffects.Cue(a,113,"水电导电 +20%！全员炸毛!",t.WaterElectricDuration);
                }
            }
        }
    }
}
