using System;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.LuaBridge
{
    // Authority-checked world primitives. Card choices, cooldowns and event scheduling belong to Lua.
    public static class ArenaWorldApi
    {
        public static bool InCombat=>ArenaWorld.Instance&&ArenaWorld.Instance.InCombat;
        public static bool ProgressionEnabled=>GameEntry.Instance&&!GameEntry.LegacyValidation;
        public static int PlayerCount=>ArenaWorld.Instance?ArenaWorld.Instance.Animals.Count:0;
        public static int DraftId=>GameEntry.Instance&&GameEntry.Instance.Match?GameEntry.Instance.Match.DraftId:0;
        public static int Phase=>GameEntry.Instance&&GameEntry.Instance.Match?(int)GameEntry.Instance.Match.CurrentPhase:0;
        public static float Radius=>ArenaWorld.Instance?ArenaWorld.Instance.Radius:14;
        public static float MaxThrowDistance=>ConfigTables.Tuning.MaxThrowDist;
        public static float AirdropInterval=>ArenaSessionTuning.Current.AirdropInterval;
        public static float AirdropWarning=>ArenaSessionTuning.Current.AirdropWarning;
        public static AnimalEntity GetActor(int id)
        {if(ArenaWorld.Instance)foreach(var actor in ArenaWorld.Instance.Animals)if(actor.EntityId==id)return actor;return null;}
        public static bool IsAllowedCard(int id)=>ItemBattleRules.IsDraftProp(id)||Array.IndexOf(ArenaSessionTuning.Current.EnabledCardIds,id)>=0;
        public static bool IsHumanSlot(int id)=>GameEntry.Instance?.NetService!=null&&GameEntry.Instance.NetService.IsHumanSlot(id);
        public static int AliveCount=>ArenaWorld.Instance?ArenaWorld.Instance.Animals.FindAll(a=>a.IsAlive).Count:0;
        public static bool TryUseDraftReroll(int draftId)=>ArenaWorld.IsAuthoritative&&GameEntry.Instance.Match.TryUseDraftReroll(draftId);
        public static bool GrantDraftCard(int id,int card)=>ArenaWorld.IsAuthoritative&&!IsHumanSlot(id)&&GameEntry.Instance.Match.GrantDraftCard(id,card);
        public static void SetDraftOffer(int a,int b,int c)
        {if(ArenaWorld.IsAuthoritative)GameEntry.Instance.Match.SetDraftOffer(new[]{a,b,c});}
        public static void ConfirmDraft(int draftId,int card)=>GameEntry.Instance?.NetService?.SubmitCardDraft(draftId,new[]{card});
        public static bool EquipActorCards(int id,int a,int b,int c)
        {
            if(!ArenaWorld.IsAuthoritative)return false;var actor=GetActor(id);if(!actor)return false;
            var ids=new[]{a,b,c};foreach(int card in ids)if(card!=0&&!IsAllowedCard(card))return false;
            actor.EquippedCardIds.Clear();foreach(int card in ids)if(card!=0)actor.EquippedCardIds.Add(card);
            LuaCombatBridge.EquipCards(actor);foreach(int card in ids)if(ItemBattleRules.IsDraftProp(card)){actor.ActiveProp.Equip(card-600);break;}return true;
        }
        private static Vector3 SafePosition(Vector3 point,float clearance)
        {var flat=Vector3.ClampMagnitude(new Vector3(point.x,0,point.z),Mathf.Max(1,Radius-clearance));return new Vector3(flat.x,point.y,flat.z);}
        public static bool SpawnCardItem(int ownerId,int itemId,float angle,float speed,float lift)
        {
            if(!ArenaWorld.IsAuthoritative||!InCombat||ArenaWorld.Instance.Items.Count>=ArenaSessionTuning.Current.CardSpawnItemLimit)return false;
            var owner=GetActor(ownerId);if(!owner||!owner.IsAlive)return false;
            var direction=Quaternion.Euler(0,angle,0)*Vector3.forward;
            var position=SafePosition(owner.transform.position+direction*(owner.CollisionRadius+1.05f),1);
            position.y=Mathf.Max(.3f,owner.transform.position.y+.3f);
            var item=ArenaFactory.CreateItem(itemId,position);item.OnThrown(owner,direction*speed+Vector3.up*lift);return true;
        }
        public static void Pulse(int ownerId,Vector3 position,float radius,float damage,float force)
        {
            if(!ArenaWorld.IsAuthoritative||!InCombat)return;var source=GetActor(ownerId);if(!source)return;
            // The discrete CardTriggeredEvent owns the one visual pulse; this bridge only applies physics/damage.
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(target==source||!target.IsAlive||target.IsCarried)continue;var delta=Vector3.ProjectOnPlane(target.transform.position-position,Vector3.up);
                if(delta.sqrMagnitude>radius*radius)continue;
                var context=new DamageContext();context.Reset(source,target,0,damage,EDamageTag.Physical|EDamageTag.CardEffect,delta,force);context.CanBeBlocked=false;DamagePipeline.Resolve(context);
            }
        }
        public static bool SpawnGroundItem(int ownerId,int itemId)
        {
            if(!ArenaWorld.IsAuthoritative||!InCombat||ArenaWorld.Instance.Items.Count>=ArenaSessionTuning.Current.CardSpawnItemLimit)return false;
            var owner=GetActor(ownerId);if(!owner||!owner.IsAlive)return false;
            var p=SafePosition(owner.transform.position,1);p.y=.15f;
            var item=ArenaFactory.CreateItem(itemId,p);item.GrantOwnerImmunity(owner);return true;
        }
        public static void ShowAirdrop(int eventId,float remaining,bool warning,float effectRemaining)
        {
            if(!ArenaWorld.IsAuthoritative)return;
            EventBus.Instance.Publish(new AirdropSnapshot{EventId=eventId,Remaining=remaining,Warning=warning,Visible=eventId!=0,EffectRemaining=effectRemaining});
        }
        public static void DropItem(int itemId,float x,float z,float height)
        {
            if(!ArenaWorld.IsAuthoritative||!InCombat)return;
            // Scripted supplies share the ordinary independent quotas. Player drops,
            // squirrel spills and card projectiles are not silently deleted to fit a cap.
            int count=0;bool nut=itemId==2205,food=FoodItemBase.IsFoodId(itemId);
            foreach(var existing in ArenaWorld.Instance.Items)
            {
                if(!existing||!existing.gameObject.activeInHierarchy)continue;
                if(nut?existing.ItemConfigId==2205&&!existing.IsHeld:food?existing is FoodItemBase&&existing.ItemConfigId!=2205:existing is not FoodItemBase&&!existing.IsHeld)count++;
            }
            int cap=nut?AllStarCombatTuning.Current.ChestnutGroundCap:food?P0BGameplayTuning.Current.FoodGroundCap:ArenaWorld.Instance.Map.max_ground_items;
            if(count>=cap)return;
            var item=ArenaFactory.CreateItem(itemId,SafePosition(new Vector3(x,height,z),1));item.DropFromAir(Vector3.down*2);
        }
        public static void DropBuffBall(int kind)
        {if(ArenaWorld.IsAuthoritative&&InCombat)ArenaAirdropController.Instance?.DropBuffBall(kind);}
        public static void DropOverloadBall(float x,float z)
        {if(ArenaWorld.IsAuthoritative&&InCombat)ArenaAirdropController.Instance?.DropBall(2,SafePosition(new Vector3(x,.9f,z),1));}
    }
}
