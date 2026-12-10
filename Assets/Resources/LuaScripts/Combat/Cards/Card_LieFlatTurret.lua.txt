local Card = {}
local R=require('Combat.CardRuntime')
function Card.OnStatusChanged(entity)
    entity.Roguelike.PreventKnockback=R.Flat(entity)
    local state=R.State(entity);local active=entity.Roguelike.PreventKnockback and entity.IsAlive
    if state.flatAura~=active then state.flatAura=active;CS.ArenaAnimals.LuaBridge.LuaCombatBridge.SetCardAura(entity.EntityId,3013,active) end
end
function Card.OnUnequip(entity)
    entity.Roguelike.PreventKnockback=false;R.State(entity).flatAura=false
    CS.ArenaAnimals.LuaBridge.LuaCombatBridge.SetCardAura(entity.EntityId,3013,false)
end
function Card.OnTakeDamage(entity,ctx)
    if R.Flat(entity) then ctx.KnockbackForce=0; ctx.HasVelocityOverride=false end
end
function Card.OnTick(entity,dt)
    local state=R.State(entity)
    if not R.Flat(entity) then state.turret=R.time+1; return end
    if R.time >= (state.turret or 0) then
        state.turret=R.time+math.max(.4,1-.2*(R.Level(entity,3013)-1))
        if CS.ArenaAnimals.LuaBridge.ArenaWorldApi.SpawnCardItem(entity.EntityId,math.random(2)==1 and 2101 or 2102,math.random()*360,4,3) then
            CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(entity.EntityId,3013,'霸体 · 发射!')
        end
    end
end
return Card
