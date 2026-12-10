using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
namespace ArenaAnimals.GameMode
{
    public sealed partial class ItemBattleWorldController
    {
        // 20: basic shot; 21..23: outgoing combo; 24: bounce back;
        // 25: absorb/cancel return; 26: harmless bounce fade. Existing wire layout is unchanged.
        private readonly DamageContext _basketballHit=new DamageContext();
        public static bool IsBasketballCasting(int entityId)
        {
            var system=ArenaWorld.IsAuthoritative?_host:_client;if(!system)return false;
            for(int i=0;i<system._slots.Length;i++){var s=system._slots[i];if(s!=null&&s.Active&&s.State.OwnerId==entityId&&s.State.Kind>=21&&s.State.Kind<=25)return true;}return false;
        }
        private static Vector3 BallHand(AnimalEntity owner)
        {return owner.transform.position+Vector3.up*.36f+Vector3.ProjectOnPlane(owner.transform.forward,Vector3.up).normalized*(owner.CollisionRadius+.12f);}
        internal bool TryBasketballShot(AnimalEntity owner,bool combo)
        {
            if(_visualOnly||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat||!owner||!owner.CanAct||owner.CarriedOpponent||IsBasketballCasting(owner.EntityId)||combo&&!owner.Stamina.IsFull)return false;
            var t=AllStarCombatTuning.Current;var dir=Vector3.ProjectOnPlane(owner.transform.forward,Vector3.up).normalized;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;dir=ScatterLaunch(dir);
            var s=Rent(2005,combo?(byte)21:(byte)20,owner,BallHand(owner),dir,t.BallShotRange/(combo?t.BallComboSpeed1:t.BallShotSpeed)+.1f);if(s==null)return false;
            if(!combo&&t.BallShotStaminaCost>0&&!owner.Stamina.TrySpend(t.BallShotStaminaCost)){Return(s);return false;}
            s.BallTarget=null;s.BallStage=1;s.BallDistance=0;s.BallStart=s.State.Position;return true;
        }
        internal void CancelBasketballCombo(AnimalEntity owner)
        {
            bool cancelled=false;for(int i=0;i<_slots.Length;i++){var s=_slots[i];if(s.Active&&s.Owner==owner&&s.State.Kind>=21&&s.State.Kind<=25){Return(s);cancelled=true;}}
            if(cancelled&&owner)owner.Stamina.DrainBasketballCombo();
        }
        private void ClearBasketballShots()
        {
            for(int i=0;i<_slots.Length;i++){var s=_slots[i];if(!s.Active||s.State.Kind<20||s.State.Kind>26)continue;var owner=s.Owner;bool combo=s.State.Kind>=21&&s.State.Kind<=25;Return(s);if(combo&&owner)owner.Stamina.DrainBasketballCombo();}
        }
        private static bool CanContinue(AnimalEntity owner)
        {return owner&&owner.IsAlive&&!owner.IsCarried&&!owner.IsRestingAtChair&&owner.CanAct;}
        private void TickBasketball(Slot s,ref ActivePropSnapshot state,float dt)
        {
            var t=AllStarCombatTuning.Current;bool combo=state.Kind>=21&&state.Kind<=25;
            if(combo&&!CanContinue(s.Owner)){var owner=s.Owner;Return(s);if(owner)owner.Stamina.DrainBasketballCombo();return;}
            if(state.Kind==26)
            {
                // 普通左键投篮：无论命中还是被对手闪避，都会像阿狸 Q 一样弧线弹回鸡哥手中！
                float dur=Mathf.Max(.08f,t.BallShotBurstDuration);
                float u=Mathf.Clamp01(state.Age/dur);
                var end=s.Owner&&s.Owner.IsAlive?BallHand(s.Owner):s.BallStart;
                state.Position=Vector3.Lerp(s.BallStart,end,u)+Vector3.up*Mathf.Sin(u*Mathf.PI)*.65f;
                var toEnd=end-state.Position;
                if(toEnd.sqrMagnitude>.0001f)state.Direction=toEnd.normalized;
                if(u>=1f||!s.Owner||!s.Owner.IsAlive)Return(s);
                else s.Root.transform.position=state.Position;
                return;
            }
            if(state.Kind==24||state.Kind==25)
            {
                float u=Mathf.Clamp01(state.Age/Mathf.Max(.01f,t.BallComboReturnDuration));var end=BallHand(s.Owner);
                state.Position=Vector3.Lerp(s.BallStart,end,u)+Vector3.up*Mathf.Sin(u*Mathf.PI)*.8f;state.Direction=(end-state.Position).normalized;
                if(u>=1)
                {
                    if(state.Kind==25||!s.BallTarget||!s.BallTarget.IsAlive||s.BallTarget.IsCarried||s.BallTarget.IsRestingAtChair)
                    {var owner=s.Owner;Return(s);owner.Stamina.DrainBasketballCombo();return;}
                    s.BallStage++;state.Kind=(byte)(20+s.BallStage);state.Position=end;state.Age=0;s.BallDistance=0;
                    // 第 2、3 段铁山靠抽球：锁定第 1 球命中的目标，确保后两击必中打满三连！
                    var aimVec=Vector3.ProjectOnPlane(s.BallTarget.transform.position-end,Vector3.up);
                    state.Direction=aimVec.sqrMagnitude>.0001f?aimVec.normalized:Vector3.forward;
                    state.Remaining=Mathf.Max(1.6f,24f/(s.BallStage==2?t.BallComboSpeed2:t.BallComboSpeed3));
                    s.Owner.Seagull.TriggerRoosterFootKick(s.BallStage);
                }
                s.Root.transform.position=state.Position;return;
            }
            bool lockedHoming=combo&&s.BallStage>=2;
            if(lockedHoming)
            {
                if(!s.BallTarget||!s.BallTarget.IsAlive||s.BallTarget.IsCarried||s.BallTarget.IsRestingAtChair||s.BallTarget.IsInvulnerable)
                {
                    s.BallStart=state.Position;state.Age=0;state.Kind=25;state.Remaining=t.BallComboReturnDuration;
                    s.Root.transform.position=state.Position;return;
                }
                var toTarget=Vector3.ProjectOnPlane(s.BallTarget.transform.position-state.Position,Vector3.up);
                if(toTarget.sqrMagnitude>.0001f)state.Direction=toTarget.normalized;
            }
            float speed=!combo?t.BallShotSpeed:s.BallStage==1?t.BallComboSpeed1:s.BallStage==2?t.BallComboSpeed2:t.BallComboSpeed3;
            float maxDist=lockedHoming?24f:t.BallShotRange;
            float step=Mathf.Min(speed*dt,Mathf.Max(0,maxDist-s.BallDistance));var next=state.Position+state.Direction*step;
            RaycastHit hit=default;
            bool wall=!lockedHoming&&Physics.SphereCast(state.Position,t.BallShotRadius,state.Direction,out hit,step,1<<ArenaSceneLayers.LayerArenaWall,QueryTriggerInteraction.Ignore);
            float best=wall?hit.distance/Mathf.Max(.0001f,step):1;AnimalEntity victim=null;
            if(lockedHoming&&s.BallTarget)
            {
                var center=s.BallTarget.transform.position+Vector3.up*.3f;
                float f=Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(center-state.Position,Vector3.up),state.Direction)/Mathf.Max(.0001f,step));
                var p=Vector3.Lerp(state.Position,next,f);
                float radius=s.BallTarget.CollisionRadius+t.BallShotRadius+.15f;
                if(Vector3.ProjectOnPlane(center-p,Vector3.up).sqrMagnitude<=radius*radius){best=f;victim=s.BallTarget;}
            }
            else
            {
                foreach(var a in ArenaWorld.Instance.Animals)
                {
                    if(!a||a==s.Owner||!a.IsAlive||a.IsCarried||a.IsRestingAtChair||a.IsInvulnerable)continue;
                    var center=a.transform.position+Vector3.up*.3f;float f=Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(center-state.Position,Vector3.up),state.Direction)/Mathf.Max(.0001f,step));var p=Vector3.Lerp(state.Position,next,f);
                    float radius=a.CollisionRadius+t.BallShotRadius;
                    if(f<=best&&Mathf.Abs(center.y-p.y)<=1.8f&&Vector3.ProjectOnPlane(center-p,Vector3.up).sqrMagnitude<=radius*radius){best=f;victim=a;}
                }
            }
            s.BallDistance+=step;state.Position=Vector3.Lerp(state.Position,next,best);s.Root.transform.position=state.Position;
            if(victim)
            {
                float damage=!combo?t.BallShotDamage:s.BallStage==1?t.BallComboDamage1:s.BallStage==2?t.BallComboDamage2:t.BallComboDamage3;
                bool final=combo&&s.BallStage==3;
                _basketballHit.Reset(s.Owner,victim,2005,damage,EDamageTag.Physical,state.Direction,final?t.BallComboFinisherForce:combo?t.BallComboForce:t.BallShotForce,false);
                _basketballHit.ActionId=22;_basketballHit.FeedbackKind=final?EHitFeedbackKind.HeavyMelee:EHitFeedbackKind.Item;_basketballHit.ComboIndex=combo?s.BallStage:0;_basketballHit.HitPoint=state.Position;
                if(final){_basketballHit.StatusToApply=EAnimalStatus.Stun;_basketballHit.StatusDuration=t.BallComboFinisherStun;}
                DamagePipeline.Resolve(_basketballHit);s.BallTarget=victim;
            }
            if(victim||wall||s.BallDistance>=maxDist-.001f||state.Remaining<=0)
            {
                s.BallStart=state.Position;state.Age=0;state.Kind=!combo?(byte)26:victim&&s.BallStage<3?(byte)24:(byte)25;
                state.Remaining=combo?t.BallComboReturnDuration:t.BallShotBurstDuration;
            }
        }
    }
}
