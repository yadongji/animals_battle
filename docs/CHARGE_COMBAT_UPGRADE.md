# 受击、动物节奏、三档蓄力与整吞变形

打开 `Assets/Scenes/Phase1Greybox.unity`，直接 Play。仍用 **E 拾取 / 换物 / 抓人 / 交互；右键按住蓄力、松手投掷；左键攻击或吃手中食物；空格防御 / 专属能力**。抓着动物时右键或 E 立即甩人，默认 1 秒窗口与力量 / 体重有限距离保持原规则。

## Inspector 参数

| 资源或组件 | 参数 | 默认值与用途 |
| --- | --- | --- |
| `Assets/Resources/ArenaCombatFeedbackTuning.asset` | `Flash Duration` / `Red Flash Duration` / `Hurt Face Duration` | 白闪 0.04s → 红闪淡出 0.24s；痛苦脸独立 0.45s |
| 同上 | `Hit Red Tint` | (1, 0.16, 0.16)，Body 与 Face 同步染色，复用 MaterialPropertyBlock |
| 同上 | `Food Inflate Duration` / `Food Inflate Amount` | 吞下瞬间 0.28s 膨胀、幅度 0.35 |
| `Assets/Resources/ArenaTuning.asset` | `Knockback Upward Lift` | 0.62；Impulse 按 Rigidbody.mass 区分轻重，不修改全局时钟 |
| 同上 | `Animal Combat Rhythms` | 下表 5 种动物的攻击 / 道具投掷 CD 与空手伤害倍率 |
| Play 中动物根节点 `AnimalEntity` | `Melee Attack Cooldown` / `Item Throw Cooldown` | 可直接调整该角色；0 在初始化时读取上表资源 |
| `ArenaTuning.asset` | `Combo Grace` / `Third Hit Multiplier` | 1.1s / 1.5；连招重置窗口 = 当前攻击 CD + 1.1s |
| 同上 | `Item Soft Aim Half Angle` / `Soft Aim Range` | 左右各 45°；先比较角度、再比较距离；脚底红圈表示吸附对象 |
| 同上 | `Throw Charge Time` / `Charge Power Multipliers` | 满蓄耗时；Vector3 的 X/Y/Z 分别对应 1/2/3 档：0.75 / 1 / 1.45 |
| 同上 | `Charge Light Range` / `Charge Full Range` | 6m / 14.5m，再乘各动物既有速度倍率与 ThrowSpeed / 12 |
| 同上 | `Charge Light Lift Multiplier` / `Charge Full Lift Multiplier` | 1.45 / 0.25，再乘 ThrowLift 与动物抛物线倍率 |
| 同上 | `Item Release Height` / `Item Release Forward` | 离脚底 1m / 向前 1.2m；只影响道具、食物，围墙内夹紧生成位置 |
| 同上 | `Food Morph Duration` / `Feeding Burp Knockback` | 变形 2.5s / 满蓄投喂滑稽弹退 2.4 |
| `Assets/Resources/FoodMorphVisualCatalog.asset` | `Foods` 下各 `Texture` / `Scale` | 5 种变形身体，可拖自己的透明 PNG；奶酪默认放大 1.5，其余 1.2 |

| 动物 ID | 动物 | 攻击 CD | 道具投掷 CD | 空手基础伤害倍率 |
| --- | --- | --- | --- | --- |
| 1001 | 大熊猫 | 2.00s | 2.60s | 1.25 |
| 1002 | 屎壳郎 | 1.75s | 2.40s | 1.40 |
| 1003 | 鼠鼠 | 1.00s | 1.90s | 1.20 |
| 1004 | 哈基米 | 1.35s | 2.20s | 1.25 |
| 1005 | 优雅海鸥 | 1.30s | 2.20s | 1.25 |

大熊猫空手前两掌各 20，第三掌 30。武器仍用自己的伤害配置。攻击与投掷冷却互相独立，HUD 仅在冷却时显示剩余秒数。道具 CD 仅在成功抛出后启动，完全不检查扔人分支。

## 蓄力与弹道

`charge` 在 0..1，剩余完整体力格数为 1/2/3 时上限为 1/3、2/3、1。格内恢复不足一格不会被当作完整格；恢复出新一格后上限可动态提高。松手依实际档位扣整数 1/2/3 格，伤害和击退统一在 DamagePipeline 乘档位倍率。满体力 Buff 期间仍遵循既有无限体力规则。没有一整格时无法开始，不会先播放蓄力再扣不起体力。

蓄力时指定射程随 charge 线性增加，竖直初速线性下降；使用实际出手高度与重力解出落地时间，再以「射程 / 时间」求水平初速。这样对高弧度鼠鼠、海鸥也保证越蓄越快、越平、越远。预测线和实际 Rigidbody 共用 `LaunchVelocity`、`ItemThrowOrigin` 与重力方程，预测会截在地面 / 围墙。真实碰撞有固定步长、道具外形与反弹，不是沿线动画。

吸附只影响松手前的初始方向；飞出后不追踪。道具出手点改为胸前，避免用头顶举人挂点发射平直快球时从敌人头顶穿过。抓人仍使用原 CarryAnchor、原有限距离解算。

受有效伤害、无法行动或放下物品均会取消蓄力、关闭血条下进度与锁定圈。被打断后持续按住右键不会偷跑重蓄，需松开重新按。预览为视听层，伤害与状态仍由房主权威结算。

## 整吞规则与替图

