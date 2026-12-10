# 鸡哥铁山靠与玩家头顶 E 徽章

本次保留现有近战伤害、体力消耗、攻击冷却、第三段倍率与眩晕，以及篮球 Space 强化突进。

## 体验与调参

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，选 **1005 篮球鸡哥**，空手按左键或 **J**。按现有攻击 CD 连打三段，前两段贴地侧肩短冲，第三段速度更高并显示“铁山靠!”；空格召唤篮球后再次空格，仍是距离更长、带命中眩晕的强化突进。
2. 走近篮球、食物、折凳或可抓起的对手，**玩家自己**头顶出现暖金色粗黑边 E 徽章；小幅跑动时实时跟随，靠近摸鱼椅使用奶油色徽章。拾起唯一候选、抓着对手或离开范围时立即隐藏。鸡哥拒绝常规武器的物种规则保持有效。
3. 徽章默认高于真实头顶 **64 Canvas 像素**，还会根据当前名字/血条挂点自适应上移，避开大榴莲和肿包抬高的血条。晃动与弹跳使用 `Time.unscaledTime`。

Inspector 参数：

- `Assets/Resources/AllStarCombatTuning.asset` → **1005 篮球鸡哥**：`RoosterLightShoulderSpeed = 4.6`、`RoosterHeavyShoulderSpeed = 6.8`、对应失控锁定 `0.12 / 0.18s`。原 `ShoulderSpeed / ShoulderDuration / ShoulderForce` 继续控制篮球 Space 技能。
- Play 模式 `GameEntry/UIManager` 的 **Layer_WorldHUD** → `WorldInteractionPromptView`：`HeadOffsetPixels = 64`、`SwayDegrees = 12`、`BobPixels = 5`。生成节点 `InteractionKeyBadge/Keycap` 可检查金色卡片和大写 E。

## 逻辑与兼容性

- 原 `TriggerRoosterFootKick(int combo)` 名称、`IsRoosterKicking`、`KickRemaining`、`ApplyRemote(...)` 与 `EntitySnapshot.RoosterKick` 全部保留。该入口只改变攻击者平面前冲，不给攻击者上跳冲量。原 DamagePipeline 仍处理受击者的体重差异、击退和第三段眩晕。
- 侧倾统一作用于 `LayeredPaperRig.Root`；躯干平移/挤压后调用 `SyncAttachmentsToBelly(false)`，肩关节继续锁定。普通攻击与 Space 使用不同幅度。鸡哥不再叠加通用扑掌的交替倾角与爪形扇面，以免第二段抵消侧肩姿态。
- `InteractionPromptSnapshot` 仅追加 `PlayerHeadPosition`、`IsPickupCandidate`，原 `Visible / Text / Position` 的含义保留。候选仍完全来自 `AnimalCarryComp.GetInteractionCandidate()`，不改抓人、拾取、场景交互优先级。
- 交互候选和操作上下文未变化时复用提示文本；每帧只更新值类型快照、坐标和已有 UGUI。UI 不持有 `AnimalEntity`。`UIReferenceCollector` 继续注册 `InteractionPrompt`，原完整文字仍写入 `_label.text`。
- 客机仅同步道具的只读表现交互状态，避免已持有/飞行的代理被误当作地面可拾取物；不执行拾取、伤害或物理结算。运行时 `ComedyProps` 固定在实体根节点，避免被模型预览层清理误删而丢失客机握持/举人状态。

## 文件清单

- 战斗与输入：`AnimalAttackComp.cs`、`AnimalSeagullPassiveComp.cs`、`AnimalEntity.cs`、`ThrowableItemBase.cs`、`ArenaPlayerInput.cs`。
- 配置：`AllStarCombatTuning.cs`、`Resources/AllStarCombatTuning.asset`。
- 表现：`LayeredPaperRig.cs`、`PaperBillboardVisual.cs`、`PaperPalmSwingVFX.cs`、`ArenaCombatAudio.cs`、`AnimalVisualRig.cs`、`InteractionPromptSource.cs`。
- UI 与事件：`ArenaEvents.cs`、`WorldInteractionPromptView.cs`、`CombatGuidanceView.cs`、`LuaScripts/UI/UI_CombatGuidance.lua`，以及打包用的同名 `.lua.txt`。
- 接线与客户端：`GameEntry.cs`、`ClientWorldReplicator.cs`。
- 验证：新增 `RoosterShoulderPromptSmokeCheck.cs`（及 `.meta`）、`Tools/Verify-ShoulderPrompt-Compatibility.ps1`；更新 `AllStarNetworkSmokeCheck.cs` 与 `AllStarCombatSmokeCheck.cs`。后者只将图鉴断言的旧直系节点路径更新为现有卡片层级。`OvernightMilestoneSmokeCheck.cs` 将拍扁固定等待 0.08 秒改为最长 0.5 秒的实际姿态收敛检查，避免 12 FPS 抽帧预览和帧调度造成误判，仍检查原有拍扁尺寸与步态要求。
- 本文。主工程同期已有的骨架预览修复、`RotationZ` 美术旋转与 Renderer 更新已合并保留。

## 验证入口

新增专项通过构建 EXE 的 `-arenaShoulderPromptTest <输出目录>` 开关执行，正常游戏不运行测试逻辑。

真实 KCP 验证：`Tools/Run-AllStar-Network-Validation.ps1 -RunName <新名称>`。

最终编译、51 项专项、KCP 双进程、公开 API/Wrap 校验和改前基线对照，见 `Artifacts/rooster-shoulder-head-prompt-20261209/REPORT.md`。全量旧测试存在美术/预览相关的既有失败，报告会列出实际结果，不能据此宣称全量全绿。
