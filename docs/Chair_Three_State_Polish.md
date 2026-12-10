# 好折凳 2001：三态精修

好折凳现在按真实持有/飞行状态显示两套预建的可视模型，第三种破损形态由受害者的喜剧挂件组件呈现。

| 状态 | 显示 |
|---|---|
| 地面闲置 / 落地 / 放下 | 展开站立：橙色木凳面、靠背、四条向外张开的金属支撑腿 |
| 手持 / 三拍挥击 / 真实飞行 | 金属架贴合木板的薄型折叠拍板，继续沿原 PaperWeaponOrbit 轨道、高举/砸下/回弹与旋转时钟运动 |
| 最后一次有效命中并碎裂 | 中央有真实不规则通孔、内沿锯齿木刺的橙色木板框；无完整铁腿、无高靠背。四根短断铁棍向侧面飞散约 0.36 秒 |

原有基础耐久为 3；折凳批发商等 Lua 卡牌的额外耐久继续生效。伤害、格挡、投掷速度、Collider、Rigidbody 与抓扔窗口仍使用原路径。FoldingChairWeapon 已有的最后一击命中事件直接读取 DurianComedyTuning，不需要改动其公开方法。

## 1.5 秒统一收尾

`Assets/Resources/DurianComedyTuning.asset → Broken Chair Duration = 1.5`，C# 无资源回退默认值也为 1.5。实际碎裂、实验室与客户端快照共用此参数。

木框、红肿大包、两颗绕转金星、抱头手势和 `>～～<` 表情使用同一计时窗口。计时先结束，再更新爪子状态，并在当帧刷新脸层。纸片已被拍扁时，套脖窗口优先显示飙泪脸并保留足够脸高；到期回到当前动作对应的表情，普通站立回常态，仍在压扁时回转眼珠。

领奖台使用同一破洞木板几何，并在登台后 1.5 秒统一收掉这些临时挂件，放下抱头爪子、恢复对应表情。捕获的历史状态标记继续供结算和成就使用。

所有模型、网格、材质和断铁棍在初始化时创建并缓存；逐帧只改 Transform 和显示状态。没有增加全局 Time.timeScale 写入，xLua 预生成 Wrap 和原方法签名保留。

## Unity 实验室手测

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，Play 后打开 **ArenaAnimals → Comedy Effect Lab (角色喜剧实验室)**。点 **折凳 · 地上展开态**，检查凳面、靠背、四条张开铁腿及地面阴影。
2. 点 **折凳 · 手持合拢态**，检查薄型拍板与双爪抓握；再点 **折凳垂直拍扁**，用既有 0.5x 慢放观察身体拉长、高举、砸下压扁和回弹。实战按 E 拾取、右键抛出，飞行保持合拢，落地恢复展开。
3. 点 **破折凳套身满场跑（1.5s）**：观察破洞橙木板、短铁棍断飞、红肿大包/金星、双手抱头及飙泪脸；1.5 秒后一起消失，继续正常步态。实战用未加耐久卡的折凳连续命中三次，验证只在最后一击碎裂后套身。
4. 完成三轮后看领奖台：破损挂件不再带长铁腿/靠背，临时演出同样收尾；颜料、红叉、老板碎镜等其他残躯状态仍保留。

## Inspector

- **持续时间**：`DurianComedyTuning.asset / BrokenChairDuration`。
- **大小/握点/挥击**：运行时折凳的 `PaperWeaponOrbit`，沿用 ExaggeratedScale、OrbitRadius、HeldHeight、GripHalfWidthRatio、GripHeightRatio、WindupDuration、SweepDuration、ReturnDuration 等。2.5D 道具字段继续兼容其他道具，2001 使用预建的展开/折叠 3D 可视模型。
- **三拍身体拉伸**：角色 `PaperBillboardVisual` 中 Chair Windup / Slam / Return 参数。

## 修改清单

- `Assets/Scripts/Presentation/PaperWeaponOrbit.cs`：展开/折叠显示切换、站地朝向、飞行旋转，保留原轨道与抓握接口。
- `Assets/Scripts/Presentation/ComedyPropGeometry.cs`：两套完整折凳、带真实不规则孔洞的破木板、可复用的短铁棍几何。
- `Assets/Scripts/Presentation/AnimalComedyPropAttachComp.cs`：1.5 秒统一计时、预建短铁棍飞散、同帧手势和脸部收尾。
- `Assets/Scripts/Config/DurianComedyTuning.cs`、`Assets/Resources/DurianComedyTuning.asset`：默认持续时间 1.5 秒。
- `Assets/Scripts/Presentation/PaperBillboardVisual.cs`、`LayeredPaperRig.cs`：套脖飙泪优先级与拍扁时的脸部可读性。
- `Assets/Scripts/Presentation/MatchPodiumPresenter.cs`：同款破木板及统一到期；分层/旧版手爪和脸部恢复。
- `Assets/Scripts/Presentation/ComedyLabController.cs`、`Assets/Scripts/Editor/ComedyEffectLabWindow.cs`：三态点播入口、清理上一项演示、统一时长。
- `Assets/Scripts/Tests/DurianChairSmokeCheck.cs`、`VisualPolishSmokeCheck.cs`：三态、第三次命中、无长铁腿、同步到期、快照与零分配检查。
- `Assets/Scripts/Tests/OvernightMilestoneSmokeCheck.cs`、`OvernightNetworkSmokeCheck.cs`：统一时长，补充实际领奖台到期检查。
- `Tools/Verify-ChairThreeState-SourcePolicy.ps1`、`Verify-ChairThreeState-Multiplayer.ps1`、`Run-ChairThreeState-Network-Validation.ps1`：源码保护与真实 KCP / 宏验证。

完整测试与截图保存在 `Artifacts/chair-three-state-validation/`；原文件备份在 `Artifacts/chair-three-state-backup/`。
