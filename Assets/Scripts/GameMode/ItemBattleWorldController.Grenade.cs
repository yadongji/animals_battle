using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
namespace ArenaAnimals.GameMode
{
    public sealed partial class ItemBattleWorldController
    {
        private readonly RaycastHit[] _grenadeHits=new RaycastHit[12];
        internal Vector3 GrenadeTarget(AnimalEntity owner,Vector3 aim,bool hasPoint,Vector3 point)
        {
            var t=ItemBattleTuning.Current;var origin=Vector3.ProjectOnPlane(owner.transform.position,Vector3.up);
            var delta=hasPoint?Vector3.ProjectOnPlane(point-origin,Vector3.up):aim*t.TntDefaultRange;
            if(delta.sqrMagnitude<.0001f)delta=aim.sqrMagnitude>.001f?aim:Vector3.forward;
            float largest=Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.z));
            float distance=largest>t.TntMaxRange*2?t.TntMaxRange:Mathf.Clamp(delta.magnitude,t.TntMinRange,t.TntMaxRange);
            var direction=ScatterLaunch((delta/Mathf.Max(.000001f,largest)).normalized);
            float safe=Mathf.Max(t.TntMinRange,ArenaWorld.Instance.Radius-.6f);
            var target=Vector3.ClampMagnitude(origin+direction*distance,safe);
            if((target-origin).magnitude<t.TntMinRange)
            {
                var inward=origin.sqrMagnitude>.01f?-origin.normalized:-direction;
                target=Vector3.ClampMagnitude(origin+inward*t.TntMinRange,safe);
            }
            target=origin+Vector3.ClampMagnitude(target-origin,t.TntMaxRange);target.y=t.TntLandingHeight;return target;
        }
        private bool ThrowGrenade(AnimalEntity owner,Vector3 aim,bool hasPoint,Vector3 point)
        {
            int flying=0;for(int i=0;i<_slots.Length;i++)if(_slots[i].Active&&_slots[i].State.Kind==4&&_slots[i].Owner==owner)flying++;if(flying>=3)return false;
            var t=ItemBattleTuning.Current;var target=GrenadeTarget(owner,aim,hasPoint,point);var flat=Vector3.ProjectOnPlane(target-owner.transform.position,Vector3.up);
            var start=owner.transform.position+flat.normalized*.42f+Vector3.up*.6f;
            var horizontal=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(start,Vector3.up),Mathf.Max(1,ArenaWorld.Instance.Radius-.55f));start.x=horizontal.x;start.z=horizontal.z;
            float duration=Mathf.Lerp(t.TntMinFlight,t.TntMaxFlight,Mathf.InverseLerp(t.TntMinRange,t.TntMaxRange,flat.magnitude));
            var slot=Rent(2504,4,owner,start,target,duration);if(slot==null)return false;
            slot.GrenadeStart=start;slot.GrenadeFlight=duration;slot.GrenadeVelocity=(target-start)/duration+Vector3.up*(.5f*t.TntGravity*duration);
            // Kinematic trajectory + swept PhysX contacts: no body can block a walking actor.
            slot.Body.isKinematic=true;slot.Collider.enabled=false;return true;
        }
        private void TickGrenade(Slot slot,ref ActivePropSnapshot state,float dt)
        {
            var t=ItemBattleTuning.Current;float age=Mathf.Min(state.Age,slot.GrenadeFlight);
            var next=slot.GrenadeStart+slot.GrenadeVelocity*age-Vector3.up*(.5f*t.TntGravity*age*age);
            var delta=next-state.Position;float length=delta.magnitude,best=length;bool contact=false;
            if(length>.00001f)
            {
                int count=Physics.SphereCastNonAlloc(state.Position,t.TntHitRadius,delta/length,_grenadeHits,length,(1<<ArenaSceneLayers.LayerCharacter)|(1<<ArenaSceneLayers.LayerArenaWall),QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var hit=_grenadeHits[i];if(hit.distance>best)continue;
                    if(hit.collider.gameObject.layer==ArenaSceneLayers.LayerCharacter)
                    {
                        var actor=hit.collider.GetComponentInParent<AnimalEntity>();if(!actor||!actor.IsAlive||actor.IsCarried)continue;
                        if(actor==slot.Owner)continue; // Its own throw may still hurt the owner in the blast.
                    }
                    best=hit.distance;contact=true;
                }
            }
            state.Position=length>.00001f?state.Position+delta*(best/length):next;slot.Root.transform.position=state.Position;
            if(contact||state.Age>=slot.GrenadeFlight||state.Position.y<=t.TntLandingHeight+.001f)
            {
                Explode(slot.Owner,state.Position);
                // Morph in place, so even a saturated pool always has room for its BOOM.
                state.Kind=8;state.Age=0;state.Remaining=.95f;state.Direction=Vector3.zero;state.Rotation=Quaternion.identity;
            }
        }
    }
}
