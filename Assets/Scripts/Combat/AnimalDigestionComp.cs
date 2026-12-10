using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    /// <summary>Physical burp impulse only. Lua owns affinity, interruption, reward and the one-second timer.</summary>
    public sealed class AnimalDigestionComp:MonoBehaviour
    {
        private AnimalEntity _owner;
        private readonly DamageContext _pulse=new();
        public bool IsDigesting{get;private set;}
        public void Initialize(AnimalEntity owner){_owner=owner;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);}
        private void OnCue(AnimalAbilityCue e){if(!_owner||e.EntityId!=_owner.EntityId)return;if(e.Kind==9)IsDigesting=true;else if(e.Kind==10||e.Kind==11)IsDigesting=false;}
        private void OnDestroy()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        public void Burp()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner||!_owner.IsAlive||!ArenaWorld.Instance)return;
            float radius=ArenaCombatFeedbackTuning.Current.BurpRadius;
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(!target||target==_owner||!target.IsAlive||target.IsCarried)continue;
                var direction=target.transform.position-_owner.transform.position;direction.y=0;
                if(direction.sqrMagnitude>radius*radius)continue;
                _pulse.Reset(_owner,target,0,0,EDamageTag.CardEffect,direction,ArenaCombatFeedbackTuning.Current.BurpForce);
                _pulse.ActionId=7;_pulse.CanBeBlocked=false;_pulse.FeedbackKind=EHitFeedbackKind.None;DamagePipeline.Resolve(_pulse);
            }
        }
    }
}
