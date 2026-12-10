local Card = {}
local R=require('Combat.CardRuntime')
function Card.OnDealDamage(entity,ctx) ctx.LifeStealRatio=ctx.LifeStealRatio+.6+.2*(R.Level(entity,3002)-1) end
function Card.OnDamageResolved(entity,ctx)
    if ctx.ActualAttackerHealing>0 then CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggeredFrom(entity.EntityId,3002,ctx.Target.EntityId,'+HP') end
end
function Card.OnTakeDamage(entity,ctx)
    ctx.FinalDamage=ctx.FinalDamage*1.5; ctx.KnockbackForce=ctx.KnockbackForce*1.5
    if ctx.HasVelocityOverride then local v=ctx.VelocityOverride; ctx.VelocityOverride=CS.UnityEngine.Vector3(v.x*1.5,v.y*1.5,v.z*1.5) end
end
return Card
