# 第三人称竞技场相机：操作、调参和接入

主场景 `Assets/Scenes/Phase1Greybox.unity` 的 **Main Camera** 已挂载 `ArenaThirdPersonCamera`，使用透视投影。进入 Play 后自动绑定当前本地角色；切换动物、重开也会重新绑定。动物物理根节点、体力和有限抓扔公式保持原来的驱动链。

## 直接对比两种手感

1. 打开主场景，选中 **Main Camera → Arena Third Person Camera**，点击 Play。
2. 在 **Mode** 下拉框切换，或按 **F1 / F2**。展开对应模式的参数组，实时拖动滑块。
3. 测试从圆心跑到墙边、抓起后等待超时、抓起后立即扔出砸墙。记录喜欢的参数；Unity 在退出 Play 时会恢复编辑模式的值，需要保留时先复制组件，停止 Play 后粘贴组件值并保存场景。

| 模式 | 默认参数 | 控制 |
| --- | --- | --- |
| LowAngleFollow（F1） | Pitch 32°、Distance 11m、LookAtHeight 1.4m、FOV 55 | 不锁鼠标；WASD 保留原来的世界方向移动，鼠标射线与 Y=0 地面求交控制投掷瞄准。视点平滑跟随并有 0.8m 前向留白。 |
| FreeOrbitThirdPerson（F2） | Pitch 22°、Distance 8.5m、LookAtHeight 1.4m、FOV 55 | 锁鼠标；鼠标旋转，俯角限制 10°～50°；WASD／左摇杆按镜头水平朝向移动，投掷输入使用镜头水平前向。原有弹道和软辅助继续处理这个方向。 |

自由模式下 **Esc** 释放鼠标以操作 HUD／Inspector；点击没有 UI 的场地重新捕获鼠标，该次点击不会攻击。失去窗口焦点、回合结算、打开阻塞面板时自动释放。按住 T 也会暂时释放，松开后恢复原来的捕获策略。

## Inspector 参数位置

以下参数都在 Main Camera 的同一组件中，无须改代码或配置表。

| 参数组 | 参数 | 作用／默认值 |
| --- | --- | --- |
| Low Angle Follow / Free Orbit Third Person | Pitch / Distance / Look At Height | 两套模式各自保存；高度从动物脚底算起，避免把 1.4m 叠加在刚体中心上。 |
| 同上 | Follow Smoothness | 默认 8，越大跟随越紧。 |
| 同上 | FOV / Forward Look Ahead | 默认 FOV 55；前向留白 A=0.8m、B=0m。 |
| Target | Low Angle Yaw | A 模式的固定水平观察方向，默认 0°。 |
| Orbit Input | Mouse Sensitivity / Invert Y | 默认 0.12°/像素，可反转纵向。 |
| Wall / Scenery Collision | Obstruction Mask | 默认 Default + ArenaWall，排除动物层和道具层；新增场景障碍物需加入此遮挡层集合。 |
| 同上 | Collision Radius / Padding | 球形检测半径 0.32m、安全余量 0.12m。被挡立即拉近，震屏偏移也重新检测。 |
| 同上 | Collision Recovery Smoothness | 默认 5，控制离墙后恢复距离的速度。贴墙时实际距离会短于所填 Distance。 |
| Grab And Throw FOV | Hold Fov Reduction / Fov Smoothness | 抓起对手时 FOV 减少 5（55→50）；默认平滑度 14。超时放下、扔出、重开均解除。 |
| 同上 | Throw Fov Kick / Duration | 扔出瞬间轻微放宽 1°、持续 0.12s，可调为 0 关闭。 |
| Wall Slam Feedback | Wall Slam Shake Duration / Amplitude | 默认 0.15s / 0.16m；局部受击有更轻的 Hit Shake Amplitude。 |
| 同上 | Wall Slam Hit Stop Duration / Time Scale | 默认 0.055s / 0.1；由原有统一表现组件执行和恢复，避免重复控制 Time.timeScale。 |
| 同上 | Nearby Impact Distance | 默认 10m：本地扔出／本地受击或附近砸墙才触发新相机震屏。 |

## UI、事件与职责

