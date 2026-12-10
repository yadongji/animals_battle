-- Lua owns card timers and per-round state. C# stores only physical modifiers.
local R = { actors = {}, time = 0 }
function R.State(actor)
    local id = actor.EntityId
    if not R.actors[id] then R.actors[id] = { actor = actor, cards = {}, cooldowns = {}, chairs = {} } end
    return R.actors[id]
end
function R.Reset() R.actors = {}; R.time = 0 end
function R.Level(actor,id) return math.max(1,actor:GetCardLevel(id))+(actor.Roguelike.OverloadStacks or 0) end
function R.Ready(actor, key, cooldown)
    local state = R.State(actor)
    if (state.cooldowns[key] or -100) > R.time then return false end
    state.cooldowns[key] = R.time + cooldown
    return true
end
function R.Flat(actor)
    return actor:HasStatus(1) or actor:HasStatus(2) or actor:HasStatus(3) or actor:HasStatus(5)
end
return R
