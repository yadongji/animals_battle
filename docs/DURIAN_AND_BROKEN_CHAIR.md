# 3D 大榴莲与破折凳套身

榴莲 2102 保留真实刚体抛物线，单个实例总计 **2 次实体命中**。五种动物都通过 DamagePipeline 承受正常实体伤害和击退，原有卡牌、防御、体力及击退修正照常参与；喜臭不再减免实体伤害。

- 第一次有效命中：剩余 1 次，原榴莲关掉碰撞 / 重力，歪插 HeadAnchor；不爆气圈，也不复制一个新道具。前 1 秒不可拔，之后受害者或附近空手角色按 E 拔下，右键沿原蓄力弹道反砸。
- 受害者手上已有物品时 E 拔取会把旧物放下；旁人必须空手。解锁的头顶榴莲优先显示拔取交互，未解锁时不会抢走原有 E 抓人交互。猫仍在刨砂时也能在满 1 秒后按 E 拔自己的榴莲，仅取消自身刨砂，不清除其他真实控制。
- 第二次有效实体命中：正常伤害后立即爆开并销毁，不再插头。任意一次投空落地也立即爆裂。8 秒未拔或宿主被淘汰会自动掉下，落地后爆开；淘汰掉落使用场内死亡位置，避免跟去休息席。
- 墙体与飞行道具碰撞仍走原有弹性反弹，不在撞墙或道具互撞时爆掉。原先地上待拾的未投掷榴莲不会自行爆裂。

默认模型是饱和黄绿椭球、162 根立体尖刺、反面黑描边外壳，有真实地面投影；不再交给 PaperWeaponOrbit 转成纸片。`Resources/CustomDurianPrefab` 可替换模型：把 Prefab 放到 `Assets/Resources/CustomDurianPrefab.prefab`，下一颗新生成的榴莲就会使用它；内部 Collider / Rigidbody 自动隔离，不接管道具物理根。

## 零毒伤臭气圈

爆开会留下两个带刺的开口半壳、金黄果肉和贴地残渣，伴随半透明白 / 微黄绿的缓升扭动臭气带与白烟。几何、材质、顶点数组及 MaterialPropertyBlock 复用；候选 CustomPrefab 使用原有预热池。圈消失或被猫埋掉时一并清理残渣和特效。

| 动物 | 圈内规则 |
| --- | --- |
| 鼠鼠 1003 | 每次气圈 Tick 回 6 HP，并触发 SmellGoodHeal 爱心 |
| 屎壳郎 1002 | 持续刷新 2 秒 GrantNoCooldown；清除搓球等待，每推一球立即生新球，最短间隔 0.28 秒，不额外耗体力；离圈后窗口正常到期 |
| 哈基米 1004 | 保留 1.5 秒零伤害刨猫砂；完整完成埋圈并留 3 秒土包；被打断后同一圈不再重锁 |
| 熊猫 1001 | 臭醒睡眠，不触发近战起床气冲击波，不扣毒血 |
| 海鸥 1005 | 地面接触暂时禁止新滑翔，离圈后约 2 秒恢复；已起飞的短滑翔仍可从上方越过 |

物种判定在 Lua `ReactionMatrix.lua` 中，C# 气圈只提交零伤害的离散 Smelly 上下文，DamagePipeline 调度对应组件能力。配置源表、Resources JSON、Lua 生成表及打包副本同步更新。

## 折凳三次耐久

2001 基础耐久改成 3，3005 仍额外加 2 且不能反复拾取刷耐久。最后一击有效命中时才为命中目标套上 4.5 秒开口折凳框；最后一击挥空或单纯格挡碎裂不套人。投掷命中同样消耗耐久。当前框下移到肩胸位置、靠背置于纸片脑后，同期增加跳动红肿包与两颗金星；框由开裂中空座面、四条歪腿和歪靠背组成，没有有效物理碰撞；随纸片身体蹦跶、压扁和受击晃动，可以与可移动 Crushed 同时演出。

## Play 验收

