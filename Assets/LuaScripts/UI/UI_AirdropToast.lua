local U={}
local names={'折凳大甩卖','天降榴莲雨','伤害大反转','拼多多狂欢球'}
function U.OnSnapshot(view,s)
    local name=names[s.EventId] or ''
    local text=s.EventId==5 and string.format('决胜时刻 · 中央金球降临  %d',math.max(1,math.ceil(s.Remaining))) or (s.Warning and string.format('空投预警  %d　 ·　 %s',math.max(1,math.ceil(s.Remaining)),name) or name)
    if not s.Warning and s.EffectRemaining>0 then text=text..string.format('　 ·　 %.1f 秒',s.EffectRemaining) end
    view:SetAlert(text,s.Visible)
end
return U
