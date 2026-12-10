# P0-B：五种动物、抢饭碗与 E 交互

`Assets/Scenes/Phase1Greybox.unity` 直接 Play。左侧五个动物按钮均可选择；五人局由玩家所选动物及另外四种动物组成，每种恰好一个。二人局也使用不同动物。三轮积分、每轮五选三、八张 Lua 牌、拼多多 2.5 秒保护／12 秒冷却、休息台、观察者及 1 秒抓扔继续沿用。

## 新键位

| 操作 | 行为 |
| --- | --- |
| E | 先抓附近可举起的对手；其次拾取地上物品；再其次场景交互。持物时 E 可把旧物放脚下并换取新物。 |
| 右键 | 空手无操作；持物时按住显示弹道、松手投掷；抓着对手时按下立即扔出。再次按 E 也能立即扔人。 |
| 左键 | 普攻／武器攻击；拿着食物时一口吃掉，不额外花体力。 |
| 空格／Shift | 手持武器时仍格挡；空手时发动该动物专属动作。熊猫／鼠鼠沿用原闪避。 |
| T / R | 表情／重开；淘汰后的 CS 式观察者键位保持不变。 |

地面物品、可抓角色及摸鱼椅子会出现简短 E 提示。距离使用 `ArenaTuning.asset → PickupReach`（当前 2.1m）。场景对象的 Priority 只在场景对象之间排序，无法覆盖抓人和拾取这两级固定优先级。

## 五种动物实测清单

先正常试玩。要隔离 AI 干扰，可在 Play 中选 **GameEntry → P0BPracticeTools**，组件菜单 **P0B验收 → 1 暂停AI并生成专属与非专属食物**。它会清空玩家牌、损失 40 HP，投放两种食物，方便对比基础效果；R 恢复正常混战。

1. **大熊猫**：组件菜单第 2 项可立刻损血并睡觉。每 0.5 秒有绿字和呼吸圈，完整三秒恢复 28 HP；用对手有效伤害或 E 抓起会立即停止回血。近战打醒仍有起床气冲击波，AI 会提高打断熟睡熊猫的优先级。
2. **屎壳郎**：WASD 推动真实 Rigidbody KPI 球，移动时长大，上限 1.6x。空格耗一格体力猛推保龄球；无球时空格开始 1.2 秒重搓，期间不能移动，受控制可中断。球能撞伤震飞敌人、挡住迎面普通投掷物；撞墙、重击／武器重拍或重型投掷物命中可碎裂。无球本体受伤倍率为 1.25。踩香蕉后本体和球更容易失控。
3. **鼠鼠**：保留原高速轻体重、滑铲与投掷倍率。吃自己的奶酪会恢复 22 HP，并在 2.5 秒内获得 1.4x 速度。
4. **哈基米**：敌人进入 3.5m 或自身受伤会涨应激。空格耗一格体力哈气，满应激自动爆发；震飞半径 3.2m 的敌人、反射迎面飞来的物品，同时自身受到反向后坐力。观察炸毛抖动、环形波与程序化哈气声。鱼干能清空应激并稳住水平运动。
5. **优雅海鸥**：空格发动 0.45 秒低空滑翔，穿过香蕉与臭气；有红花重压时不可发动。菜单第 3 项可布置携带折凳的眩晕对手，面向其俯冲能把折凳叼到手里。扑空后倒栽葱插地 0.8 秒，此时可以被 E 抓起限时扔墙。吃薯条可重置俯冲冷却。

## 食物与抢饭碗

| ID | 专属动物 | 正常收益 |
| --- | --- | --- |
| 2201 鲜嫩竹笋 | 大熊猫 | +26 HP，当前困意减半 |
| 2202 极品大香球 | 屎壳郎 | +24 HP，当前 KPI 球增加 0.2 倍成长，仍受 1.6x 上限限制 |
| 2203 大块奶酪 | 鼠鼠 | +22 HP，2.5 秒加速 |
| 2204 烤小鱼干 | 哈基米 | +24 HP，应激归零、停止水平惯性 |
| 2104 黄金薯条 | 优雅海鸥 | +25 HP，俯冲冷却归零 |

E 拿起后左键吃掉；右键照常投掷，可当诱饵或砸人。吃别人的食物不回血，会消耗食物、显示 **呸！难吃!**，并切 0.6 秒难吃脸。装备 **3009 铁胃失灵** 时，任意一种食物统一回 **22 HP + 一格体力**，并触发原有 **真香!** 提示和牌效。

食物使用独立两份配额，每 11 秒补一份，落地前有 1.5 秒绿色圈与食物图标预告；不占普通武器／道具四格配额。每张地图的 `food_spawn_weights` 独立控制食物池，普通 `spawn_weights` 不加入食物。AI 低血量时会抢自己的食物，也会概率抢吃其他动物的救命粮。

持有和飞行中的食物也保留自己的食物配额，避免拿起后又补刷、再扔回时突破两份地面上限；不会为维持配额而删除正在飞行的食物。练习菜单的手动投放不受自动刷新配额限制。

