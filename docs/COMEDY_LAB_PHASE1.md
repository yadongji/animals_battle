# 角色喜剧实验室 · 阶段 1

打开 `Assets/Scenes/Phase1Greybox.unity`。本轮保留自由镜头、近墙虚化与全部围墙碰撞 / 弹性 / 反弹参数；没有重建场景，也没有生成新的 xLua Wrap。

## Play 手测 5 步

1. **打开实验室**：Play 后打开菜单 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)`，点「一键进入实验室」。AI、回合计时、普通道具刷新暂停；可切五种动物、拖入皮肤 Profile。试 `0.25x / 0.5x / 1.0x`，鼠标照常环绕、Esc 解锁。窗口获得焦点时自动解锁鼠标并停止游戏输入，回到 Game 视图后可继续环绕。实验室只允许单人；退出或关闭窗口恢复 1.0 倍，并为进入前所选动物重开一局正常选牌对战，避免预览状态污染实战。停止 Play 同样恢复 1.0。
2. **同台 A/B/C**：右侧选择 `StinkStun`，点「同台并排对比」。左 A、中 B、右 C 是相同角色，同时播放三个候选。各列的「▶ 单独试播」会重播相应角色；「编辑此候选」后可在右侧改 Prefab、挂点、偏移、大小、时长与染色，再点试播。「★ 设为正式版」和「保存配置」会持久化到 Catalog，普通对局使用 `ActiveIndex`。
3. **折凳 / 扁着走 / 飞盘**：点「折凳垂直拍扁」，观察举过头顶后垂直砸下，挥拍放大 1.45 倍，约 0.115 秒后真正命中；受击者 2.6 秒内压成约 0.39Y，脸部反向补偿高度并转动眼珠，仍可 WASD 逃跑。点「扁着走（循环）」看扭动，再点「扁着走再被拍飞」观察 1.55 倍额外击飞与飞盘旋转。实战中墙体仍自然多次反弹；「撞墙连弹 x3」单独演示三次声音 / 星爆反馈，不伪造额外墙伤。
4. **鼠鼠吃奶酪**：切鼠鼠，点「1s 消化 → 打嗝」，或正常 E 拾奶酪、左键吃。立即变为奶酪鼠、鼓肚，前 1 秒不回血且可以移动；完成后弹回原形、打嗝并回 22 HP，2.8m 内轻微震退。消化中受重击 / 眩晕 / 被抓会取消奖励。其余动物的专属食物同样延后；投掷专属食物的既有整吞与铁胃规则保持。
5. **有字 / 无字**：勾选、取消「隐藏头顶状态飘字」，重复点熏晕、爱心、睡觉鼻涕泡、哈气。隐藏时状态描述与兜底台词消失，纸片动作、特效、语音仍播放；数字伤害 / 治疗、关键卡牌和 F9 语音重载提示保留。默认隐藏状态文字，也收起躺平炮台的高频发射台词。

追加点播：**哈基米·狂刨猫砂 (1.5s)**，自动切猫并演示真实气圈与刨砂完成后的 3 秒土包；新槽位 CatBuryLitter 同样支持 A/B/C 和 Prefab 替换。详见 [规则与参数](CAT_BURY_LITTER.md)。

追加 3D 道具点播：**头顶插大榴莲 (1s可拔)**、**引爆3D榴莲臭气圈**、**破折凳套身满场跑**。DurianStinkCloud 槽位支持三候选并排与 Prefab 替换，见 [新规则及四步验收](DURIAN_AND_BROKEN_CHAIR.md)。

## 配置与扩展

`Assets/Resources/ComedyVfxCatalog.asset` 有 10 个槽位，每个默认 3 个候选：`StinkStun / SmellGoodHeal / FlattenSlam / BurpWave / SleepBubble / CatHissSpike / WallBounceSpark / IronStomachGlow / CatBuryLitter / DurianStinkCloud`。候选支持 `Head / Mouth / Center / Feet / Back`、局部偏移、Scale、Duration、PaperTint / Strength。CustomPrefab 留空使用 30 张内置粗白边程序化纸片图；有 Prefab 时按资源预热 5 份复用，禁用其内部物理。动画不逐帧实例化材质，身体与脸部共用既有 MaterialPropertyBlock 路径。

创建皮肤：Project 右键 `Create/ArenaAnimals/Animal Skin Profile`。填写 AnimalConfigId，拖 Body PNG、FaceExpressionSet 或纯 3D 模型 Prefab；WalkBounceScale / SquashScale 默认为 1，可覆盖个别特效槽位。拖到实验室 Profile 槽即时试穿，也可调用 `PaperBillboardVisual.ApplySkinProfile(profile)`；传 null 恢复默认。五份空覆盖默认 Profile 在 `Assets/Resources/Skins`。2D PNG 使用 Texture Type Default、Alpha Source Input、Alpha Is Transparency、Clamp；面部保持透明底。3D 皮肤只作为外观子节点，碰撞和刚体不会接管角色物理根。

`Assets/Resources/ArenaCombatFeedbackTuning.asset` 集中调整：

| 字段 | 默认 |
| --- | --- |
| HideStatusTextCues | true |
| FlattenDuration / FlattenY | 2.6s / 0.39（七项精修后） |
| FlattenKnockbackMultiplier | 1.55（不叠加到既有墙面反弹速度） |
| CrushedVoicePitch | 1.42 |
| BurpRadius / BurpForce | 2.8m / 3.2 |
| WallComboWindow / WallComboPitchStep | 1.8s / +0.14 |

飞盘倾角和旋转速度可在角色 `VisualRoot` 内的 `PaperBillboardVisual.FrisbeeTilt / FrisbeeSpinSpeed` 调整，默认 12° / 1100° 每秒；较小倾角避免扁饼侧成看不清的一条细线。

外置打嗝语音可放在 `Assets/StreamingAssets/VoicePacks/<panda|beetle|rat|cat|seagull|common>/burp_*.wav/.ogg/.mp3`，F9 热重载。存在外置打嗝音时优先播放；否则使用启动时合成并缓存的卡通打嗝音。

## 分层与联机

Lua `AnimalRules` 负责专属食物判定、1 秒消化队列、打断和奖励，以及折凳压扁 / 扁饼二次击飞修正。完成奖励仍由既有 `AnimalEffects.Action → DamagePipeline` 执行；C# `AnimalDigestionComp` 只产生缓存上下文的轻微物理震退。铁胃主动偷吃仍受原有有限窗口 / 冷却约束，不变成永久免伤。

`ComedyStatusVfxController` 只消费表现事件并驱动纸片姿态；`ComedyWallBounceObserver` 只观察实际接触，不写入力或碰撞材质。离散表现复用现有 Mirror `AbilityReaction` 包；客户端快照补齐状态位与变化通知，使睡觉泡、压扁状态和尖细语音可跟随代理角色。权威伤害、消化计时、奖励仍只在 Host / Solo 执行；联网对局不开放实验室慢放。

`ComedyLabController` 是唯一新增允许写 Time.timeScale 的位置，且仅实验室能设置慢放。默认游戏运行、普通攻击、砸墙、粒子和纸片反馈都不改全局时钟。实验室退出重开正常对局，会清除临时皮肤、A/B 克隆与测试状态；不会把沙盒中的 HP / 状态当成正式比赛存档。

## 验证与文件清单

运行 `Tools/Run-ComedyLab-Validation.ps1` 执行新专项与全部历史套件；`-Only comedy-lab` 单跑新专项。每次使用独立 RunName 保留报告与截图。`Tools/Verify-ComedyLab-SourcePolicy.ps1` 检查围墙 / 镜头源文件、物理参数、既有 Wrap / 方法签名、场景物理数据与 Lua 打包副本。完整逐项清单见 `Artifacts/comedy-lab-validation/changed-files.txt`，结果见同目录 `summary.json`、`source-policy.json`。

源码备份在 `Artifacts/comedy-lab-backup`，原 Windows 构建保留为 `Builds/Windows-before-comedy-lab`。

本轮完整运行回归 **16 套、830 项全通过，运行时 Warning / Error 为 0**。新增专项包含 61 项；热路径预热后 250 次纸片姿态 / 特效更新实测 0 托管字节。静态检查保护 96 个文件，54 个 Wrap 与 119 个既有公开方法签名保持；围墙与相机源文件完整不变。

联机测试 EXE 另通过 61 项专项，运行时无 Warning / Error；两种 EXE 的运行时程序集哈希一致。正常插件、关闭 xLua、同时关闭 xLua / Mirror 三条编译路径均通过。编辑器窗口创建与 ActiveIndex 保存 / 重导入检查通过。
