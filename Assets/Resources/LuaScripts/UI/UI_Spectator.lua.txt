local View={}
function View.OnSnapshot(view,s)
    local title=s.Overview and '全景吃瓜视角 · 休息席观战中' or
        string.format('正在观战：%s  (HP %d / %d)',s.TargetName or '',math.ceil(s.Hp),math.ceil(s.MaxHp))
    local keys='左键 / D 下一名 · A 上一名   ·   右键 / 空格 切换全景视角   ·   T 休息席表情'
    if s.CanSkip then keys=keys..'   ·   Enter 跳过本轮（单人）' end
    view:SetSpectatorHud(s.Active,title,keys)
end
return View