## 摸鱼椅子

圆盘内侧边缘有一把薄荷绿小椅子，缩圈时保持在墙内。附近无更高优先级物品／可抓角色时按 E 坐下，再次 E 或移动立即起身。每 0.5 秒回复一格体力和约 3 HP。

攻击、投掷物、带击退／控制的冲击命中会立即打断，显示 **摸鱼被抓!**、眩晕 0.8 秒并把椅子翻倒；5 秒后椅子扶正。被打断后角色仍走正常 DamagePipeline、血条和抓扔规则。坐椅子与淘汰后的场边休息台是独立状态。

## Inspector 和 Lua 参数

| 位置 | 主要参数 |
| --- | --- |
| `Assets/Resources/P0BGameplayTuning.asset` → Panda sleep healing | SleepHealInterval、SleepHealFraction；睡眠时长仍在 ArenaTuning.PandaSleepDuration |
| 同资产 → Beetle ball | BallMaxScale、BallGrowthRate、BallSpeed、BallDamage、BallKnockback、BallRebuildTime、BeetleExposedDamage |
| 同资产 → Cat stress / hiss | CatThreatRadius、CatGaugeRate、CatHitGauge、CatPulseRadius、CatPulseForce、CatRecoil、CatCooldown、CatPulseStun |
| 同资产 → Seagull glide | GullDuration、GullSpeed、GullHeight、GullCooldown、GullMissStuck、GullImpactDamage、GullImpactForce |
| 同资产 → Independent food quota | FoodGroundCap、FoodInterval、FoodTelegraph |
| 同资产 → Rest chair | ChairHealInterval、ChairHealPerSecond、ChairStaminaPerTick、ChairStun、ChairCooldown |
| `Assets/LuaScripts/Combat/AnimalRules.lua` | 食物归属、回血量、专属增益与难吃提示；铁胃例外仍在 Card_IronStomach.lua 的标准 OnTakeDamage 钩子中，新回血／控制结果通过 DamagePipeline 应用 |
| `ConfigData/Datas/items.json` / `arena_maps.json` | 食物基础伤害、Food 标签及独立刷新池；改表后运行 `Tools/GenerateConfigs.ps1` |

新动物纸片模型在 `Assets/GameAssets/Paper/Models`，角色在 `Paper/Animals`；新身体、粗白边和表情为程序化 PNG，仍用原有双面 Cutout 阴影材质、VisualRoot、BodyQuad / FaceQuad 及 MPB 闪白。可以沿用原 PNG／FBX 替换流程。

## 扩展场景交互

实现 `IInteractable` 的 `PromptText`、`Priority`、`InteractionPoint`、`CanInteract(AnimalEntity)`、`OnInteract(AnimalEntity)`，在 OnEnable / OnDisable 调用 `SceneInteractions.Register(this)` / `Unregister(this)` 即可参与第三级交互。

候选查询只读；实际拾取、抓取和椅子状态修改只在 Host 执行。角色和物品实现同一接口，UI 只订阅 `InteractionPromptSnapshot`，不持有 AnimalEntity。新增网络快照包含动物配置 ID、能量条和椅子休息标记；当前仍使用现有本地回环网络，未引入另一套战斗流程。

## 自检与文件清单

`Tools/Run-P0B-Validation.ps1 -Only p0b` 运行专项；去掉 `-Only p0b` 连同原有十一套 SmokeCheck 一起运行。需先构建 Windows 开发版，菜单 **ArenaAnimals → P0B → Prepare Five Animals Food And Bindings** 可重新生成新美术与 xLua 绑定。最新结果索引位于 `Artifacts/p0b-validation/summary.json`。

专项使用真正五种动物，验证睡觉治疗／伤害与抓取中断、E／右键／左键真实输入、优先级、椅子治疗与翻倒、KPI 球实际碰撞与挡投掷物、应激哈气、真实叼物／扑空、滑翔越过香蕉与臭气、五份专属食物和抢饭碗、独立配额，并包含五种动物 AI 自主混战。

最终 Windows 实机验证 **551 项全部通过**：P0-B／新输入专项 74 项，加原有 477 项；12 套检查的 Warning / Error 为 0。最新报告与截图在 `Artifacts/p0b-validation/release-final`，Windows 构建零错误，关闭 `ENABLE_XLUA` 后的 Stub 编译也通过。

原有十一套回归保留原熊猫／鼠鼠测试夹具，避免体重／反应与新被动改变旧用例的前置条件；这只由对应测试命令行标记启用。正常 Play 和 P0-B 专项始终使用五种不重复动物。旧原始输入抓取已迁移到 `InteractPressed`，配置数量和独立配额检查同步更新。

完整文件清单：`Artifacts/p0b-validation/changed-files.txt`。原文件备份：`Artifacts/p0b-backup`；旧试玩包：`Builds/Windows-before-p0b`。
