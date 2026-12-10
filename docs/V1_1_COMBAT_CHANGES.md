# v1.1 围墙与 1 秒抓扔改造

本次只实现围墙、限时抓扔、有限扔人距离、砸墙／砸人四项；保留原有移动、三格体力、近战与四类道具。文档中的后期缩墙不在本次范围。普通近战击退不会自动变成 `Thrown`，只有抓起后扔出才可触发砸墙重伤。

## 试玩与场景

运行 `开始试玩.cmd`；Unity 内重新进入 Play 即可。已有场景即使尚未重新加载，启动时也会补建围墙。场景资产已做增量升级，保留原有地面、灯光、相机及 GameEntry。

菜单 **ArenaAnimals → Upgrade Current Scene to v1.1 Walls** 可按参数重建围墙；**Create Phase1 Greybox Scene** 继续支持从头生成带围墙的新白模场景。

## 规则

- 环形围墙使用 `ArenaWall` Tag 和第 10 层 `ArenaWall`，64 段重叠 BoxCollider 封闭，适度弹性。可视墙高与碰撞墙高分开，避免遮挡顶视角。
- 道具碰墙交给 PhysX 自然反弹，不在墙碰撞回调中销毁、消耗或把飞行标记清掉。原有道具寿命与拾取逻辑不变。
- 抓起 Stun / Sleep / Crushed / Stuck / Exhausted 对手即开始 1 秒窗口，头顶显示黄色剩余进度条。再次按右键可立即扔出，也支持按住瞄准后松开。超时自动放在安全位置，清除被抓者的控制状态并恢复刚体、碰撞和行动。
- 扔人距离为 `Clamp(ThrowPower / Max(0.5, Target.Mass), MinThrowDist, MaxThrowDist)`；使用目标当前 Rigidbody.mass，包含缩放／卡牌改重。扔人不叠加原道具的蓄力或满体力远投倍率。初速度按同一份弹道解计算，预览显示有限落点，遇墙提前显示碰撞位置；飞行后没有追踪或转向。
- 只有 `Thrown` 撞墙才通过 DamagePipeline 结算 `Physical | WallSlam`：默认 28 伤害、向内反弹、0.9 秒眩晕及短促顿帧／镜头震动。同一次飞行只触发一次，墙角两个碰撞体也不会重复扣血。
- 飞行中砸中第三个动物时，对双方分别结算 `Physical | BodySlam`，默认各 18 点并弹开；两个被扔动物互撞也会去重。短投直接落地不额外扣撞墙伤害。
- 淘汰只由 HP 归零触发。异常越界／跌落采用无伤复位保护，不再掉崖秒杀。

## Inspector 参数

主参数资产：`Assets/Resources/ArenaTuning.asset`。

| 参数组 | 字段 | 默认值／用途 |
| --- | --- | --- |
| opponent carry | MaxHoldOpponentDuration | 1.0 秒 |
| opponent carry | MinThrowDist / MaxThrowDist | 2.2 / 12 米 |
| opponent carry | OpponentThrowLift | 5，调弧线高度；水平速度会重新反解，距离不额外增加 |
| opponent carry | AnimalThrowOverrides | 按 AnimalConfigId 覆盖 ThrowPowerOverride、MaxHoldDurationOverride；0 表示读取角色表或全局默认 |
| arena wall | WallSegments / WallThickness / WallHeight / WallVisualHeight | 64 / 0.65 / 5.5 / 1；修改后通过升级菜单重建 |
| arena wall | WallBounciness / WallFriction | 0.65 / 0.15；重建时写入墙材质 |
| wall-slam & body-slam | WallSlamDamage / WallSlamStun / WallSlamMinSpeed | 28 / 0.9 / 1 |
| wall-slam & body-slam | WallReboundMultiplier / MinSpeed / MaxSpeed | 0.45 / 3 / 8，向内反弹的速度范围 |
| wall-slam & body-slam | BodySlamDamage / BodySlamReboundSpeed / BodySlamStun | 18 / 4 / 0.35 |
| local impact presentation | SlamHitStopDuration / TimeScale | 0.055 秒 / 0.1；超时、停用、重开时恢复 |
| local impact presentation | SlamShakeDuration / Amplitude | 0.16 秒 / 0.12 |

墙的共享物理材质是 `Assets/GameAssets/Materials/ArenaWallBouncy.physicMaterial`，也可直接在 Inspector 调 Bounciness；通过升级菜单重建时会再次使用 ArenaTuning 的墙材质参数。

角色表 `ConfigData/Datas/animals.json` 已补齐：熊猫 1001=18、屎壳郎 1002=21、鼠鼠 1003=8.5、哈基米 1004=13、海鸥 1005=7.5。`max_hold_opponent_duration=0` 表示沿用全局 1 秒；大于 0 时按角色覆盖。修改表后运行 `ConfigData/gen_configs.bat`，再打包 Lua。其余三种动物的专属玩法仍未在本次实现。

## Lua 拦截接口

砸墙／砸人均沿用缓存的 OnDealDamage / OnTakeDamage，不直接扣 HP。DamageContext 新增 `HasTag`、`CanBeBlocked`、`HasVelocityOverride`、`VelocityOverride`、`MotionLockDuration`、`HitPoint`；最终物理应用在 Lua 钩子之后。只在离散命中时跨入 Lua；弹道、计时条跟随及物理循环不逐帧传 Lua 对象。

后续卡牌可在标准 OnTakeDamage 中写：

```lua
if ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) then
    ctx.FinalDamage = 0
    ctx.StatusDuration = 0
    ctx.MotionLockDuration = 0
    ctx.VelocityOverride = ctx.VelocityOverride * 1.5
end
```

这是接口示例；没有把尚未实现的完整肉鸽牌库混入本次改造。

## 验证

- 独立副本增量升级和 Windows 构建成功，0 个编译错误。
- 36 项原型回归通过，覆盖移动／三连击／体力／原有道具／AI／重开清理。
- 41 项 v1.1 专项实机检查通过，包括 360 方向围墙封闭、1 秒超时、角色覆盖、真实有限落地、普通撞墙无伤、单次 28 点墙伤、双人各 18 点碰撞、同撞去重、四种道具反弹、Lua 免伤与反弹改写。
- 原生 PhysX 实测：鼠鼠扔熊猫落地约 2.79 米，熊猫扔鼠鼠约 12.10 米；解析预览分别为 2.833 / 12 米，离散物理步长带来厘米级偏差。
- 结果：`Artifacts/v11-smoke-result.json`、`Artifacts/smoke-result.json`；画面：`Artifacts/v11-preview.png`。

改动的完整文件清单见 `Artifacts/v11-changed-files.txt`；改造前源码和资源副本保存在 `Artifacts/v1.1-baseline`。
