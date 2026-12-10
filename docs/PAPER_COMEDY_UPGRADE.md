# 纸片喜剧升级：移动、换脸、熊猫漂移与场景贴图

主工程仍为 `E:\大乱斗`，Unity 6000.3.29f1。当前主场景与 Windows 试玩版默认使用新的模块化身体／脸部、重型漂移、香蕉皮三拍摔倒，以及外围立体书装饰。

## 最常用的三个 Inspector 入口

### 1. 熊猫漂移阈值与移动手感

打开 `Assets/GameAssets/Paper/Animals/Animal_Panda_Paper.prefab`，选根节点的 **Animal Movement Profile**。鼠鼠对应 `Animal_Rat_Paper.prefab`。

| 参数 | 熊猫默认值 | 作用 |
| --- | --- | --- |
| EnableHeavyTurnDrift | 开 | 轻型角色默认关闭；可给其他重型角色独立开启。 |
| DriftSpeedFraction | 0.75 | 当前水平速度必须大于角色基础 MoveSpeed 的此比例。 |
| DriftTurnAngle | 95° | 新移动输入与惯性速度夹角必须大于此值。使用移动输入，鼠标瞄准不会触发漂移。 |
| DriftDuration | 0.35s | 强制保留惯性滑行的时间。 |
| DriftCooldown | 0.65s | 一段漂移结束后再次允许触发的间隔。 |
| DriftSteeringAcceleration / DriftDrag | 4 / 2 | 漂移期间的微量转向与减速；降低可更滑，提高可更快收住。 |
| Acceleration / Braking / TurnAcceleration | 22 / 30 / 24 | 普通加速、松手刹停与普通转向；鼠鼠默认 48 / 72 / 80，停手和反向更干脆。 |
| RotationSpeed | 320°/s | 根节点朝向的转速；鼠鼠 720°/s。 |
| PandaBananaStunDuration | 1.0s | 熊猫踩香蕉后的默认眩晕时长，走 DamagePipeline，可被后续 Lua 钩子调整。 |
| PandaBananaVelocityRetention / MotionLock | 0.35 / 0.18s | 初始惯性保留比例和很短的物理滑行锁定；随后按眩晕状态刹住。 |

在 Play 中可选中生成的熊猫根节点调同一组件。要持久保存，记录试出的数值后回到角色 Prefab 修改并保存。漂移在权威端的原 PlayerInputCommand／PhysX 路径执行；投掷飞行、失控滑行和闪避沿用既有分支。

漂移的白烟、痛苦脸及侧倾由 PaperBillboardVisual 读取移动状态显示。侧倾角在 `Paper_Panda.prefab → Paper Billboard Visual → Heavy Drift Tilt`，默认 25°，方向按惯性反方向计算。

### 2. FaceQuad 位置与尺寸

打开 `Assets/GameAssets/Paper/Models/Paper_Panda.prefab` 或 `Paper_Rat.prefab`，选根节点的 **Paper Billboard Visual**：

- **Use Modular Face**：默认开启。
- **Body Tex**：无眼睛／嘴巴的身体 PNG；旧 Idle／Walk／Sleep 等整张状态图槽位保留作非模块化模式回退。
- **Face Expressions**：角色自己的 FaceExpressionSet。默认配置位于 `Assets/GameAssets/Paper/Faces/Face_Panda.asset`、`Face_Rat.asset`，其他三个预留角色也有各自配置。
- **Face Offset**：脸片相对身体脚底轴心的位置。X 调左右，Y 调高低；Z 的绝对值为深度间距，默认 0.02m，系统把正面放在 -Z、背面放在 +Z。
- **Face Scale**：脸片的宽／高，单位与模型相同。熊猫默认约 `(1.05, 0.57)`，鼠鼠 `(0.79, 0.43)`。

实际层级为 `PaperFacing / PaperPose / PaperFlip`，其下包含 BodyQuad 和 FaceLayer；FaceLayer 内有 FaceQuad 与 FaceQuadBack。两面脸片一起翻面、挤压、抖动，避免翻到 180° 后脸被身体遮住。脸片接收光照／阴影，自身不重复投射脸部阴影。

调整后点组件菜单 **Apply Paper Preview** 并保存模型 Prefab。需要重新适配整只动物身高与 HeadAnchor 时，在角色 Prefab 根节点点击 **Animal Model Swapper → Apply Model Preview**。物理根节点保持 Scale=(1,1,1)。

