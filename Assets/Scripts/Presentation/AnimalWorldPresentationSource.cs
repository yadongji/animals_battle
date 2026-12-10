using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    // Publishes value-only world HUD data after physical/visual transforms; no Lua per-frame calls.
    [DefaultExecutionOrder(200)]
    public sealed class AnimalWorldPresentationSource:MonoBehaviour
    {
        private AnimalEntity _owner;private int _round;private PaperBillboardVisual _paper;
        public Vector3 HeadHudPosition{get;private set;}
        public void Initialize(AnimalEntity owner){_owner=owner;_round=GameEntry.Instance.Match.DraftId;_paper=owner.GetComponentInChildren<PaperBillboardVisual>();}
        private void LateUpdate()
        {
            if(!_owner)return;
            _owner.VisualRig.RefreshAnchors();var head=_owner.VisualRig.HeadAnchor.position+Vector3.up*.06f;
            if(ArenaWorld.Instance)foreach(var item in ArenaWorld.Instance.Items)if(item is DurianItem fruit&&fruit.PinnedTo==_owner)head.y=Mathf.Max(head.y,fruit.VisualTopY+.22f);
            if(_owner.ComedyProps&&_owner.ComedyProps.BrokenChairRemaining>0&&_owner.ComedyProps.CartoonBump)head.y=Mathf.Max(head.y,_owner.ComedyProps.CartoonBump.position.y+.55f*_owner.VisualRig.TotalVisualScale);
            HeadHudPosition=head;
            EventBus.Instance.Publish(new WorldActorPresentationEvent{EntityId=_owner.EntityId,RoundId=_round,Name=_owner.Definition.display_name,
                Hp=_owner.CurrentHp,MaxHp=_owner.MaxHp,Alive=_owner.IsAlive,LastHpBadge=_owner.Roguelike.ShowLastHpBadge&&_owner.CurrentHp<=1.001f,
                ChargeActive=_owner.Carry.IsCharging,Charge=_owner.Carry.ChargeNormalized,ChargeCap=_owner.Carry.ChargeCap,ChargeTier=_owner.Carry.CurrentChargeTier,
                HeadPosition=head,StoredNuts=_owner.Squirrel?_owner.Squirrel.StoredNuts:(byte)0});
        }
        private void OnDisable(){if(_owner)EventBus.Instance.Publish(new WorldActorPresentationEvent{EntityId=_owner.EntityId,RoundId=_round,Alive=false});}
    }
}
