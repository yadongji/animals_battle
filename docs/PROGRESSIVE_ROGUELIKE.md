# 三轮渐进强化与淘汰奖励

本次实装替代旧版每轮五选三、每十五秒随机空投。五动物、食物整吞、E 交互、三档蓄力、差异化 CD、红闪、抓扔砸墙、休息台与观察者按键沿用原系统。

## 直接 Play 验收

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，Play。第一轮只有 3 张大卡片，名字 4 字、说明不超过 14 字；点任意卡立即开战，或者 10 秒自动随机选 1 张。你和四个 AI 都只有一份强化。HUD 左下显示短名与 `Lv.1`。
2. 淘汰动物时，观察它先前在圆盘的位置出现青蓝发光球，带「强化 +1」字样；淘汰者仍坐在休息台。存活角色撞球得到实际 `+22 HP`、本轮所有已装备卡临时加一级，并出现「吸收强化 Lv+1!」。剩 2 人时顶部预警「决胜时刻 · 中央金球降临」，2 秒后中央落一颗金球，先到者获 5 秒锁血和无限体力。T 表情、左右键观战和单人 Enter 跳过仍可使用。
3. 第二轮会保留第一轮卡，再选 1 张；第三轮再选 1 张。同名选项显示将达到的 `Lv.2` / `Lv.3`，选中后 HUD 合并为一个升星条目；不同名则新增一项。上一轮最先淘汰，或上一轮结算后累计积分并列最低时，下轮会出现一次「免费换一批」按钮。第三轮结束仍走原积分总结算，重开才清空永久构筑。

同名再次出现由公共牌池随机决定；可用落后保护刷新寻找同名卡。自动专项会固定发出升级选项，验证同名升星与真实数值，而正常对局仍随机发牌。

## 等级数值

| ID / 短名 | Lv.1 | Lv.2 | Lv.3 |
| --- | --- | --- | --- |
| 3001 拼多锁血 | 锁血 2.5s，CD 12s | 锁血 3.3s，CD 9s | 锁血 4.1s，CD 6s |
| 3002 脆皮吸血 | 吸血 60% | 吸血 80% | 吸血 100% |
| 3005 折凳批发 | 爆炸半径 3.5m，冲量 18 | 4.2m，23 | 4.9m，28 |
| 3006 威斯大力 | 普通砸墙伤害 | 砸墙 +30% | 砸墙 +60% |
| 3009 铁胃真香 | 坏道具回 15；食物回 22 | 25 / 32 | 35 / 42 |
| 3012 边逃留蕉 | CD 3s | CD 2.5s | CD 2s |
| 3013 躺平正义 | 道具间隔 1s | 0.8s | 0.6s |
| 3014 弹簧护墙 | CD 10s，反弹速度 18 | 7s，22 | 4s，26 |

吸血鬼受伤 / 击飞 +50%、折凳耐久 +2、威斯克 2 秒举人 / 无视体重扔人、铁胃恢复一格体力、躺平免疫击飞等基础机制保留。未装备威斯克牌时仍是原有 1 秒抓扔。

永久等级最多三级，对应三轮的三次选择。每吃一颗强化球，本轮临时过载再 +1；多球可累计，可临时超出三级。每层还带来 5% 移速和空手攻击增幅。冷却最低 1 秒，躺平发射间隔最低 0.4 秒。本轮结束清除临时等级、移速与攻击增幅，下轮只恢复永久选择。

## 流程与边界

