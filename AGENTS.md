# AGENTS.md — Codex / AI 编程协作总规范

欢迎参与 **《圆盘动物大乱斗（暂定名）》**（Unity + xLua + Mirror/Steam P2P + Luban）的工程开发。
在编写任何代码之前，**请务必先完整阅读** `docs/GDD_and_Architecture_v1.0.md` 与 `docs/CODEX_PHASE_TASKS.md`。

---

## 1. 不可违背的架构红线

1. **核心场地与威斯克式抓扔规则（v1.1 实测修订）**：
   * 圆盘四周必须有**环形围墙碰撞体**（取消无墙掉崖秒杀），投掷物撞墙自然反弹回场地；
   * 只有处于 `Thrown`（被抓起扔出）或强力击飞状态的角色撞到围墙时，才触发 **Wall-Slam 撞墙高伤 + 顿帧反弹**（撞到其他动物触发双人碰撞伤）；
   * 抓起晕倒/睡着/压趴对手后，**必须在 `1.0s` 内扔出（默认 `MaxHoldOpponentDuration = 1.0f`），超时自动放下**并恢复对手自由；
   * 扔人距离严格受限于 **扔人者 `ThrowPower` / 被扔者 `Mass`**（并做 `[MinThrowDist, MaxThrowDist]` 限幅），绝不可所有人无限远扔。

2. **严格的 C# 与 Lua 职责边界**：
   * **C# 层（`Assets/Scripts/`）**：只负责底层稳定内核——Unity 3D PhysX 物理、碰撞、抛物线软辅助瞄准、对象池、资源加载、Mirror/Steamworks 网络收发与快照插值、UI 容器层级管理、`DamagePipeline` 调度骨架。
   * **Lua 层（`Assets/LuaScripts/`）**：负责全部高频迭代玩法与业务——**全部肉鸽卡牌逻辑**、**“臭味相投”角色×道具化学反应**、**2 秒空投事件调度**、**UI 视图业务逻辑**（极简 HUD、5选3发牌、LoL 表情轮盘）。
   * **禁止事项**：严禁在 `FixedUpdate` / 高频物理碰撞循环里逐帧跨 C#↔Lua 传递大量装箱对象或产生 GC 分配；只在离散事件节点（命中、格挡、状态切换、道具相撞、空投触发）通过 `LuaCombatBridge` 桥接调用 Lua。

2. **单人与多人同一套代码（Host-Client 房主权威状态同步）**：
   * **严禁做纯帧同步（Lockstep）**，继续沿用 Unity PhysX + 房主权威状态同步。
   * 所有伤害结算、道具生成、状态施加、肉鸽抽牌 **仅在权威端（Host / SoloHost）执行**；客户端只发 `PlayerInputCommand` 和可靠操作请求（选牌、发表情），接收状态快照做平滑插值与视听表现。
   * 单人模式 = 本地启动 `LocalLoopbackNetService` + 4 个 AI 控制器（AI 也产出 `PlayerInputCommand`），绝不写两套独立战斗逻辑。

3. **统一物品接口 & 严禁道具抵消销毁**：
   * 所有可拾取道具必须实现 `IThrowableItem`（100% 可右键抛物线投掷）。
   * 只有武器/装备类（折凳、平底锅、鸡毛掸子、《五三》、机械键盘等）额外实现 `IWeaponItem`（支持左键攻击、格挡防御、2~3 次有限耐久碎裂）。
   * 两个飞行道具相撞时，**严禁直接互相销毁抵消**，必须按 Unity 刚体弹性自然弹开，并通知 `LuaCombatBridge.OnItemCollide` 供肉鸽牌（如【乱弹大分裂】）拦截。

4. **UI 极简与解耦原则**：
   * UI 层**严禁直接持有或修改 `AnimalEntity` 字段**，所有数据同步必须通过 `EventBus`（C#）或 `LuaEventBus`（Lua）事件驱动。
   * UI 节点引用统一走 `UIReferenceCollector`，禁止在运行时大量使用 `GameObject.Find`。

5. **编译宏约定（保障无插件也能零报错编译）**：
   * xLua 相关真实调用统一包裹在 `#if ENABLE_XLUA` 中，提供干净的 Stub 回退。
   * Mirror 相关网络同步统一包裹在 `#if ENABLE_MIRROR` 中。
   * Steamworks / FizzySteamworks 相关代码统一包裹在 `#if ENABLE_STEAMWORKS` 中。

---

## 2. 编码与命名规范

* **C# 规范**：
  * 命名空间统一以 `ArenaAnimals.` 开头（如 `ArenaAnimals.Core`、`ArenaAnimals.Combat`、`ArenaAnimals.UI`、`ArenaAnimals.Network`、`ArenaAnimals.LuaBridge`）。
  * 枚举加 `E` 前缀（`EAnimalStatus`、`EDamageTag`）；接口加 `I` 前缀（`INetService`、`IThrowableItem`）。
  * 物理与战斗关键数值禁止硬编码，统一从配置表（Luban / ScriptableObject）读取。
* **Lua 规范**：
  * 肉鸽卡牌采用一卡一文件（`Assets/LuaScripts/Combat/Cards/Card_<Name>.lua`），并在 `CardRegistry.lua` 注册。
  * 所有卡牌必须只通过标准生命周期钩子介入战斗：`OnEquip`、`OnUnequip`、`OnDealDamage`、`OnTakeDamage`、`OnStatusChanged`、`OnDodgeOrKnockback`、`OnItemCollide`、`OnNearEdgeFall`、`OnTick`。

---

## 3. 新增内容标准流程（Checklist）

* **新增一个动物**：`ConfigData/Datas/animals.json` 填表 → `ReactionMatrix.lua` 补齐臭味相投反应 → 白模 Prefab 挂 `AnimalEntity` 与专属被动组件。
* **新增一个道具/武器**：`ConfigData/Datas/items.json` 填表 → 实现 `IThrowableItem`（武器再实现 `IWeaponItem`）→ 在 `arena_maps.json` 对应地图权重池加入 ID。
* **新增一张肉鸽牌**：`ConfigData/Datas/roguelike_cards.json` 填表 → 在 `Assets/LuaScripts/Combat/Cards/` 新建卡牌脚本并注册到 `CardRegistry.lua`。
