# 默认自由视角、围墙虚化与残血铁胃

## Play 模式四条手测

1. **转视角 / UI 焦点**：打开 `Assets/Scenes/Phase1Greybox.unity`，Play 并选卡。默认鼠标移动旋转视角，WASD 按镜头方向移动、投掷按镜头前向瞄准；F1 切固定跟随，F2 回自由视角。Esc 解锁，点击场地重锁且该次点击不会误出拳。选卡、结算、T 轮盘时自动解锁；联机 IP 输入框获得焦点时也解锁、暂停角色输入，常驻联机栏本身不阻止游戏。
2. **贴墙 / 弹射**：移动至围墙内侧，绕到让相机位于墙外的位置。相机保持 9.5m 跟随距离，近侧墙变成约 20% 透明且关闭自身投影，背侧墙保持不透明；换方向后平滑恢复。Inspector 关闭 `FadeArenaWallInsteadOfZoom` 可对比原球形碰撞拉近模式。继续抓扔砸墙、扔折凳撞墙，确认物理反弹完整保留。
3. **榴莲体验（已升级）**：Play 中可用 GameEntry → CameraIronPracticeTools 布置榴莲反应靶。最新实体规则为全员正常受伤，第一次命中插头、1 秒后 E 可拔，第二次或投空落地爆开；将榴莲投到地上，才会出现零毒伤气圈：鼠鼠回血、屎壳郎连推、猫刨砂。默认隐藏中文状态提示，用动作、爱心和臭气表现；详细手测见 [3D 榴莲与破折凳](DURIAN_AND_BROKEN_CHAIR.md)。
4. **残血救场 / 冷却**：同一组件菜单点「2 准备4HP残血铁胃」，再点「3 向玩家投掷异种食物」，真实 PhysX 命中后应显示「残血铁胃·真香!」，回复 18 HP 与 1 格体力。2.5 秒窗口结束后点「4 设为5HP（保留CD）」并再次执行投食，冷却中应正常掉血；等窗口结束后的 10 秒 CD 结束，再设低血投食可重新触发。主动 E 捡别家食物、左键吃，冷却就绪时显示「铁胃偷吃·真香!」，冷却中仍「呸！难吃!」。R 恢复普通对局。

练习菜单会启动新的五动物对局并暂停 AI；只用来快速验收，不改变正常按键或对局规则。

## 参数与规则

| 位置 | 参数 |
| --- | --- |
| Main Camera / ArenaThirdPersonCamera | Mode 默认 FreeOrbitThirdPerson；Pitch 25、Distance 9.5、ForwardLookAhead 0.25；`FadeArenaWallInsteadOfZoom` 默认开启 |
| ArenaWall_环形围墙 / ArenaBoundaryComp | `CameraWallAlpha=0.2`、`CameraFadeNearDistance=7.5`、`CameraFadeSightlineWidth=1.8`、`CameraFadeSmoothness=12` |
| `Assets/Resources/ArenaWallCameraFade.mat` | Standard Fade 着色变体，随构建打包，运行时各墙段共享同一个本地材质实例 |
| `Assets/LuaScripts/Combat/Cards/Card_IronStomach.lua` | 濒危阈值 5、窗口 2.5 秒、回血 `18+8×(等级−1)`、窗后 CD `10−2×(等级−1)` 秒（最低 2 秒） |

铁胃 Lv.1 / Lv.2 / Lv.3 对应回血 18 / 26 / 34，窗后冷却 10 / 8 / 6 秒。窗口内也必须满足「当前 HP≤5，或按最终伤害预计跌到≤5」才豁免飞来食物；高血量普通命中始终正常处理。该判定在吸血鬼易伤等修正之后、拼多多锁血之前执行，卡牌槽位顺序不会漏掉濒危救场。

主动偷吃别家食物不要求残血，但与救场共用同一套窗口 / 冷却，不能在窗口内反复主动偷吃回血。自己的专属食物按原生归属处理：2204 烤小鱼干属于哈基米，竹笋属于熊猫、奶酪属于鼠鼠、大香球属于屎壳郎、黄金薯条属于海鸥。原有专属投喂与整吞没有改归属。

榴莲 2102 是现有 **Smelly 投掷物**，不属于 `ActionId==4 + Food` 的食物命中；铁胃不再永久豁免它，也不永久豁免红花 2103 与五三 2004。鼠鼠 / 屎壳郎喜欢榴莲源自原生反应矩阵，猫现已改成零气体伤害、实体 1.0 倍物理命中后刨猫砂，见 [刨猫砂说明](CAT_BURY_LITTER.md)。

反应飘字在伤害最终结算后由既有 Lua 钩子发出；真实铁胃覆写会抑制重复原生文案。成功铁胃仍可出现原有食物变形，但免除该次投喂的控制与击退。新增 `AbilityReaction` 可靠事件值，复用现有 Mirror 表现包字段，让客户端也能看到因果提示；未新增 Lua 强类型委托。

