# Codex / GPT 分阶段编码任务单（Phase 0 ~ Phase 3）

> 使用方式：在 VS Code 中打开项目根目录后，按阶段顺序将下方单个 Task 的提示词复制给 Codex / GPT。每个 Task 都受 `AGENTS.md` 架构红线约束。

---

## Phase 0：验证五大基建与 xLua / Luban 联调

### Task 0.1：接入真实 xLua 跑通 C# ↔ Lua 闭环
```text
请先阅读 AGENTS.md 和 docs/GDD_and_Architecture_v1.0.md。
我已经在 Unity 工程中导入了 xLua 并在 Scripting Define Symbols 开启了 ENABLE_XLUA。
请检查 Assets/Scripts/LuaBridge/XLuaManager.cs 与 LuaCombatBridge.cs：
1. 完善自定义 Lua Loader，确保从 Assets/LuaScripts 加载所有 .lua 文件（兼容后续 Addressables/AB 扩展）；
2. 在启动测试场景中验证 GameEntry -> XLuaManager -> Main.lua 启动链；
3. 编写一个 Editor 或 Runtime 测试入口，验证 C# 调用 LuaCombatBridge.ApplyReactionMatrix（例如：榴莲命中鼠鼠触发回血、红色超额花呗命中鼠鼠触发压趴）与 Card_PddShield（拼多多2s 最多扣当前血量 50%）能够返回正确修正结果。
不要引入任何多余框架，保持零 GC 与清晰日志输出。
```

### Task 0.2：接通 Luban 一键导表
```text
请检查 ConfigData/luban.conf、ConfigData/Defines/arena_types.xml 与 ConfigData/Datas/ 下的初始数据。
请帮我校验 schema 与 JSON 字段是否完全一致，并完善 ConfigData/gen_configs.bat 使其同时输出：
1. C# 配置代码到 Assets/Scripts/Config/Gen
2. Lua 配置表到 Assets/LuaScripts/Config/Gen
并在 Assets/Scripts/Core/GameEntry.cs 和 Assets/LuaScripts/Main.lua 中完成配置加载接入。
```

---

## Phase 1：白模 3D 圆盘核心战斗手感验证（纯本地先玩爽！）

### Task 1.1：搭建带围墙的 3D 圆盘白模与威斯克式 1 秒抓扔手感（熊猫 vs 鼠鼠）
```text
请严格遵循 AGENTS.md 中的组件化战斗架构（含 v1.1 围墙砸伤与 1 秒抓扔修订），完成 Phase 1 白模基础战斗：
1. 圆盘场景四周必须搭建环形围墙（Layer: ArenaWall，带弹性物理材质，道具撞墙会反弹回场内）；
2. 在 Assets/Scripts/Combat/ 下补全以下组件的具体实现：
   - AnimalMovementComp：基于 Rigidbody 的 360° 移动、体重 Mass 影响被推与被扔距离、以及 Wall-Slam 撞墙检测（仅当角色处于 Thrown 状态且高速撞到 ArenaWall 时，走 DamagePipeline 触发砸墙伤害 + 顿帧震屏 + 反弹短晕；半路撞到其他动物触发双人撞击伤）；
   - AnimalStaminaComp：3 格体力豆，停手 0.8s 后快速恢复，耗空后触发 0.8s 喘气硬直（EAnimalStatus.Exhausted）；
   - AnimalCarryComp：右键拾取地面 IThrowableItem 或抓起处于 Stun/Sleep/Crushed/Stuck/Exhausted 状态的对手；
     * 抓起对手后强制启动 1.0s 倒计时（MaxHoldOpponentDuration），必须在 1s 内按右键扔出，超时立刻自动放下对手并恢复其自由；
     * 扔人距离严格按公式 Clamp(Thrower.ThrowPower / Target.Mass, MinThrowDist, MaxThrowDist) 计算（例如熊猫扔鼠鼠极远易砸墙，鼠鼠扔熊猫只能甩出很短距离），按住右键显示有限落点抛物线，松手走非指向性 + ±18° 软辅助抛出。
3. 为白模【大熊猫（大圆球）】实现“困意条攒满强制睡着 3s + 被近战打醒触发起床气冲击波”；为白模【鼠鼠（小椭圆）】实现“高移速低体重 + 空格卑微滑铲短无敌”。
4. 编写调试场景构建脚本（Editor Menu: ArenaAnimals/Create Phase1 Greybox Scene），一键生成带环形围墙的 3D 圆柱圆盘、基础光源、极简顶视角相机、大熊猫与鼠鼠白模供我直接 Play 测试“1 秒抓扔砸墙”手感。
```

