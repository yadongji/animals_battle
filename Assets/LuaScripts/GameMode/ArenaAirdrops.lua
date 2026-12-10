-- Elimination rewards only. Execute is an explicit developer diagnostic, never scheduled.
local A={time=0,pending=nil,reversalUntil=0,finalTriggered=false}
local Api=CS.ArenaAnimals.LuaBridge.ArenaWorldApi
function A.Reset()
 A.time=0;A.pending=nil;A.reversalUntil=0;A.finalTriggered=false;A.seen={};Api.ShowAirdrop(0,0,false,0)
end
function A.Start() A.Reset() end
function A.Stop() A.Reset() end
function A.OnEliminated(id,x,z)
 if ITEM_BATTLE_ENABLED then return end -- Old numeric/healing rewards are not the active-prop ruleset.
 if not Api.ProgressionEnabled or not Api.InCombat then return end
 if A.seen[id] then return end;A.seen[id]=true
 Api.DropOverloadBall(x,z)
 if Api.PlayerCount==5 and Api.AliveCount==2 and not A.finalTriggered then
  A.finalTriggered=true;A.pending={at=A.time+Api.AirdropWarning};Api.ShowAirdrop(5,Api.AirdropWarning,true,0)
 end
end
function A.Tick(dt)
 if not Api.ProgressionEnabled then return end
 A.time=A.time+dt
 if ITEM_BATTLE_ENABLED then return end -- Keep explicit legacy diagnostics' durations finite.
 if A.pending then
  local left=math.max(0,A.pending.at-A.time)
  if Api.AliveCount<2 then A.pending=nil;Api.ShowAirdrop(0,0,false,0)
  elseif left<=.001 then A.pending=nil;Api.DropBuffBall(1);Api.ShowAirdrop(0,0,false,0)
  else Api.ShowAirdrop(5,left,true,0) end
 end
end
function A.Execute(id)
 if not Api.InCombat then return end
 if id==1 then for i=1,3 do Api.DropItem(2001,i*2-4,4,6) end
 elseif id==2 then for i=1,4 do Api.DropItem(2102,i*2-5,4,7) end
 elseif id==3 then A.reversalUntil=A.time+5
 elseif id==4 then Api.DropBuffBall(1) end
end
function A.TransformDamage(ctx)
 if A.reversalUntil<=A.time or not ctx.Attacker or ctx.Attacker==ctx.Target or ctx.FinalDamage<=0 then return end
 ctx.HealTargetAmount=ctx.HealTargetAmount+ctx.FinalDamage;ctx.FinalDamage=0;ctx.LifeStealRatio=0;ctx.HealAttackerAmount=0
 ctx.StatusToApply=0;ctx.StatusDuration=0;ctx.SpeedDuration=0;ctx.HasVelocityOverride=false;ctx.KnockbackForce=2;ctx.SuppressDebt=true;ctx.WakeTarget=false
end
return A
