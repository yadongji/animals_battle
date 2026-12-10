# 恶搞道具赛 · 第 2 批

默认三选一池扩为 `3101…3110`，地面刷新为 `2501…2510`，仍使用 Q / 手柄 LB；E 拾取直接换入 Q 槽，猫同样可以用。原有 Q HUD、50/30/20 选牌大图与 Lamb×Genshin 六个界面源文件保持原样，新增图标通过共享目录自动取得；松鼠空手 0.1 秒 CD 保留。

## Inspector 参数

选择 `Assets/Resources/ItemBattleTuning.asset`，Batch 2 分组全部可以调参，不需要改代码或重新切图。

| 道具 | 库存 / CD | 默认效果与字段 |
| --- | --- | --- |
| 2506 烟雾弹 | `SmokeUses=1` / `SmokeCooldown=3` | `SmokeDuration=5`；全局烟云、隐藏预测线/落点圈/锁定圈；`SmokeMinAngle=35` / `SmokeMaxAngle=65`，发射后随机左偏或右偏；`SmokeOpacity=.42` |
| 2507 大渔网 | `NetUses=1` / `NetCooldown=3.5` | `NetRange=7.5`、`NetSpeed=10`、`NetRadius=3.2`、`NetDuration=2.5`、`NetPullSpeed=5`；包括释放者，禁止移动/攻击/闪避，仍受伤 |
| 2508 碰碰车 | `CarUses=1` / `CarCooldown=4` | `CarDuration=9`、`CarSpeed=7.5`、`CarTurnRate=145`；`CarFrontHalfAngle=65` 正面免近战；`CarDamage=12`、`CarForce=18`、`CarHitCooldown=.7`；侧后近战或远程命中破车 |
| 2509 高压水枪 | `WaterUses=3` / `WaterCooldown=1.5` | `WaterDuration=.8`、`WaterRange=6.2`、`WaterHalfAngle=14`（全角28°）、`WaterDamage=2.5` 总预算、`WaterPush=65`；`WaterRadius=2`、`WaterPoolDuration=5.5`；导电晕1秒、焦灰炸毛4秒 |
| 2510 可控大雪球 | `SnowUses=1` / `SnowCooldown=4` | `SnowDuration=5`、`SnowSpeed=7`、`SnowTurnRate=100`、半径 `.9→1.75`；`SnowBlastRadius=2.6`、`SnowDamage=24`，另加最长8点时长加成及6点撞墙加成，`SnowForce=19` |

碰碰车和雪球用水平 yaw 最大角速度转向，持续前进，没有原地掉头。雪球卷住的角色暂存刚体/碰撞开关，释放时恢复；场地墙体、材质弹性、碰撞矩阵都不改。胶水会减慢两种载具；禁锢也会停下雪球，防止绕过第一批控制状态。

烟雾偏转只在**真正发射时**执行一次：普通道具/榴莲/篮球走 `ThrowableItemBase.OnThrown`；扔人走实际速度提交点；TNT、火箭、渔网等 Q 发射走共用入口。自然空投继续走 `DropFromAir`，不受影响。隐藏预测线不会取消已蓄的投掷力度。

水枪持续推力会短暂让物理推力优先于普通移动阻尼，停止喷射后恢复；命中伤害按时间累加，上限仍为一次2.5点。水电规则在 `Assets/LuaScripts/Combat/ItemBattleReactions.lua`，电击离散事件查询 Lua 决策，C# 负责水池空间扫描、全员状态和物理执行，不逐物理帧跨 Lua。

## 资源与联机

- 五张正式 PNG 原像素不改；Importer：Default / sRGB / Alpha Is Transparency / Clamp / Bilinear / 512，无 Mipmap。共享 `PaperItemVisualCatalog` 提供地面、选牌和 HUD 图标。`ArenaAnimals/Item Battle/Prepare Batch 2 Assets` 可重复绑定，保留已有调参值。
- 32 个已有池槽复用，不逐次 Instantiate/Destroy 烟云、网、车、水、雪球和爆裂。B2 材质为引用计数共享，最后一个池销毁时释放；每个 Renderer 复用属性块。
- 所有新池对象/视觉子节点属于 RoundRoot/Interactables（客机同类容器），Layer9 / Tag Interactable，切轮统一销毁。
- 既有输入、Mirror 消息和 ActivePropSet 编码沿用；EntitySnapshot 只尾部追加6字段：`NettedRemaining`、`NetCenter`、`BumperRemaining`、`PropDriveDirection`、`SnowDriverId`、`SnowRemaining`。主客机必须使用同版构建。
- 活跃效果 Kind：10浓烟、11飞网、12网兜、13车壳、14水柱、15水渍、16雪球、17雪花爆裂、18翻车碎片、19导电水渍。可靠 Cue：110浓烟、111网展开、112翻车、113导电、114雪爆。
- 客机只插值并表现；主机独占命中、偏转随机数、移动、化学反应和伤害。抽选权重/描述仍在 Lua；地面权重仍由配置表生成，TNT 保持约6%原始地面权重并受去重配额约束。

## 五分钟 Play 手测

1. 开局选烟雾弹或 E 捡取后 Q；确认全场烟云，右键仍可蓄力但没有预测/落点圈，榴莲、火箭、TNT、网发射会明显左右偏，5秒后恢复。
2. 近距离向对手丢网，确认自己也会中网，双方聚拢扭动且无法攻击/闪避，仍可被第三方拍打；2.5秒解开。
3. 开碰碰车，按反方向看转弯弧度；让对手从正面空手打、侧面折凳打、正面榴莲/电击打，依次应为挡住、翻车、翻车。9秒耗尽也散架。
4. 向敌人喷水，确认少量扣血但持续推走，路径留下蓝水池；把多人引到同一池，对池方向开电击枪，检查释放者也在池里时同样全员通电炸毛。
5. 开雪球用方向键微调，卷进至少一名敌人后撞墙，检查全部掉血炸飞、头身恢复；再用两份同版 EXE Host/Join 127.0.0.1 重复上述操作，核对双方状态与次数/CD一致。

自动化入口：`Tools/Run-ItemBattleBatch2-Validation.ps1 -RunName <唯一名称> -IncludeNetwork`。专项包含真实 PhysX 水推力步骤、雪球墙面 SphereCast、主客机Q和追加状态字段；验收报告在 `Artifacts/item-battle-batch2-20261209/REPORT.md`。
