local Hud={}
local character,opponents=1001,4
local Draft=require('UI.UI_CardDraft')
local states={[0]='自由行动','眩晕中','睡着了 Zzz','被债务压趴','插地中','喘口气','害怕中','信号不稳','失控滑行','被扔飞行中',[10]='已淘汰 · 观战中'}
local items={[2001]='好折凳',[2101]='香蕉皮',[2102]='榴莲',[2103]='红花账单'}
local phase=0
local species={panda=1001,beetle=1002,rat=1003,cat=1004,gull=1005}
local titles={[1001]='黑帮大熊猫 · 熟睡回血',[1002]='嘴硬柴柴 · 前扑挂咬 / 拆家',[1003]='冰河松鼠 · 囤松果 / 蹦跳',[1004]='圆头耄耋 · 极速猫猫拳',[1005]='篮球鸡哥 · 远程投篮 / 回旋三连击'}
local gauges={[1001]='困意 / 睡满回20%HP',[1002]='空格前扑挂咬 / 拆椅子 / 竹笋火箭',[1003]='囤松果(最多5颗) / 重击撒一地',[1004]='3拍累瘫 / 空格蹬脸跳',[1005]='满体力空格回旋三连 / 右键三连弹'}
for _,row in ipairs(require('Config.Gen.items')) do items[row.id]=row.display_name end
function Hud.OnAction(view,action)
    if action=='continue' and phase==5 and CS.ArenaAnimals.Core.GameEntry.Instance.NetService.IsMultiplayerSession then
        CS.ArenaAnimals.UI.MultiplayerLobbyView.Instance:ReturnToRoom();return
    end
    if action=='continue' and phase==4 then view:RequestContinue();return end
    if species[action] then character=species[action]
    elseif action=='brawl' then opponents=opponents==1 and 4 or 1 end
    view:RequestStart(character,opponents)
end
local Room=require('UI.UI_MultiplayerLobby')
function Hud.OnHud(view,s)
    local net=CS.ArenaAnimals.Core.GameEntry.Instance.NetService
    local localId=net.LocalEntityId
    phase=tonumber(s.Phase)
    local id=tonumber(s.AnimalConfigId);local title=titles[id] or titles[character];view:SetAnimalGaugeCaption(gauges[id] or gauges[character])
    local held=s.IsCarrying and string.format('%.1f秒抓扔 · 再按右键立即扔出',s.HoldDuration) or (items[s.HeldItemId] or '空手 · 三连击可打晕')
    if s.HeldItemId==2001 then held=held..'  耐久 '..s.Durability end
    if s.InfiniteStamina then held=held..string.format('　狂欢锁血 / 无限体力 %.1fs',s.BuffRemaining) end
    local state=states[tonumber(s.Status)] or '自由行动'
    if phase==3 and s.AttackCooldownRemaining>0.01 then state=state..string.format('  攻击CD %.1fs',s.AttackCooldownRemaining) end
    if phase==3 and s.ItemThrowCooldownRemaining>0.01 then state=state..string.format('  投掷CD %.1fs',s.ItemThrowCooldownRemaining) end
    local ended=phase>=4
    local scores={s.Score1,s.Score2,s.Score3,s.Score4,s.Score5};local ranks={s.Rank1,s.Rank2,s.Rank3,s.Rank4,s.Rank5}
    local standings={};local orderIds={}
    for i=1,s.Total do orderIds[#orderIds+1]=i end
    table.sort(orderIds,function(a,b)
        if scores[a]~=scores[b] then return scores[a]>scores[b] end
        local ra=(ranks[a] and ranks[a]>0) and ranks[a] or 99
        local rb=(ranks[b] and ranks[b]>0) and ranks[b] or 99
        if ra~=rb then return ra<rb end
        return a<b
    end)
    for pos,i in ipairs(orderIds) do
        local name=i==localId and '你' or ('AI '..i)
        if i~=localId and net.IsMultiplayerSession then name=Room.HumanName(i) or name end
        standings[#standings+1]=string.format('#%d  %s　 末轮第 %d　 ·　 总分 %d 分',pos,name,ranks[i],scores[i])
    end
    local banner=''
    if phase==5 then banner=(orderIds[1]==localId) and '三轮结束 · 你是积分冠军！' or '三轮结束 · 积分总结算'
    elseif ended then banner=string.format('第 %d 轮结束 · %s',s.Round,s.WinnerId==localId and '你吃鸡了！' or ('槽位 '..s.WinnerId..' 吃鸡')) end
    view:SetHud(title,s.Hp,s.MaxHp,s.Stamina,s.Gauge,
      string.format('第 %d/%d 轮  ·  积分 %d\n存活 %d/%d　 %03ds　 圈 %.1fm',s.Round,s.TotalRounds,s.LocalPoints,s.Alive,s.Total,math.max(0,math.ceil(s.Remaining)),s.ArenaRadius),
      state..'   /   '..held,banner,ended)
    local counts,order={},{};for _,card in ipairs({s.CardA,s.CardB,s.CardC}) do if card>0 then if not counts[card] then counts[card]=0;order[#order+1]=card end;counts[card]=counts[card]+1 end end
    local lines={ITEM_BATTLE_ENABLED and '本轮恶搞道具 · 按 Q 使用' or '当前强化'};if not ITEM_BATTLE_ENABLED then for _,card in ipairs(order) do lines[#lines+1]=Draft.ShortName(card)..'  Lv.'..counts[card]..(s.OverloadStacks>0 and (' (+'..s.OverloadStacks..')') or '') end end
    local cardText=table.concat(lines,'\n')
    local caption=phase==4 and ('下一轮（'..math.ceil(s.Remaining)..'s）') or '再战三轮'
    if phase==5 and net.IsMultiplayerSession then caption=net.IsHost and '返回准备大厅' or '等待房主返回大厅' end
    view:SetProgressionHud(cardText,table.concat(standings,'\n'),caption)
end
return Hud
