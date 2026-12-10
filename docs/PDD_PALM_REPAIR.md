# 拼多多限时破盾与熊猫猛拍验收

## 在 Phase1Greybox 里直接测试

1. 打开 `Assets/Scenes/Phase1Greybox.unity` 并点 Play。在 Hierarchy 选择 **GameEntry**，找到运行时新增的 **PddPalmPracticeTools** 组件，打开组件右上角菜单，选择 **验收 → 1 准备拼多多测试**。它会自动结束选牌、装备 3001、恢复玩家血量与正常体型，并暂停／移远 AI，方便观察。
2. 再选择 **验收 → 2 致命命中玩家**：玩家降至 1 HP，出现常驻红白护盾及 `0.01%` 徽标。2.5 秒内可重复点该命中测试，玩家仍存活；2.5 秒后护盾／徽标关闭并显示 **砍成了!**，此时再次命中即可击杀。运行时 `AnimalRoguelikeComp` 的 **PddLockRemaining / PddCooldownRemaining** 可直接观察时间。
3. 选择 **验收 → 3 准备空手猛拍**，对空地连续左键三次（按原攻击节奏约每 0.3 秒一次）：白色左挥、白色右挥、放大的金红重拍，均带明显前扑和空挥声。**R** 恢复正常三轮五人比赛。开发版提供这些手动工具，正式普通对局不会自动启用验收操作。

也可直接正常选取 3001 实战；所有 AI 通过同一套 Lua 牌效。训练命中仍走 DamagePipeline，并未用直接扣血模拟保护逻辑。

## 3001 的修复规则

致死判断使用其他牌效修正后的 **FinalDamage**，在半血减伤之前判断：

- **非致死命中**（`CurrentHp - FinalDamage > 1`）：单次伤害最多为当前 HP 的 50%；触发缩小后最低保持 **0.65x**，物理根节点仍为 Scale=1。
- **致死／逼近 1 HP 的命中**：保护已就绪时立刻降至 1 HP，并启动 **2.5 秒**保护窗口；窗口内伤害受 1 HP 下限保护，治疗仍可正常恢复 HP。
- **窗口结束**：清理持续护盾、徽标及对应瞬时盾圈，显示 **砍成了!**，从窗口结束时开始 **12 秒冷却**。
- **冷却期间**：致死命中原样通过，不再有 1 HP 保底；非致死半血上限仍保留。12 秒结束后，下一次致死命中可再次触发新的有限窗口。

计时、触发、缩放下限与来源组合均在 `LuaScripts/Combat/Cards/Card_PddShield.lua`。`ConfigData/Datas/roguelike_cards.json` 中 3001 的 **param1=2.5、param2=12** 为窗口与冷却；改表后运行原配置生成器。半血比例、每次缩放与 0.65 下限在该 Lua 模块的配置字段中。

### 狂欢球与清理

狂欢球继续提供原有 **6 秒临时半血上限／1 HP 保底 + 无限体力**，使用独立 `buffUntil`。它不会创建、续接或重置 3001 的 2.5 秒窗口。球与牌同时存在时分别计时：牌窗口结束照常进入冷却；球仍有效时保留球的保护；球到期且无其他有效保护时立即移除保护并允许击杀。

换牌、死亡、换轮、重开和回合结算都会清理相应状态。回合结算也会解除正在运行的盾与狂欢球，防止 Combat Tick 停止后在结算界面留下永不结束的状态。

## 空手攻击演出与参数

`AnimalAttackEvent` 现在包含 **EntityId、AttackDirection、ComboIndex、Reach、IsWeapon**。事件在合法出招时立即发出，即使挥空也会驱动演出；实际近战范围、伤害时机、三格体力、第三下眩晕和武器逻辑沿用原实现。

纸片沿事件方向做 **0.04 秒微后仰 → 约 0.45m 前扑 → 回弹**，倾斜 25°，第三下约 28°并额外放大 1.2x。位移与放大只作用于纸片外观，Rigidbody、主 Collider、GameplayScale 与根节点 Scale 不受猛拍影响。血条数据跟随外观前扑偏移；睡眠、压趴、受抓、被扔和香蕉摔倒保留状态优先级。

`PaperPalmSwingVFX` 复用扇面网格与三条宽爪痕，放在角色正前方约 **0.95m 胸口高度**。第一下从左向右展开白弧，第二下反向，第三下扩大为金红扇面。专用 `PalmSwingGlow.shader` 使用短时叠加绘制，保证胖熊猫身体不会遮住掌风；特效不带碰撞、不判伤害。

空挥声在启动时程序化生成 PCM 并复用 AudioSource；每次合法空手出招立即播放。熊猫基础音调较低，鼠鼠较高，三段逐步升调；原有命中撞击音继续独立播放。

| 调整项 | Inspector 位置 |
| --- | --- |
| 蓄力／猛拍／回弹时长 | `Assets/Resources/ArenaCombatFeedbackTuning.asset` → Unarmed palm：PalmWindupDuration / PalmStrikeDuration / PalmRecoveryDuration |
| 前扑、后仰距离 | 同一资产：PalmLungeDistance=0.45、PalmWindupDistance=0.065 |
| 挥拍倾斜与第三下放大 | 同一资产：PalmLeanDegrees=25、PalmHeavyScale=1.2 |
| 掌风高度／宽度／范围 | 同一资产：PalmArcHeight=0.95、PalmArcWidth=0.16、PalmArcHalfAngle=70、PalmArcDuration=0.22 |
| 空挥音量与角色音调 | 同一资产：WhooshVolume、PandaWhooshPitch=0.78、RatWhooshPitch=1.18、WhooshComboStep=0.14 |
| 保护剩余时间（只观察） | Play 中角色根节点 `AnimalRoguelikeComp`：PddLockRemaining、PddCooldownRemaining、CarnivalBuffRemaining |

## 验证与修改清单

`Tools/Run-PddPalm-Validation.ps1` 顺序运行新增专项与原有九套检查。每次创建独立运行目录，保留旧证据；当前结果索引在 `Artifacts/pdd-palm-validation/summary.json`，最新运行目录名见 `latest-run.txt`。

最终 Windows 实机验证 **415 项全部通过**（本次专项 54 项 + 原有 361 项），10 套检查的运行警告为 0；Windows 构建零错误，关闭 `ENABLE_XLUA` 后的 Stub 编译也通过。

专项覆盖：非致死半血上限、0.65 缩放下限、2.5 秒保护、破盾后击杀、12 秒冷却重新触发、狂欢球独立到期、双来源清理、结算与重开清理、真实空挥事件、三段音调、0.45m 前扑与 28°重拍、实际 GPU 掌风像素、第三下放大及物理根节点不变。

原有永久保底假设的测试已改用 **非致死输入**验证半血减伤；新增专项单独验证致死、破盾及冷却击杀，保留原流程／物理／UI 的检查覆盖。

完整新增／修改清单：`Artifacts/pdd-palm-validation/changed-files.txt`。原文件备份：`Artifacts/pdd-palm-backup`；旧试玩包：`Builds/Windows-before-pdd-palm`。xLua／材质生成入口：**ArenaAnimals → Pdd Palm → Prepare Assets and Generate xLua**。
