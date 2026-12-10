local Card = {}
local R=require('Combat.CardRuntime')
local Api=CS.ArenaAnimals.LuaBridge.ArenaWorldApi
function Card.OnItemPickedUp(entity,item)
    local state=R.State(entity); local key=item:GetInstanceID()
    if not state.chairs[key] then item:AddBonusDurability(2); state.chairs[key]=true end
end
function Card.OnWeaponBroken(entity,item)
    CS.ArenaAnimals.LuaBridge.LuaCombatBridge.NotifyCardTriggered(entity.EntityId,3005,'折凳爆!')
    local extra=R.Level(entity,3005)-1;Api.Pulse(entity.EntityId,item.transform.position,3.5+extra*.7,0,18+extra*5)
end
return Card
