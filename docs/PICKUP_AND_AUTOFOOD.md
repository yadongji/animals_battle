# 角色拾取限制与本命食物自动进食

当前规则覆盖旧文档里「猫拿武器」和「本命食物先 E 拾取再左键」的描述。角色 ID 与外观/皮肤无关：胖橘皮肤同样遵守 1004 的限制。

| 角色 | 自动食物 | 行为 |
|---|---|---|
| 1001 黑帮大熊猫 | 2201 竹笋 | 直接触发原 Lua 1 秒消化、26 HP 与困意奖励；不换掉手里的武器 |
| 1002 嘴硬柴柴 | 2202 | 直接触发原 Lua 消化、24 HP 与专属奖励；咬人期间不吃；2201 仍可作为外来食物拾取并手动吃出火箭 |
| 1003 冰河松鼠 | 2205 栗子、2203 奶酪 | 直接囤腮帮，最多 MaxNuts；满腮后2205留在地面、不回血，2203仍按原 Lua 食物规则消化回血；均不占手 |
| 1004 圆头耄耋 | 2204 小鱼干 | 自动消化、24 HP；所有道具/武器都不能持有。E 仅保留举人、休息椅和拔头顶榴莲 |
| 1005 篮球鸡哥 | 2104 薯条 | 直接消化、25 HP；手里篮球保持不变；2005 篮球仅限 1005 |

本命食物 CanInteract 为 false，因此即使尚未吃掉、正在消化或有短暂保护，也不出现 E 拾取徽章。非本命食物仍可由猫以外的角色拾取并物理投掷；原 Food ActionId=4 保留。

## 实现与参数

- AnimalCarryComp.TickAutoFood 只在 Host/SoloHost 战斗 Tick 扫描，倒序访问 Items，最多成功消费一份，避免移除集合元素后跳项。
- 水平距离 <= CollisionRadius + AutoFoodExtraRadius，垂直差 <= AutoFoodHeightTolerance。要求 CanAct、未被举、未坐椅；正在咬人的柴柴不可进食。
- FoodItemBase.TryConsumeDirectly 为新 C# 入口，复用原 DamagePipeline ActionId=3 与 Lua AnimalRules 的消化/回血。原 TryEat(AnimalEntity) 签名保留，用于合法手持外来食物；不会为迁就旧用例伪造重复吃成功。
- 消费后立即标记、退出 Items、停用对象并销毁，防止同帧重复消费。不会 ReleaseHeldItem 或修改当前武器。
- 松鼠 Collect 更新原 StoredNuts 字节并销毁食物；Spill 为原主人设置短暂自动回收保护，其他松鼠不受保护限制。
- 统一限制 CanInteract / SwapItem / Equip / OnPickedUp。四个派生道具也在拒绝后跳过武器卡牌事件、香蕉解除武装和气球点火等副作用。
- 榴莲头顶挂件使用独立的 AttachToHolder 物理挂件入口，不占手。猫按 E 或到时拔下后落到脚边；其他动物仍按原流程拿到手中。
- AI 只让猫追小鱼干；本命食物的停步距离取自动半径内侧，避免小松鼠停在旧 E 拾取距离之外。
- 客机使用相同的纯候选过滤；消费、伤害/回血、库存与销毁仅由 Host 决定。复用既有物品列表、StoredNuts、FoodMorph、HP 和可靠能力 Cue，无网络契约改动。

Inspector：Resources/P0BGameplayTuning.asset → Preferred food: hands-free host pickup：AutoFoodExtraRadius=.78、AutoFoodHeightTolerance=1.6、SpilledFoodOwnerGrace=1.2。松鼠容量沿用 Resources/AllStarCombatTuning.asset 的 MaxNuts；板栗2205专用拾取半径为同一资源的 ChestnutPickupExtraRadius=.80。独立刷新、塞嘴与密集踩滑规则见 [CHAIR_CHESTNUT_ECOLOGY.md](CHAIR_CHESTNUT_ECOLOGY.md)。

## 验收入口

- 独立玩家：-arenaPickupFoodTest <输出目录>，PickupFoodSmokeCheck。
- 实际双进程：Tools/Run-PickupFood-Network-Validation.ps1 -RunName <唯一名称>，端口 17800。
- 证据与完整文件清单：Artifacts/pickup-autofood-20261209/REPORT.md。

旧测试明确依赖「猫持武器」「本命食物在手里」「栗子按手持食品消化回血」的断言，与本轮正式规则冲突。没有通过豁免生产规则或删除用例掩盖这些冲突；逐项结果保存在报告中。AllStarCombatSmokeCheck 已改为验证栗子短暂回收保护和无手囤积，原作用覆盖保留；RainbowPawsSmokeCheck 增加旧手持前置检查，避免空手被错误解引用。
