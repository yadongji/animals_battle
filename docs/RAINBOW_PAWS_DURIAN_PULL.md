# 七彩瀑布、常驻双爪与限时拔榴莲

## 已实现

- `StinkStun` 保留染绿、鼓腮晕眩脸和连续弯腰，改为七条高饱和网格色带从嘴边流动，附星星与气泡。A 普通 / B 高压 / C 闪星均能在实验室并排预览，保留各候选自定义 Prefab 接口。
- 五动物各有按毛色区分的常驻描边圆爪：待机下垂、步态交替摇摆、抓道具、举人、破凳颤抖抱头、拔榴莲。优先级为隐藏（死亡/翻滚）→拔榴莲→抱头→举人→持物→待机，避免同时出现两双手。
- 每个动物单独配置头顶偏移与缩放，读取纸片实际头顶和 GameplayScale；领奖台共用配置，保留创可贴与常驻爪。
- 首次榴莲命中仍走原物理伤害与击退；0.9 秒前顶着跑，0.9 秒后可 E 提前拔，0.9～1.5 秒双爪拉扯，最迟 1.5 秒自动换持原榴莲。旧物品放下。拔出时喷漫画红色水珠、播放合成“啵—呲”，脑门留 2.5 秒歪斜十字创可贴。第二次命中或扔空落地照旧爆裂；死亡仍在场内掉落。
- 客户端只接收插头年龄/创可贴剩余时间和既有可靠表现事件，不执行自动拾取、伤害或物理。

## Edit 模式预览

打开 `Phase1Greybox.unity` 后会自动显示 `FiveAnimal_EditPreview_VisualOnly`，包含五个只有外观的动物及小爪。该组设置 `DontSaveInEditor | DontSaveInBuild`，不含 Rigidbody/Collider，进入 Play 前自动清除，返回 Edit 时重建。需要时点击 **ArenaAnimals / Refresh Five Animal Edit Previews**。

给单独的 `PaperBillboardVisual` 点 **Apply Paper Preview**，也会初始化预览爪；在同节点 `AnimalComedyPropAttachComp.PreviewAnimalId` 指定毛色。正式角色爪子在模型替换器完成初次清理后初始化，后续热路径复用对象。

## Inspector 参数

| 位置 | 参数 |
| --- | --- |
| `Assets/Resources/DurianComedyTuning.asset` | `HeadPinOffset[0..4]` 与 `HeadPinScale[0..4]` 对应 1001 熊猫、1002 屎壳郎、1003 鼠鼠、1004 哈基米、1005 海鸥。缩放为 `DurianVisualScale × HeadPinScale × GameplayScale`；偏移沿相机水平右/上/前方向。 |
| 同资产 | `HeadUnlockDelay = 0.9`；保留旧字段名 `HeadAutoDropDelay = 1.5`，现在代表自动拔下时间，上限钳制 1.5 秒；`BandageDuration = 2.5`。`HeadInsertOffset` 只作未知 ID 的兼容回退。 |
| `AnimalComedyPropAttachComp` | `IdlePawOffset`、`IdleSwingAngle`、`CarryPawScale`、`DurianGripOffset`、`OverheadGripOffset`；脚本调试可读取 `PawPose` 当前动作。 |
| `ComedyVfxCatalog.asset / StinkStun` | A/B/C 的 `Scale`、`Duration`、`PaperTint`、`PaperTintStrength`、`CustomPrefab`；B 的喷射长度更长，C 的星星气泡更醒目。`RainbowMaterial` 使用共享顶点色 Shader。 |
| `ComedyVfxCatalog.asset / DurianPullPop` | 小红水珠喷泉的持续时间、尺寸与可选替换 Prefab。 |

## 三步手测

1. **Edit**：打开场景，确认五动物预览均有一双小爪；Play 后进入 **ArenaAnimals / Comedy Effect Lab (角色喜剧实验室)**，逐一切换五动物。
2. 点 **头顶插大榴莲（1.5s 双手拔）**：观察大小与插入点、0.9 秒后拉扯、1.5 秒内拿到手上、红色水珠与创可贴。0.9～1.5 秒间按 E 测提前拔；再投出去验证第二次命中/砸地爆裂。点 **折凳垂直拍扁** 与 **破折凳套身满场跑**，确认抓握/抱头互斥正常。
3. 点 **榴莲熏晕（狂吐七彩瀑布）**，在 `StinkStun` 槽选 A/B/C 并排比较。检查彩虹从嘴边向前下方流动、星星气泡、弯腰鼓腮和染绿；退出实验室继续正常三轮对局，查看领奖台、成就与 BGM。

## 验证入口

新增 `RainbowPawsSmokeCheck`：`-arenaRainbowPawsTest <报告目录>`。覆盖五动物插头适配、待机双爪、自动换持与 E 拔、二次命中、创可贴寿命、合成音、七种真实网格色与 A/B/C，预热后每种彩虹 500 次更新和待机爪 500 次更新零托管分配。

编辑模式由 `AnimalEditPreviewAuthoring.VerifyAndBuild` 验证五组双爪及无物理组件；`Tools/Verify-RainbowPaws-SourcePolicy.ps1` 检查 xLua Gen、Lua、物理、伤害、抓扔、步态和 BGM 源码保护。完整结果、截图和修改清单放在 `Artifacts/rainbow-paws-validation/`。

最终回归：22 组共 1393 项通过，包含对最终构建重跑音乐自检、84 项新功能自检和抓握自检；所有原始运行报告保留。音乐自检在测量时暂时暂停其他动物的随机闲聊，结束后恢复，避免闲聊再次触发压低而造成偶发误报。正式动态 BGM 与语音逻辑未改。

联机与编译：最终 Mirror 构建 84 项新功能自检通过，真实 KCP Host 17 / Client 13 项通过；xLua 开/关 × Mirror 开/关四种组合均零 C# 编译错误。54 个 xLua Gen 文件及 59 个 Lua 源/元文件未变，未新增全局时间缩放写入。此前的原始运行记录仍保存在 E:\大乱斗-rainbow-paws-validation\Artifacts\overnight-validation，最终汇总另存为 rainbow-complete。
