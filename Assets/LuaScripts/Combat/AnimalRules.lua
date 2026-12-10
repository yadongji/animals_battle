local Rules={}
local tuning=CS.ArenaAnimals.Config.P0BGameplayTuning
local Effects=CS.ArenaAnimals.Combat.AnimalEffects
local Runtime=require('Combat.CardRuntime')
local StudyDesk=require('Combat.StudyDeskRules')
local Feedback=CS.ArenaAnimals.Config.ArenaCombatFeedbackTuning
local foods={ [2201]={1001,26},[2202]={1002,24},[2203]={1003,22},[2204]={1004,24},[2104]={1005,25},[2205]={1003,3} }
function Rules.IsPreferredFood(actor,id) local food=foods[id];return food~=nil and actor.AnimalConfigId==food[1] end
local function reward(actor,food,c)
    c.HealTargetAmount=food[2]
    if food[1]==1001 then actor.SpecialGauge=math.max(0,actor.SpecialGauge*.5)
    elseif food[1]==1002 and actor.Beetle~=nil then actor.Beetle:GrowBall(.2)
    elseif food[1]==1003 then c.SpeedMultiplier=1.4;c.SpeedDuration=2.5
    elseif food[1]==1004 then actor.SpecialGauge=0;actor.Cat:StabilizeMotion()
    elseif food[1]==1005 then actor.Seagull:ResetCooldown() end
end
local function cancel(actor)
    local state=Runtime.State(actor)
    if not state.digestion then return end
    state.digestion=nil;actor:BeginFoodMorph(0,.1)
    Effects.Cue(actor,11,nil,.25)
end
function Rules.Tick(actor)
    local state=Runtime.State(actor);local meal=state.digestion
    if not meal then return end
    if not actor.IsAlive or actor.IsCarried or actor:HasStatus(1) or actor:HasStatus(2) or actor:HasStatus(4) or actor:HasStatus(9) then cancel(actor);return end
    if Runtime.time+.00001>=meal.untilTime then Effects.Action(actor,6) end
end
function Rules.Resolved(c)
    if not c or not c.Target then return end
    local heavy=c.FeedbackKind==2 or c.FeedbackKind==3 or c.FeedbackKind==5 or c.FeedbackKind==6
    if (heavy and c.RawDamage>0) or (c.StatusToApply~=0 and c.StatusToApply~=3 and c.StatusDuration>0) then cancel(c.Target) end
