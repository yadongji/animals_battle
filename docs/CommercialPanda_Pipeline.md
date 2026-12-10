# 1001 商用大熊猫分层纸片管线

已将定稿图接入 `Phase1Greybox.unity`、编辑模式五动物预览、角色喜剧实验室、单人/Host/纯客户端，以及残躯领奖台。默认皮肤为 `Assets/Resources/Skins/Default_1001.asset`，其 Layered Parts 引用 `Assets/Resources/CommercialPandaParts.asset`。

## 素材来源与透明切片

使用项目中已保存的两张定稿原图：

- `ArtReferences/Panda/Panda_Cel_Final_CharacterSheet_v4.png`
- `ArtReferences/Panda/Panda_Cel_HeadExpressions_8_v1.png`

不使用旧版带腰带、粉爪垫或大眼睛的设定图。两张原图保持原样。

导出目录：`Assets/GameAssets/Paper/CommercialPanda/`。

| 身体层 | PNG |
|---|---|
| 无五官圆头 / 独立呆毛 | `Head_Blank.png` / `HairTuft.png` |
| 梨形双弧线肚皮 | `Belly.png` |
| 左右臂 / 左右腿 / 尾巴 | `ArmL.png` / `ArmR.png` / `LegL.png` / `LegR.png` / `Tail.png` |
| 日常 / 得意 / 睡觉 / 抱头 | `Head_Normal.png` / `Head_Smug.png` / `Head_Sleep.png` / `Head_Headache.png` |
| 凹陷熏晕 / 打嗝 / 惊恐 / 空眼眶 | `Head_DizzyHollow.png` / `Head_Burp.png` / `Head_Scared.png` / `Head_CrushedBlank.png` |
| 老板挂件，完好与碎裂 | `BossSunglasses_Intact.png` / `BossSunglasses_Broken.png` / `BossCigar_Intact.png` / `BossCigar_Broken.png` |

未收到独立老板配件原图，因此最后四张为可替换的轻量 2D 占位贴片。

一次性离线工具：退出 Play，菜单 **ArenaAnimals → Commercial Panda → Extract Atlases And Apply Default Skin**。工具按定稿布局取 ROI，只去掉与图像外侧连通的米色背景，保留被轮廓/白边包围的奶白毛发；保留外侧白色贴纸边及半透明抗锯齿，使用预乘透明度插值和透明边缘 RGB 扩展。身体部件按独立轮廓裁切；无表情头与八种表情头统一为 **1024 × 1024**，按双耳基准缩放、平移登记，不将凹陷脸颊拉回普通圆脸。

源图是手绘稿，耳朵局部形状存在细微差异；工具统一画布、位置与基础尺寸，并保留每种表情的轮廓。身体细节保持源图信息，放大输出不会凭空增加原稿细节。

切图清单、源矩形、底部中心 Pivot、空眼眶中心 UV 写入 `CommercialPandaAtlasManifest.json`。菜单 **Validate Extracted Assets** 会检查实际 PNG 像素、透明边缘、白边、奶白区域、头部登记及导入器，报告位于 `Artifacts/commercial-panda-validation/asset-audit.json`。

重新切图会覆盖生成的身体/头部 16 张 PNG，并恢复默认套件布局；已存在的四张老板挂件 PNG 不会覆盖。自己替换商用 PNG 时直接绑定 PartSet，通常无需重新切原稿。

## Unity PNG 导入与替换

所有生成 PNG 已自动设置：Sprite (2D and UI)、Single、Full Rect、Bottom Center、PPU 512、Alpha Source=Input Texture Alpha、Alpha Is Transparency=true、Clamp、Bilinear、Uncompressed、Max Size=2048。开启 Mip Maps 适配 3D 远近视距。透明图使用现有双面 Alpha-Cutout 纸片材质，继续投射和接收真实阴影。

1. 将新 PNG 拖入上述目录，按这些导入设置 Apply。完整表情头请保持同一 1024 正方画布及相同头部基准，不在每张脸里重复画呆毛。
2. 选中 `CommercialPandaParts.asset`，把身体纹理/Sprite 放到对应八层；`Full Heads` 填入八种完整表情头。`Use Full Head Expressions` 已开启。身体层中 Sprite 优先于 Texture：仅替换 Texture 时请清空旧 Sprite，或同时替换对应 Sprite。
3. 选中 `Default_1001.asset` 确认 Layered Parts 指向该套件，打开实验室预览。新皮肤可复制 PartSet 并把副本绑定到新 AnimalSkinProfile，无需改代码。

完整头部模式会隐藏旧 FaceQuad；若明确设置皮肤 Override Faces，或调用原有自定义脸 PNG 接口，则安全回到旧模块化脸层，原接口继续可用。格 8 才显示独立黑眼珠，其余完整头不叠加额外五官。

## 关键 Inspector 参数

主要位置：`Assets/Resources/CommercialPandaParts.asset`。