- 新相机订阅现有 `DamageResolvedEvent`（即伤害结算通知，含 WallSlam）、`CarryWindowEvent`，以及新增加的 `OpponentThrownEvent`。伤害仍全部走 `DamagePipeline`；没有在相机里扣血、加状态或更改投掷初速度。
- `DamageResolvedEvent` 增加 `AttackerId` 和世界 `Position`；`OpponentThrownEvent` 携带扔出双方 ID、发射位置和速度，只在实际成功扔出后发布。
- `ArenaImpactPresentation` 继续单独管理顿帧与冲击圈；新相机启用时它不再写相机震屏，避免两个 LateUpdate 同时移动相机。停用新相机时保留旧反馈回退路径。
- 继承 `UIPanelBase` 的 Window／Popup 打开时通过 `CameraUiFocusEvent` 释放鼠标、阻止战斗输入，关闭最后一个面板才恢复。HUD／Toast 不会一直抢鼠标。普通 Lua 面板可直接挂 `ArenaCameraUiFocus`，用 SetActive 驱动开关；没有角色实体引用。
- 原项目尚未有完整选牌和表情轮盘界面，本次接好其容器级鼠标协议；T 轻按仍发送原有默认表情。
- 输入受 UI／Esc 阻塞时仍向 Host 发送零移动、不攻击、不投掷的命令，清除上一帧缓存的移动输入。没有改为单独一套战斗逻辑。

自定义主场景可用菜单 **ArenaAnimals → Upgrade Main Camera To Third Person** 就地挂载；无需重建场地。已有工程启动时也有 `GameEntry` 兜底挂载，以兼容编辑器仍载着旧场景的情况。

## 修改文件

新增：

- `Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs`：两套参数、跟随／环绕、球形防遮挡、事件镜头反馈和光标策略。
- `Assets/Scripts/UI/ArenaCameraUiFocus.cs`：可组合的面板焦点注册和事件通知。
- `Assets/Scripts/Editor/ArenaCameraAuthoring.cs`：就地升级相机菜单／批量构建入口。
- `Assets/Scripts/Tests/ArenaCameraSmokeCheck.cs`：真实 Windows Player 相机集成检查。
- 上述四个脚本各自的 `.meta`。
- `docs/THIRD_PERSON_CAMERA.md`：本文档。

修改：

- `Assets/Scenes/Phase1Greybox.unity`：只调整 Main Camera 的投影、初始位置／旋转及新增组件。
- `Assets/Scripts/Core/ArenaPlayerInput.cs`：按模式映射移动／瞄准，UI 阻塞时发送中性输入。
- `Assets/Scripts/Core/ArenaEvents.cs`：补充扔出／UI 焦点事件和伤害表现数据。
- `Assets/Scripts/Core/ArenaImpactPresentation.cs`：统一顿帧读取新相机参数，避免重复震屏。
- `Assets/Scripts/Core/GameEntry.cs`：相机兜底接入及可选检查入口。
- `Assets/Scripts/Combat/AnimalCarryComp.cs`：成功扔出后的表现事件。
- `Assets/Scripts/Combat/DamagePipeline.cs`：在结算通知中附带来源／位置。
- `Assets/Scripts/UI/UIPanelBase.cs`：面板生命周期通知相机焦点。
- `Assets/Scripts/UI/ArenaHudView.cs`：新增 F1／F2／Esc 操作提示。
- `Assets/Scripts/Editor/Phase1ProjectBuilder.cs`：以后新生成的场景也采用新相机。
- `README.md`：操作入口和验证结果。

## 验证与产物

Windows 构建入口 `ArenaAnimals.Editor.ArenaCameraAuthoring.UpgradeSceneAndBuild` 就地升级已有主场景并打包；后续普通构建继续用 `Phase1ProjectBuilder.BuildWindows`。

`-arenaCameraTest <输出目录>` 启用相机检查，其余试玩不执行测试。结果在 `Artifacts/CameraRuntime/camera-runtime-result.json`，包含 24 项实机检查和零 Warning/Error：两个模式、俯角限幅／方向映射、嵌套面板焦点、真实 W 输入在 UI 打开时清零、144 个墙边镜头姿态、距离恢复、实时调参、真实抓扔／超时 FOV、真实砸墙的伤害／震屏／顿帧恢复、角色重开自动重绑和物理根节点完整性。

截图：`Artifacts/CameraRuntime/camera-low-angle.png`、`camera-free-orbit.png`、`camera-wall-occlusion.png`。原型战斗、v1.1 抓扔、换模运行时检查分别保留在 Artifacts 的 BaselineRuntime／V11Runtime／VisualRuntime 子目录。当前可执行文件为 `Builds/Windows/大乱斗.exe`；替换前的版本留在 `Builds/Windows-before-camera`。
