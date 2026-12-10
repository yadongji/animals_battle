# 2.5D 纸片立牌：替换 PNG、调手感与验收

后续已升级为独立 Body／Face 的模块化角色；最新身体、表情 PNG 替换与移动喜剧参数见 [喜剧升级说明](PAPER_COMEDY_UPGRADE.md)。下文的整张状态图槽位继续用于非模块化模式，道具贴图操作仍适用。

当前可玩的熊猫、鼠鼠和折凳／香蕉皮／榴莲／红花默认采用纸片外观；圆盘、围墙、角色刚体、主碰撞体、近战判定、体力、1 秒抓扔、有限距离弹道和 DamagePipeline 保留原来的逻辑。可直接打开主场景 Play，或运行最新 `Builds/Windows/大乱斗.exe`。

## 三步换入自己的 PNG

1. **导入透明 PNG。** 拖到 `Assets/GameAssets/Paper/Textures` 或自己的美术目录。Inspector 中设 Texture Type = **Default**、Texture Shape = **2D**、sRGB 开启、Alpha Source = **Input Texture Alpha**、**Alpha Is Transparency** 开启、Wrap Mode = **Clamp**、Filter Mode = **Bilinear**。保留 Mip Maps，开启 **Preserve Coverage**，Alpha Cutoff／Alpha Test Reference Value 对齐 **0.45**；原画较小时先用 Compression = None、Max Size 至少为原图尺寸，Read/Write 关闭。点击 Apply。这里使用 Texture2D 槽位，无需导入成 Sprite 或加入 SpriteAtlas。各状态 PNG 应使用一致的画布／人物比例，底部贴紧脚底，避免大量透明下边距造成“悬空”。
2. **填角色状态槽。** 双击 `Assets/GameAssets/Paper/Models/Paper_Panda.prefab` 或 `Paper_Rat.prefab`，选中根节点的 **Paper Billboard Visual**，拖入 `Idle Tex`；可继续填 `Walk Tex / Attack Tex / Sleep Tex / Crushed Tex / Hurt Or Stun Tex`。空状态槽自动回退 Idle。设置 Width／Height、Tilt Angle、Bounce 等参数，组件右上菜单点击 **Apply Paper Preview**，保存 Prefab。五种动物各有独立 Paper 模型 Prefab，当前只把已实现玩法的熊猫／鼠鼠接入默认角色。
3. **验收尺寸与动作。** 需要重新适配身高时，打开 `Assets/GameAssets/Paper/Animals/Animal_Panda_Paper.prefab` 或对应鼠鼠 Prefab，在根节点 **Animal Model Swapper → Apply Model Preview** 更新外观尺寸和 HeadAnchor，再保存。打开 `Assets/Scenes/Phase1Greybox.unity` 点击 Play，按 F1／F2 对比视角，移动、左键挥折凳、右键抓扔验收。物理根节点保持 Scale = 1；通过纸片参数／Swapper 调外观即可。

道具 PNG 在 **`Assets/Resources/PaperItemVisualCatalog.asset → Items`** 中持久化替换，按 Item Config Id 找到条目：2001 折凳、2002 平底锅、2003 鸡毛掸子、2004 五三、2101 香蕉皮、2102 榴莲、2103 红花。每项有 Texture 与 Size；Paper Material／Quad Mesh 为共用资源。平底锅等预留条目仅提供外观，不改变项目现有的武器玩法实现进度。

## Inspector 调参位置

