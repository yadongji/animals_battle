local M={}
local hints={
    [1]='左键攻击 / E 拾取',
    [2]='E 举起扔出场外',
    [3]='左键拍打 / 右键蓄力扔出',
    [4]='左键吃食物 / 右键蓄力扔出',
    [5]='右键猛甩 / E 立刻扔出',
    [6]='等待恢复 / T 表情',
    [7]='左键/J 快速投篮 / 满体力空格三连击',
}
function M.Hint(code)return hints[code] or '' end
function M.FrenzyCaption()return '疯狂时刻 · 道具刷新加速！' end
return M