### Task 1.2：实现 4 个核心白模道具 + 折凳攻守一体 + 稀疏刷新器
```text
请基于 IThrowableItem 和 IWeaponItem 实现首批白模道具，并遵循“全物理互撞绝不抵消销毁”原则：
1. FoldingChairWeapon（好折凳）：2 次耐久；左键大范围横扫+短眩晕；防御键正面格挡（耗1耐久）；右键随时可当旋转飞凳扔出；耐久归零时碎裂并触发视觉反馈事件。
2. BananaPeelItem（香蕉皮）：落地成陷阱，踩中者按当前速度×3失控滑行。
3. DurianItem（榴莲）：重物抛物线投掷，命中产生 Physical+Smelly 标签伤害，落地生成持续 4s 的臭气圈。
4. RedOverdraftItem（红色超额花呗）：命中产生 Debt 标签重压；头顶挂载红花标记期间，被压者撞击其他角色可将红花“甩锅”转移给对方。
5. 完善 ArenaItemSpawner：限制场上地面道具上限 4 个，在 6~8 个分散锚点按最小间距刷新，高价值道具落地前提前 1.5s 显示地面投影圈预告。
```

---

## Phase 2：xLua 肉鸽系统（5 选 3 + 2 秒空投）+ 5 人吃鸡 AI

### Task 2.1：补齐 5 大动物与首批 16 张 Lua 肉鸽卡牌
```text
请阅读 docs/GDD_and_Architecture_v1.0.md 第 2.3 与 2.7 节，在 Lua 层完成：
1. 补齐剩余 3 个白模动物机制（屎壳郎推真实物理大球、哈基米应激哈气声浪与反作用力、优雅海鸥滑翔滞空与俯冲叼取道具/扑空插地）；
2. 参照 Assets/LuaScripts/Combat/Cards/Card_PddShield.lua 的模式，在 Cards/ 目录下补齐其余 13 张肉鸽卡牌脚本并全部注册进 CardRegistry.lua；
3. 实现局中每 15s 触发一次的“2秒肉鸽空投球”调度器（Assets/LuaScripts/Mode/AirdropScheduler.lua），支持个人抢夺 Buff 与全场变异事件。
```

### Task 2.2：极简 5 选 3 选牌 UI 与 4 个互坑 AI 吃鸡控制器
```text
请完成：
1. 在 Assets/Scripts/AI/ 中实现 ArenaAIController：通过产出标准 PlayerInputCommand 驱动动物（追击、抢折凳/空投、把晕倒的人举起来往圆盘外扔、遇到香蕉皮/臭气圈按角色性格做简单决策），从而让单人模式能直接跑通 5 人圆盘吃鸡；
2. 对接 Assets/LuaScripts/UI/UI_CardDraft.lua 与极简 UGUI 预制体，完成局前 12s 发 5 选 3 选牌交互（纯大图标 + 4 字短名）。
```

---

## Phase 3：LoL 式表情轮盘 + Mirror & FizzySteamworks 联机

### Task 3.1：LoL 式快捷表情系统
```text
请完善 AnimalEmoteComp（C# 世界坐标气泡跟随与弹性动画）与 Assets/LuaScripts/UI/UI_EmoteWheel.lua：
1. 按住 T 弹出 5 向极简环形轮盘（嘲讽大笑 / 哭唧唧 / 问号 / 红温 / 弱赞），轻按 T 直接发主表情；
2. 允许角色在睡眠、压趴、插地、甚至跌落圆盘过程中发送表情；
3. 接入 2.5s CD 防刷屏与低频可靠网络广播包 EmoteBroadcastPacket。
```

### Task 3.2：接入 Mirror + FizzySteamworks 房主权威联机
```text
我已导入 Mirror、Steamworks.NET 与 FizzySteamworks 并开启了 ENABLE_MIRROR 和 ENABLE_STEAMWORKS。
请完善 Assets/Scripts/Network/MirrorSteamNetService.cs：
1. 实现 Host 权威状态同步（20~30Hz 不可靠快照广播 + 客户端轻量位置插值 + 可靠战斗/选牌/表情事件）；
2. 接入 SteamMatchmaking 好友建房与邀请；
3. 接入 SteamUserStats 记录玩家总胜场、吃鸡次数与趣味成就上报。
```
