local rules = require('Config.Gen.reaction_matrix')
local matrix = {}
for _, rule in ipairs(rules) do matrix[rule.animal_id * 10000 + rule.item_id] = rule end
local statuses = { Stun = 1, Sleep = 2, Crushed = 3, Stuck = 4, Exhausted = 5, Fear = 6 }
local ReactionMatrix = {}
local Effects=CS.ArenaAnimals.Combat.AnimalEffects
local messages={DurianHealsRat='臭味相投! +HP',DurianBuffsBeetleBall='嘴硬充能!',DurianBreaksSeagull='臭得打不动球!',WaterBlastsCat='讨厌碰水!'}
-- Present after all card hooks so a genuine override never emits a conflicting cause.
function ReactionMatrix.PresentResolved(ctx)
    if not ctx or not ctx.Target or ctx.FoodOverride or ctx.ActionId~=0 then return end
    if ctx.ItemConfigId==2102 and ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.Physical) and ctx.FeedbackKind~=0 then return end
    local rule=matrix[ctx.Target.AnimalConfigId*10000+ctx.ItemConfigId]
    local text=rule and messages[rule.lua_handler]
    if text then
        local positive=rule.lua_handler=='DurianHealsRat' or rule.lua_handler=='DurianBuffsBeetleBall'
        Effects.Cue(ctx.Target,positive and 1 or 3,text,.75)
    end
end
function ReactionMatrix.Apply(ctx)
    if not ctx or not ctx.Target or ctx.ItemConfigId == 0 then return end
    -- Smelly attacks wake a sleeping panda quietly. Melee wake-up is handled by the physics kernel.
    if ctx.ItemConfigId == 2102 and ctx.Target.AnimalConfigId == 1001 then ctx.WakeTarget = true end
    local rule = matrix[ctx.Target.AnimalConfigId * 10000 + ctx.ItemConfigId]
    if not rule then return end
    if ctx.ItemConfigId==2102 then
        local gas=ctx.FeedbackKind==0 or not ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.Physical)
        if not gas then
            -- Physical durian contact hurts every species equally. Affinity belongs to the ground cloud.
            ctx.StatusToApply=0;ctx.StatusDuration=0
            if ctx.Target.AnimalConfigId==1004 then ctx.ActionId=9 end
            return
        end
        ctx.RawDamage=0;ctx.FinalDamage=0;ctx.KnockbackForce=0;ctx.HasVelocityOverride=false;ctx.FeedbackKind=0;ctx.StatusToApply=0;ctx.StatusDuration=0
        if ctx.Target.AnimalConfigId==1003 then ctx.HealTargetAmount=ctx.HealTargetAmount+CS.ArenaAnimals.Config.DurianComedyTuning.Current.RatGasHeal
        elseif ctx.Target.AnimalConfigId==1002 then ctx.ActionId=10
        elseif ctx.Target.AnimalConfigId==1004 then ctx.ActionId=9
        elseif ctx.Target.AnimalConfigId==1005 then ctx.ActionId=11 end
        return
    end
    if rule.lua_handler=='DurianSickensCat' then
        local gas=ctx.FeedbackKind==0 or not ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.Physical)
        ctx.FinalDamage=gas and 0 or ctx.FinalDamage*rule.damage_multiplier
        ctx.StatusToApply=0;ctx.StatusDuration=0;ctx.ActionId=9
        if gas then ctx.RawDamage=0;ctx.KnockbackForce=0;ctx.HasVelocityOverride=false;ctx.FeedbackKind=0 end
        return
    end
    ctx.FinalDamage = ctx.FinalDamage * rule.damage_multiplier
    ctx.HealTargetAmount = ctx.HealTargetAmount + rule.heal_amount
    local status = statuses[rule.status_to_apply]
    if status then ctx.StatusToApply = status; ctx.StatusDuration = rule.status_duration end
    if rule.status_to_apply == 'SpeedBoost' or rule.status_to_apply == 'AwakeFrenzy' then
        ctx.SpeedMultiplier = rule.status_to_apply == 'AwakeFrenzy' and 2 or 1.3
        ctx.SpeedDuration = rule.status_duration
    end
    if rule.lua_handler == 'PandaIgnoresDebt' then ctx.KnockbackForce = ctx.KnockbackForce * .3 end
    if rule.lua_handler == 'CoffeeWakesPanda' then ctx.WakeTarget = true end
    if rule.lua_handler == 'WaterBlastsCat' then ctx.KnockbackForce = ctx.KnockbackForce * 2.2 end
    if rule.lua_handler == 'DurianBuffsBeetleBall' and ctx.Target.Beetle~=nil then ctx.Target.Beetle:GrowBall(.25) end
end
return ReactionMatrix
