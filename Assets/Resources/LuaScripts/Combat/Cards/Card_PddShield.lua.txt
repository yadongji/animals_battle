local Card={DamageRatio=.5,ScaleMultiplier=.9,MinScale=.65,LockDuration=2.5,Cooldown=12}
local R=require('Combat.CardRuntime')
local Bridge=CS.ArenaAnimals.LuaBridge.LuaCombatBridge
for _,row in ipairs(require('Config.Gen.roguelike_cards')) do
    if row.id==3001 then Card.LockDuration=row.param1;Card.Cooldown=row.param2;break end
end
local function ballActive(state) return state.buffUntil and state.buffUntil>R.time+.00001 end
local function refresh(entity,state)
    local active=(state.pddEquipped and state.pddUntil and state.pddUntil>R.time+.00001) or ballActive(state) or false
    entity.Roguelike.PddLockRemaining=math.max(0,(state.pddUntil or 0)-R.time)
    entity.Roguelike.PddCooldownRemaining=math.max(0,(state.pddCooldownUntil or 0)-R.time)
    entity.Roguelike.ShowLastHpBadge=active
    if state.pddAura~=active then state.pddAura=active;Bridge.SetCardAura(entity.EntityId,3001,active) end
end
local function shrink(entity,ctx)
    local scale=math.max(.001,entity.GameplayScale)
    local desired=math.max(Card.MinScale,scale*(1+ctx.TargetScaleDelta)*Card.ScaleMultiplier)
    ctx.TargetScaleDelta=desired/scale-1
end
local function floorOne(entity,ctx,forceToOne)
    local hp=entity.CurrentHp
    if hp<1 then ctx.FinalDamage=0;ctx.HealTargetAmount=ctx.HealTargetAmount+1-hp
    else ctx.FinalDamage=forceToOne and (hp-1) or math.min(ctx.FinalDamage,hp-1) end
    ctx.FinalDamage=math.max(0,ctx.FinalDamage)
end
function Card.Clear(entity)
    local state=R.State(entity);state.pddUntil=nil;state.pddCooldownUntil=nil;state.buffUntil=nil;state.pddEquipped=false
    entity.Roguelike.InfiniteStamina=false;entity.Roguelike.CarnivalBuffRemaining=0;refresh(entity,state)
end
function Card.OnEquip(entity)
    local state=R.State(entity);state.pddEquipped=true;state.pddUntil=nil;state.pddCooldownUntil=nil
    if entity.GameplayScale<Card.MinScale then entity:ApplyScaleDelta(Card.MinScale/entity.GameplayScale-1) end
    refresh(entity,state)
end
function Card.OnUnequip(entity)
    local state=R.State(entity);state.pddEquipped=false;state.pddUntil=nil;state.pddCooldownUntil=nil;refresh(entity,state)
end
function Card.OnTick(entity,dt,equipped)
    local state=R.State(entity)
    if equipped~=nil and state.pddEquipped~=equipped then
        state.pddEquipped=equipped
        if not equipped then state.pddUntil=nil;state.pddCooldownUntil=nil end
    end
    if state.buffUntil then
        local remaining=math.max(0,state.buffUntil-R.time)
        entity.Roguelike.CarnivalBuffRemaining=remaining
        if remaining<=.00001 then state.buffUntil=nil;entity.Roguelike.InfiniteStamina=false;entity.Roguelike.CarnivalBuffRemaining=0 end
    end
    if state.pddUntil and R.time+.00001>=state.pddUntil then
        state.pddCooldownUntil=state.pddUntil+math.max(1,Card.Cooldown-3*(R.Level(entity,3001)-1));state.pddUntil=nil
        Bridge.NotifyCardEnded(entity.EntityId,3001,'砍成了!')
    end
    refresh(entity,state)
end
function Card.OnTakeDamage(entity,ctx)
    local state=R.State(entity);Card.OnTick(entity,0,true)
    if ctx.FinalDamage<=0 then return end
    if state.pddUntil then floorOne(entity,ctx,false);shrink(entity,ctx);return end
    -- Test lethality BEFORE the half-damage cap, otherwise a 1-HP cap can never expire.
    if entity.CurrentHp-ctx.FinalDamage<=1 then
        if R.time+.00001<(state.pddCooldownUntil or 0) then return end
        state.pddUntil=R.time+Card.LockDuration+.8*(R.Level(entity,3001)-1)
        floorOne(entity,ctx,true);shrink(entity,ctx);refresh(entity,state)
        Bridge.NotifyCardTriggered(entity.EntityId,3001,'99.99%!')
        return
    end
    local cap=entity.CurrentHp*Card.DamageRatio
    if ctx.FinalDamage>cap then
        ctx.FinalDamage=cap;shrink(entity,ctx)
        Bridge.NotifyCardTriggered(entity.EntityId,3001,'拼多多 · 半价!')
    end
end
-- The six-second airdrop is a separate source; it never arms or extends the card's own timer.
function Card.ApplyCarnivalProtection(entity,ctx)
    if ctx.FinalDamage<=0 then return end
    local cap=math.max(0,math.min(entity.CurrentHp*Card.DamageRatio,entity.CurrentHp-1))
    if ctx.FinalDamage>cap then ctx.FinalDamage=cap;shrink(entity,ctx) end
    if entity.CurrentHp<1 then floorOne(entity,ctx,false) end
end
return Card
