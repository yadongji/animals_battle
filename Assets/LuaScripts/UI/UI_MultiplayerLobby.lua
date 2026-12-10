local Lobby={}
local humanNames={}
local hats={[1]='纸板皇冠',[2]='博士方帽',[3]='粉色蝴蝶结',[4]='头顶咸鱼'}
function Lobby.HumanName(id) return humanNames[id] end
local animals={[1001]='黑帮大熊猫',[1002]='嘴硬柴柴',[1003]='冰河松鼠',[1004]='圆头耄耋',[1005]='篮球鸡哥'}
function Lobby.OnState(view,state,localId,host,multiplayer)
    for id=1,5 do
        local slot=state:GetSlot(id)
        humanNames[id]=slot.IsHuman and slot.DisplayName or nil
        local tag=id==1 and '房主' or ('槽位 '..id)
        if id==localId then tag=tag..' · 你' end
        local variant=slot.AnimalConfigId==1004 and slot.CatSkinId==1 and " · 大橘为重" or ""
        local ready=slot.IsHuman and (slot.IsReady and '已准备' or '等待准备') or '自动补齐'
        view:SetSlot(id,tag..'\n'..(slot.DisplayName or 'AI 补位')..'\n'..(animals[slot.AnimalConfigId] or '待选择')..variant..'\n'..ready..(hats[slot.HatId] and ('\n'..hats[slot.HatId]) or ''),slot.IsHuman,id==localId)
    end
    local map=state.SelectedMapId==2 and '魔鬼学习桌' or '经典圆盘'
    local hint=host and '可自由同选动物；所有真人准备后开始，剩余空槽由 AI 补齐。' or '选择你的动物并点击准备；换动物或房主换地图后需重新准备。'
    view:SetRoomPresentation(multiplayer and state.InLobby,'大乱斗 · 联机准备大厅',state.RoomCodeOrAddress or '',map,host,state.CanStart,state:GetSlot(localId).IsReady,hint)
end
function Lobby.OnAction(view,action,value)
    if action=='solo' then view:StartSolo()
    elseif action=='host' then view:CreateRoom()
    elseif action=='join' then view:JoinRoom()
    elseif action=='pick' then view:SendPick(value)
    elseif action=='map' then view:SendMap(value)
    elseif action=='ready' then view:SendReady(not view.LocalReady)
    elseif action=='start' then view:StartPreparedMatch()
    elseif action=='copy' then view:CopyRoomAddress()
    elseif action=='return' then view:ReturnToRoom()
    elseif action=='invite' then view:InviteSteamFriends()
    elseif action=='transport' then view:ToggleTransport() end
end
return Lobby
