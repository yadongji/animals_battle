using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Combat
{
    // Common configured weapons must remain IWeaponItem even without a bespoke visual script.
    public sealed class ConfiguredWeaponItem:ThrowableItemBase,IWeaponItem
    {
        public int CurrentDurability{get;private set;}public int MaxDurability{get;private set;}
        protected override void OnConfigured()=>CurrentDurability=MaxDurability=Mathf.Max(1,Definition.durability);
        public void AddBonusDurability(int extra){CurrentDurability+=Mathf.Max(0,extra);MaxDurability=Mathf.Max(MaxDurability,CurrentDurability);}
        public override void OnPickedUp(AnimalEntity holder){if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;base.OnPickedUp(holder);ArenaAnimals.LuaBridge.LuaCombatBridge.OnConfiguredWeaponEvent(holder,this,false);}
        public bool TryMeleeAttack(AnimalEntity wielder)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||!wielder||CurrentDurability<=0)return false;
            wielder.Attack.Sweep(ConfigTables.Tuning.MeleeReach,ConfigTables.Tuning.MeleeHalfAngle,Definition.base_damage,Definition.knockback_force,.2f,ItemConfigId);Spend();return true;
        }
        public bool TryBlock(AnimalEntity wielder,DamageContext incoming)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||CurrentDurability<=0||!wielder.Attack.IsBlocking||Vector3.Angle(wielder.transform.forward,-incoming.KnockbackDirection)>ConfigTables.Tuning.BlockHalfAngle)return false;Spend();return true;
        }
        private void Spend(){if(--CurrentDurability>0)return;var actor=Holder?Holder:Thrower;if(Holder)Holder.ReleaseHeldItem();ArenaAnimals.LuaBridge.LuaCombatBridge.OnConfiguredWeaponEvent(actor,this,true);Destroy(gameObject);}
    }
}
