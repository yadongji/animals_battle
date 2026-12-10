# 战斗表现与道具投掷平衡升级

打开 `Assets/Scenes/Phase1Greybox.unity` 后直接 Play，继续使用原来的三轮五人五选三流程。头顶血条、打击音效、局部顿帧、卡牌光环和新投掷倍率自动接入。

## Inspector 调参位置

| 调什么 | 位置 | 默认值 |
| --- | --- | --- |
| 局部视觉顿帧 | `Assets/Resources/ArenaCombatFeedbackTuning.asset` → Local paper hitstop | LightHitstop=0.04、HeavyHitstop=0.07、ItemHitstop=0.05、WallHitstop=0.10 秒 |
| 顿帧微抖 | 同一资产 → HitstopJitter / JitterFrequency | 0.012 / 95 |
| 闪白与方向性果冻 | 同一资产 → Flash and directional jelly | FlashDuration=0.07 秒；LightSquash=0.2、HeavySquash=0.34、DirectionalHitLean=12° |
| 白条延迟／收缩 | 同一资产 → World HUD | WhiteBarDelay=0.15 秒、WhiteBarSmoothness=10、HealthBarSize=128×9 |
| 飘字与特效 | 同一资产 → FloatingText / Particles | 48 个飘字池、0.85 秒寿命、0.65 秒卡牌脉冲圈 |
| 音效音量／音高 | 同一资产 → Procedural audio | 连击 0.92 / 1.08 / 1.28；折凳 0.72、砸墙 0.60；ImpactVolume=0.24 |
| 轻击／重击／道具震屏 | `Main Camera` → `ArenaThirdPersonCamera` | HitShakeAmplitude=0.025、HeavyHitShakeAmplitude=0.075、ItemHitShakeAmplitude=0.045 |
| 砸墙震屏 | 同一相机组件 → Wall slam feedback | WallSlamShakeAmplitude=0.16、WallSlamShakeDuration=0.15 秒 |
| 震屏时长与频率 | 同一相机组件 → Directional combat hit feedback | LightHitShakeDuration=0.065、HeavyHitShakeDuration=0.11、HitShakeFrequency=110 |
| 熊猫投掷倍率（Play 实测） | Hierarchy 中 `玩家_大熊猫` → `AnimalEntity` → Item throw tuning | ItemThrowSpeedMultiplier=1.35、ItemThrowArcMultiplier=0.72 |
| 熊猫投掷倍率（永久覆盖） | `Assets/GameAssets/Paper/Animals/Animal_Panda_Paper.prefab` → 根节点 `AnimalEntity` | 填正数覆盖动物表；0 表示生成角色时读取动物表 |

顿帧、闪白、震屏、音高和角色倍率支持 Play 中实时调节。血条尺寸、飘字池容量在初始化时建立，修改后重新 Play。Play 模式中的对象修改通常随退出 Play 恢复；保存手感时把数值记回对应资产或角色 Prefab。

## 头顶血条与飘字

`UIManager/Layer_WorldHUD` 上自动创建 `WorldHealthBarView` 和 `WorldCombatTextView`。五个血条槽与飘字池跨轮复用，切换到双人局后隐藏多余槽。死亡、角色禁用和换轮会清理对应显示，旧角色的延迟销毁回调通过 RoundId 与新一轮隔离。

我方 EntityId=1 用翠绿条，敌方用猩红条；敌方白条在掉血后停留 0.15 秒，再平滑追上实际 HP。名字来自动物配置。Lua 装备 3001 时设置显示标记，HP≤1 时血条末端闪烁红色 `0.01%`。

UI 接收 `WorldActorPresentationEvent` 值快照，缓存位置／血量数据并投影到屏幕；不持有 AnimalEntity 或角色 Transform。普通伤害白字，重击／武器大号黄字，实际治疗绿字。同一瞬间的数字会短暂合并，同一张牌的重复短提示做显示限流，避免多人围攻时文字堆叠；伤害事件与卡牌触发仍逐次结算。

## 命中事件与局部顿帧

攻击与碰撞填写 `DamageContext.FeedbackKind`、`ComboIndex`、`HitPoint`。DamagePipeline 完成 Lua 修正和真实 HP／物理结算后，通过 `HitFeedbackEvent` 分发实际伤害、目标治疗、攻击者治疗、命中方向、命中点与类型：轻击、第三下重击、武器重拍、道具、WallSlam、BodySlam。

`ArenaImpactPresentation` 统一驱动双方纸片、粒子池及声音；相机和飘字分别订阅事件。先准备命中反馈，再发出既有 `DamageResolvedEvent`，保持原相机／战斗观察者的回调契约。格挡成功不生成普通受击；拼多多最后 1 HP 的真实接触仍保留打击反馈，飘字始终使用实际损失的 HP。臭气持续伤害只显示数值，不按物理接触反复抖动相机。

PaperBillboardVisual 的姿态时钟独立暂停：蹦跶、翻面、呼吸、出招和果冻暂停，局部位置微抖继续，0.07 秒闪白按真实时间结束。其他角色、输入、状态计时、Rigidbody 和 PhysX 继续运行。连续命中重置挤压幅度，保留睡眠／压趴／香蕉摔倒的姿态优先级。

