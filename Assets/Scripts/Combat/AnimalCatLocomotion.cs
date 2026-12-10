using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Combat
{
    public sealed partial class AnimalCatPassiveComp
    {
        private float _runTime,_runBlend,_runSkid,_smugRemaining,_kickLandingAge;
        private Vector3 _runSkidVelocity,_runFacing;private bool _kickAwaitLanding;
        public float RunBlend=>_runBlend;public float RunSkidRemaining=>_runSkid;public float SmugRemaining=>_smugRemaining;
        public Vector3 RunFacing=>_runFacing;
        public bool IsRunSkidding=>_runSkid>0;
        public bool IsWheelRunning=>(_runBlend>.85f||(_action==2&&IsLaserChasing))&&!IsRunSkidding&&!IsLaserSkidding;
        public bool IsTrickSmug=>_smugRemaining>0;
        public float RunSpeedMultiplier=>Mathf.Lerp(1,CatCombatTuning.Current.FastSpeedMultiplier,_runBlend);
        public int RunSkids{get;private set;}
        internal void CancelLocomotion(){_runTime=_runBlend=_runSkid=0;_runSkidVelocity=Vector3.zero;}
        internal void ResetLocomotion(){CancelLocomotion();_smugRemaining=0;_kickAwaitLanding=false;_kickLandingAge=0;}
        internal void CelebrateSlap(){if(!IsOverloaded)StartTrickSmug();}
        private void StartTrickSmug()
        {if(!_owner||!_owner.IsAlive)return;_smugRemaining=CatCombatTuning.Current.SmugDuration;AnimalEffects.Cue(_owner,45,null,_smugRemaining);}
        internal void ApplyRemoteLocomotion(float blend,float skid,float smug,Vector3 facing){_runBlend=blend;_runSkid=skid;_smugRemaining=smug;_runFacing=facing;}
        private void TickTrick(float dt)
        {
            _smugRemaining=Mathf.Max(0,_smugRemaining-dt);
            if(DisabledByStatus||IsOverloaded||IsBurying){CancelLocomotion();_kickAwaitLanding=false;return;}
            if(IsKicking||IsLaserChasing)CancelLocomotion();
            if(_kickAwaitLanding){_kickLandingAge+=dt;if(!IsKicking&&_kickLandingAge>.12f&&_owner.Movement.IsGrounded&&_owner.Body.linearVelocity.y<=1){_kickAwaitLanding=false;StartTrickSmug();}}
        }
        internal bool TickLocomotion(Vector2 input,Vector3 velocity,float dt,bool grounded,out Vector3 skidVelocity)
        {
            skidVelocity=velocity;
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||!_owner.CanAct||DisabledByStatus||IsOverloaded||IsBurying||IsKicking||IsLaserChasing||_owner.CarriedOpponent||!grounded||(_owner.StudyStatus&&_owner.StudyStatus.IsWeak))
            {CancelLocomotion();return false;}
            var t=CatCombatTuning.Current;var desired=new Vector3(input.x,0,input.y);
            if(_runSkid<=0&&_runBlend>.85f&&velocity.magnitude>_owner.MoveSpeed*.75f&&(desired.sqrMagnitude<.01f||Vector3.Angle(velocity,desired)>t.RunTurnAngle))
            {_runSkid=t.RunSkidDuration;_runSkidVelocity=velocity;_runFacing=desired.sqrMagnitude>.01f?desired.normalized:_owner.transform.forward;_runTime=_runBlend=0;RunSkids++;AnimalEffects.Cue(_owner,44,null,_runSkid);}
            if(_runSkid>0){_runSkid=Mathf.Max(0,_runSkid-dt);float f=1-_runSkid/Mathf.Max(.01f,t.RunSkidDuration);skidVelocity=_runSkidVelocity*Mathf.Lerp(1,t.SkidEndSpeed,Mathf.SmoothStep(0,1,f));return true;}
            if(input.sqrMagnitude>.04f){_runTime+=dt;_runFacing=desired.normalized;}else _runTime=0;
            _runBlend=Mathf.MoveTowards(_runBlend,_runTime>=t.FastGearDelay?1:0,dt/Mathf.Max(.01f,t.FastGearRamp));return false;
        }
    }
}
