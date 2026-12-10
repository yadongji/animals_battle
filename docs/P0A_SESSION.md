# P0-A：三轮积分吃鸡、五选三、局中空投

## 直接体验

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，点击 **Play**。默认是你操控熊猫，另有 4 个 AI；当前外观与能力仍使用已实现的熊猫／鼠鼠组合。
2. 开战前显示 5 张牌，点击选择／取消，最多 3 张。点 **立刻开打**立即提交；12 秒到时保留已选牌并随机补齐 3 张。AI 同时随机装备 3 张，使用相同 Lua 牌效。
3. 每轮按淘汰顺序结算，第一至第五名分别得 **5 / 3 / 2 / 1 / 0** 分。5 秒后自动进入下一轮，也可点下一轮；第 2、3 轮重新发牌，可选择 **保留上轮 3 张搭配**。第三轮结束停留在积分总结算，点再战三轮或按 R 开新比赛。

选牌与结算会自动释放自由视角的鼠标。战斗 HUD 左下角显示当前三张牌；右上显示轮次、累计积分、存活数、计时和圈半径。切换动物或人数会重开整场比赛。旧的单轮平局处理已由确定的排名替代：时间到时，存活者按剩余 HP 比例排名，同值按 EntityId 排序；总积分相同者为并列冠军。

## 八张实际生效的牌

| ID | 牌 | 生效方式 |
| --- | --- | --- |
| 3001 | 拼多多体质 | 非致死伤害最多当前 HP 一半；致死命中触发 2.5 秒 1 HP 保护，结束后冷却 12 秒，冷却中可被击杀。体型缩小至多到 0.65x，物理根保持 Scale=1。[新版验收](PDD_PALM_REPAIR.md)。 |
| 3002 | 脆皮吸血鬼 | 按防守方所有修正后实际造成的伤害吸血 60%；自身受伤与击飞增加 50%。拼多多上限最后处理。 |
| 3005 | 折凳批发商 | 首次拾取该折凳耐久 +2；碎裂时经 DamagePipeline 震飞 3.5m 内敌人。重复拾取同一折凳不反复加耐久。 |
| 3006 | 威斯克大力王 | 默认抓人 1 秒变 2 秒；忽略目标体重，使用当前全局 MaxThrowDist（默认 12m）。预测与实际弹道共用同一距离。卸牌恢复原规则。 |
| 3009 | 铁胃失灵 | 榴莲／红花／五三的负面命中转为 15 HP 与 1 格体力；清除本次状态、击退与债务附着。 |
| 3012 | 边逃边留蕉 | 成功闪避或重击击飞时，脚下生成免费香蕉皮，共享 3 秒冷却；保留短暂投掷者保护。 |
| 3013 | 躺平即正义 | 睡眠、压趴、眩晕或喘气期间免疫击飞，每 1 秒向周围弹出香蕉或榴莲。正常行动后解除免疫。 |
| 3014 | 弹簧防撞墙 | 免疫一次 WallSlam 伤害与本次眩晕，沿墙法线强力反弹；冷却 10 秒。普通撞墙仍不扣血。 |

牌效、冷却、生命周期和组合顺序都在 `Assets/LuaScripts/Combat`；每张牌一个脚本，在 `CardRegistry.lua` 注册。原牌表其余 8 张仍是后续内容，当前不进入发牌池。换牌／换轮会解除旧的物理修正并清理计时状态。

## 空投与内缩

Lua 在每轮战斗的第 15、30、45…秒发出预警，预警 **2 秒后**执行。草图普通道具刷新与空投独立；每次随机一种：

- **折凳大甩卖**：3 把空降折凳，可拾取／格挡／投掷。
- **天降榴莲雨**：4 颗实体榴莲，落地生成原有臭气圈，继续走臭味相投与伤害管线。
- **伤害大反转**：5 秒内有攻击者的非自伤伤害改为治疗，并轻微推开目标；环境臭气没有攻击者时保留原反应。
- **拼多多狂欢球**：中央落下发光实体球，首次接触者获得 6 秒临时拼多多锁血及无限体力。与已装备拼多多不重复缩小；Buff 不占卡槽，结束／换轮即清理。