普通、武器、道具及砸墙反馈均不写 `Time.timeScale` 或 `Time.fixedDeltaTime`。旧相机全局顿帧字段保留序列化兼容并隐藏，当前顿帧参数统一使用新 Feedback 资产。围墙防遮挡仍覆盖震屏后的位置。

程序化音频在启动时生成三种 PCM 撞击声，复用八个 AudioSource；连击命中依次升调，折凳与砸墙采用更低沉的声底。`EnableAudio` 和 `ImpactVolume` 可用于一键静音或调音。

## Lua 肉鸽触发提示

玩法仍由 `Assets/LuaScripts/Combat/Cards/` 判断，C# 只映射外观：

| 效果 | 演出 |
| --- | --- |
| 3001 实际截断伤害 | 红白护盾环、`砍不死 99.99%!` |
| 3002 实际恢复 HP | 从被吸血者飞向攻击者的猩红流光、绿字 `+HP` 与实际治疗量 |
| 3005 折凳实际碎裂 | 3.5m 橙红冲击波、`折凳爆!` |
| 3006 实际抓起对手 | 紫色闪电圈、金色两秒剩余时间 |
| 3009 拦截负面道具 | 亮绿星形环、`真香!` 与实际治疗量 |
| 3012 成功生成香蕉 | 明黄色脚底闪光圈 |
| 3013 躺平／睡眠等有效状态 | 常驻金色霸体圈；实际发射道具时火花 |
| 3014 冷却允许的撞墙反弹 | 多层青色波纹、`弹回去!` |
| 伤害反转空投 | 全体角色脚底紫色反转环，事件到期／换轮清理 |

Lua 可调用：

```lua
local Bridge = CS.ArenaAnimals.LuaBridge.LuaCombatBridge
Bridge.NotifyCardTriggered(entityId, cardId, '短提示')
Bridge.NotifyCardTriggeredFrom(entityId, cardId, sourceEntityId, '+HP')
Bridge.SetCardAura(entityId, effectId, true) -- false 关闭；4003 表示全场伤害反转
```

新增的离散 `OnOpponentGrabbed` 钩子用于抓人瞬间；`OnDamageResolved` 后结算钩子让 Lua 按实际治疗量触发吸血演出，满血时不会虚报回血。特效由固定大小的环形几何、粒子与飘字池复用，光环不参与碰撞或伤害判定。

## 非对称道具投掷

动物表新增 `item_throw_speed_multiplier` 与 `item_throw_arc_multiplier`，经过现有 schema 导出器生成 C#／Lua 配置。五个配置值为：

| 动物 | 水平速度倍率 | 抬高倍率 |
| --- | --- | --- |
| 熊猫 1001 | 1.35 | 0.72 |
| 屎壳郎 1002 | 1.12 | 0.90 |
| 鼠鼠 1003 | 0.78 | 1.25 |
| 哈基米 1004 | 0.92 | 1.05 |
| 海鸥 1005 | 0.78 | 1.25 |

当前可玩角色仍是已实现的熊猫和鼠鼠，其余三种动物的数值已写入配置，供后续角色使用。

```text
水平初速度 = ThrowSpeed × Lerp(0.7, 满体力蓄力倍率, charge) × ItemThrowSpeedMultiplier
垂直初速度 = ThrowLift × ItemThrowArcMultiplier
轨迹 P(t) = ItemThrowOrigin(v) + v × t + 0.5 × Physics.gravity × t²
```

LaunchVelocity、预览与实际出手共用起点和这套初速度。方向软辅助保留，近距离自动配速已移除，让角色速度差完整生效。预测展示首段自由飞行，实际碰撞后继续按原 PhysX 弹性反弹；固定物理步进与渲染采样之间存在小量离散误差。扔动物仍使用原来的力量／体重有限距离解，不读取这两个道具倍率。

## 构建、验证与文件清单

修改桥接签名后执行 **ArenaAnimals → Combat Juice → Prepare Feedback and Generate xLua**。原 BuildWindows 入口会打包最新 Lua TextAssets。

`Tools/Run-CombatJuice-Validation.ps1` 运行新增打击感检查与原八套回归；结果、截图及每套检查明细位于 `Artifacts/juice-validation`。新增检查覆盖真实 UGUI、双方局部时钟、第三者和物理继续运行、所有卡牌演出、三段音高、两种动物的实际投掷、二／五人跨轮清理及实际三轮 AI 对局。无插件 Stub 编译记录在 `Artifacts/juice-stub-compile.txt`。

本次 Windows 构建零错误；新增 **67 项**与原有 **294 项**共 **361 项**实机检查全部通过，运行警告／错误为 0。包含 12 FPS 抽帧时实际材质闪白准时结束、旧式物理 DamageContext 兼容，以及零伤锁血接触仍有打击反馈。原相机检查已更新为局部顿帧保持全局时间不变的契约。

完整新增／修改清单：`Artifacts/juice-validation/changed-files.txt`。原文件备份：`Artifacts/juice-backup`；旧试玩包：`Builds/Windows-before-juice`。
