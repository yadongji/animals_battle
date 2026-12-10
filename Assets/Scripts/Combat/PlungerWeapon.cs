using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Combat
{
    public sealed class PlungerWeapon:ThrowableItemBase,IWeaponItem
    {
        public int CurrentDurability{get;private set;}public int MaxDurability{get;private set;}
        protected override void OnConfigured(){CurrentDurability=MaxDurability=Definition.durability;ChaosPropGeometry.MakePlunger(transform);}
        public bool TryMeleeAttack(AnimalEntity wielder)
        {
            if(!ArenaWorld.IsAuthoritative||CurrentDurability<=0||!ArenaWorld.Instance)return false;
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(!target||target==wielder||!target.IsAlive||target.IsCarried)continue;var delta=Vector3.ProjectOnPlane(target.transform.position-wielder.transform.position,Vector3.up);
                if(delta.magnitude>wielder.MeleeReach||Vector3.Angle(wielder.transform.forward,delta)>60)continue;
                Context.Reset(wielder,target,ItemConfigId,Definition.base_damage,EDamageTag.Physical,delta,Definition.knockback_force,true);Context.HitPoint=target.VisualRig.HeadAttachMount.position;DamagePipeline.Resolve(Context);
            }
            Spend();return true;
        }
        public bool TryBlock(AnimalEntity owner,DamageContext incoming)=>false;
        public void AddBonusDurability(int count){CurrentDurability+=Mathf.Max(0,count);MaxDurability=Mathf.Max(MaxDurability,CurrentDurability);}
        public override void OnHitEntity(AnimalEntity target,Vector3 point){base.OnHitEntity(target,point);if(Context.WasResolved&&!Context.IsBlocked){gameObject.SetActive(false);Destroy(gameObject);}}
        private void Spend(){if(--CurrentDurability>0)return;if(Holder)Holder.ReleaseHeldItem();EventBus.Instance.PublishNamed("OnWeaponBroken",ItemConfigId);gameObject.SetActive(false);Destroy(gameObject);}
    }
}
