-- Chemical policy is a discrete Lua decision, not a per-physics-frame bridge.
local R={}
function R.ShouldConduct(itemId,touchesWater) return itemId==2502 and touchesWater==true end
return R
