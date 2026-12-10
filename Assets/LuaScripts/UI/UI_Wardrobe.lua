-- Discrete wardrobe economy and Chinese UI business rules; no per-frame Lua calls.
local M = {}
local items = {
    { '纸板小皇冠', 0, '免费也要当大王' },
    { '博士方帽', 120, '知识就是发型' },
    { '粉色大蝴蝶结', 150, '打架也要精致' },
    { '头顶咸鱼干', 200, '摸鱼摸到头顶' },
}
function M.Price(id) return items[id] and items[id][2] or 0 end
function M.CatSkinPrice(id) return id == 1 and 180 or 0 end
local accessories={
    [1]={{'大佬墨镜',0},{'像素墨镜',180}},
    [2]={{'粉红领结',0},{'大金链子',160}},
    [3]={{'摸鱼小书包',0},{'英雄小披风',220}},
}
function M.AccessoryPrice(slot,id) local row=accessories[slot] and accessories[slot][id];return row and row[2] or 0 end
function M.PresentAccessories(view,slot,balance,owned,equipped)
    for id,row in ipairs(accessories[slot] or {}) do
        local has=math.floor(owned/2^id)%2==1
        view:SetItem(id,row[1]..'\n全动物通用 · 重击崩坏\n'..(equipped==id and '已佩戴' or has and '佩戴' or row[2]..' 币解锁'),equipped~=id and (has or balance>=row[2]))
    end
end
function M.Reward(champion, awards) return (champion and 100 or 50) + math.max(0, math.min(11, awards)) * 30 end
function M.Present(view, balance, owned, hat, reward, catOwned, catSkin)
    catOwned, catSkin = catOwned or 0, catSkin or 0
    local fatOwned = math.floor(catOwned / 2) % 2 == 1
    view:SetCatSkin(0, "纤细小橘 · 1004 默认免费\n" .. (catSkin == 0 and "已使用" or "切换"), catSkin ~= 0)
    view:SetCatSkin(1, "大橘为重 · 1004 专属\n" .. (catSkin == 1 and "已使用" or fatOwned and "切换" or "180 摸鱼币解锁"), catSkin ~= 1 and (fatOwned or balance >= M.CatSkinPrice(1)))
    view:SetWallet('摸鱼币余额  ' .. balance, '本局获得  +' .. reward .. ' 摸鱼币     ·     余额 ' .. balance)
    for id, row in ipairs(items) do
        local has = math.floor(owned / 2 ^ id) % 2 == 1
        local action = hat == id and '已佩戴' or has and '佩戴' or (row[2] .. ' 币解锁')
        view:SetItem(id, row[1] .. '\n' .. row[3] .. '\n\n' .. action, hat ~= id and (has or balance >= row[2]))
    end
end
return M
