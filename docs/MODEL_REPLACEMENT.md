# 3D 动物模型与动画替换

## 拿到新 FBX 后的 3 步操作

1. 将 FBX（及材质／贴图）导入项目，比如 `Assets/Models`。已有模型 Prefab 也可以直接使用。
2. 双击打开 `Assets/GameAssets/Prefabs/Animals/Animal_Panda.prefab` 或 `Animal_Rat.prefab`，选中角色根节点，将 Project 窗口中的 FBX／纯模型 Prefab 拖入 **AnimalModelSwapper → ModelPrefab**。
3. 点击 **Apply Model Preview**，确认脚底、朝向和挂点；需要时调整 `TargetHeight`、`UniformScale`、`PositionOffset`、`RotationOffset` 后再次点击。按 Ctrl+S 保存 Prefab，回场景进入 Play。重开／切换角色仍使用保存后的模型。

没有 Animator、只有走路动画或没有攻击／受击动画，也能直接运行；程序化动作提供兜底。可随时清空 ModelPrefab 并预览，恢复灰盒外观。

## 编辑入口

- 两个角色 Prefab：`Assets/GameAssets/Prefabs/Animals/`。
- 工厂映射：`Assets/Resources/AnimalVisualCatalog.asset`，将动物配置 ID 映射到角色 Prefab。1001=熊猫，1003=鼠鼠。
- 模板创建菜单：**ArenaAnimals → Create Animal Model Templates**。重复执行保留已有角色 Prefab 及其选定模型，不会覆盖美术修改。
- 预览按钮和同名组件右键菜单 **Apply Model Preview** 均支持编辑模式；请先双击进入角色 Prefab 编辑模式，而不是直接修改导入的 FBX 资产。

## 节点约定

```text
Animal（AnimalEntity / Rigidbody / 主 CapsuleCollider，Scale 始终为 1,1,1）
├─ VisualRoot（只有外观缩放与程序化动效）
│  └─ ModelPivot（适配偏移、朝向、缩放）
│     └─ 外部模型实例（Mesh / 骨骼 / Animator）
├─ HeadAnchor（状态文字、红花、表情）
├─ HandAnchor（手持道具）
└─ CarryAnchor（抓人位置和扔人弹道原点）
```

外部模型实例中的 Collider、Joint、Rigidbody 全部清理，含未激活子节点。运行时先禁用碰撞、冻结刚体，再延迟移除；源 FBX／模型 Prefab 资产不会被修改。动画根运动关闭。

现有物理根节点采用居中胶囊，因此 VisualRoot 放在胶囊底部对应的脚底平面；自动适配将模型脚底对齐 **VisualRoot 的 Y=0**，角色站在圆盘上时该平面对应地面。换皮不移动物理根节点，不改胶囊大小／中心，不改质量、抓人计时或伤害数据。

HeadAnchor 自动跟随适配后的头顶高度。HandAnchor 与 CarryAnchor 是独立同级挂点，可以在 Prefab 模式中直接移动／旋转；默认保留原型原有的持物和抓扔高度，以维持已有手感。黄色／青色／红色场景标识分别显示三个挂点。

## AnimalModelSwapper 参数

| 字段 | 用途 |
| --- | --- |
| ModelPrefab | 外部 FBX／纯模型 Prefab。不要把整个战斗角色 Prefab 自己拖到这里 |
| PositionOffset | 贴地后追加的模型局部偏移；Y=0 时自动贴地，非零 Y 为作者主动的微调 |
| RotationOffset | 适配方向，如默认朝 -Z 的模型设 Y=180 |
| UniformScale | 仅模型缩放；启用自动适配时作为目标高度的额外倍率 |
| AutoFitHeight / TargetHeight | 按所有有效 Renderer.bounds 计算高度和脚底；支持 MeshRenderer 和 SkinnedMeshRenderer |
| HeadPadding | 头顶挂点额外留白 |
| DriveAnimator | 是否驱动模型 Animator；关闭后仍可使用程序化动效 |

新组件默认 UniformScale=1、AutoFitHeight=true、TargetHeight=1.6。现有熊猫／鼠鼠模板分别预设 1.7／1.25 米，以匹配原型体型；换模型后可自由调整，均不影响物理碰撞体。

## 动画参数／状态映射

在同一角色根节点的 **AnimalVisualController → AnimatorMapping** 设置：

- `MoveSpeed`：Float 参数名，可选择归一化速度或实际米／秒。
- `AttackTrigger`、`HitTrigger`：Trigger 参数名。
- `SleepBool`、`CrushedBool`：可选 Bool 参数名。
- `IdleState`、`MoveState`、`AttackState`、`HitState`、`SleepState`、`CrushedState`、`ThrownState`：可选状态名，建议完整路径，如 `Base Layer.Walk`。留空即可不强制切换状态。
- `Layer`、`MoveDamping`、`CrossFade`：动画层、速度阻尼及状态过渡。

驱动前缓存名称和参数类型；参数不存在、类型不符、状态不存在或没有 Controller 时安全跳过。Animator 不会参与物理根运动。

## 程序化喜剧动作

`AnimalVisualController` 可独立勾选总开关和每种动作，并调整幅度／速度：

- 移动速度超过 0.2 时，轻微蹦跶和左右摇摆。
- Sleep 平滑侧躺约 90°，叠加缓慢呼吸。
- Crushed 立即压为 0.35 倍 Y，XZ 略微撑宽。
- DamagePipeline 的受击／WallSlam 事件触发果冻挤压拉伸并回弹；攻击另有轻微前倾兜底。

这些变换只作用于 VisualRoot，挂点、碰撞和 Rigidbody 根节点独立。旧 AnimalPresentationComp 现在只管理识别圈／头顶提示，避免两个脚本同时改外观姿态。

肉鸽卡牌的体型变化仍保持原有体重和碰撞尺寸效果；实现改为显式调整胶囊几何、质量和外观 GameplayScale，根节点不再被缩放。重新换皮不会重置卡牌效果。

## 验证和文件清单

- Windows 构建成功，0 编译错误。
- 14 项编辑器检查：真实 FBX 导入、自动贴地、偏移／朝向／倍率、头顶挂点、SkinnedMeshRenderer、源资产不修改、重复预览和持久化 Prefab。
- 36 项新运行时检查：完整物理隔离、Animator 参数与实际状态切换、缺少／错误参数类型无 Warning/Error、四种喜剧动作、真实 Lua 拼多体质缩放，以及各挂点接入。
- 原有 36 项基础战斗和 41 项抓扔砸墙回归均通过，共 **127 项检查通过**。
- 结果：`Artifacts/visual-editor-result.json`、`Artifacts/visual-runtime-result.json`、`Artifacts/smoke-result.json`、`Artifacts/v11-smoke-result.json`。截图：`Artifacts/visual-preview.png`；截图中的长方体为测试 FBX，不是最终动物美术。
- 完整修改／新增清单：`Artifacts/visual-changed-files.txt`。旧源文件保存在 `Artifacts/visual-baseline`，旧试玩程序保存在 `Builds/Windows-before-visuals`。

专项测试入口：`ArenaAnimals.Editor.AnimalVisualVerification.VerifyAndBuild`；原型内可选运行 `-arenaVisualTest <结果目录>`。未传测试参数时不会执行测试或加载测试模型。