## 保护与检查

- 围墙 `Build` / `SetRadius` 物理代码逐字保持；场景全部 Transform、Rigidbody、BoxCollider 序列化数据保持。虚化只改 Renderer 的共享材质引用、复用属性块中的颜色，以及 shadowCastingMode。
- 原有物理材质、战斗抬升与反弹参数、`ArenaTuning.asset`、抓扔 / 受击 / 抛投代码保持。真实折凳双向多次反弹专项检查覆盖此约束。
- `Assets/XLua/Gen` 全部保持原样，`XLuaManager` / 绑定列表 / `ArenaWorldApi` 保持原样；已有公开方法签名核对通过。
- 围墙 Renderer、透明度、原色、原阴影模式数组只初始化一次；透明材质与 MaterialPropertyBlock 复用。热路径不使用 LINQ、临时数组、字符串格式化、旧 Input API 或 Time.timeScale 写操作。专项检查测量预热后相机 / 虚化连续 250 次调用的托管分配。
- 历史测试按新铁胃规则调整，测试时序绕开 PNG 编码对 0.45 秒表情时钟的干扰；观战表情检查改为当前 P1 图形气泡。

执行 `Tools/Run-CameraIron-Validation.ps1` 跑专项与历史检查；`-Only camera-iron` 单跑新专项。`Tools/Verify-CameraIron-SourcePolicy.ps1` 可复核保护文件、Wrap、公开签名和场景物理数据。报告 / 截图在 `Artifacts/camera-iron-validation/release-final`，静态结果在同目录上层的 `source-policy.json`。

本轮 Windows 原生运行回归：15 套、762 项全部通过，运行时 Warning / Error 为 0；联机测试 EXE 另跑 45 项专项全部通过。预热后连续 250 次相机 / 围墙更新实测 0 托管字节分配。正常启用插件、关闭 xLua、同时关闭 xLua / Mirror 三种编译路径通过。静态保护检查覆盖 98 个文件、54 个既有 Wrap、64 个既有公开方法签名。

`ArenaAnimals/Build Windows Multiplayer Test EXE` 菜单现在在构建前重新打包 Lua，避免 EXE 沿用旧铁胃逻辑；批处理构建不再弹出资源管理器窗口。已更新 `Builds/Windows/大乱斗.exe` 与 `Builds/MultiplayerTest/ArenaAnimals.exe`。本轮检查覆盖客户端事件消费；未把该单机专项运行冒充为双进程 KCP 对战实测。

## 修改文件

- Lua：`Combat/ReactionMatrix.lua`、`Combat/Cards/Card_IronStomach.lua`、`Combat/AnimalRules.lua`、`Combat/CardRegistry.lua`、`UI/UI_CardDraft.lua`，及对应五份 `Resources/LuaScripts/*.lua.txt` 打包副本；同时同步原有 `Main.lua` 的打包副本，使 EXE 与当前源码一致。
- 镜头 / 显示：`ArenaThirdPersonCamera.cs`、`ArenaBoundaryComp.cs`、`ArenaHudView.cs`、`MultiplayerLobbyView.cs`；新增 `ArenaCameraUiFocusOnSelect.cs`、`Resources/ArenaWallCameraFade.mat`；更新 `Phase1Greybox.unity` 的相机和显示字段。
- 事件 / 装配：`NetContracts.cs`、`ArenaWorld.cs`、`ClientWorldReplicator.cs`、`GameEntry.cs`；仅桥接离散因果提示并装配验收组件。
- 新增测试 / 编辑器工具：`CameraIronSmokeCheck.cs`、`CameraIronPracticeTools.cs`、`CameraIronAuthoring.cs`、`Tools/Run-CameraIron-Validation.ps1`、`Tools/Verify-CameraIron-SourcePolicy.ps1`；修改 `MultiplayerTestBuilder.cs`。
- 更新历史测试：`ArenaCameraSmokeCheck.cs`、`ChargeCombatSmokeCheck.cs`、`CombatJuiceSmokeCheck.cs`、`P0ASessionSmokeCheck.cs`、`P0BSmokeCheck.cs`、`ProgressiveRogueSmokeCheck.cs`、`SpectatorSmokeCheck.cs`。
- 文档：`README.md` 与本文件；新增资源配套 `.meta` 文件。未重新生成任何 Wrap。

含完整路径、打包副本及 `.meta` 的逐项文件清单：[changed-files.txt](../Artifacts/camera-iron-validation/changed-files.txt)。原文件备份：`Artifacts/camera-iron-backup`；旧 Windows 版：`Builds/Windows-before-camera-iron`。本次原工程没有旧的 `Builds/MultiplayerTest`，联机测试 EXE 为新建输出。