| 参数 | 用途 |
|---|---|
| Head / Belly / ArmL / ArmR / LegL / LegR / Tail / HairTuft 的 Texture、Sprite、Position、Size | 各层图片、局部位置和物理无关的显示尺寸。呆毛 Position 相对于 Head，其余相对于 Rig |
| ArmL/R.Grip UV、Shoulder UV、Use Authored Limb Anchors | 图片中的爪心与肩根。拿物、举人、拔榴莲、抱头沿真实目标抓握；待机使用原稿自然下垂位置 |
| Head Crown Y | 头部图片中实际头顶高度，排除透明画布边距，供头顶挂点使用 |
| Hair Spring Frequency / Hair Damping / Hair Walk Angle / Hair Acceleration Gain | 呆毛二阶弹簧、急停余振、走路及横向加速度响应；折凳高举后甩、砸下前甩跟随现有三拍时钟 |
| Belly Spring Frequency / Belly Damping / Belly Walk Lag / Belly Vertical Lag / Belly Walk Squash | 肚腩横纵滞后、上下肥肉弹性与体积压缩 |
| Digestion Inflation | 1 秒消化期间的独立肚皮膨胀 |
| Left/Right Pupil UV / Pupil Size / Pupil Orbit Radius | 格 8 空眼眶中的独立黑眼珠对齐、大小、活动范围 |
| Lighting Ceiling | 商用套件为 1，保留暖米白平涂配色；其他套件默认 8，沿用原照明范围 |
| Enable Boss Accessories、四张 Boss Texture、Sunglasses/Cigar UV、Size | 老板配件开关、替换图及头部对齐 |

调整 PartSet 布局后，在场景角色的 `LayeredPaperRig` 组件右键选择 **Apply Layered Part Set Preview**，可立即重建布局和图片网格。

运行时 `BossAccessoryLayer.Show Accessories` 可立即开关配件，实验室也有同名显示开关，便于看清八种原始表情。首次第三下重击/武器重拍/砸墙后切到碎裂形态，轻击不碎，随后受击不重复播放碎裂声。新一轮恢复完整；碎裂状态随快照及残躯记录保留。快照先到、可靠命中后到时仍只播放一次碎裂反馈；结束帧延迟反馈与后续权威快照也能更新已生成的领奖台挂件。特殊表情时墨镜会抬高，碎裂形态保留可见眼睛。

二阶弹簧按局部视觉时间推进，复用数组、网格、MPB、线条点阵；受击暂停只沿用已有局部视觉时钟。物理根节点、主碰撞体、体重、抓扔/CD/卡牌规则均不参与外观缩放。

## 五分钟实验室验收

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，打开 **ArenaAnimals → Comedy Effect Lab (角色喜剧实验室)**，进入实验室选择 **1001 大熊猫**。先关闭老板挂件观察完整原始脸；Edit 模式场景里的熊猫预览也已换为新套件。
2. 点 **循环走路步态演示**，再用既有 **0.5x** 慢放：看肚皮双弧线上下晃、急停呆毛余振、短腿交替与小尾巴。点 **折凳垂直拍扁**，看双爪抓握、高举拉长、呆毛后甩、砸下压扁与前甩。继续点拔榴莲、举人、破折凳抱头，检查手臂目标对齐。
3. 依次点 **表情 1～8**：呆萌、坏笑、睡神、`>~~~~<`、真实凹陷绿脸、打嗝、惊恐、空眼眶转眼珠。表情 5 进入已有干呕及 60% 弱态拖腿，表情 8 保留可辨识脸高。另点 **1s 消化 → 打嗝** 检查独立鼓肚、仰天动作与波浪特效。
4. 打开老板挂件，点 **重置老板墨镜雪茄 → 拍碎老板墨镜雪茄**。看完整墨镜/雪茄切为歪斜碎镜/蔫雪茄，玻璃碎屑与清脆声只播一次。再切真实对战用折凳或第三掌命中，触发同一路径。
5. 连打三轮或用已有实验室结算测试，检查领奖台保留当局表情、独立呆毛、碎老板挂件及已有红叉/颜料/破凳/榴莲。联机时使用本次一起更新的 Host 与 Client EXE，检查客户端同样显示完整头部与碎挂件。

## 自动检查与证据

- `Tools/Run-Overnight-Validation.ps1`：含新 `commercial-panda` 的完整 24 套回归；专项用 `-Only commercial-panda -RunName 自定义新名字`。
- `Tools/Verify-CommercialPanda-Multiplayer.ps1`：临时打开 Mirror，构建双插件 EXE、跑商用熊猫专项和两个真实 KCP 进程，编译 Mirror-only / 无插件回退，最终恢复原项目宏。
- `Tools/Verify-CommercialPanda-SourcePolicy.ps1`：校验原 54 个 xLua Wrap、Lua 桥签名、Lua 玩法、墙体/刚体/抓扔/卡牌等受保护源码及原配置记录。
- 交付验证与全部变化路径：`Artifacts/commercial-panda-validation/verification-overview.json`、`changed-files.txt`、`source-manifest.json`。实际截帧在 `full-regression/commercial-panda/`。
- 新热路径的 500 次预热后 Tick 测量必须为 0 字节；初始化、离线切图、测试截图、回合构建是离散工作，报告不将 Unity 引擎/整个项目的所有分配都称为零 GC。