1. 打开 `Assets/Scenes/Phase1Greybox.unity` 并 Play，进入 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)`，点 **头顶插大榴莲 (1s可拔)**。满 1 秒后按 E，右键反砸；观察第二次命中爆裂。也可不拔，观察 8 秒后掉下爆开。
2. 点 **引爆3D榴莲臭气圈**，观察开口裂壳、果肉和缓升白气。右侧选 **DurianStinkCloud**，点 A/B/C 并排对比，拖入粒子 Prefab、调整偏移 / Scale / Duration，试播并保存正式候选。
3. 切鼠鼠、屎壳郎、哈基米分别进入真实臭圈：核对回血爱心、连续空格推球和 1.5 秒刨砂。熊猫睡眠被臭醒，地面海鸥暂时无法起飞；所有动物都不因气体持续掉血。
4. 点 **破折凳套身满场跑**，用 WASD 检查挂件跟随。正常实战 E 拿折凳连续命中三次，第三下碎裂后目标套框，仍可扁着走；框 4.5 秒后自动消退。原有肉鸽碎裂爆炸与威斯克 1 秒抓扔继续可用。

## Inspector 参数与联机

`Assets/Resources/DurianComedyTuning.asset`：HeadUnlockDelay=1、HeadAutoDropDelay=8、DurianVisualScale=0.715（原 1.3 的 55%）、RatGasHeal=6、BeetleNoCooldownDuration=2、BeetleRapidPushInterval=0.28、GullGasBlockDuration=2、BrokenChairDuration=4.5。

`Assets/Resources/ComedyVfxCatalog.asset → DurianStinkCloud`：Candidates[0..2] 的 CustomPrefab、LocalOffset、Scale、Duration；ActiveIndex 选择正式版本。预览时 Duration 控制试播时长，实际气圈寿命仍由 ArenaTuning 的 GasDuration 控制。刨砂和土包时间保持在 P0BGameplayTuning。

房主快照新增榴莲插头目标、剩余命中耐久 / 解锁时间、气圈位置 / 剩余时间、破凳框剩余时间及 KPI 球位置 / 旋转 / 大小，客户端可在中途加入时恢复表现；客户端不执行实体伤害或气圈增益，也不自建有 Rigidbody 的 KPI 球；连推球使用快照插值表现。新旧 EXE 协议字段不同，联机两端应使用本次同一版本构建。联机专项验证快照接收和 Mirror 二进制序列化，不冒充双进程 KCP 对战实测。

## 检查与变更记录

`Tools/Run-DurianChair-Validation.ps1` 跑新专项与全部历史回归，`-Only durian-chair` 单跑新专项。静态保护检查为 `Tools/Verify-DurianChair-SourcePolicy.ps1`；关闭 xLua / 关闭两插件编译检查用 `Tools/Verify-DurianChair-MacroCompile.ps1`（追加 `-NoPlugins`）。

完整报告、截图和逐项修改清单在 `Artifacts/durian-chair-validation`。原源码备份到 `Artifacts/durian-chair-backup`，原构建保留为 `Builds/Windows-before-durian-chair` 与 `Builds/MultiplayerTest-before-durian-chair`。围墙 / 相机源文件、原有物理材质和 xLua Wrap 保持。

本次最终回归为 **18 套、938 项全通过，运行时 Warning / Error 为 0**；新专项 69 项，包含五种动物真实 E 拔取、猫自主拔头中止刨砂、两次实体命中、真实 PhysX 落地爆裂、圈内增益、折凳第三击套框、晚加入快照恢复、KPI 球纯视觉代理与 Mirror 二进制字段往返。预热后 250 次臭气曲线网格更新测得 0 托管字节。静态检查核对 90 个保护文件、54 个 Wrap 和 119 个既有公开方法签名，场景物理数据、完整围墙和相机源码保持不变。

Windows 与 MultiplayerTest 构建均成功、编译错误为 0；两个 EXE 的运行时程序集 SHA256 相同。联机测试 EXE 另跑 69 项新专项全通过、无运行时警告或错误。关闭 xLua、同时关闭 xLua / Mirror 两条编译路径通过；实验室窗口与正式候选 ActiveIndex 保存 / 重导入 / 还原检查通过。

七项外观精修的最新参数、截图与验收方法见 [VISUAL_COMEDY_POLISH.md](VISUAL_COMEDY_POLISH.md)。上述 18 套记录为当时的历史验证。
