# 篮球鸡哥远程法师与熊猫 2 秒翻滚

1005 左键/J 改为快速直线篮球。开场预热四颗招牌物理球，自动保持腰侧持球与运球；右键仍使用原来的蓄力三分三连弹。投出后从缓存补回，不在 Tick 创建新物体。常规武器仍拒绝并踢开，本命食物、Q 随身道具不变。

空格要求体力完全回满。第一球固定向瞄准方向发射，命中后用 0.30 秒弧线弹回；第二、三球分别在出手时采样目标当前位置，此后直线飞行。任一球躲开或撞墙就吸回结束。施法期间暂停自动回体；最后吸收或被眩晕、睡眠、抓取、淘汰打断时清空体力，即使有无限体力增益也清零。第二次击球沿用 Cue 47 的白色铁山靠残影，第三次为金色超级铁山靠。

## Inspector

`Assets/Resources/AnimalComedyMotionTuning.asset`：`PandaRollCooldown = 2.0`。其他熊猫滚动参数未改。

`Assets/Resources/AllStarCombatTuning.asset`（脚本默认值同名）：

| 参数 | 默认 |
|---|---|
| BallShotRange / Speed / Radius | 8.5 / 16 / 0.42 |
| BallShotCooldown / Damage / Force | 0.45 / 9 / 5.5 |
| BallShotStaminaCost | 1（可调为 0） |
| BallComboSpeed1 / 2 / 3 | 18 / 20 / 22 |
| BallComboDamage1 / 2 / 3 | 9 / 12 / 18 |
| BallComboForce / FinisherForce / FinisherStun | 5.5 / 13 / 0.45 |
| BallComboReturnDuration | 0.30 |
| BallAutoRefillDelay / SignatureFlightLife | 0.08 / 5.5 |
| BallShotBurstDuration | 0.16 |

## 同步与兼容

没有修改网络契约或序列化器。复用现有 32 格 ActiveProps 池和快照：Kind 20 为普攻球，21/22/23 为三段出球，24 为命中弹回，25 为吸收回收，26 为普攻弹开消散。目标、阶段、距离仅存 Host 的私有 Slot；客户端插值位置并复用球与拖尾。所有命中走 DamagePipeline。右键物理篮球继续走原 ItemSnapshot。

`TriggerRoosterFootKick`、`IsRoosterKicking`、`IsIronShoulderDashing`、`IsBasketballSlamming`、`ActiveBasketball`、`ApplyRemote`、`PhysicsFlight` 等公开签名保留；旧肩靠通道用于回球击打表现，不再推动鸡哥身体。武器接口与左键共享攻击冷却。

分层骨架保留 SyncAttachmentsToBelly(false)。骨架求解后以零时间步刷新世界空间木枷锁/大包/爪子，修复它们比头骨更新早导致的一帧挂点偏差，不重复扣计时。

## 手测

1. 单人选 1005，确认开场腰侧运球；离敌人约 5～7 米按左键/J，观察快速直线球和轻击退。靠近折凳按 E 仍踢开。右键蓄力扔出后保留三连弹并自动补球。
2. 体力不足时按空格应提示“体力未满!”；满体力面对站定目标释放，观察普通发球→白色铁山靠抽球→金色超级铁山靠，裸伤合计 39，最终眩晕并清空体力。
3. 让目标在第一或第二球出手后侧步，观察直线球不会转弯追人，随后回旋吸收、结束并清空体力；施法中被打晕/抓取时技能球立即消失。
4. 双开 Host + Join 127.0.0.1，重复上述步骤，双方应看到相同球位、回收、击球残影与血量；切换熊猫检查原肉球翻滚与 2.0 秒 CD。

## 自动验证

`Tools/Run-RoosterMage-Validation.ps1 -RunName <唯一名称> -IncludeNetwork -SkipKnownArtBaselines` 执行本次核心回归及十组双进程 KCP。

两个旧美术自检另行完整执行并保留失败证据：`-Suite panda-roll,commercial-panda`。修改前主工程 EXE 也分别失败于固定墨镜/雪茄尺寸与默认肚皮弧线引用，未通过删断言或回退定稿美术掩盖。新的独立专项直接验证原熊猫肉球以及实际 2 秒冷却。

完整数据、修改清单和已知基线问题见 `Artifacts/rooster-ranged-mage-20261210/REPORT.md`。
