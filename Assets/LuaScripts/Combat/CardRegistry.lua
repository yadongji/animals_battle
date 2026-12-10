local Registry, modules = {}, {}
local Runtime = require('Combat.CardRuntime')
local Api = CS.ArenaAnimals.LuaBridge.ArenaWorldApi
Registry.LegacyPool = {3001,3002,3005,3006,3009,3012,3013,3014}
Registry.Pool = ITEM_BATTLE_ENABLED and require('Combat.ItemBattleProps').Pool or Registry.LegacyPool
function Registry.Init()
    modules[3001] = require('Combat.Cards.Card_PddShield')
    modules[3002] = require('Combat.Cards.Card_GlassVampire')
    modules[3005] = require('Combat.Cards.Card_ChairWholesale')
    modules[3006] = require('Combat.Cards.Card_WeskerPower')
    modules[3009] = require('Combat.Cards.Card_IronStomach')
    modules[3012] = require('Combat.Cards.Card_BananaEscape')
    modules[3013] = require('Combat.Cards.Card_LieFlatTurret')
    modules[3014] = require('Combat.Cards.Card_WallSpring')
end
local function ids(entity)
    local result = {}
    local list = entity.EquippedCardIds
    if type(list) == 'table' then for _,id in ipairs(list) do result[#result+1] = id end
    else for i=0,list.Count-1 do result[#result+1] = list[i] end end
    local unique,seen={},{};for _,id in ipairs(result) do if not seen[id] then seen[id]=true;unique[#unique+1]=id end end
    return unique
end
local function hasPdd(entity)
    for _,id in ipairs(ids(entity)) do if id==3001 then return true end end
    return false
end
local function iterate(entity, hook, value, skipShield)
    if not entity then return end
    for _,id in ipairs(ids(entity)) do
        local card = modules[id]
        if card and card[hook] and (not skipShield or id ~= 3001) and not (hook=='OnTakeDamage' and id==3009) then card[hook](entity, value) end
    end
end
function Registry.Register(actor) Runtime.State(actor) end
function Registry.Equip(actor)
    local state = Runtime.State(actor)
    for _,id in ipairs(state.cards) do local c=modules[id]; if c and c.OnUnequip then c.OnUnequip(actor) end end
    actor.Roguelike:ResetModifiers()
    state.cards = ids(actor); state.cooldowns = {}; state.turret = Runtime.time+1; state.buffUntil = nil
    iterate(actor,'OnEquip');modules[3001].OnTick(actor,0,hasPdd(actor)); Registry.StatusChanged(actor)
end
function Registry.Remove(actor)
    local s = Runtime.actors[actor.EntityId]
    if s then for _,id in ipairs(s.cards) do local c=modules[id]; if c and c.OnUnequip then c.OnUnequip(actor) end end end
    modules[3001].Clear(actor)
    Runtime.actors[actor.EntityId] = nil
end
function Registry.Reset() Runtime.Reset() end
function Registry.EndRound()
    for _,state in pairs(Runtime.actors) do modules[3001].Clear(state.actor);state.actor.Roguelike.OverloadStacks=0;state.actor.Roguelike.OverloadMoveMultiplier=1;state.actor.Roguelike.OverloadAttackMultiplier=1 end
end
function Registry.StatusChanged(actor) iterate(actor,'OnStatusChanged') end
function Registry.DodgeOrKnockback(actor,reason) iterate(actor,'OnDodgeOrKnockback',reason) end
function Registry.ItemPickedUp(actor,item) iterate(actor,'OnItemPickedUp',item) end
function Registry.WeaponBroken(actor,item) iterate(actor,'OnWeaponBroken',item) end
function Registry.OpponentGrabbed(actor) iterate(actor,'OnOpponentGrabbed') end
function Registry.DispatchResolved(ctx) if ctx then require('Combat.AnimalRules').Resolved(ctx);require('Combat.ReactionMatrix').PresentResolved(ctx);iterate(ctx.Attacker,'OnDamageResolved',ctx) end end
function Registry.DispatchDealDamage(ctx) if ctx then iterate(ctx.Attacker,'OnDealDamage',ctx) end end
function Registry.DispatchTakeDamage(ctx)
    if not ctx then return end
    -- Global event transformation precedes target defence; shield is always last.
    require('GameMode.ArenaAirdrops').TransformDamage(ctx)
    iterate(ctx.Target,'OnTakeDamage',ctx,true)
    -- Critical-food defence sees vulnerability modifiers, but precedes the lethal PDD floor.
    if ctx.Target:GetCardLevel(3009)>0 then modules[3009].OnTakeDamage(ctx.Target,ctx) end
    local equipped=hasPdd(ctx.Target)
    local state = Runtime.State(ctx.Target)
    modules[3001].OnTick(ctx.Target,0,equipped)
    if state.buffUntil and state.buffUntil>Runtime.time then modules[3001].ApplyCarnivalProtection(ctx.Target,ctx)
    elseif equipped then modules[3001].OnTakeDamage(ctx.Target,ctx) end
end
function Registry.DispatchItemCollide(ownerId,itemA,itemB,point)
    local actor = Api.GetActor(ownerId)
    if actor then iterate(actor,'OnItemCollide',{ItemA=itemA,ItemB=itemB,Point=point}) end
end
function Registry.Tick(dt)
    Runtime.time = Runtime.time + dt
    for _,state in pairs(Runtime.actors) do
        local actor = state.actor
        if actor.IsAlive then
            require('Combat.AnimalRules').Tick(actor)
            modules[3001].OnTick(actor,dt,hasPdd(actor));iterate(actor,'OnTick',dt,true)
        else modules[3001].Clear(actor)
            if state.flatAura then CS.ArenaAnimals.LuaBridge.LuaCombatBridge.SetCardAura(actor.EntityId,3013,false);state.flatAura=false end
        end
    end
end
function Registry.BuffPickedUp(actor,kind)
    if kind==2 then
        actor.Roguelike.OverloadStacks=actor.Roguelike.OverloadStacks+1
        actor.Roguelike.OverloadMoveMultiplier=1+actor.Roguelike.OverloadStacks*.05
        actor.Roguelike.OverloadAttackMultiplier=1+actor.Roguelike.OverloadStacks*.05
        CS.ArenaAnimals.Combat.AnimalEffects.Action(actor,5)
        CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(actor.EntityId,4002,'吸收强化 Lv+1!');return
    end
    if kind ~= 1 then return end
    local state=Runtime.State(actor); state.buffUntil=Runtime.time+5
    actor.Roguelike.InfiniteStamina=true; actor.Roguelike.CarnivalBuffRemaining=5
    actor.Stamina:Restore(3); actor:ClearStatus(5)
    CS.ArenaAnimals.Combat.AnimalEffects.Cue(actor,8,'决胜狂欢 5s!',.8)
    modules[3001].OnTick(actor,0,hasPdd(actor))
end
return Registry
