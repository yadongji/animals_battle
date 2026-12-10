# 掉落物与空投系统审查 / 2026-12-09

本次只调整物品生命周期、补给调度与表现资源管理。卡牌/反应/空投调度继续由 Lua 决定，伤害、刷新和碰撞保持 Host 权威。`Assets/XLua/Gen/`、现有公共签名、`NetContracts.cs`、围墙与碰撞矩阵不改。

## 发现与修复

| 级别 | 发现 | 处理 |
|---|---|---|
| 高 | `ArenaWorldApi.DropItem` 用 `OnThrown(null, ...)` 生成自然补给，榴莲错误进入砸地爆裂分支 | 新增 C# `DropFromAir(Vector3)`，空投与工厂刷新使用明确的自然下落入口，不设置投掷状态/伤害所有者 |
| 高 | `WasThrown/Thrower` 在主动放下、拾取后残留，旧投掷可能影响后续落地 | 放下/拾取清除旧意图；普通落地爆裂要求 `WasThrown && Thrower` |
| 中 | 淘汰时从脑门脱落的已用榴莲与新补给共用匿名投掷标记 | 已核对旧测试仅约束淘汰坐标与解除挂头；改为自然落地且保留剩余 1 次命中，避免没有角色投掷也无故爆裂 |
| 中 | 空中武器不计入补刷配额，回落后可能超量 | 增加内部未持有配额，飞行物保留刷新名额；公开 `GroundCount` 含义不变 |
| 中 | Lua 手动空投能无视普通补给上限 | `DropItem` 按普通物品/食物/板栗分别使用相同补给配额 |
| 中 | 板栗初始 5/6、上限 12、3.2 秒补 1–2，与其他物品叠加杂乱 | 改为初始 3/4、上限 7、5.2 秒补 1；不改囤积上限 5、三栗踩滑、散射速度/冷却 |
| 中 | 聚堆只找列表第一颗板栗，所有新栗子偏向同一位置 | 无临时列表的水库抽样随机选种子；加入栗子间距与物品间距检查 |
| 中 | 物品/食物忽略板栗间距，预告结束也不复查位置 | 栗子参与间距；预告位置保留，并在真正刷新前复查；正确忽略自己的预留名额 |
| 中 | `PromptText` 拼接操作与配置名，频繁读取会分配 | `Configure` 一次缓存拾取、换取、鸡哥踢开三条字符串，属性只选择引用 |
| 中 | 每次食物预告创建/销毁物体、立牌、线条，并重复加载目录 | 每轮预建一个预告，缓存图集/立牌/圆圈，以 `SetActive`、纹理与位置更新复用 |
| 中 | 自然补给共享投掷物高弹性，落地容易散乱 | 自然下落第一次触地清零残余速度并休眠；不改共享物理材质、不影响玩家投掷/墙弹。板栗踩滑和松鼠吐栗子显式退出自然落地收束 |
| 中 | 爆裂/过期等待 `Destroy` 执行，期间注册表还能收集旧对象 | 立即退出注册表并隐藏，随后销毁；仍保留 `OnDestroy` 兜底和换轮清理 |
| 低 | 列表初始容量 16，补给+囤积吐出可能触发扩容 | 物品及快照物品列表预留 64；协议字段不变 |
| 低 | 奖励球无超时/掉出世界清理；标签逐帧查询主摄像机 | 奖励球增加有效战斗时间寿命与低于 -8 清理；缓存标签摄像机；生成入口补 Host 校验 |
| 低 | 折凳程序几何仅为四条腿临时创建两个整型数组 | 使用整数循环替代 |

## 资源与 GC 边界

- 预告 Mesh/材质使用共享目录与立牌；线条使用 `ArenaVisuals` 的共享材质。每轮只有一个预告，换轮随 RoundRoot 清理。
- `DurianStinkCloudVisual` 的 5 张动态 Mesh 由该组件持有并在 `OnDestroy` 释放；自定义 Prefab 返回既有池。专项测试实际生成、埋掉并验证 5 张 Mesh 都销毁。
- `ArenaBuffPickup.OwnedMaterial` 在 `OnDestroy` 释放，`OnDisable` 退出奖励球列表。专项测试验证材质与登记同时释放。
- 工厂共享物理材质、静态几何及固定颜色材质为跨轮缓存，不能在每个物品销毁时释放。
- 被审查的扫描/更新路径无 LINQ、装箱、临时集合或 `FindObjectsByType`。测试本身的反射/截图/日志仅在测量窗口之外执行。
- **0 B 结论只覆盖已预热热循环与预告复用。** 真实生成新的物理物品/臭气圈、Lua 离散命中、截图、网络序列化不在该结论内，仍有事件级分配；不把这些伪称为全游戏零分配。

