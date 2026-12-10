local Card={Threshold=5,WindowDuration=2.5,BaseCooldown=10,CooldownPerLevel=2,BaseHeal=18,HealPerLevel=8}
local R=require('Combat.CardRuntime')
local Rules=require('Combat.AnimalRules')
local Bridge=CS.ArenaAnimals.LuaBridge.LuaCombatBridge
function Card.OnEquip(entity)
 local s=R.State(entity);s.ironUntil=nil;s.ironCooldownUntil=nil
end
function Card.OnUnequip(entity) Card.OnEquip(entity) end
function Card.OnTick(entity,dt)
 local s=R.State(entity);if s.ironUntil and R.time+.00001>=s.ironUntil then s.ironUntil=nil end
end
function Card.OnTakeDamage(entity,ctx)
 if not ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.Food) then return end
 local eating=ctx.ActionId==3
 local incoming=ctx.ActionId==4 and ctx.Attacker~=nil and ctx.Attacker~=entity
 if not eating and not incoming then return end
 -- Own food keeps its normal affinity when eaten; only stealing invokes the card.
 if eating and Rules.IsPreferredFood(entity,ctx.ItemConfigId) then return end
 local s=R.State(entity);local active=s.ironUntil and R.time<s.ironUntil-.00001
 local ready=R.time+.00001>=(s.ironCooldownUntil or 0)
 if eating then
  if active or not ready then return end
 else
  local critical=entity.CurrentHp<=Card.Threshold or entity.CurrentHp-math.max(0,ctx.FinalDamage)<=Card.Threshold
  if not critical or (not active and not ready) then return end
 end
 local level=R.Level(entity,3009)
 if not active then
  s.ironUntil=R.time+Card.WindowDuration
  s.ironCooldownUntil=s.ironUntil+math.max(2,Card.BaseCooldown-Card.CooldownPerLevel*(level-1))
 end
 ctx.FoodOverride=true;ctx.FoodAccepted=true;ctx.FinalDamage=0
 ctx.HealTargetAmount=Card.BaseHeal+Card.HealPerLevel*(level-1);ctx.RestoreTargetStamina=1
 ctx.StatusToApply=0;ctx.StatusDuration=0;ctx.SpeedDuration=0;ctx.KnockbackForce=0;ctx.HasVelocityOverride=false
 ctx.SuppressDebt=true;ctx.WakeTarget=false
 Bridge.NotifyCardTriggered(entity.EntityId,3009,eating and '铁胃偷吃·真香!' or '残血铁胃·真香!')
end
return Card