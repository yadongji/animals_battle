# 恶搞道具赛：第 1 批

默认对战每轮从 Lua 池 `3101…3105` 三选一，装备到独立 Q 槽；下一轮重新选一个并补满次数，不跨轮升星。E 捡取地上 `2501…2505` 会替换 Q 槽，不占用、也不丢弃手中的武器。猫仍不能拿普通武器，但可以捡取和使用这五种 Q 道具。

键盘 Q / 手柄 LB 使用，鼠标瞄准。HUD 显示图标、次数、冷却遮罩与耗尽状态。AI 使用同一主机权威路径。原有 E 抓睡觉/压趴目标、右键投掷、食物与摸鱼椅回血继续保留；默认普通 Stun 不再可举起。

## 参数与素材

选择 `Assets/Resources/ItemBattleTuning.asset` 在 Inspector 调整以下字段，Authoring 重跑不会覆盖已有参数。

| 道具 / 选牌 ID | 次数 / CD | 默认效果与主要字段 |
| --- | --- | --- |
| 2501 / 3101 强力胶水 | 2 / 4s | 涂胶与透明胶池均持续4秒，半径1.45米；单目标累计减速最多2秒，之后1.5秒脱粘保护；按动物使用不同倍率。`GlueEscapeMultiplier=2`，胶中咬人防普通受击打断，挣脱需5次。详见 [液体胶修订](GLUE_LIQUID_BALANCE.md) |
| 2502 / 3102 电击枪 | 2 / 3s | `TaserRange=5.5`，`TaserSoftAngle=22`，`TaserDamage=4`，`TaserStun=1`，`TaserCharredDuration=4` |
| 2503 / 3103 冲天小火箭 | 1 / 3s | `RocketRange=11`，`RocketLiftDuration=1.1`，`RocketHeight=7.5`，`RocketDamage=8`，`RocketCharredDuration=5` |
| 2504 / 3104 TNT | 1 / 3.5s | Q 直接点火向前抛；`TntFuse=3.5`，`TntRadius=3.8`，`TntDamage=65`，`TntForce=24`；包含释放者，可自杀 |
| 2505 / 3105 捕鼠夹 | 2 / 2.5s | `TrapPlaceDistance=1.1`，`TrapArmDelay=.6`，`TrapRadius=.75`，`TrapRootDuration=1`，`TrapDamage=10`，`TrapLifetime=18`；可夹释放者 |

`CharredTint / FrizzShake / FrizzFrequency` 调共享焦灰炸毛表现，`AiUseDistance` 调 AI 使用距离。

正式五张 PNG 保持原像素，Importer 配为 Default / sRGB / Alpha Is Transparency / Clamp / Bilinear。共享 `PaperItemVisualCatalog` 同时供应地面、选牌、Q HUD 图标。菜单 `ArenaAnimals/Item Battle/Prepare Batch 1 Assets` 可重复修复导入设置和目录绑定。

选牌权重与文案在 `Assets/LuaScripts/Combat/ItemBattleProps.lua`；地面权重在 `ConfigData/Datas/arena_maps.json`，用 `Tools/GenerateConfigs.ps1` 同步表。经典圆盘 TNT 原始总权重占比约 5.84%，其余常规地图约 6%；实际还受地面配额、高价值物品去重影响。已装备未用的 TNT 会阻止继续地面补刷；地面已有 TNT 时不能再取出第二颗点火实体。多名角色可各持一个未点火的 Q 库存，但同时只能有一颗点火 TNT。

## 权威、网络、资源生命周期

- C# 承担 Q 库存、碰撞、控制状态、池化和网络；Lua 承担默认抽选池、权重、文案和阶段规则。旧卡代码与直接发卡 API 保留，默认生产池不再使用旧回血/数值卡；旧淘汰数值奖励球也不再自动生成。
- `PlayerInputCommand` / `ClientInputMsg` 只追加 Q 标志；`EntitySnapshot` 只追加道具次数/CD 与状态倒计时。`WorldSnapshot` / Mirror 消息只追加 `ActiveProps`。协议变化要求联机双方运行同版本构建。
- 每轮预建 32 个世界效果槽，主机处理胶池、射线、火箭、TNT 和夹子；客机只消费快照、插值并播放可靠 Cue。`ActivePropSet` 是值类型，专用 Mirror 序列化只发有效项，每项 61 字节。
- Cue `100/101/102/103/104/105` 分别为上胶、电击、火箭起飞、顶点烟花、TNT 爆炸、夹子命中。伤害仍经 `DamagePipeline`；火箭有独立无敌飞行窗，致死时烟花仍在真实空中顶点播放。
- 新对象及所有视觉子节点均为 RoundRoot/Interactables 下的 Layer 9 / Interactable；客机归入其 Interactables 容器。切轮销毁池，换角色清理独立状态表现根；音频与 HUD 自建资源在销毁时释放。视觉不改全局 timeScale，也不单独旋转 Belly 骨骼。

## 历史验证夹具

`-arenaLegacyRogue` 可显式进入原肉鸽规则。历史 `-arena…Test / Host / Client` 与 `-arenaP0ASoak` 自动作为只读旧夹具识别；新的 `-arenaItemBattle…` 旗标明确排除，专项与新版 KCP 测试跑真实生产规则。常规 Editor / EXE / 联机大厅均默认新模式，不依赖构建类型切换规则。实验室仍支持旧 Stun 抓举演示。

旧 `ArenaAirdrops.Execute` 诊断接口保留；生产模式不再自动发旧数值奖励。若显式调用伤害反转诊断，其 5 秒计时仍正常结束。

## 可重复验收

1. 打开 Phase1Greybox，单人开局确认三张都是新道具，选一张，Q HUD 只出现一个有限次数道具。走近地面道具按 E 替换，手持武器不应丢失；普通晕眩敌人不应出现抓举入口。
2. 柴柴咬人前后 Q 上胶，旁人普通攻击不松口，挣脱计数升为5；其他动物Q也留下半透明乳白冰蓝胶池。池与涂胶近身接触共用2秒减速预算，随后1.5秒保护；电击打断蓄力，1秒抽搐后保留焦灰炸毛。
3. 小火箭绑人升空、空中爆彩色烟花、落回安全圆盘；TNT Q 抛出后 3/2/1 倒计时，可同时炸伤自己与对手。夹子 0.6 秒后可夹住自己并禁移动/闪避 1 秒。
4. 同版本 EXE 一端 Host、一端 Join 127.0.0.1，确认双方都能 E 捡 Q 用，CD/次数、焦灰、火箭烟花、TNT、夹子一致；下一轮没有残留池或状态。

构建后运行 `Tools/Run-ItemBattleBatch1-Validation.ps1 -RunName <唯一名称> -IncludeNetwork`。专项 `ItemBattleBatch1SmokeCheck` 覆盖生产规则，`ItemBattleBatch1NetworkSmokeCheck` 使用两进程真 KCP。证据与测量边界见 `Artifacts/item-battle-batch1-20261209/REPORT.md`。

当前柴柴前扑与普通1次/胶水5次挣脱规则见 [SHIBA_POUNCE_CAT_BALANCE.md](SHIBA_POUNCE_CAT_BALANCE.md)。
