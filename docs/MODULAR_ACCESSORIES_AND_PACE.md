# 四槽饰品与局内节奏

## 四槽与美术替换

衣帽间新增头顶、脸眼、脖颈、背部四页，分别装备、解锁与卸下。旧帽子、摸鱼币、购买记录和胖橘皮肤自动迁移到 v3 存档。

在 `Assets/Resources/WardrobeAccessoryCatalog.asset` 编辑 Entries：Slot、Id、Texture、BrokenTexture、Size、Offset、BreakMode、CrookedAngle。直接拖入透明 PNG 即可替换通用贴片；PNG 建议 Alpha Is Transparency、Clamp、Bilinear。默认提供四个旧头饰、两副墨镜、领结/金链、书包/披风；每槽第一件免费，其余价格在 `Assets/LuaScripts/UI/UI_Wardrobe.lua`。

HeadTopSlot 复用 HeadAttachMount；FaceEyeSlot 跟随 Head；NeckCollarSlot/BackPropSlot 跟随 Belly。单卡角色跟随纸片姿态，换模型前先解绑挂件，换完重新跟随。不会改变刚体、碰撞体、伤害属性或 Belly 旋转。

有效 HeavyMelee / Weapon / WallSlam 命中会令四槽分别打歪或打飞；格挡、纯回血和普通轻击不触发。飞出 Quad 在装备时预建，重击时只复用。下轮恢复完好；换一个槽位不会修复其他槽的破损。领奖台保留歪斜饰品，并在角色身旁摆放打飞掉落的饰品。

`CosmeticLoadout` 严格四字节：每槽低六位是美术 ID，高两位是本轮崩坏态（0 完好、1 打歪、2 打飞）。大厅选择不接受客户端伪造崩坏位；世界/领奖台快照带完整四字节。可靠离散事件播飞出动画，不可靠快照保留状态；过时快照不能将刚刚打坏的配件修好。旧 HatId / SetHat / PickLobbyHat 接口继续兼容。

## 十秒动态提示与疯狂时刻

每局首轮开战后的前十秒显示底部单行操作，按空手、附近可举对手、持武器、持食物、举人、篮球鸡哥空手切换。选牌、淘汰、结算、大厅不显示；第二、三轮不重复新手提示。文案在 `UI_CombatGuidance.lua`，初始化后缓存，无逐帧 Lua 调用；UI 只消费事件。

`Assets/Resources/ArenaPaceTuning.asset` 提供：

| Inspector 参数 | 默认 | 作用 |
|---|---:|---|
| NewPlayerHintDuration | 10 | 首轮动态按键提示时长 |
| FrenzyLastSeconds | 30 | 每轮疯狂时刻阈值 |
| FrenzySpawnMultiplier | 1.6 | 武器/道具/食物刷新计时倍率 |
| FrenzyToastDuration | 2.2 | 顶部轻提示时长 |
| EdgeOpacity | 0.055 | 屏幕边缘提醒透明度 |
| EdgeShakePixels | 2.5 | 边缘条轻微振动幅度 |

刷新数量上限、分散间距与落地预警时长继续生效。客户端从房主已有阶段/倒计时派生提醒，不运行刷新器。全局时间、摄像机距离、围墙弹性和反弹力度保持原值。

## 五分钟体验

1. 打开衣帽间，四页分别装备任一饰品，切换动物确认压扁、翻面、走路时挂件紧贴骨骼。换模型后再次确认挂件完整。
2. 用第三拳、折凳、砸墙打中：帽子飞走，墨镜/领结打歪。打满三轮，领奖台检查歪斜和掉落饰品；下轮重新穿戴完好。
3. 新开一局：首十秒靠近武器、晕倒对手、拾起折凳，观察底部仅一行按键随状态改变；鸡哥空手显示召篮球/飞踹。十秒后干净隐藏。
4. 剩三十秒时观察短提示与轻量边缘提醒，刷新明显加快，原有落地预警仍完整可读。
5. Host/Join 双开：客机四槽装扮同步，双方重击崩坏一致，客机能看到正确的持物提示与疯狂时刻；三轮结束回大厅不断线。

## 自动化

新增 `ModularAccessoriesSmokeCheck`（`-arenaAccessoriesTest`）及 `ModularAccessoriesNetworkSmokeCheck`（真实 KCP 17793）。覆盖四字节 Mirror 序列化、存档、骨骼挂点、重击/致死捕获、领奖台、旧快照防修复、独立换槽、十秒提示、1.6x 刷新、预警保留与预热后热路径零托管分配。完整入口：`Tools/Run-Accessories-ReleaseValidation.ps1`。

Steam 好友跨网沿用相同协议；本机 KCP 与 Steam 初始化失败回退不能替代两台不同 Steam 账号的跨网实测。
