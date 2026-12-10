using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public abstract class DeskMeleeItemBase:ThrowableItemBase,IWeaponItem
    {
        public int CurrentDurability{get;private set;}
        public int MaxDurability{get;private set;}
        protected override void OnConfigured(){CurrentDurability=MaxDurability=Definition.durability;}
        public bool TryMeleeAttack(AnimalEntity wielder)
        {
            if(!ArenaWorld.IsAuthoritative||CurrentDurability<=0)return false;
            wielder.Attack.Sweep(ConfigTables.Tuning.ChairReach,100,Definition.base_damage,Definition.knockback_force,0,ItemConfigId);Spend();return true;
        }
        public bool TryBlock(AnimalEntity wielder,DamageContext incoming)
        {if(!wielder.Attack.IsBlocking||CurrentDurability<=0||Vector3.Angle(wielder.transform.forward,-incoming.KnockbackDirection)>60)return false;Spend();return true;}
        public void AddBonusDurability(int count){CurrentDurability+=Mathf.Max(0,count);MaxDurability=Mathf.Max(MaxDurability,CurrentDurability);}
        public override void OnHitEntity(AnimalEntity target,Vector3 point){base.OnHitEntity(target,point);if(Context.WasResolved&&!Context.IsBlocked)Spend();}
        private void Spend(){if(--CurrentDurability>0)return;var actor=Holder;if(actor)actor.ReleaseHeldItem();EventBus.Instance.PublishNamed("OnWeaponBroken",ItemConfigId);gameObject.SetActive(false);Destroy(gameObject);}
    }
}
