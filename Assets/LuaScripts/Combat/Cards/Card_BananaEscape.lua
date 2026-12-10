local Card = {}
local R=require('Combat.CardRuntime')
function Card.OnDodgeOrKnockback(entity,reason)
    if R.Ready(entity,'escape',math.max(1,3-.5*(R.Level(entity,3012)-1))) and CS.ArenaAnimals.LuaBridge.ArenaWorldApi.SpawnGroundItem(entity.EntityId,2101) then
        CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(entity.EntityId,3012,'')
    end
end
return Card
