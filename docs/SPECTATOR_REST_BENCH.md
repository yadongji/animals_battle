# 休息台吃瓜与观察者模式

打开 `Assets/Scenes/Phase1Greybox.unity` 直接 Play 即可使用，无需重建场景或手摆 Prefab。`ArenaWorld` 会在原始 14m 围墙外生成 `RestBench · 观众休息台`，包含五个 `BenchSeat_0` 至 `BenchSeat_4`。原有生成式纸片装饰会给该角落留出空间，后期围墙内缩时休息台保持原位。

## 三步验收

1. Play 后选择 Hierarchy 的 **GameEntry**，在 **SpectatorPracticeTools** 组件右上角菜单中选 **观战验收 → 1 玩家先淘汰，AI继续混战**。它会确保五人开战并让玩家先淘汰。玩家坐到场边、手中物品掉回场内，四个 AI 继续战斗；镜头自动跟随一名存活者。
2. **左键 / D 下一名，A 上一名**；**右键 / 空格**切换全景吃瓜视角。全景能看见整个圆盘和休息台；按 **T**，休息席上的玩家仍会冒头顶表情。组件菜单的 **观战验收 → 2 淘汰当前观战对象** 可验证镜头等待 0.8 秒后自动切到下一名幸存者。
3. 按 **Enter**：立即按幸存者的 `CurrentHp / MaxHp` 排名结算，已淘汰者名次保留，按原有 5/3/2/1/0 积分规则加分；随后经过原有 RoundEnd 倒计时进入下一轮五选三。第三轮结束进入 MatchSummary。新轮角色全部回场、座位清空、相机回到玩家，观战条关闭。**R** 可随时重开正常比赛。

这些菜单仅存在于 Editor / Development Build，只有主动点击才生效；正常实战仍以真实战斗伤害将 HP 打至零。练习入口的强制淘汰使用 Host 的 HP 修改，便于绕过拼多多保护或伤害反转来稳定验收。

## 规则与职责

- 淘汰后保留同一 `AnimalEntity` 及 EntityId 用于积分、快照与表情；停止刚体运动和重力、关闭所有受击碰撞体及碰撞检测，取消异常状态和飞行，解除双方抓取关系。AI、近战选敌和 DamagePipeline 通过原有 `IsAlive` 筛选自然排除观众。
- 物品在传送前掉落，继续遵守原来的物理与耐久规则。普通抓扔仍是 1 秒，3006 的覆盖仍有效。
- 纸片外观切换为轻微压缩坐姿、吃瓜晃动和小西瓜，使用现有坏笑脸；外部 3D 模型使用轻微坐姿摇摆兜底。根节点保持 Scale=1，不改碰撞形状来实现坐姿。
- LocalPlayer 淘汰且至少两人存活时进入观察者；只剩一人时正常结算。鼠标切视角会跳过已淘汰角色，角色死亡后的自动切人延迟为 0.8 秒。主动切人会返回跟随视角；自动切人保留当前全景选择。
- 观察者输入只操作本地相机，不再向 Host 发送移动／攻击／抓扔命令；T 的可靠表情请求和 R 重开仍可用。弹窗或按住 T 时不抢占观战输入；自由视角模式下观战会解锁鼠标。
- 只有 `MatchFlowController.IsSolo` 且具有 Host 权限的已淘汰玩家可跳过本轮。多人标签回合及仍存活的玩家不能跳过。重复 Enter 不会重复计分。
- `SpectatorSnapshot` 只包含值与角色名字；`ArenaHudView` 订阅事件，由 `UI/UI_Spectator.lua` 格式化标题与按键提示，UI 不引用 `AnimalEntity`。
- `EntitySnapshot` 新增 `IsRestingSpectator`、`RestSeatIndex`，继续携带淘汰角色的位置、HP 与朝向，供后续网络客户端还原场边表现。当前仍使用现有本地回环网络。
- 全过程不修改全局 `Time.timeScale` 或物理步长。

## Inspector 调参

| 位置 | 参数 |
| --- | --- |
| Play → GameEntry → SpectatorController | `AutoSwitchDelay=0.8`；`ReadSpectatorInput` 可暂时关闭观战输入 |
| Main Camera → ArenaThirdPersonCamera → Spectator / bench overview | `SpectatorTransitionSmoothness=5`；`BenchOverviewDistance=34`、`BenchOverviewHeight=28`、`BenchOverviewFOV=58` |
| Play → RestBench · 观众休息台 | 五个 Seats 锚点可直接展开查看或移动；整体位置由 `CornerAngle=20`、`WallClearance=3.2` 的生成默认值决定，`SeatSpacing=2.4`、`SeatHeight=1.25` |
| 动物 VisualRoot 中的 PaperBillboardVisual → Rest bench comedy | `BenchSeatedYScale=0.8`、`BenchSwayAngle=3`、`BenchSwayFrequency=0.7` |

相机组件上的参数可在 Play 中实时调整；生成式休息台的构建参数在首次生成时读取。Play 期间调整不会自动保存到源场景。

相机接口：`SetSpectateTarget(AnimalEntity target)`；传 null 恢复本地玩家；`SetBenchOverviewMode(bool enabled)` 切换全景。观察者控制器负责合法目标、循环顺序和延迟，镜头组件只负责跟随、过渡、视野与围墙防遮挡。

## 验证与文件清单

使用 `Tools/Run-Spectator-Validation.ps1` 跑新增观察者专项与原有十套检查。每次创建独立报告目录，索引在 `Artifacts/spectator-validation/summary.json`。专项包含真实键盘／鼠标输入、死亡时正被抓取、掉落道具、多人独占座位、0.8 秒切换、不同最大血量的比例排名、三轮积分与下一轮选牌、单人跳过权限和二人局正常结算；并保存全景、跟随视角截图。

最终 Windows 实机验证 **477 项全部通过**（观察者专项 62 项 + 原有 415 项），11 套运行检查的 Warning / Error 为 0，Windows 构建零错误，关闭 `ENABLE_XLUA` 后的 Stub 编译也通过；最新报告和截图在 `Artifacts/spectator-validation/verified`。

原 P0-A 折凳爆炸检查的受击者增加短时保护以保持存活，再验证真实击退。旧检查连续四次折凳命中已经会杀死鼠鼠，过去仍以尸体移动速度断言爆炸；现在淘汰者必须停止物理运动并坐到休息台，因此修正测试前置条件，保留击退与释放武器的原检查。

完整新增／修改文件（含 xLua 生成绑定、打包 Lua 和 .meta）见 `Artifacts/spectator-validation/changed-files.txt`。原文件备份为 `Artifacts/spectator-backup`，旧试玩包为 `Builds/Windows-before-spectator`。