### 3. 拖入自定义脸部 PNG

1. 将 PNG 导入 Assets。Texture Type 选 **Default**，Texture Shape 选 **2D**；开启 sRGB、Alpha Is Transparency，Alpha Source 选 Input Texture Alpha；Clamp、Bilinear，保留 Mip Maps／Preserve Coverage，Alpha Cutoff 参考 0.45。Read/Write 关闭即可。透明背景便于只覆盖五官，整张梗图也可以作为脸片使用。
2. 选角色的 **FaceExpressionSet**，将 PNG 拖入 **Normal**，或分别填 DriftPanic、AttackOrSmug、ScaredOrLifted、StunOrHurt、Sleep。空状态槽回退 Normal；Normal 也为空时隐藏脸片，不显示白色矩形。想保留原表情可先复制一份配置，再把副本拖回模型的 Face Expressions。
3. 在模型 Prefab 调 **Face Offset / Face Scale** 对齐，点 Apply Paper Preview，保存并 Play。脸部 PNG 的画布可与身体不同，尺寸由 Face Scale 独立控制。

已提供本地运行时接口：

```csharp
bool loaded = paper.LoadCustomFaceTexture(@"E:\Faces\my_face.png");
// paper 为当前角色外观中的 PaperBillboardVisual。
```

也可在 Play 中展开 `PaperFlip / FaceLayer`，在 **PaperFaceLayer** 填入 **Custom Png Path**，用组件菜单 **Load Custom Face PNG**。默认仅替换 Normal，仍保留漂移、惊恐等状态脸；勾选 **Custom Face Overrides All Expressions** 可让自定义图覆盖全部表情。菜单 **Clear Custom Face** 恢复配置。

接口返回 bool，失败时保留原脸，可读取 `FaceLayer.LastLoadError`。接受本地 PNG，最大 8MB、4096×4096；替换时释放上一次自行加载的纹理，不修改 FaceExpressionSet 原资产。此接口为本地外观加载，后续联机文件分发可在上层接入。

## 走路与三拍摔倒的表现规则

- 翻面只读取**实际水平速度在相机右向量上的点积**。绝对值严格大于 0.25 才允许触发，默认 0.15s 冷却，翻面本身仍为 0.12s 平滑曲线。静止时保持最后朝向。
- `walkPhase` 按实际水平速度线性推进；上下位移使用非负 `Abs(Sin(walkPhase)) * BounceHeight`，停止时平滑淡出。波谷给出约 Y=0.92 的短踩地压扁与灰尘。变换后的四角继续做贴地补偿。低于 0.3m/s 时恢复立正，战斗状态仍有自己的表现优先级。
- 熊猫急转弯会保持一小段原惯性，显示 DriftPanic、反惯性侧倾和持续白烟。鼠鼠等关闭重型漂移的角色采用独立的快速加减速参数。
- 熊猫真实踩香蕉后通过 DamagePipeline 施加默认 **Stun 1.0s**，且不额外扣 HP；其他动物保留原香蕉皮 Slipping。前 0.15s 外观腾空并顺时针翻到约 110°，0.15～0.25s 拍回地面；落点产生一次烟尘圈与 0.1s 轻震屏；0.25～1.0s 保持约 100° 仰躺、破防脸和旋转眩晕星。动画不向刚体施加腾空力、不改全局时间。
- 抓起、扔出、死亡或更高优先级的状态可中断对应演出，1 秒抓扔和落地释放逻辑继续工作。星星和烟尘为本地表现，不参与碰撞。

## 场景立牌与地面／墙纹理

**装饰立牌：** 新建空 GameObject，挂 **PaperSceneProp**，拖入 Decoration Texture，调 Width／Height 和根节点的位置、Y 轴朝向。组件自动使用共用双面 Cutout 阴影材质，不创建 Collider／Rigidbody。Face Camera 可选；固定方向更像立体书，开启则只绕 Y 朝相机。推荐放在围墙外围，当前示例为半径 16.6m 的八块灯笼／椰子树／书堆／围栏立牌。

