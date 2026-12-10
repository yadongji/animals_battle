-- LoL 式快捷表情轮盘 UI 视图逻辑（按住 T 呼出 5 向轮盘，轻按 T 发默认主表情，CD 2.5s）
local UI_EmoteWheel = {}

UI_EmoteWheel.DefaultEmoteId = 5001 -- 5001: 嘲讽大笑
UI_EmoteWheel.WheelSlots = {
    5001, -- 上：嘲讽大笑
    5002, -- 右上：哭唧唧
    5003, -- 右下：大问号
    5004, -- 左下：红温冒烟
    5005, -- 左上：弱赞
}

function UI_EmoteWheel.ResolveSlotByAngle(angleDegrees)
    local normalized = (angleDegrees % 360 + 360) % 360
    local sector = math.floor(normalized / 72) + 1
    return UI_EmoteWheel.WheelSlots[sector] or UI_EmoteWheel.DefaultEmoteId
end

return UI_EmoteWheel
