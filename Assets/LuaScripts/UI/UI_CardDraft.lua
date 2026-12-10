local D={MaxSelectCount=1,OfferedCardIds={},epoch=0,previous={},active=false}
local Cards=require('Combat.CardRegistry')
local Api=CS.ArenaAnimals.LuaBridge.ArenaWorldApi
local Props=require('Combat.ItemBattleProps')
local descriptions={
 [3001]={'拼多锁血','濒死锁血，挨打缩小','生存','#70E5B0'},
 [3002]={'脆皮吸血','打人吸血，自己更脆','爆发','#F27794'},
 [3005]={'折凳批发','折凳更耐用，碎了炸人','武器','#F4BA60'},
 [3006]={'威斯大力','举人更久，砸墙更狠','抓扔','#B5A1FF'},
 [3009]={'残血铁胃','≤5血接食回血，有冷却','反应','#8EDCEA'},
 [3012]={'边逃留蕉','闪避挨重击，脚下留蕉','陷阱','#F7DC73'},
 [3013]={'躺平正义','躺着霸体，还能弹道具','反击','#92C3F5'},
 [3014]={'弹簧护墙','撞墙不疼，还能弹回去','生存','#A5EDCD'}}
D.Descriptions=descriptions
function D.ShortName(id) return descriptions[id] and descriptions[id][1] or '—' end
function D.Draw(count,exclude)
 local pool={};for _,id in ipairs(Cards.Pool) do if not exclude or not exclude[id] then pool[#pool+1]=id end end
 if #pool<count then for _,id in ipairs(Cards.Pool) do if exclude and exclude[id] then pool[#pool+1]=id end end end
 if ITEM_BATTLE_ENABLED then
  local result={};for i=1,count do local total=0;for _,id in ipairs(pool) do total=total+(Props.Weights[id] or 1) end
   local roll=math.random(total);for n,id in ipairs(pool) do roll=roll-(Props.Weights[id] or 1);if roll<=0 then result[#result+1]=id;table.remove(pool,n);break end end
  end;return result
 end
 for i=#pool,2,-1 do local j=math.random(i);pool[i],pool[j]=pool[j],pool[i] end
 local result={};for i=1,count do result[i]=pool[i] end;return result
end
local function offer() D.epoch=Api.DraftId;Api.SetDraftOffer(table.unpack(D.OfferedCardIds)) end
function D.Prepare()
 Cards.Pool=ITEM_BATTLE_ENABLED and Props.Pool or Cards.LegacyPool
 D.OfferedCardIds=D.Draw(3);offer()
 for id=2,Api.PlayerCount do Api.GrantDraftCard(id,D.Draw(1)[1]) end
end
function D.Confirm(id)
 if not D.active and Api.Phase~=2 then return end
 if type(id)~='number' or id<0 then id=D.OfferedCardIds[math.random(#D.OfferedCardIds)] end
 Api.ConfirmDraft(D.epoch,id)
end
function D.AutoConfirm() D.Confirm(-1) end
function D.Roll()
 if not Api.TryUseDraftReroll(D.epoch) then return false end
 local old={};for _,id in ipairs(D.OfferedCardIds) do old[id]=true end
 D.OfferedCardIds=D.Draw(3,old);offer();return true
end
function D.OnSnapshot(view,s)
 D.active=s.Active
 view:SetVisible(s.Active);if not s.Active then return end
 D.epoch=s.DraftId
 if s.OfferA>0 and s.OfferB>0 and s.OfferC>0 then D.OfferedCardIds={s.OfferA,s.OfferB,s.OfferC} end
 D.previous={};for _,id in ipairs({s.PreviousA,s.PreviousB,s.PreviousC}) do if id>0 then D.previous[#D.previous+1]=id end end
 local seconds=math.ceil(s.Remaining)
 if D.renderEpoch~=s.DraftId or D.renderSeconds~=seconds then
  if ITEM_BATTLE_ENABLED then view:SetHeader(string.format('恶搞道具赛 · 第 %d / 3 轮',s.Round),string.format('开局 3 选 1 · %02d 秒 · 按 Q 使用，左键攻击，右键扔东西',seconds),s.Rerolls>0)
  else view:SetHeader(string.format('第 %d / 3 轮 · 三选一',s.Round),string.format('点一张立即开战 · %02d 秒后自动选择 · 同名升星',seconds),s.Rerolls>0) end
 end
 if D.renderEpoch==s.DraftId and D.renderA==s.OfferA and D.renderB==s.OfferB and D.renderC==s.OfferC then D.renderSeconds=seconds;return end
 D.renderEpoch=s.DraftId;D.renderSeconds=seconds;D.renderA=s.OfferA;D.renderB=s.OfferB;D.renderC=s.OfferC
 for slot,id in ipairs(D.OfferedCardIds) do
  local level=1;for _,owned in ipairs(D.previous) do if owned==id then level=level+1 end end
  local c=descriptions[id] or Props.Descriptions[id]
  if ITEM_BATTLE_ENABLED then view:SetCard(slot-1,id,c[1],c[2],c[3],c[4],false)
  else view:SetCard(slot-1,id,c[1]..'  Lv.'..level,c[2],c[3],c[4],level>1) end
 end
end
function D.OnAction(view,id) if id==-2 then D.Roll() else D.Confirm(id) end end
return D
