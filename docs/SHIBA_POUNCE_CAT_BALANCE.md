# 圆头耄耋减伤与嘴硬柴柴前扑挂咬

输入不变：左键攻击/挣脱，空格角色技能，Q恶搞道具，E交互。Host/Solo负责所有物理、命中和伤害；Client只发输入并消费状态。

## 圆头耄耋

`ConfigData/Datas/animals.json`中1004的melee_damage改为6，运行Tools/GenerateConfigs.ps1同步Resources JSON、Lua Gen，再打包Lua资源。CatCombatTuning脚本及资产KickDamage为7。

ArenaTuning的1004节奏伤害倍率原为1.25，现改为1，使裸装实际三掌为6+6+9=21；保留1.5第三段倍率、0.11秒防抖、自动近身呼巴掌、零击退、抓痕与三连累瘫。其他动物节奏倍率不变；其他真实增益仍能影响伤害。

## 撕咬与挣脱

AllStarCombatTuning脚本与资产：

| 参数 | 默认值 |
| --- | --- |
| BiteTickInterval / BiteDuration | 1秒 / 4.5秒 |
| BiteSquirrelDamage / BiteRoosterDamage / BiteCatDamage / BiteShibaDamage / BitePandaDamage | 10 / 9 / 8 / 6 / 4 |
| BiteFallbackMinMass / BiteFallbackMaxMass | 0.75 / 3 |
| BiteEscapeRequired | 1 |
| GlueBiteEscapeRequired | 5（独立可调，范围3～12） |
| BiteDragMultiplier / BiteReleaseForce / BiteReleaseStun | 保持0.78 / 7 / 0.45秒 |

五种动物按ID映射每秒伤害，未知ID按mass从10递减插值到4，钳制4～10。旧BiteDamage字段保留兼容，正式分级DoT不再使用它。计时器保留小数余量并处理跨多个整秒的更新。伤害统一DamagePipeline.Resolve，ActionId16，零强击退。

接触瞬间锁定目标局部水平挂点方向与高度差；后续使用目标刚体位姿跟随，不再每帧重选右侧。位置始终限制在当前圆盘半径内。普通撕咬按一次左键即消耗本次攻击输入、松口弹开并短硬直；第三方有效攻击仍打断。胶水期间仍防普通外部攻击震落，独立配置为五次挣脱；死亡、举起、坐椅和最长持续时间安全解除不变。

提示条预缓存：普通显示“左键 (A一下) 打掉狗子!”，胶水显示“强力胶死咬！左键连点 (x/y)”，逐帧不拼接文本。原胶水GlueEscapeMultiplier字段保留，新的GlueBiteEscapeRequired明确控制最终所需次数。

## 空格前扑

| 参数 | 默认值 |
| --- | --- |
| PounceCooldown | 4.2秒，发动时消耗1格体力 |
| PounceWindup | 0.10秒，锁定方向、压低身子 |
| PounceDuration / PounceSpeed / PounceJumpLift | 0.34秒 / 18.5 / 4.2 |
| PounceImpactDamage | 6，零击退，ActionId21经DamagePipeline |
| PounceMissRecovery | 0.35秒，禁止移动/攻击 |
| PounceHitPadding / PounceHitHeight | 0.35米 / 1.8米 |

普通约6.3米直线低空前扑。冲刺采用带半径的水平扫掠，包含起点重叠，按最先接触顺序选择目标；围墙单独PhysX SphereCast阻挡，不能隔墙挂咬。扑中先清零冲刺速度，处理一次6点冲击，再切为目标固定挂点的运动学撕咬。扑空/撞墙刹车收招，随后恢复行动。最后一格体力导致自身Exhausted时仍能完成本次命中挂咬；真实外部硬控、死亡等正常取消。

旧IsInflated/InflateRemaining/DeflateRemaining/VisualScale/Ball/ApplyRemote等公开签名保留，膨胀状态返回false/0、比例1，不再提供旧增伤/霸体。拆椅、嘴硬强笑、竹笋火箭、成就持久化ID仍保留。

表现使用整根_root旋转、肚皮挤压和SyncAttachmentsToBelly(false)，不单独旋转Belly。每只柴犬预建七条可复用速度线/烟尘线；Cue117蓄势、118起跳、119扑空/撞墙，音效复用现有声源和音频，不在技能时新建材质/网格。

EntitySnapshot尾部追加ShibaPouncePhase(byte：0闲置/1蓄势/2冲刺/3收招)、ShibaPounceRemaining、ShibaPounceDirection；原74字段名字、顺序、类型不变。旧ShibaInflate等字段保留并置零，咬合仍复用BiteTargetId/BiteRemaining/点击计数。联机两端须用同版本新包。

## 验收

1. 猫裸装贴脸自动三掌合计21伤，三掌后正常累瘫；空格蹬脸伤害7。
2. 柴犬普通咬住后，目标左键一下即甩开；不挣扎时每秒一次DoT，小动物更痛、大熊猫更轻。
3. 柴犬Q涂胶咬人：外部普通攻击不松口，目标四下不掉、第五下甩开；保护与胶池的2秒减速预算保持。
4. 空格先压低再跳扑，扑中自动挂咬；故意扑空或贴墙发动，观察0.35秒收招和地面扬尘。攻击/移动不能抢跑。
5. 两端同版本KCP，客机控制柴犬空格，双方看到同样的飞扑、挂咬、整秒掉血和松口；反过来让客机被咬，验证提示和左键次数。

运行Tools/Run-ShibaPounce-Validation.ps1 -RunName <新名称> -IncludeNetwork；另跑PickupFood、ChairChestnut网络脚本。专项含500次预热采样，分别记录物理/计时和骨架/池化表现的实际托管分配。原5点击/膨胀测试按新规格迁移，未移除食物、书塔拍扁、篮球和围墙的断言。