## Inspector 参数

`Assets/Resources/AllStarCombatTuning.asset`：

- `ChestnutInitialCount = 3`、`ChestnutInitialWithSquirrel = 4`
- `ChestnutGroundCap = 7`、`ChestnutSpawnInterval = 5.2`
- `ChestnutSpawnMin / ChestnutSpawnMax = 1 / 1`
- `ChestnutClusterChance = 0.55`
- `ChestnutMinSpacing = 0.38`、`ChestnutItemSpacing = 1.15`
- `SupplyDropHeight = 0.85`

普通补给仍受地图 `max_ground_items = 4`，食物受 `P0BGameplayTuning.FoodGroundCap = 2`。板栗上限是**自动补刷与脚本空投的配额**：完整保留松鼠受击吐出全部库存，已有库存吐出、玩家主动放下物品、卡牌发射物不会被硬删以凑数；超额时自动补给停止，按既有生命周期清理。

## 旧测试与兼容说明

- `ChairChestnutSmokeCheck` 与真实 KCP 断言由旧 5/6/12/3.2 秒改为新 3/4/7/5.2 秒；三栗陷阱、囤积不回血、满嘴留栗子、吐栗子、散射和冷却断言全部保留。
- `P0ASessionSmokeCheck` 的旧“补给榴莲雨落地必出臭气”改为“4 颗补给完整落地”；分开清理各诊断批次，避免依赖无上限堆物。玩家主动扔空爆裂另有真实 PhysX 检查。
- `DurianChairSmokeCheck` 将猫拔下榴莲后的“拿在手里”改为现行规则“拔下放地上”；保留五动物粘头、1 秒拔取、二次爆裂和第三下折凳检查。实验室最后一段使用独立演示对象并显式更新姿态，避免新建立牌初始化与旧演示状态污染断言；没有移除原抱头/飙泪/自动消退检查。
- `DropPinned` 旧断言只要求从死亡时圆盘坐标脱落、解除运动学与头部跟随，没有“脱落必须秒炸”的断言。本次按新需求改为自然落地可再拾取，剩余耐久不重置；角色真正扔出后仍照常砸地爆裂。
- 新专项同时验证自然空投、刷新、放下旧投掷、匿名旧入口、玩家扔空、头顶已用榴莲脱落、二次命中、配额、真实食物预告完成、资源销毁和换轮清理。

## 一键复测

```powershell
Tools/Run-Drop-Airdrop-Validation.ps1 -RunName my-drop-review -IncludeNetwork
Tools/Verify-Drop-Airdrop-Compatibility.ps1
```

第一条使用 `Builds/Windows/大乱斗.exe`，跑 9 套专项/核心测试和真实 KCP 双进程；结果在 `Artifacts/drop-airdrop-validation/<RunName>/` 与 `Artifacts/chair-chestnut-network-validation/<RunName>/`。兼容检查依赖本次保存的构建前程序集与基线，输出在 `Artifacts/drop-airdrop-review-20261209/`。

## 手测

1. 经典圆盘 Play，观察刷新榴莲：低落差稳稳落地，E 可拾取，地上无无缘无故爆开的臭气。
2. 拿该榴莲砸人：首次插头顶，解锁后拔下；第二次命中爆裂。另扔空一次，仍落地爆裂。
3. 用松鼠捡栗子，确认不直接回血；受重击吐出后，让其他动物跑过 3 颗密集板栗，确认踩滑并径向散开。
4. 看两轮食物预告：Hierarchy 每轮始终只有一个预告节点反复显隐；主机/客机物品状态一致。

完整实测数值、所有变更文件与日志路径见 `Artifacts/drop-airdrop-review-20261209/REPORT.md`。
