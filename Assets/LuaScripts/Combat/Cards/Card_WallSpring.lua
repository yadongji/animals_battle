local Card = {}
local R=require('Combat.CardRuntime')
function Card.OnTakeDamage(entity,ctx)
    local extra=R.Level(entity,3014)-1
    if not ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) or not R.Ready(entity,'wallSpring',math.max(1,10-extra*3)) then return end
    ctx.FinalDamage=0; ctx.StatusToApply=0; ctx.StatusDuration=0; ctx.KnockbackForce=0
    local n=ctx.KnockbackDirection
    local speed=18+extra*4;ctx.HasVelocityOverride=true; ctx.VelocityOverride=CS.UnityEngine.Vector3(n.x*speed,3,n.z*speed); ctx.MotionLockDuration=.25
    CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(entity.EntityId,3014,'弹回去!')
end
return Card
