-- 轻量 Lua 侧事件总线（用于 UI 视图逻辑与玩法模块解耦）
local LuaEventBus = {}
local listeners = {}

function LuaEventBus.On(eventName, handler)
    if not listeners[eventName] then
        listeners[eventName] = {}
    end
    table.insert(listeners[eventName], handler)
end

function LuaEventBus.Off(eventName, handler)
    local list = listeners[eventName]
    if not list then return end
    for i = #list, 1, -1 do
        if list[i] == handler then
            table.remove(list, i)
        end
    end
end

function LuaEventBus.Emit(eventName, ...)
    local list = listeners[eventName]
    if not list then return end
    for i = 1, #list do
        list[i](...)
    end
end

return LuaEventBus
