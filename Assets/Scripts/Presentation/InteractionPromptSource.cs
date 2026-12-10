using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(210)]
    public sealed class InteractionPromptSource:MonoBehaviour
    {
        private AnimalEntity _actor;private IInteractable _candidate;private IThrowableItem _held;private bool _seated;private string _text="";
        private void LateUpdate()=>TickPresentation();
        internal void TickPresentation()
        {
            var world=ArenaWorld.Instance;var actor=world?world.LocalPlayer:null;
            var target=actor&&actor.IsAlive&&world.InCombat?actor.Carry.GetInteractionCandidate():null;
            // The same item policy is evaluated on host actors and snapshot-only proxies.
            if(target is ThrowableItemBase pickup&&!pickup.CanInteract(actor))target=null;
            if(actor&&AnimalBeetlePassiveComp.FindBiter(actor))target=null;
            if(actor&&!ArenaWorld.IsAuthoritative&&actor.ComedyProps&&actor.ComedyProps.PawPose==EPawPose.Opponent)target=null;
            bool seated=actor&&actor.IsRestingAtChair;var held=actor?actor.HeldItem:null;
            // Item prompts are configured once; retain discrete reads for other interactables too.
            if(actor!=_actor||!ReferenceEquals(target,_candidate)||!ReferenceEquals(held,_held)||seated!=_seated)
            {_actor=actor;_candidate=target;_held=held;_seated=seated;_text=target?.PromptText??"";}
            Vector3 head=Vector3.zero;
            if(actor&&actor.VisualRig){var paper=actor.VisualRig.PaperVisual;head=paper&&paper.isActiveAndEnabled&&!paper.Uses3DModel?paper.ComedyHeadPosition:actor.VisualRig.HeadAnchor.position;}
            EventBus.Instance.Publish(new InteractionPromptSnapshot{Visible=target!=null,Text=_text,Position=target?.InteractionPoint??Vector3.zero,PlayerHeadPosition=head,IsPickupCandidate=target is IThrowableItem||target is AnimalEntity});
        }
    }
}
