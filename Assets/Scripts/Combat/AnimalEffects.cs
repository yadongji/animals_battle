using UnityEngine;
using ArenaAnimals.Core;
namespace ArenaAnimals.Combat
{
    public static class AnimalEffects
    {
        public static void Action(AnimalEntity actor,int action)
        {var c=new DamageContext();c.Reset(actor,actor,0,0,EDamageTag.None,Vector3.zero,0);c.ActionId=action;c.CanBeBlocked=false;c.FeedbackKind=EHitFeedbackKind.None;DamagePipeline.Resolve(c);}
        public static void Status(AnimalEntity actor,EAnimalStatus status,float seconds)
        {var c=new DamageContext();c.Reset(null,actor,0,0,EDamageTag.CardEffect,Vector3.zero,0);c.StatusToApply=status;c.StatusDuration=seconds;c.CanBeBlocked=false;DamagePipeline.Resolve(c);}
        public static void Cue(AnimalEntity actor,int kind,string text,float duration=.6f)=>EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=actor.EntityId,Kind=kind,Text=text,Duration=duration,Position=actor.VisualRig.HeadAnchor.position});
    }
}
