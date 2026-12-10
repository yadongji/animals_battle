# 抓握小爪与折凳三拍重砸

本次只调整呈现、配置与客户端的只读呈现绑定。保留破折凳抱头爪、`>~~~<` 痛苦脸、五动物步态、领奖台、动态 BGM，以及既有攻击/投掷/抓扔结算。

## 参数位置

| 位置 | 参数与默认值 |
| --- | --- |
| `Assets/Resources/DurianComedyTuning.asset` | `DurianVisualScale = 0.54`；`HeadInsertOffset = (0.22, 0.14, 0.02)`，按相机水平右/上/前方向解释，保留斜插摆动。领奖台引用同一配置；插头榴莲随动物体型同比缩放。 |
| 动物根节点 `AnimalComedyPropAttachComp` | `CarryPawScale = 1`；`DurianGripOffset = (0.49, -0.12, -0.24)`（3D 榴莲模型局部坐标）；`OverheadGripOffset = (0.43, -0.12, -0.06)`（举人挂点两侧）。初始化时一次性创建两只爪，空手/死亡/翻滚/破凳抱头时隐藏。 |
| 手持纸片道具 `PaperWeaponOrbit` | `GripHalfWidthRatio = 0.30`、`GripHeightRatio = 0.38`，相对可见贴图尺寸设置抓握位置；与贴图朝向/旋转/放大同步。 |
| 动物 `VisualRoot/PaperBillboardVisual` | `ChairWindupStretch = 1.38`、`ChairWindupHop = 0.20`、`ChairWindupLean = -14`；`ChairSlamSquash = 0.64`、`ChairSlamWidth = 1.35`、`ChairSlamLean = 22`；`ChairReturnOvershoot = 0.13`。 |
| 手持折凳 `PaperWeaponOrbit` | 三阶段时长仍为 `WindupDuration = 0.07` / `SweepDuration = 0.09` / `ReturnDuration = 0.12` 秒。身体读取同一动作时钟，局部受击停顿时一起暂停；实验室原有 0.5x 慢放可完整检查。 |

## 三步试玩

1. 打开 `Phase1Greybox.unity`，Play，进入 **ArenaAnimals / Comedy Effect Lab (角色喜剧实验室)**，选择动物，点击 **头顶插大榴莲**。观察头顶偏斜的小榴莲及上移避让的血条；切换五动物检查大小。插头位置跟随实际纸片头顶，拉伸或拍扁时也不会悬空留在旧挂点。
2. 点击 **双爪抓大榴莲**、**双爪举晕倒对手（1s）**，观察持握和自动放下；再点 **破折凳套身满场跑**，确认只保留抱头爪与 `>~~~<` 表情，没有四只手叠加。
3. 设置 **0.5x**，点击 **折凳垂直拍扁**。当前展示角色持凳举过头顶，身体拉长踮脚→下砸压扁→弹性站直，小爪全程抓住可见凳柄。退出实验室恢复正常对局，连续三轮后检查领奖台榴莲、抱头与 BGM。

## 客户端与验证

客户端通过道具快照绑定 `PaperWeaponOrbit` 的呈现持有者，不调用拾取、伤害或权威 Carry；快照新增 `CarriedOpponentId` 只为举人小爪定位。Host 与 Client 须使用本次同版本构建。

新增 `CarryGripSlamSmokeCheck`，命令行 `-arenaCarryGripSlamTest <报告目录>`，覆盖五动物空手/武器/食物/榴莲/举人/破凳抱头互斥、慢放实帧拉长与拍扁、客户端只读绑定，以及预热后抓握/曲线计算零托管分配。原有 `VisualPolishSmokeCheck` 的榴莲比例断言同步更新。

完整结果与逐文件清单位于 `Artifacts/carry-juice-validation/`。`Tools/Verify-CarryJuice-SourcePolicy.ps1` 检查 Wrap、Lua、围墙/反弹/攻击/抓扔/伤害源码、物理场景与现有公开方法签名保持不变。

本次验收：21 组单人回归 1308 项全部通过；Mirror 构建的新抓握自检 211 项通过；真实 KCP 双进程 Host 16 / Client 11 项通过（含客户端握凳拉伸与举人托举）。上述运行报告均为 0 警告/错误。xLua 开/关 × Mirror 开/关四种组合均零 C# 编译错误。54 个 Gen 文件、59 个 Lua 源及元文件逐字节未变，53 个受影响类型的既有公开方法签名保留。项目原有编译警告不在本次修改范围。
