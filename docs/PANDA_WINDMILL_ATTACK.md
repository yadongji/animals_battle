# 1001 老板旋风：空手 360° 风车攻击

空手左键 / J：第一、二段各转一圈（0.28s），第三段转两圈（0.38s）并显示“老板旋风!”。第一、二段范围为物种近战距离 × 1.18，第三段为 × 1.28；伤害/击退继续使用原基础值及第三段倍率，第三段眩晕继续使用原配置。原攻击 CD、每次 1 格体力、攻击困意累积和全部 DamagePipeline / Lua 肉鸽钩子保留。

## 实现与联机

- `AnimalAttackComp` 仅对持物为空的大熊猫使用 `Sweep(reach, 180f, ...)`。每个目标各结算一次，沿目标减攻击者的方向径向击退；不旋转 Rigidbody、不冻结移动、不给攻击者附加起跳。武器和食物仍走原分支。
- `AnimalPandaPassiveComp` 新增 `SpinAttackRemaining`、`SpinCombo`、`IsSpinAttacking` 与 `TriggerSpinAttack(int combo)`。Space 滚球、被控制、休息、淘汰与犯困能中止旋转；不会恢复已被中断的旧计时。
- **新 Cue Kind = 49**。沿用可靠 `AbilityReaction`：原 `IntA` 装 Cue Kind，原 `IntB` 装段数，原 `FloatA` 装持续时间。没有添加或改名 `EntitySnapshot` 字段，也没有改网络契约或既有 public 方法/属性签名。
- 客机收到 Cue 后恢复段数与纸片姿态时钟，播放同一圈数、风圈与音效；不执行伤害判定。纸片姿态时钟兼容原局部 hitstop 与实验室慢放，全局 `Time.timeScale` 不变。
- `PaperBillboardVisual` 在 `FlipRoot` 上叠加 EaseOutCubic 的 360° / 720° 自转；暂存原朝向，旋转中不触发普通左右翻面，结束精确回到原朝向。中段离心压扁，收尾小幅果冻回弹；不叠加旧扑掌倾角和爪形扇面。
- `LayeredPaperRig` 通过 `SyncAttachmentsToBelly(false)` 保持头肩四肢连接，双臂大张；老板公文包在本帧手臂约束完成后刷新挂点，随右手甩动。
- `AnimalAbilityPresentation` 复用 `ArenaVisuals.Ring` 的扩张淡出圈，最大半径使用实际命中公式。`ArenaCombatAudio` 初始化时合成一次厚重双脉冲风声，出招复用 AudioSource 与音频，不逐帧分配。

## Inspector

`Assets/Resources/AllStarCombatTuning.asset` → **1001 老板旋风 / 空手，不影响武器与滚球**：

| 参数 | 默认 |
|---|---|
| PandaSpinDuration | 0.28s |
| PandaHeavySpinDuration | 0.38s |
| PandaSpinReachMultiplier | 1.18 |
| PandaHeavySpinReachMultiplier | 1.28 |

现有 `ArenaTuning.asset` 的 `ThirdHitMultiplier / ThirdHitStun` 继续控制第三段强度；物种近战 CD 与 `AnimalComedyMotionTuning` 的 Space 滚球参数不变。

## 手测

1. `Phase1Greybox.unity` 点 Play，选黑帮大熊猫。按现有攻击 CD 用左键 / J 打出三段：单圈、单圈、双圈；观察结束朝向、墨镜、头肩、公文包和暖白 / 金色风圈。
2. 让四个敌人站前后左右约 2.6m，各方向都应命中并向外飞；第三段更强并眩晕。移动中攻击仍能滑步；拿折凳时为原垂直重拍，Space 仍为原肉球翻滚；困意攒满仍睡着。
3. Host + Client 双开，在客机上观察房主三段旋风，再由客机大熊猫左键攻击；双方应见到相同段数的旋转、风圈和风声。

## 文件与验证

- 战斗 / 配置：`AnimalAttackComp.cs`、`AnimalPandaPassiveComp.cs`、`AllStarCombatTuning.cs`、`AllStarCombatTuning.asset`。
- 表现：`PaperBillboardVisual.cs`、`LayeredPaperRig.cs`、`PaperPalmSwingVFX.cs`、`AnimalAbilityPresentation.cs`、`ArenaCombatAudio.cs`。
- 事件桥：`ArenaWorld.cs`、`ClientWorldReplicator.cs`。`NetContracts.cs` 与 `Assets/XLua/Gen/` 不变。
- 验证接线：`GameEntry.cs`；新增 `PandaSpinSmokeCheck.cs`、`PandaSpinNetworkSmokeCheck.cs`（及各自 `.meta`）、`Tools/Run-PandaSpin-Network-Validation.ps1`。
- 旧测试：`PddPalmSmokeCheck.cs` 保留全部锁血检查，将通用扑掌表现参考角色改为柴柴；大熊猫新全向判定、整圈旋转、武器/滚球兼容由新增专项覆盖，没有删减原通用扑掌覆盖。

专项 EXE 参数：`-arenaPandaSpinTest <输出目录>`；KCP 脚本：`Tools/Run-PandaSpin-Network-Validation.ps1 -RunName <新名称>`。

编译、57 项专项、34 项新 KCP、88 项旧 KCP、热路径及 API / Wrap 审计的最终证据见 `Artifacts/panda-spin-20261209/REPORT.md`。旧美术与预览断言的既有失败会如实列出，不能宣称全量全绿。
