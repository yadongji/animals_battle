# 角色喜剧实验室 · 七项视觉精修

这次修改只调整外观、挂点和实验室展示。伤害 / 体力 / 抓扔 / 弹射 / 食物规则及 Lua 卡牌保持原样，既有 xLua Wrap 不重新生成。新演出只推进局部视觉时钟，未增加或改写 Time.timeScale 操作。

## Play 验收

打开 `Assets/Scenes/Phase1Greybox.unity`，Play 后进入菜单 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)`，勾选「隐藏头顶状态飘字」，依次检查：

1. **头顶插大榴莲**：体积改为原来的 55%（1.3 → 0.715），歪插在头侧并微晃，眼睛完整可见。血条根据榴莲真实 Renderer.bounds 自动抬到模型上方；1 秒解锁、E 拔取、两次耐久等规则未变。
2. **炸毛哈气**：按钮自动切哈基米。背部弓起、原地小跳和高频颤抖；专属身体有黑边锯齿竖毛、毛茸尾巴与横压飞机耳，表情为大张嘴尖牙哈气。原有正面红星改成身体后缘竖毛，避免挡脸。
3. **扁着走（循环）**：身体约 0.39 高、1.5 倍宽，行走时小幅扭动。脸部纵向反向缩放，一双独立黑瞳孔绕圈偷瞄；即使受击瞬间也限制最低厚度。旧 3D 动效控制器发现纸片外观后让出姿态驱动，防止父子节点重复压扁。
4. **1s 消化 → 打嗝**：前摇仍由真实 Lua 消化驱动，完成时回血，向后仰约 29°、拉长 1.25 倍，保持 O 嘴约 0.25 秒后弹回。三条粗边白色波浪与三个小气泡从嘴边升起、扇形散开并透明淡出，快速离开眼睛区域。
5. **榴莲熏晕**：清除 StinkStun 候选 A 的测试 Prefab，使用内置演出。染绿、鼓腮嫌弃脸，1.2 秒内约三次前弓干呕；两条绿色漫画呕吐弧线朝前下方喷出，头上另有两缕绿臭烟。实验室点播不更改实战猫刨砂和零毒伤气圈规则。
6. **破折凳套身满场跑**：框位于肩胸，靠背在相机可见纸片的背后，短断腿不穿地。头顶有粉红跳动大包和两颗绕转金星；与破框同样持续 4.5 秒、无有效碰撞，可与拍扁叠加。血条也避开大包和星星。
7. **切屎壳郎**：观察焦糖棕立体球、8 个深浅泥团、3 根干草、小绿叶、黑描边、一缕白气和两只苍蝇；无 CD 窗口变四只苍蝇。球面不再有 TextMesh / KPI 字样，客户端也使用同一外观。静止的实验室角色侧身展示球，闲置时镜头旋转不会把球拖到身体后面；移动、攻击、投掷和正常战斗仍使用原控制。

实验室隐藏非当前角色的物理粪球，并把当前角色的球摆到展示位置，避免它们从原开局坐标穿过演出区误伤。退出实验室仍会开始原角色的正常新对局，预览状态不会带回实战。

## Inspector 参数与替换入口

| 位置 | 参数 / 槽位 |
| --- | --- |
| `Resources/DurianComedyTuning.asset` | DurianVisualScale=0.715，HeadInsertOffset=(0.52, 0.32, 0.04) |
| `Resources/ArenaCombatFeedbackTuning.asset` | FlattenY=0.39，原来受击 / 击飞参数保持 |
| 角色 `PaperBillboardVisual` | CrushedWidth=1.5、HissHop=0.22、BurpLean=29、RetchLean=28 |
| `PaperFaceLayer` | CrushedFaceHeight=0.68、EnableCrushedEyeComedy |
| 各动物 `FaceExpressionSet` | 新增 Hiss / Burp / Retch / CrushedPeek 贴图槽；空槽安全回退 Normal，原表情槽与自定义 PNG 接口保留 |
| `Resources/PaperComedyResources.asset` | CatHissBody、PupilTexture，可换成自己的透明 PNG |
| `Resources/ComedyVfxCatalog.asset` | StinkStun / BurpWave / CatHissSpike 三候选、BurpBubblesTexture / StinkVomitTexture；特效专用透明材质 PolishPaperMaterial |

可在 `Assets/Resources/CustomBeetleBallPrefab.prefab` 放自己的模型，建议按直径约 1 Unity 单位制作。它只替换外观，内部 Collider / Rigidbody 被隔离；原球的 SphereCollider、质量、增长、推出速度与伤害逻辑保持。榴莲的 CustomDurianPrefab 入口也保留。

自制身体与脸部 PNG 使用 Default、Alpha Source=Input、Alpha Is Transparency、Clamp；面部保持透明底。更换专属脸图时，保留表情整体位置一致；CrushedPeek 建议画眼白并留出瞳孔，由独立瞳孔层驱动。可关闭 EnableCrushedEyeComedy 使用自己的完整表情。

新角色纹理继续使用原 Lit / Cutout 双面阴影材质；仅嘴边漫画线、气泡和竖毛粒子使用共享的 ComicVfxPaper 透明材质与复用属性块，不逐帧实例化材质。

## 检查与记录

Windows 最终回归：**19 套 / 990 项通过，运行时 Warning / Error 为 0**。新增专项 52 项，附七张真实 Play 截图；七组预热热路径分别连续调用 250 次，托管分配均为 0 字节。静态保护检查通过：96 个保护文件、Wrap 目录全部 54 个文件（含元数据）、119 个既有公开方法签名保持。

联机测试 EXE 另通过 52 项专项，运行时 Warning / Error 为 0，与 Windows 版的 Assembly-CSharp.dll 哈希相同。Editor 点播窗口可打开，A/B/C 选择经保存和重新导入仍正确，并恢复原选择。关闭 xLua、关闭 xLua + Mirror 的编译分支均通过。

旧 PddPalmSmokeCheck 继续校验三次后仰、0.45m 前扑、22°～28° 挥拍及第 3 下 1.2x 放大。针对冷启动首次绘制 / 音频挤占 40ms 采样窗口的问题，仅在测试中增加掌风预热与帧率设置，保留原幅度断言；实际攻击动画与战斗逻辑未改。

`Tools/Run-VisualPolish-Validation.ps1` 运行新专项与全部旧套件，`-Only visual-polish` 单跑新专项；报告、七张 Play 截图、静态保护结果与完整文件清单在 `Artifacts/visual-polish-validation/`。

`Tools/Verify-VisualPolish-SourcePolicy.ps1` 检查所有 Lua / 配置表、既有 Wrap / 方法签名、核心战斗代码、相机围墙及场景物理保持。`Tools/Verify-VisualPolish-MacroCompile.ps1` 检查关闭 xLua，追加 `-NoPlugins` 检查同时关闭 xLua / Mirror。验证构建额外覆盖 ENABLE_MIRROR 路径；主工程原有宏设置保持。

原文件备份在 `Artifacts/visual-polish-backup`，原 Windows / 联机构建保留为 `Builds/Windows-before-visual-polish` 与 `Builds/MultiplayerTest-before-visual-polish`。联机两端需使用同一新版本，才能同步无 CD 期间的苍蝇数量。联机专项覆盖序列化与客户端代理，未将其当作双进程 KCP 真人对战实测。