- 对局层保存每个玩家 / AI 的三次选择，角色换轮重新生成时还原；列表中的同名条目代表等级，Lua 在分发事件前去重，同一张卡只执行一次钩子。
- Lua `CardRuntime.Level` 读取永久等级与本轮过载。所有升级数值仍由各张卡的生命周期函数决定；强化球回血由 `AnimalRules.lua` 经 `AnimalEffects.Action → DamagePipeline` 应用。
- 免费刷新由房主校验，只能用一次，换出与原来不同的三张牌；不会重复给 AI 加牌或重置选牌倒计时。刷新会更新请求编号，旧选牌请求失效。
- 淘汰事件携带坐休息台之前的位置。球生成在圆盘内安全位置；重复淘汰事件不会重复出球。奖励球不占武器 / 食物刷新配额。
- 五人局才有两人决赛圈金球，每轮最多一次；预警期间若已决出胜负，取消待降落事件。结算、重开和换轮清理球、预警及临时 Buff。
- 常驻肉鸽细线光环与动物阵营脚圈已关闭。真实触发才播一次不超过 0.28 秒的粗短脉冲和飘字，折凳爆炸不再重复叠画圆环。抛物线、锁定目标提示、道具刷新预告等动作提示仍保留。
- 旧空投 `Execute` 只用于显式开发回归调用；生产 `Tick` 没有十五秒循环，也不会调度折凳雨、榴莲雨或伤害反转。

## 调整位置

- `Assets/Resources/ArenaSessionTuning.asset`：`DraftDuration` 默认 10、`AirdropWarning` 默认 2、三轮积分与缩圈参数。
- `Assets/LuaScripts/UI/UI_CardDraft.lua`：八张牌的四字短名、一句话说明、随机发牌与刷新。
- `Assets/LuaScripts/Combat/Cards/`：各卡等级增益。`Card_PddShield.lua` 的初始时长 / CD 仍读取原配置表。
- `Assets/LuaScripts/Combat/CardRegistry.lua`：金球 5s、本轮过载每层 5% 的增幅；强化球 22 HP 位于 `Combat/AnimalRules.lua` 的 Action 5。
- `Assets/Scripts/Presentation/RoguelikeFeedbackVFX.cs`：一次性脉冲；既有反馈配置的 `CardPulseDuration` 在此上限 0.28s。

## 文件与验证

主要修改：`MatchFlowController.cs`、`ArenaWorld.cs`、`AnimalEntity.cs`、`AnimalRoguelikeComp.cs`、`AnimalEffects.cs`、`DamagePipeline.cs`、`ArenaAirdropController.cs`、`ArenaAIController.cs`、`ArenaWorldApi.cs`、`XLuaManager.cs`、`ArenaLuaBindings.cs`、`ArenaEvents.cs`、`NetContracts.cs`、`CardDraftView.cs`、`ArenaHudView.cs`、`UILayer.cs`、`RoguelikeFeedbackVFX.cs`、`AnimalPresentationComp.cs`、`ArenaVisuals.cs`、`ArenaSessionTuning.cs` 与对应资源。

Lua 修改：`Main.lua`、`UI_CardDraft.lua`、`UI_GreyboxHUD.lua`、`UI_AirdropToast.lua`、`ArenaAirdrops.lua`、`AnimalRules.lua`、`CardRuntime.lua`、`CardRegistry.lua` 与 8 张卡脚本。重新生成 xLua 绑定并打包构建用 Lua。

新增 `Tests/ProgressiveRogueSmokeCheck.cs`、`Editor/ProgressiveRogueAuthoring.cs`、`Tools/Run-Progressive-Validation.ps1`。更新 P0A、持续运行、拼多多、打击感测试与历史阵容配置。持续运行测试现在以真正五种动物完成三轮。

执行 `Tools/Run-Progressive-Validation.ps1` 运行全部检查，`-Only progressive` 单独检查渐进选牌 / 升级 / 奖励。每次产生独立目录，不覆盖旧证据。JSON 和截图见 `Artifacts/progressive-validation/release-final`。

发布完整文件清单在 [changed-files.txt](../Artifacts/progressive-validation/changed-files.txt)，逐文件 SHA256 在 [source-manifest.json](../Artifacts/progressive-validation/source-manifest.json)。原文件备份 `Artifacts/progressive-backup`，旧构建 `Builds/Windows-before-progressive`。
