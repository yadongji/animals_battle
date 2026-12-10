# 折凳放平瞪眼与板栗生态

折凳2001的近战命中经原 DamagePipeline、Sweep 和命中掩码确认后，发送可靠 AnimalAbilityCue 60，驱动约0.80秒的专用表现。躯干纸片平面朝地面翻倒84度，保留正常尺寸；头在脖颈连接处反向回正并高频哆嗦，复用预建弹出眼珠。最后0.14秒回正，随后短促弹性回弹。四肢仍跟随躯干，肩关节用原固定支点校准。

这是表现分流，不改Crushed战斗状态、伤害、控制、耐久、第三下短晕或破凳框。非折凳Crushed每次施加都发送可靠Cue61：立即取消专用倒地并恢复原有煎饼表现。即使状态原本已是Crushed，学习桌书塔/书本再次施加也能正确覆盖。网络快照布局无需改变。

## 板栗

- 仅Host/SoloHost生成和扫描。开战0.65秒后生成5颗，有松鼠则6颗；每3.2秒补1–2颗，上限12，包含暂时弹到空中的地面库存。被重击吐出的库存仍完整保留，可能短时超过刷新上限；此时停止补刷，不删除玩家战利品。
- 板栗不占原武器GroundCount与FoodQuotaCount，也不挤占原刷新锚点间距。周期刷新可在已有板栗附近补充，便于形成小堆。
- 松鼠自动拾取距离为CollisionRadius+0.80，复用既有高度限制；只Collect囤积、不回血、不占手，最多5。满后第6颗留在地面。奶酪2203满腮后的既有消化规则不变。
- 可靠Cue54驱动0.34秒双手塞嘴、头部/脸颊1.14倍弹性过冲和缓存咔嘣音；原StoredNuts快照字节同步新腮帮尺寸。Cue55保留重击吐栗子并中止塞嘴。
- FixedUpdate扫描其他可行动、着地且水平速度>1.2的角色；半径1.45米内至少3颗落稳且不在保护期的板栗，调用与香蕉皮相同的滑倒入口。熊猫使用原三拍摔倒。松鼠免疫。
- 触发后1.65米内板栗径向弹开，水平6–9、竖直2.6–4.2、随机角速度，并设置0.85秒保护。散射不标为攻击飞行物，不会把板栗变成伤害弹；落地后可再捡/踩。Cue62可靠同步滑倒音效、短提示和熊猫摔倒表现，位置/旋转复用原ItemSnapshot。

## Inspector参数

选中 `Assets/Resources/AllStarCombatTuning.asset`：

| 组 | 字段 |
|---|---|
| 折凳放平瞪眼 | ChairLayDuration、ChairLayAngle、ChairLayReturn |
| 初始/持续供应 | ChestnutInitialCount、ChestnutInitialWithSquirrel、ChestnutInitialDelay、ChestnutSpawnInterval、ChestnutSpawnMin/Max、ChestnutGroundCap、ChestnutClusterChance |
| 地面/拾取 | ChestnutGroundMaxY、ChestnutPickupExtraRadius |
| 密集踩滑 | ChestnutSlipCount、ChestnutSlipRadius、ChestnutSlipMinSpeed |
| 四散弹飞 | ChestnutScatterRadius、ChestnutScatterCooldown、ChestnutScatterSpeed、ChestnutScatterLift |
| 囤积与塞嘴 | MaxNuts、HeadGrowthPerNut、ChestnutStuffDuration、NutSpillSpeed |

## 手测

1. Phase1Greybox点Play、确认选牌，熊猫拿好折凳拍人：身体躺向地面、头与大眼珠朝镜头颤抖一下再回正；第三下仍碎凳套脖。
2. 切学习桌，让书塔倒塌或用书本拍扁：仍是原来的扁饼干，覆盖正在播放的折凳姿态时也成立。
3. 选松鼠、掉一点血后路过板栗：看双手塞嘴、腮帮增大，HP不增加；囤满5颗后继续路过，第6颗保持在地上。重击松鼠可见库存全部吐出。
4. 用其他角色跑进至少3颗密集板栗：滑倒并把板栗弹向四周；刚散开的栗子不会马上反复触发，落稳后仍可收集。松鼠直接跑过同一堆不会滑倒。
5. 本机Host+Client选择不同角色重复上述操作，核对头部/眼珠、塞嘴、物品消失/散射以及熊猫摔倒一致。

专项入口：`-arenaChairChestnutTest <输出目录>`；真实双进程KCP：`Tools/Run-ChairChestnut-Network-Validation.ps1 -RunName <新名称>`，端口17802。兼容审计：`Tools/Verify-ChairChestnut-Compatibility.ps1`。完整证据见 `Artifacts/chair-chestnut-20261209/REPORT.md`。
