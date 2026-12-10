using UnityEngine;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class FoodItemBase:ThrowableItemBase
    {
        public bool WasStashed{get;internal set;}
        private bool _consumed;private int _blockedAutoActor;private float _autoAfter;
        private float _chestnutSafeUntil;
        internal bool IsGroundChestnut=>ItemConfigId==2205&&!_consumed&&IsAvailable&&!IsFlying&&Body&&!Body.isKinematic&&transform.position.y<=ArenaAnimals.Config.AllStarCombatTuning.Current.ChestnutGroundMaxY&&Mathf.Abs(Body.linearVelocity.y)<.9f;
        internal bool CanTriggerChestnutSlip=>IsGroundChestnut&&Time.time>=_chestnutSafeUntil;
        internal void ScatterChestnut(Vector3 center)
        {
            if(!ArenaWorld.IsAuthoritative||!IsGroundChestnut)return;
            EndNaturalDrop(); // A slip is a deliberate physical scatter, not a settled supply drop.
            var t=ArenaAnimals.Config.AllStarCombatTuning.Current;_chestnutSafeUntil=Time.time+t.ChestnutScatterCooldown;
            var direction=Vector3.ProjectOnPlane(transform.position-center,Vector3.up);if(direction.sqrMagnitude<.001f)direction=Random.insideUnitSphere;
            direction=Quaternion.Euler(0,Random.Range(-18f,18f),0)*Vector3.ProjectOnPlane(direction,Vector3.up).normalized;
            Body.linearVelocity=direction*Random.Range(t.ChestnutScatterSpeed.x,t.ChestnutScatterSpeed.y)+Vector3.up*Random.Range(t.ChestnutScatterLift.x,t.ChestnutScatterLift.y);
            Body.angularVelocity=Random.insideUnitSphere*18;
        }
        internal bool IsPreferredBy(AnimalEntity actor)=>actor&&actor.AnimalConfigId==PreferredAnimalId;
        internal bool CanAutoConsume(AnimalEntity actor)=>!_consumed&&IsAvailable&&!IsFlying&&IsPreferredBy(actor)&&(_blockedAutoActor!=actor.EntityId||Time.time>=_autoAfter)&&
            (ItemConfigId!=2205||Time.time>=_chestnutSafeUntil);
        internal void DelayAutoConsumption(AnimalEntity actor,float seconds){_blockedAutoActor=actor.EntityId;_autoAfter=Time.time+Mathf.Max(0,seconds);}
        internal void RetireConsumed()
        {if(_consumed)return;_consumed=true;ArenaWorld.Instance.UnregisterItem(this);gameObject.SetActive(false);Destroy(gameObject);}
        public override void OnHitEntity(AnimalEntity target,Vector3 point)
        {
            if(_consumed)return;
            Context.Reset(Thrower,target,ItemConfigId,Definition.base_damage,EDamageTag.Food|EDamageTag.Physical,target.transform.position-transform.position,Definition.knockback_force);
            Context.ActionId=4;Context.ChargeTier=ChargeTier;Context.ChargePowerMultiplier=ChargePowerMultiplier;Context.HitPoint=point;
            DamagePipeline.Resolve(Context);
            if(Context.WasResolved&&Context.FoodAccepted)RetireConsumed();
        }
        public static bool IsFoodId(int id)=>id==2104||(id>=2201&&id<=2205);
        public int PreferredAnimalId=>ItemConfigId==2104?1005:ItemConfigId==2205?1003:ItemConfigId-1200;
        public bool TryEat(AnimalEntity actor)
        {
            if(!actor||!ReferenceEquals(actor.HeldItem,this))return false;
            return Consume(actor,true);
        }
        public bool TryConsumeDirectly(AnimalEntity actor)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!actor||!actor.CanAct||actor.IsCarried||actor.IsRestingAtChair||!CanAutoConsume(actor))return false;
            if(ItemConfigId==2205&&actor.Squirrel&&actor.Squirrel.StoredNuts>=Mathf.Clamp(ArenaAnimals.Config.AllStarCombatTuning.Current.MaxNuts,1,5))return false;
            if(actor.Squirrel&&actor.Squirrel.StoredNuts<Mathf.Clamp(ArenaAnimals.Config.AllStarCombatTuning.Current.MaxNuts,1,5))
            {actor.Squirrel.Collect(this);return _consumed;}
            return Consume(actor,false);
        }
        private bool Consume(AnimalEntity actor,bool fromHand)
        {
            if(_consumed||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat||!actor||!actor.CanAct||actor.IsCarried||actor.IsRestingAtChair)return false;
            if(actor.Digestion&&actor.Digestion.IsDigesting)return false;
            Context.Reset(actor,actor,ItemConfigId,0,EDamageTag.Food,Vector3.zero,0);Context.ActionId=3;Context.FeedbackKind=EHitFeedbackKind.None;
            DamagePipeline.Resolve(Context);if(!Context.WasResolved)return false;
            if(fromHand)actor.ReleaseHeldItem();RetireConsumed();return true;
        }
    }
}