end
function Rules.Apply(c)
    -- Species trade-off belongs to the Lua damage rules, before the item-specific reaction.
    if (c.ActionId==0 or (c.ActionId==4 and c.FoodPhase==0)) and c.Attacker and c.Attacker.AnimalConfigId==1004 and c.ItemConfigId~=0 and c.RawDamage>0 then
        c.FinalDamage=c.FinalDamage*.75
    end
    if StudyDesk.Apply(c) then return end
    local actor=c.Target;local t=tuning.Current
    if c.ActionId==20 then
        if actor.AnimalConfigId==1003 and c.Attacker==actor then
            local n=math.max(1,math.min(5,c.ChargeTier));local star=CS.ArenaAnimals.Config.AllStarCombatTuning.Current
            if n==1 then c.HealTargetAmount=star.NutSwallowHeal1 elseif n==2 then c.HealTargetAmount=star.NutSwallowHeal2
            elseif n==3 then c.HealTargetAmount=star.NutSwallowHeal3 elseif n==4 then c.HealTargetAmount=star.NutSwallowHeal4 else c.HealTargetAmount=star.NutSwallowHeal5 end
            c.FoodAccepted=true
        end
        return
    end
    -- Deliberate species reaction uses the existing wrapped value-event bridge.
    -- The host component owns the delayed rigidbody impulse; clients only render its cue.
    if actor.AnimalConfigId==1002 and c.ItemConfigId==2201 and (c.ActionId==3 or c.ActionId==4) then
        c.FoodAccepted=true;c.FinalDamage=0;c.KnockbackForce=0;c.StatusToApply=0;c.StatusDuration=0
        if c.ActionId==3 or c.FoodPhase==1 then c.FoodMorphItemId=2201;c.FoodMorphDuration=.5;Effects.Cue(actor,57,nil,.5) end
        return
    end
    if c.ActionId==8 then cancel(actor);return end
    if c.ActionId==6 then
        local state=Runtime.State(actor);local meal=state.digestion
        if meal and Runtime.time+.00001>=meal.untilTime then
            state.digestion=nil;local food=foods[meal.id]
            actor:BeginFoodMorph(0,.1)
            if food then reward(actor,food,c);c.FoodAccepted=true;Effects.Cue(actor,10,'嗝——！',.65) end
        end
        return
    end
    if c.ActionId==0 and c.RawDamage>0 and not c:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) then
        -- HeldItem and CurrentDurability already exist in the generated xLua wraps.
        -- DamagePipeline has rejected blocked hits before this hook; durability is spent after the sweep.
        local chair=c.IsMelee and c.ItemConfigId==2001 and c.Attacker and c.Attacker.HeldItem
        local finalChair=chair and chair.ItemConfigId==2001 and chair.CurrentDurability==1
        if actor:HasStatus(3) and not finalChair and (c.KnockbackForce>0 or c.HasVelocityOverride) and not actor.Roguelike.PreventKnockback then
            local multiplier=Feedback.Current.FlattenKnockbackMultiplier
            c.KnockbackForce=c.KnockbackForce*multiplier
            if c.HasVelocityOverride then local v=c.VelocityOverride;c.VelocityOverride=CS.UnityEngine.Vector3(v.x*multiplier,v.y*multiplier,v.z*multiplier) end
            Effects.Cue(actor,13,nil,1.8)
        end
        if c.ItemConfigId==2001 and c.IsMelee then
            if finalChair then
                -- The breaking bonk restores the upright neck/head-hug silhouette.
                actor:ClearStatus(3)
                c.StatusToApply=1;c.StatusDuration=CS.ArenaAnimals.Config.ConfigTables.Tuning.ChairStun
            else
                c.StatusToApply=3;c.StatusDuration=Feedback.Current.FlattenDuration
                -- First hit is a downward squash; the next hit launches the mobile pancake.
                if not actor:HasStatus(3) then c.KnockbackForce=c.KnockbackForce*.35 end
            end
        end
    end
    if c.ActionId==5 then c.HealTargetAmount=22;return end
    if c.ActionId==1 then c.HealTargetAmount=actor.MaxHp*t.SleepHealFraction*math.max(.05,t.SleepHealInterval)/CS.ArenaAnimals.Config.ConfigTables.Tuning.PandaSleepDuration;return end
    if c.ActionId==2 then c.HealTargetAmount=t.ChairHealPerSecond*t.ChairHealInterval;c.RestoreTargetStamina=t.ChairStaminaPerTick;return end
    if c.ActionId==4 and c.FoodPhase==0 then
        local food=foods[c.ItemConfigId]
        if food and actor.AnimalConfigId==food[1] then c.FoodAccepted=true;c.FinalDamage=0;c.HealTargetAmount=food[2]
        end
        return
    end
    if c.ActionId~=3 and c.ActionId~=4 then
        return
    end
    local food=foods[c.ItemConfigId];if not food then return end
    if c.ActionId==4 then
        if not c.FoodAccepted then return end
        c.FinalDamage=0;c.KnockbackForce=not c.FoodOverride and c.ChargeTier>=3 and CS.ArenaAnimals.Config.ConfigTables.Tuning.FeedingBurpKnockback or 0
        c.FeedbackKind=0;c.StatusToApply=0;c.StatusDuration=0;c.WakeTarget=false
        c.FoodMorphItemId=c.ItemConfigId;c.FoodMorphDuration=CS.ArenaAnimals.Config.ConfigTables.Tuning.FoodMorphDuration
        if not c.FoodOverride then Effects.Cue(actor,8,c.ChargeTier>=3 and '嗝~ 噎住了! +HP' or '咕咚! +HP',.7) end
    end
    if c.FoodOverride then return end
    if actor.AnimalConfigId~=food[1] then Effects.Cue(actor,3,'呸！难吃!',.6);return end
    if c.ActionId==3 then
        if Runtime.State(actor).digestion then return end
        Runtime.State(actor).digestion={id=c.ItemConfigId,untilTime=Runtime.time+1}
        c.FoodAccepted=true;c.HealTargetAmount=0;c.FoodMorphItemId=c.ItemConfigId;c.FoodMorphDuration=1
        Effects.Cue(actor,9,'咕咚!',1)
    else reward(actor,food,c) end
end
return Rules
