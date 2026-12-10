local R={}
local Effects=CS.ArenaAnimals.Combat.AnimalEffects
local Runtime=require('Combat.CardRuntime')
function R.Apply(c)
    if c.ActionId==12 then c.FinalDamage=0;c.KnockbackForce=0;c.StatusToApply=3;c.StatusDuration=2.6;return true end
    if c.ActionId==13 then
        c.SpeedMultiplier=.6;c.SpeedDuration=2.2
        Effects.Cue(c.Target,33,nil,2.2);return true
    end
    if c.ActionId~=0 then return false end
    if c.ItemConfigId==2301 then Effects.Cue(c.Target,128,nil,0)
    elseif c.ItemConfigId==2302 then
        local state=Runtime.State(c.Target)
        -- Draw without replacement: impacts vary, while three colours remain achievable in three hits.
        if not state.deskPaintBag or #state.deskPaintBag==0 then state.deskPaintBag={129,130,131} end
        local index=math.random(#state.deskPaintBag)
        local kind=table.remove(state.deskPaintBag,index)
        Effects.Cue(c.Target,kind,nil,2.5)
    elseif c.ItemConfigId==2303 then Effects.Cue(c.Target,132,nil,3) end
    return false
end
return R