| 位置 | 参数 | 默认／用途 |
| --- | --- | --- |
| Paper 模型 Prefab → PaperBillboardVisual | TiltAngle / FlipDuration / FlipCurve | 后仰 12°、翻面 0.12s；围绕世界 Y 面向主相机，翻面独立绕局部 Y。 |
| 同上 | WalkFrameRate | 8，移动时 Idle／Walk 两张图交替。 |
| 同上 | BounceFreq / BounceHeight / SwayAngle | 熊猫 2.6Hz／0.045m／3°；鼠鼠 5Hz／0.1m／8°；另有三套预留动物外观。 |
| 同上 | HitSquash / LandingSquash / AttackSquash / JellyDuration | 受击、落地和攻击的挤压量与回弹时间；XZ 按 `1 / sqrt(Y)` 补偿缩放体积。 |
| 同上 | SleepRoll / BreathAmplitude / BreathFrequency | 侧倒 90°、慢呼吸；自动按变换后的四个角贴地。 |
| 同上 | CrushedY / CrushShake / CrushShakeFrequency | 压趴高度 0.35、高频小抖动。 |
| 同上 | WallPauseDuration / WallReturnDuration / WallSplatScale | 0.15s 局部停顿、0.25s 弹回；碰墙时按接触点和墙法线拍扁，只钉住外观。 |
| 同上 | Tint / HotTint / HotAmount / HitFlashColor / HitFlashDuration | 基础色、红温混色和受击闪白，均使用复用的 MaterialPropertyBlock。 |
| 同上 | SteppedFPS / VisualFPS | 默认关闭，开启后为 12 FPS 身体动效／切图；翻面仍平滑，物理持续正常运行。 |
| Play 中道具根节点 → PaperWeaponOrbit | ExaggeratedScale / OrbitRadius / HeldHeight / RestAngle | 默认比例 1.2、轨道半径 0.9m、手持高度 1.05m、静止角 65°。 |
| 同上 | WindupDuration / SweepDuration / ReturnDuration / 三段 Curve | 0.07s 反向蓄力 → 0.09s 横扫 → 0.12s 回弹；SweepAngle 160°，WindupAngle 40°。 |
| 同上 | FlightSpinSpeed / TrailLifetime / TrailWidth | 900°/s 飞行自旋、0.12s 刀光、0.3m 起始宽度；落地恢复立牌姿态。 |
| PaperCutout 材质／PaperStandeeRenderer | AlphaCutoff | 默认 0.45；贴图 Mip 覆盖率应与它匹配。 |

角色的参数可在模型 Prefab 保存。道具的轨道参数可在 Play 中选中道具根节点实时比较；其贴图／基础尺寸保存于 ItemVisualCatalog。Unity 的运行时组件改值在退出 Play 后恢复，持久调整时记录试出的参数。

## 表现层边界

