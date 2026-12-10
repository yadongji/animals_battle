using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    /// <summary>Observe real contacts after the first damaging slam too; never change velocity, material or collision.</summary>
    public sealed class ComedyWallBounceObserver:MonoBehaviour
    {
        private AnimalEntity _owner;private float _nextCue;private int _source,_chain;
        private void Awake()=>_owner=GetComponent<AnimalEntity>();
        private void OnEnable(){EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<OpponentThrownEvent>(OnThrown);}
        private void OnDisable(){EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<OpponentThrownEvent>(OnThrown);}
        private void OnHit(HitFeedbackEvent h){if(_owner&&h.TargetId==_owner.EntityId&&h.HasImpact&&h.Kind!=EHitFeedbackKind.WallSlam&&h.AttackerId!=_owner.EntityId){_source=h.AttackerId;_chain=0;}}
        private void OnThrown(OpponentThrownEvent h){if(_owner&&h.TargetId==_owner.EntityId){_source=h.ThrowerId;_chain=0;}}
        private void OnCollisionEnter(Collision hit)
        {
            if(hit.contactCount>0&&hit.GetContact(0).normal.y>.65f){_chain=0;return;}
            if(!ArenaWorld.IsAuthoritative||!_owner||!_owner.IsAlive||!ArenaWorld.Instance.InCombat||Time.time<_nextCue||
                !hit.collider.CompareTag(ArenaBoundaryComp.WallTag)||hit.relativeVelocity.sqrMagnitude<16)return;
            if(_owner.CurrentStatus==EAnimalStatus.Normal&&_owner.Movement.IsGrounded&&_owner.Body.linearVelocity.y<=.2f)return;
            _nextCue=Time.time+.08f;
            _chain++;if(_source>0)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=_source,TargetId=_owner.EntityId,Kind=EComedyMetric.WallBounce,Value=_chain});
            AnimalEffects.Cue(_owner,12,null,1.8f);
        }
    }
}
