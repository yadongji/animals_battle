using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    // Stored food is host state. Clients only receive the bounded byte and animate it.
    public sealed class AnimalSquirrelPassiveComp:MonoBehaviour,IInteractable
    {
        private AnimalEntity _owner;
        private readonly DamageContext _swallow=new();
        private static readonly string[] Prompts={"","E 吞下 1 颗松果","E 吞下 2 颗松果","E 吞下 3 颗松果","E 吞下 4 颗松果","E 吞下 5 颗松果"};
        public bool CanSwallow=>_owner&&_owner.IsAlive&&_owner.CanAct&&!_owner.IsRestingAtChair&&!_owner.CarriedOpponent&&StoredNuts>0;
        public string PromptText=>Prompts[Mathf.Clamp(StoredNuts,0,5)];public int Priority=>550;public Vector3 InteractionPoint=>_owner.VisualRig.HeadAnchor.position;
        public bool CanInteract(AnimalEntity actor)=>actor==_owner&&CanSwallow;
        public void OnInteract(AnimalEntity actor){if(actor==_owner)TrySwallow();}
        public bool TrySwallow()
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!CanSwallow)return false;
            int count=StoredNuts;_swallow.Reset(_owner,_owner,2205,0,EDamageTag.Food,Vector3.zero,0);_swallow.ActionId=20;_swallow.ChargeTier=count;_swallow.CanBeBlocked=false;_swallow.FeedbackKind=EHitFeedbackKind.None;
            DamagePipeline.Resolve(_swallow);if(!_swallow.WasResolved)return false;
            StoredNuts=0;_owner.SpecialGauge=0;AnimalEffects.Cue(_owner,54,"",AllStarCombatTuning.Current.ChestnutStuffDuration);
            AnimalEffects.Cue(_owner,115,"一口吞 "+count+" 颗! +"+Mathf.RoundToInt(_swallow.ActualTargetHealing)+" HP",.9f);return true;
        }
        public byte StoredNuts{get;private set;}
        public void Initialize(AnimalEntity owner)=>_owner=owner;
        public void Collect(FoodItemBase food)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!_owner||!_owner.CanAct||!food||food.WasStashed||!food.CanAutoConsume(_owner)||StoredNuts>=Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5))return;
            food.WasStashed=true;StoredNuts=(byte)Mathf.Clamp(StoredNuts+1,0,Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5));
            food.RetireConsumed();
            _owner.SpecialGauge=StoredNuts*20;AnimalEffects.Cue(_owner,54,"囤起来!",AllStarCombatTuning.Current.ChestnutStuffDuration);
        }
        public void ApplyRemote(byte count)=>StoredNuts=(byte)Mathf.Clamp(count,0,Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5));
        public void Spill()
        {
            if(!ArenaWorld.IsAuthoritative||StoredNuts==0)return;
            int count=StoredNuts;StoredNuts=0;_owner.SpecialGauge=0;
            for(int i=0;i<count;i++)
            {
                float angle=(i+.35f)*Mathf.PI*2/count;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var food=ArenaFactory.CreateItem(2205,_owner.transform.position+direction*.65f+Vector3.up*.4f);
                food.EndNaturalDrop(); // Spilled nuts keep their intentional radial bounce on landing.
                if(food is FoodItemBase snack)snack.DelayAutoConsumption(_owner,P0BGameplayTuning.Current.SpilledFoodOwnerGrace);
                food.Body.linearVelocity=direction*AllStarCombatTuning.Current.NutSpillSpeed+Vector3.up*3;
            }
            AnimalEffects.Cue(_owner,55,"漏松果了!",.5f);
        }
    }
}