食物物理碰撞进入 DamagePipeline，先让 Lua 判定自己的专属食物，卡牌钩子再判定 3009，最终由 Lua 配置回血、专属增益、变形时长与满蓄弹退。自己的食物或铁胃可接受的食物不会被当作伤害触发拼多多锁血。普通吃食物与砸中喂食使用同一套专属规则；吃别人的食物规则保持原样，扔错对象则是普通物理攻击。

| 食物 | 整吞身体 |
| --- | --- |
| 2203 奶酪 | 巨型黄色多孔三角奶酪，鼠耳与长尾 |
| 2201 竹笋 | 竹筒胖墩、熊猫耳朵与鼓腮 |
| 2104 黄金薯条 | 方形薯条盒与长脖子海鸥 |
| 2204 小鱼干 | 横躺鱼形身体、猫耳与鱼尾 |
| 2202 大香球 | 发光球体、长腿与触角 |

1. 导入透明 PNG：Texture Type 用 `Default`，开启 Alpha Is Transparency，Wrap Mode `Clamp`，Filter Mode `Bilinear`，关闭有损压缩可保留白边；无需 SpriteRenderer。
2. 将 PNG 拖到 `FoodMorphVisualCatalog.asset → Foods → 对应 Food Id → Texture`，用 `Scale` 调节夸张程度；普通身体和脸仍在对应 PaperBillboardVisual / FaceExpressionSet 中配置。
3. Play 中把食物投到对应动物身上；满蓄触发「嗝~ 噎住了! +HP」，变形保留独立脸、蹦跶、果冻与真实阴影，2.5s 后还原。退出、死亡或换轮不会把变形写回原身体资源。

占位图初始化与重绑菜单：`ArenaAnimals → Charge Combat → Prepare Tuning Art And Bindings`。它会重绑内置 Faces 目录下 5 份表情集的受击槽、初始化 5 种整吞贴图配置；其他目录的自定义表情集不受影响，同名生成 PNG 不覆盖。日常换图直接编辑 Inspector 中的贴图槽即可。

## 验证

运行 `Tools/Run-Charge-Validation.ps1` 可依次执行新蓄力测试与全部 12 套历史回归；`-Only charge` 单独运行新测试。每次生成独立时间戳目录，JSON 与截图在 `Artifacts/charge-validation`，保留旧报告。

新测试使用真实 xLua 与五动物阵容，覆盖实际 2s 三连、白红闪 / 痛苦脸时钟、体重击飞、5×5 档弹道单调性、体力扣费、进度条、冷却与扔人隔离、打断、FoodMorph 到期与铁胃投喂。历史连招测试只推进独立攻击计时器或等待新 CD，不改基础体力逻辑；原投掷测试更新为同一套新弹道公式，仍验证真实 PhysX 轨迹误差。

手动快速验收：Play 后选场景 `GameEntry → ChargeCombatPracticeTools` 的组件菜单，执行「蓄力验收 / 准备投喂靶与对应食物」。会暂停 AI、清牌并布置 4m 正前方的鼠鼠（若玩家为鼠鼠则布置熊猫），E 捡起脚前食物，右键蓄满松手即可看完整吞。R 恢复正常比赛。

## 修改与新增文件

| 范围 | 文件 |
| --- | --- |
| 纸片与贴图 | `Presentation/PaperBillboardVisual.cs`、`Editor/PaperComedyArtGenerator.cs`；新增 `Presentation/FoodMorphVisualCatalog.cs`、`Editor/ChargeCombatAuthoring.cs` |
| 攻击、击退、蓄力 | `Combat/AnimalEntity.cs`、`Combat/AnimalAttackComp.cs`、`Combat/AnimalCarryComp.cs`、`Combat/AnimalCatPassiveComp.cs`（反射保留蓄力信息） |
| 命中结算 | `Combat/ThrowableItemBase.cs`、`Combat/FoldingChairWeapon.cs`、`Combat/FoodItemBase.cs`、`Combat/CombatTypes.cs`、`Combat/DamagePipeline.cs` |
| 参数 | `Config/ArenaTuning.cs`、`Config/ArenaCombatFeedbackTuning.cs`；对应 Resources 下两个 `.asset`；新增 `Resources/FoodMorphVisualCatalog.asset` |
| Lua 规则与 HUD | `Assets/LuaScripts/Combat/AnimalRules.lua`、`Combat/Cards/Card_IronStomach.lua`、`UI/UI_GreyboxHUD.lua` |
| 事件、快照与 UI 容器 | `Core/ArenaEvents.cs`、`Core/GameEntry.cs`、`GameMode/ArenaWorld.cs`、`Network/NetContracts.cs`、`Presentation/AnimalWorldPresentationSource.cs`、`UI/WorldHealthBarView.cs` |
| 测试 | 新增 `Tests/ChargeCombatSmokeCheck.cs`、`Tests/ChargeCombatPracticeTools.cs`、`Tools/Run-Charge-Validation.ps1`；更新 `Core/RuntimeSmokeCheck.cs`、`Tests/PddPalmSmokeCheck.cs`、`Tests/CombatJuiceSmokeCheck.cs`、`Tests/PaperVisualSmokeCheck.cs` |
| 美术资源与生成物 | 5 张整吞 PNG、5 张新版痛苦脸 PNG、5 份表情集引用；重新生成 xLua Wrap 与 Resources/LuaScripts 构建文本 |

上表 C# 相对路径均以 `Assets/Scripts/` 为根。含 Unity `.meta`、生成绑定与 SHA256 的完整清单见 [source-manifest.json](../Artifacts/charge-validation/source-manifest.json)，方便逐文件核对。原文件备份在 `Artifacts/charge-backup`，旧 Windows 构建在 `Builds/Windows-before-charge`。
