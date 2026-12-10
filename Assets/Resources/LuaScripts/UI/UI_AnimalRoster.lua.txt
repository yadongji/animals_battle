local rows=require('Config.Gen.animals')
local skills={
 [1001]='翻滚碾压 · 睡觉回血 · 重装抡凳',
 [1002]='空格前扑挂咬 · 拆椅子 · 竹笋放屁火箭',
 [1003]='拾食囤栗子(最多5颗) · 重击漏栗子 · 蹦跳甩尾',
 [1004]='三拍累瘫 · 后脚蹬脸 · 激光催眠打滑',
 [1005]='快速投篮 · 满体力回旋三连 · 三分三连弹'
}
local View={}
function View.Describe(id)
 for _,row in ipairs(rows) do if row.id==id then return row.display_name..'\n'..skills[id] end end
 return ''
end
return View
