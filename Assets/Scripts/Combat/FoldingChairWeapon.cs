using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.Combat
{
    public sealed class FoldingChairWeapon : ThrowableItemBase, IWeaponItem
    {
        public int CurrentDurability { get; private set; }
        public int MaxDurability { get; private set; }
        private AnimalEntity _pendingWielder;
        private float _slamDelay;
        protected override void OnConfigured() => CurrentDurability = MaxDurability = Definition.durability;
        public override void OnPickedUp(AnimalEntity holder)
        {if(!ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;base.OnPickedUp(holder);ArenaAnimals.LuaBridge.LuaCombatBridge.OnItemPickedUp(holder,this);}
        public bool TryMeleeAttack(AnimalEntity wielder)
        {
            if (CurrentDurability <= 0) return false;
            if(ItemConfigId==2001){if(_pendingWielder)return false;_pendingWielder=wielder;_slamDelay=.115f;return true;}
            Strike(wielder);return true;
        }
        protected override void Update()
        {
            base.Update();
            if(!_pendingWielder)return;
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||!_pendingWielder.IsAlive||(!_pendingWielder.CanAct&&_pendingWielder.CurrentStatus!=EAnimalStatus.Exhausted)||!ReferenceEquals(_pendingWielder.HeldItem,this)){_pendingWielder=null;return;}
            _slamDelay-=Time.deltaTime;if(_slamDelay>0)return;
            var actor=_pendingWielder;_pendingWielder=null;Strike(actor);
        }
        private void Strike(AnimalEntity wielder)
        {
            var tuning = ConfigTables.Tuning;
            wielder.Attack.Sweep(tuning.ChairReach, tuning.ChairHalfAngle, Definition.base_damage,
                Definition.knockback_force, tuning.ChairStun, ItemConfigId);
            if(ItemConfigId==2001)foreach(var target in ArenaWorld.Instance.Animals)
                if(target.IsAlive&&(wielder.Attack.LastSweepHitMask&(1<<target.EntityId))!=0)
                    AnimalEffects.Cue(target,ComedyCueKinds.ChairLaydown,"",AllStarCombatTuning.Current.ChairLayDuration);
            if(ItemConfigId==2001&&CurrentDurability==1)foreach(var target in ArenaAnimals.GameMode.ArenaWorld.Instance.Animals)
                if((wielder.Attack.LastSweepHitMask&(1<<target.EntityId))!=0){AttachBrokenFrame(target);EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=wielder.EntityId,TargetId=target.EntityId,Kind=EComedyMetric.ChairFrame,Value=1});}
            SpendDurability();
        }
        public bool TryBlock(AnimalEntity wielder, DamageContext incoming)
        {
            if (CurrentDurability <= 0 || !wielder.Attack.IsBlocking) return false;
            var direction = -Vector3.ProjectOnPlane(incoming.KnockbackDirection, Vector3.up);
            if (direction.sqrMagnitude < .001f || Vector3.Angle(wielder.transform.forward, direction) > ConfigTables.Tuning.BlockHalfAngle) return false;
            SpendDurability(); return true;
        }
        public void AddBonusDurability(int extra) { CurrentDurability += Mathf.Max(0, extra); MaxDurability = Mathf.Max(MaxDurability, CurrentDurability); }
        public override void OnHitEntity(AnimalEntity target, Vector3 point)
        {
            Context.Reset(Thrower, target, ItemConfigId, Definition.base_damage, EDamageTag.Physical,
                target.transform.position - transform.position, Definition.knockback_force);
            Context.StatusToApply = EAnimalStatus.Stun; Context.StatusDuration = ConfigTables.Tuning.ChairStun;
            Context.HitPoint=point;
            Context.ChargeTier=ChargeTier;Context.ChargePowerMultiplier=ChargePowerMultiplier;
            DamagePipeline.Resolve(Context);
            if(Context.WasResolved&&!Context.IsBlocked){if(ItemConfigId==2001&&CurrentDurability==1){AttachBrokenFrame(target);if(Thrower)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=Thrower.EntityId,TargetId=target.EntityId,Kind=EComedyMetric.ChairFrame,Value=1});}SpendDurability();}
        }
        private static void AttachBrokenFrame(AnimalEntity target){EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=target.EntityId,Kind=22,Position=target.transform.position,Duration=DurianComedyTuning.Current.BrokenChairDuration});if(!target.IsAlive)EventBus.Instance.Publish(new ActorFinalAppearanceEvent{EntityId=target.EntityId,AdditionalFlags=4});}
        private void SpendDurability()
        {
            if (--CurrentDurability > 0) return;
            var position = transform.position;
            var owner=Holder?Holder:Thrower;
            if (Holder) Holder.ReleaseHeldItem();
            ArenaAnimals.LuaBridge.LuaCombatBridge.OnWeaponBroken(owner,this);
            ArenaVisuals.Ring(position, 1.6f, new Color(1f, .65f, .2f), .35f);
            EventBus.Instance.PublishNamed("OnWeaponBroken", ItemConfigId);
            Destroy(gameObject);
        }
    }
}