## 文件清单（不含自动生成的 .meta）

新增：

- `Assets/GameAssets/Paper/CommercialPanda/`：20 张透明 PNG、切图登记 JSON。
- `Assets/Resources/CommercialPandaParts.asset`。
- `Assets/Scripts/Editor/CommercialPandaAtlasUtility.cs`、`CommercialPandaAuthoring.cs`、`CommercialPandaAssetAudit.cs`。
- `Assets/Scripts/Presentation/FullHeadPeekingPupils.cs`、`BossAccessoryLayer.cs`。
- `Assets/Scripts/Tests/CommercialPandaSmokeCheck.cs`。
- `Tools/Run-CommercialPanda-Network-Validation.ps1`、`Verify-CommercialPanda-Multiplayer.ps1`、`Verify-CommercialPanda-SourcePolicy.ps1`。
- 本说明。

修改：

- `LayeredPaperPartSet.cs`、`LayeredPaperRig.cs`：第八部件、完整头、双轴肚皮/呆毛弹簧、真实抓握、冻结拷贝。
- `PaperBillboardVisual.cs`、`PaperFaceLayer.cs`：默认商用套件、完整头与旧脸层兼容、实验室表情预览。
- `BossAccessoryLayer.cs` 联动的 `AnimalEntity.cs`、`ArenaEvents.cs`、`ArenaCombatAudio.cs`：纯外观状态、离散事件与玻璃短音效。
- `ArenaWorld.cs`、`NetContracts.cs`、`ClientWorldReplicator.cs`、`MatchPodiumPresenter.cs`：仅增加老板外观状态字节及其领奖台重建，不改变权威玩法。
- `PaperStandeeRenderer.cs`、`URP_PaperStandee.shader`、`PaperErasure.shader`：可选照明上限参数，MPB 复用。
- `ComedyLabController.cs`、`Editor/ComedyEffectLabWindow.cs`：八表情及重置/拍碎按钮。
- `Core/GameEntry.cs`、`Tests/OvernightNetworkSmokeCheck.cs`、`Tools/Run-Overnight-Validation.ps1`：测试注册、真实联机检查与套件入口。
- `Assets/Resources/Skins/Default_1001.asset`：默认引用商用套件；`PandaLayeredParts.asset` 仅补序列化新字段默认值，旧示范贴图保留。

未重新生成 xLua Wrap，所有既有公开方法签名保留，未新增 CSharpCallLua 强类型委托。没有在新增表现逻辑中写 Time.timeScale，也未改既有实验室慢放机制。

## 装配坐标校准（肚皮遮四肢、无脖子、呆毛贴头）

下表为 Rig 空间的前后层级，负 Z 朝镜头。静止时手臂自然垂在身侧后方；拿道具、举人、抱头和拔榴莲时继续按真实抓握点驱动，允许手臂进入前景，动作结束后恢复资产中的静止 Z。

| 部件 | Rig 深度 Z | 装配位置 / 尺寸 |
|---|---|---|
| 墨镜 / 雪茄 | -0.022 / -0.023 | Head 子节点的局部 Z 分别 -0.008 / -0.009 |
| 呆毛 | -0.015 | Head 子节点局部位置 (0, 0.66808, -0.001) |
| Head | -0.014 | Position (0.015, 0.82, -0.014)，Size (0.94, 0.88) |
| Belly | -0.008 | 原有高度/宽度保留，遮住肩根与腿根 |
| ArmL / ArmR | +0.004 / +0.005 | X = ±0.55，Y = 0.60 |
| LegL / LegR | +0.006 / +0.007 | 原有短腿尺寸及脚底高度保留 |
| Tail | +0.014 | 保留原有侧后方位置 |

呆毛的 `Grip UV = (0.5, 0.205)` 在此表示图片实际墨线根部。Rig 将 Art 图片相对转轴向下移，让弹簧围绕墨线根部旋转；呆毛根部略嵌入八张头图共同的头顶墨线，不再绕透明留边转动而悬浮。HairTuft 的坐标属于 Head 局部空间，不能把 Rig 深度 -0.015 再当成它的局部 Z，否则会叠加为 -0.029。

菜单 **ArenaAnimals → Commercial Panda → Calibrate Assembly Layout** 仅重新应用这一套装配数据，不重新切 PNG。完整 Extract 菜单也调用同一 `ApplyAssemblyLayout`，重生成不会恢复旧的脖子/图层顺序。运行时 Inspector 改完后，可用 Rig 的 **Apply Layered Part Set Preview** 重新装配。

`MatchPodiumPresenter` 没有另一套熊猫坐标；它通过 `LayeredPaperRig.CreateFrozenCopy` 复制实际骨骼局部坐标、Head→HairTuft 父子层级和 Art 根部偏移。专项 SmokeCheck 已同时验证活体和真正三轮结束后的领奖台，原有刚体、Collider、Lua Wrap 与全局时间逻辑保持不变。