最后 30 秒围墙半径从 **14m 连续缩到 8.5m**，同时更新 `ArenaWorld.Radius` 与原有 64 段 ArenaWall 的位置、宽度和可视墙体。Tag、弹性材质、围墙高度与碰撞规则保留。普通角色不会被移动围墙留在外侧；飞行抛投维持原弹道。下一轮恢复 14m。没有掉崖秒杀。

## Inspector 参数与代码入口

| 位置 | 参数 |
| --- | --- |
| `Assets/Resources/ArenaSessionTuning.asset` | TotalRounds、DraftDuration、RoundEndDuration、RankPoints；ShrinkStartsAt、FinalRadius；AirdropInterval、AirdropWarning；HeavyKnockbackThreshold、CardSpawnItemLimit、LuaTickInterval |
| `Assets/Resources/ArenaTuning.asset` | RoundDuration（默认 120s）、MaxHoldOpponentDuration、Min/MaxThrowDist、WallSlamDamage、WallSlamStun、墙弹性／高度／段数等原有物理参数 |
| `Assets/LuaScripts/Combat/Cards/Card_*.lua` | 8 张卡的具体数值／冷却与逻辑；`ConfigData/Datas/roguelike_cards.json` 是对应表元数据，修改表后运行原配置生成器 |
| `Assets/LuaScripts/UI/UI_CardDraft.lua` | 牌面短名、效果说明、颜色、抽牌与补牌；保留上轮搭配策略 |
| `Assets/LuaScripts/GameMode/ArenaAirdrops.lua` | 四种空投、5 秒反转、随机落点与局中调度；`Combat/CardRegistry.lua` 管狂欢球 6 秒 Buff |

运行时在角色 `AnimalRoguelikeComp` 可观察 Lua 写入的抓人倍率、距离覆盖、击飞免疫、无限体力和 Buff 剩余时间。该组件只承载物理修正，不实现某张牌的规则。当前配置限定 8 张牌，改 `EnabledCardIds` 时也应同步 Lua 的 `Registry.Pool`。

## 架构与验证

`MatchFlowController` 负责房主权威阶段、排名与积分；Lua 发牌并为所有 AI 装牌，可靠提交携带 DraftId，房主拒绝过期轮次、非本地玩家、重复卡、池外卡和非本轮候选组合。跨轮仅允许完整保留上轮三张搭配。UI 仅通过快照、Lua 委托和可靠请求工作，不持有 AnimalEntity。C# `ArenaWorldApi` 提供生成、冲量、拾取等物理原语，所有伤害及爆炸击退进入 DamagePipeline。

Windows 构建会自动打包 `.lua.txt`。修改 xLua 签名后用 **ArenaAnimals → P0-A → Prepare Session and Generate xLua** 重新生成桥接，再执行原 BuildWindows。

本次 Windows 构建零错误；原有 210 项、新增 71 项 P0-A 集成及 13 项完整三轮 AI 实测，共 **294 项全部通过**。AI 实测从发牌到三轮总结算自动运行，33 积分总量正确，运行警告／错误为 0。关闭 `ENABLE_XLUA` 后全部脚本及旧测试的编译也通过。

`Tools/Run-P0A-Validation.ps1` 顺序运行原有六套检查、P0-A 原生 Lua／UGUI／PhysX 集成检查和完整三轮 AI 计时对局，报告与截图输出 `Artifacts/p0a-validation`。AI 计时测试仅在明确命令行参数 `-arenaP0ASoak` 下缩短回合并加速测试时间，正常 Play 使用正式配置。

原六套验证仍通过专属命令行参数启动，用固定双人单轮、不发随机牌的环境验证原规则；并未删除或绕过任何原断言。P0-A 与 AI 计时测试使用正式选牌、牌效、空投及跨轮路径。默认仅启用已存在的 LocalLoopback SoloHost；本次没有补做 Mirror／Steam 联机传输。

完整修改清单见 `Artifacts/p0a-validation/changed-files.txt`，原文件备份在 `Artifacts/p0a-backup`，旧 Windows 包另存 `Builds/Windows-before-p0a`。
