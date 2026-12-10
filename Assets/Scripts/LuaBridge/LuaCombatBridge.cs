using ArenaAnimals.Combat;
using UnityEngine;

namespace ArenaAnimals.LuaBridge
{
    public static class LuaCombatBridge
    {
        internal static bool ShouldConductItemBattleWater(int itemId,bool touchesWater)
        {
#if ENABLE_XLUA
            var manager=XLuaManager.Instance;if(manager&&manager.IsLuaActive){using(var rule=manager.Env.Global.GetInPath<XLua.LuaFunction>("ItemBattleReactions.ShouldConduct")){var result=rule?.Call(itemId,touchesWater);return result!=null&&result.Length>0&&result[0] is bool allowed&&allowed;}}
#endif
            return itemId==2502&&touchesWater;
        }
        public static void ApplyAnimalRules(DamageContext ctx)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.AnimalRules?.Invoke(ctx);
#endif
        }
        public static void NotifyCardEnded(int entityId,int cardId,string shortText)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            ArenaAnimals.Core.EventBus.Instance.Publish(new ArenaAnimals.Core.CardTriggeredEvent{EntityId=entityId,CardId=cardId,OriginEntityId=entityId,ShortText=shortText,TextOnly=true});
        }
        public static void NotifyCardTriggered(int entityId,int cardId,string shortText)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            NotifyCardTriggeredFrom(entityId,cardId,entityId,shortText);
        }
        public static void NotifyCardTriggeredFrom(int entityId,int cardId,int originEntityId,string shortText)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            ArenaAnimals.Core.EventBus.Instance.Publish(new ArenaAnimals.Core.CardTriggeredEvent{EntityId=entityId,CardId=cardId,OriginEntityId=originEntityId,ShortText=shortText});
        }
        public static void SetCardAura(int entityId,int effectId,bool active)
        {
            if(!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative)return;
            ArenaAnimals.Core.EventBus.Instance.Publish(new ArenaAnimals.Core.CardAuraEvent{EntityId=entityId,EffectId=effectId,Active=active});
        }
        public static void OnDamageResolved(DamageContext ctx)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.DamageResolved?.Invoke(ctx);
#endif
        }
        public static void OnOpponentGrabbed(AnimalEntity actor)
        {
#if ENABLE_XLUA
            if(actor&&actor.Roguelike.Registered)XLuaManager.Instance?.OpponentGrabbed?.Invoke(actor);
#endif
        }
        public static void OnBuffPickedUp(AnimalEntity actor,int kind)
        {
#if ENABLE_XLUA
            if(actor&&actor.Roguelike&&actor.Roguelike.Registered)XLuaManager.Instance?.BuffPickedUp?.Invoke(actor,kind);
#endif
        }
        public static void RegisterActor(AnimalEntity actor)
        {
            if(!actor||!actor.Roguelike)return;actor.Roguelike.Registered=true;
#if ENABLE_XLUA
            XLuaManager.Instance?.ActorRegistered?.Invoke(actor);
#endif
        }
        public static void EquipCards(AnimalEntity actor)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.CardsEquipped?.Invoke(actor);
#endif
        }
        public static void UnregisterActor(AnimalEntity actor)
        {
            if(!actor)return;
#if ENABLE_XLUA
            XLuaManager.Instance?.ActorRemoved?.Invoke(actor);
#endif
            if(actor.Roguelike){actor.Roguelike.Registered=false;actor.Roguelike.ResetModifiers();}
        }
        public static void OnStatusChanged(AnimalEntity actor)
        {
#if ENABLE_XLUA
            if(actor&&actor.Roguelike&&actor.Roguelike.Registered)XLuaManager.Instance?.StatusChanged?.Invoke(actor);
#endif
        }
        public static void OnDodgeOrKnockback(AnimalEntity actor,int reason)
        {
#if ENABLE_XLUA
            if(actor&&actor.Roguelike&&actor.Roguelike.Registered)XLuaManager.Instance?.DodgeOrKnockback?.Invoke(actor,reason);
#endif
        }
        public static void OnItemPickedUp(AnimalEntity actor,FoldingChairWeapon item)
        {
#if ENABLE_XLUA
            if(actor)XLuaManager.Instance?.ItemPickedUp?.Invoke(actor,item);
#endif
        }
        // Other configured weapons reuse the existing Lua hooks without changing the
        // generated FoldingChair delegate or adding a CSharpCallLua delegate type.
        internal static void OnConfiguredWeaponEvent(AnimalEntity actor,ThrowableItemBase item,bool broken)
        {
#if ENABLE_XLUA
            var manager=XLuaManager.Instance;if(!actor||!manager||!manager.IsLuaActive)return;
            using(var callback=manager.Env.Global.GetInPath<XLua.LuaFunction>(broken?"CombatHooks.OnWeaponBroken":"CombatHooks.OnItemPickedUp"))callback?.Call(actor,item);
#endif
        }
        public static void OnWeaponBroken(AnimalEntity actor,FoldingChairWeapon item)
        {
#if ENABLE_XLUA
            if(actor)XLuaManager.Instance?.WeaponBroken?.Invoke(actor,item);
#endif
        }
        public static void ApplyReactionMatrix(DamageContext ctx)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.Reaction?.Invoke(ctx);
#endif
        }
        public static void RunCardDealDamageHooks(DamageContext ctx)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.DealDamage?.Invoke(ctx);
#endif
        }
        public static void RunCardTakeDamageHooks(DamageContext ctx)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.TakeDamage?.Invoke(ctx);
#endif
        }
        public static void OnItemCollide(int thrower, int itemA, int itemB, Vector3 point)
        {
#if ENABLE_XLUA
            XLuaManager.Instance?.ItemCollide?.Invoke(thrower, itemA, itemB, point);
#endif
        }
    }
}