**地面和墙：** 主场景选 **PaperSceneArtwork → Paper Arena Surface Style**，直接拖入 **Ground Texture / Wall Texture**，可调 Tiling 和 Tint。Ground Renderer 指向原圆盘 Renderer，Wall Root 指向原 ArenaBoundaryComp；只改材质属性，不改 MeshCollider、墙的 Tag、弹性材质或碰撞尺寸。默认占位图配有较低 Ground Tint，便于辨认 HUD 和白烟。清空纹理并 Apply Arena Textures 可恢复原共享材质的底色／贴图。

自定义场景可手工放置上述组件，或用菜单 **ArenaAnimals → Paper → Add Storybook Arena Artwork**。菜单 **Upgrade Comedy And Modular Faces** 更新角色外观资产；批量入口 `ArenaAnimals.Editor.PaperComedyAuthoring.UpgradeAndBuild` 同时升级现有主场景并构建。

## 文件清单

新增代码与 Shader：

- `Assets/Scripts/Combat/AnimalMovementProfile.cs`
- `Assets/Scripts/Presentation/FaceExpressionSet.cs`
- `Assets/Scripts/Presentation/PaperFaceLayer.cs`
- `Assets/Scripts/Presentation/PaperComedyResources.cs`
- `Assets/Scripts/Presentation/PaperComedyParticles.cs`
- `Assets/Scripts/Presentation/PaperSceneProp.cs`
- `Assets/Scripts/Presentation/PaperArenaSurfaceStyle.cs`
- `Assets/Scripts/Editor/PaperComedyArtGenerator.cs`
- `Assets/Scripts/Editor/PaperComedyAuthoring.cs`
- `Assets/Scripts/Tests/PaperComedySmokeCheck.cs`
- `Assets/GameAssets/Shaders/PaperDust.shader`

新增资源：五张无脸 Body PNG、五套各六张表情 PNG、五个 FaceExpressionSet、烟尘材质与 PaperComedyResources、星星／外围装饰／地面／围墙占位图，以及它们的 `.meta`。

修改：

- `Assets/Scripts/Combat/AnimalMovementComp.cs`：区分加速／刹停／转向、重型漂移状态。
- `Assets/Scripts/Combat/BananaPeelItem.cs`：熊猫专属、经管线结算的眩晕与演出通知。
- `Assets/Scripts/Core/ArenaEvents.cs`：香蕉摔倒与本地落地反馈事件。
- `Assets/Scripts/Core/GameEntry.cs`：可选专项检查入口。
- `Assets/Scripts/Presentation/PaperBillboardVisual.cs`：翻面防抖、脚步相位、模块化脸、漂移／摔倒动作。
- `Assets/Scripts/Presentation/ArenaThirdPersonCamera.cs`：订阅轻微落地震屏，保留已有砸墙反馈。
- `Assets/Scripts/Editor/PaperPlaceholderGenerator.cs`：额外生成无脸身体。
- `Assets/Scripts/Tests/PaperVisualSmokeCheck.cs`：兼容新的速度翻面与模块化身体，保留原立牌检查。
- 五个 `Paper_*.prefab` 模型、两个 `Animal_*_Paper.prefab` 角色、`Phase1Greybox.unity` 主场景。
- `Packages/manifest.json`／`packages-lock.json`：加入 Unity 自带 ParticleSystem 模块。
- `README.md`、`docs/PAPER_VISUALS.md` 和本文档。

逐文件清单见 `Artifacts/comedy-changed-files.txt`。DamagePipeline、体力、抓扔、投掷弹道、墙碰撞与道具反弹代码、Lua 卡牌和配置表均保持原文件内容。

## 验证

最终 **38 项新增检查 + 172 项原有检查，共 210 项 Windows Player 运行时检查通过**。新增检查包括翻面死区／冷却、摩擦下的真实速度相位关系、非负蹦跶与踩地烟尘、轻重角色刹停区别、真实重型急转弯、状态脸、外部 PNG 资源释放、两侧脸部 GPU 像素、真实香蕉接触的一秒眩晕／三拍演出、局部镜头反馈与无物理的场景装饰。专项运行无 Warning／Error，构建 0 错误。

结果：`Artifacts/ComedyRuntime/comedy-runtime-result.json`；其余五套报告在 BaselineRuntime／V11Runtime／VisualRuntime／CameraRuntime／PaperRuntime。截图包括 `comedy-panda-drift.png`、`comedy-banana-beat1/2/3.png` 和 `comedy-custom-face-front/back.png`。

原构建保留于 `Builds/Windows-before-comedy`，修改前原件保留于 `Artifacts/comedy-baseline`。