- **脚底双面网格：** PaperQuad 是四顶点、底部 Y=0 的单位网格，不创建 Collider 或 Rigidbody。MeshRenderer 使用 TwoSided 阴影与 Receive Shadows；所有材质都为共享资源，通过复用 PropertyBlock 切图／变色，避免实例化材质。
- **光照与阴影：** 当前工程仍用内置管线，着色器包含内置 ForwardBase／ShadowCaster 以及 URP UniversalForwardOnly／ShadowCaster／DepthOnly 两套 SubShader。颜色与投影都使用相同的 Alpha Cutout。URP 分支用 PackageRequirements 隔离，未安装 URP 时不会因缺少 HLSL 包报错。实现参考 [Unity 自定义 URP 阴影方法](https://docs.unity.com/en-us/engine/6000.6/manual/materials-and-shaders/shaders/writing-custom-shaders-urp/use-built-in-shader-methods/shadows) 与 [PackageRequirements 规则](https://docs.unity3d.com/cn/2022.1/Manual/SL-PackageRequirements.html)。
- **局部停顿：** PaperBillboardVisual 读取 DamageResolvedEvent。WallSlam 时外观保持在接触处 0.15s，刚体按原来的 DamagePipeline 反弹／眩晕。原 ArenaImpactPresentation 对纸片角色跳过全局顿帧；相机震屏继续工作。纸片组件没有 Time.timeScale 写操作。
- **外观控制互斥：** AnimalVisualController 遇到纸片模型时只维护原 VisualRoot 基础姿态，由纸片自己的 Facing／Pose／Flip 子节点表现动作。换回 FBX 后仍使用原来的 Animator／程序化动作路径。
- **武器轨道：** PaperWeaponOrbit 读取 Holder／IsFlying 与 AnimalAttackEvent，只移动道具的 VisualRoot，角色侧边另建无物理的 WeaponOrbitPivot。道具本体仍被原 Carry 逻辑放在 HandAnchor，碰撞体、发射起点、初速度、耐久和体力消耗不变。三段挥砍是表现时间，实际命中判定时机沿用原近战逻辑。
- **红花头标：** 保留原有债务标记的启停逻辑，在其下显示纸片红花；不修改传染、减速或伤害规则。
- **C#／Lua：** 新增内容均为渲染、资源和动画表现；没有新增 C# 卡牌／反应逻辑，也没有逐帧跨 Lua 传输动画数据。

## 资源与修改清单

新增代码：

- `Assets/Scripts/Presentation/PaperStandeeRenderer.cs`
- `Assets/Scripts/Presentation/PaperBillboardVisual.cs`
- `Assets/Scripts/Presentation/PaperWeaponOrbit.cs`
- `Assets/Scripts/Presentation/PaperItemVisualCatalog.cs`
- `Assets/Scripts/Editor/PaperPlaceholderGenerator.cs`
- `Assets/Scripts/Editor/PaperVisualAuthoring.cs`
- `Assets/Scripts/Tests/PaperVisualSmokeCheck.cs`
- `Assets/GameAssets/Shaders/URP_PaperStandee.shader`
- `Assets/GameAssets/Shaders/PaperTrail.shader`
- 各脚本／着色器的 `.meta`。

新增美术／配置：

- `Assets/GameAssets/Paper/Textures/*.png`：37 张原创程序化粗白边占位图，包含五种动物各六张状态图与七种道具图。
- `Assets/GameAssets/Paper/Models/Paper_*.prefab`：五套可独立调节的纯外观模型。
- `Assets/GameAssets/Paper/Animals/Animal_Panda_Paper.prefab`、`Animal_Rat_Paper.prefab`：从原角色复制，保留物理和挂点设置。
- `Assets/GameAssets/Paper/PaperQuad.asset`：脚底轴心网格。
- `Assets/GameAssets/Paper/Materials/PaperCutout.mat`、`ComicTrail.mat`。
- `Assets/Resources/PaperItemVisualCatalog.asset`。
- 以上资源及目录的 `.meta`；本文档。

修改：

- `Assets/Scripts/Presentation/AnimalVisualController.cs`：识别纸片模型，避免重复写外观姿态。
- `Assets/Scripts/Core/ArenaFactory.cs`：创建道具后挂载纸片表现。
- `Assets/Scripts/Core/ArenaImpactPresentation.cs`：纸片采用局部停顿。
- `Assets/Scripts/Core/GameEntry.cs`：可选纸片实机检查入口。
- `Assets/Scripts/Tests/ArenaCameraSmokeCheck.cs`：相机检查分别验收纸片局部停顿／旧 3D 全局顿帧。
- `Assets/Resources/AnimalVisualCatalog.asset`：默认指向两只纸片角色，原 3D 角色 Prefab 完整保留。
- `README.md`：试玩与说明入口。

精确到每个文件的清单：`Artifacts/paper-changed-files.txt`。本次没有修改 Combat 目录、ConfigData、Lua、主场景、Packages 或 ProjectSettings 的内容。

## 重新生成与验证

菜单 **ArenaAnimals → Paper → Create Assets And Activate Paper Visuals** 创建缺失的占位图／模型／材质并接入默认纸片角色，已有美术资源不会被覆盖。批量入口：`ArenaAnimals.Editor.PaperVisualAuthoring.CreateAndBuild`。普通后续打包继续用 `Phase1ProjectBuilder.BuildWindows`。

最终 Windows Player 中，**35 项纸片专项 + 原有 137 项运行时回归，共 172 项通过**。结果分别保存在 `Artifacts/PaperRuntime`、`BaselineRuntime`、`V11Runtime`、`VisualRuntime`、`CameraRuntime`。纸片专项包含双面 GPU 像素验证、透明角裁剪、真实阴影开关／实心矩形对照、1000 次 PropertyBlock 更新零托管分配、翻面中间角度、睡觉贴地、压趴、12FPS、真实攻击轨迹、原弹道速度、1 秒抓扔和局部拍墙／刚体反弹。

另外，在独立 **URP 17.3 / Unity 6000.3.29f1** 工程中用相同着色器生成 Windows Player，验证双面轮廓与真实地面阴影；报告为 `Artifacts/PaperURP/urp-runtime-result.json`。当前工程的渲染管线和依赖没有因此切换。

示例截图：`Artifacts/PaperRuntime/paper-arena-preview.png`、`paper-wall-splat.png`。旧试玩版本备份于 `Builds/Windows-before-paper`，被改文件原件备份于 `Artifacts/paper-baseline`。
