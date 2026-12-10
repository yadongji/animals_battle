local Card = {}
local R=require('Combat.CardRuntime')
function Card.OnDealDamage(entity,ctx) if ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) then ctx.FinalDamage=ctx.FinalDamage*(1+.3*(R.Level(entity,3006)-1)) end end
function Card.OnOpponentGrabbed(entity) CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(entity.EntityId,3006,'威斯克 · 2s!') end
function Card.OnEquip(entity)
    entity.Roguelike.HoldDurationMultiplier=2
    entity.Roguelike.ThrowDistanceOverride=CS.ArenaAnimals.LuaBridge.ArenaWorldApi.MaxThrowDistance
end
function Card.OnUnequip(entity) entity.Roguelike.HoldDurationMultiplier=1; entity.Roguelike.ThrowDistanceOverride=0 end
return Card
