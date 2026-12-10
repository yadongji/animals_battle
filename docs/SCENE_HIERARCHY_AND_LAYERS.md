# 场景层级与固定Layer约定

Editor菜单：`ArenaAnimals/Scene/Organize Phase1Greybox Hierarchy`。工具保存Phase1Greybox，保留对象名、引用、世界位姿；重复执行保持四个相同主容器。`ArenaSceneLayers`集中常量及创建期分组辅助，运行时不增加逐帧Hierarchy扫描。

## 保存的场景

```text
01_System
  GameEntry
  Main Camera
  主光源
02_Environment
  圆盘_半径14米       [Layer 0 Default, Tag Environment]
  圆心
  ArenaWall            [Layer 10, Tag ArenaWall]
  PaperSceneArtwork
    StorybookProp_*     [Layer 11, Tag Environment]
    LambSkyDomeSphere   [Layer 11, Tag Environment]
03_Characters
04_Interactables
```

四个容器的Position/Rotation为0、Scale为1。`FiveAnimal_EditPreview_VisualOnly`仍为场景根部临时预览，保留DontSaveInEditor/DontSaveInBuild，不写进场景文件。审计实际创建并保留五只预览。

Tags只追加Environment/Character/Interactable，ArenaWall保留；Layers只补索引8=Character、9=Interactable、11=Environment，0=Default和10=ArenaWall不变，其他索引与碰撞矩阵不动。Camera保留原mask并包含0/8/9/10/11。装饰可视子节点递归使用11，地面碰撞体明确保留0。角色/物品标记作用于实体根；外部模型视觉或特殊子Collider的旧配置保留。

## 每轮与客机

采用RoundRoot内部双分组，完整保留原RoundRoot属性、名字及统一清理/隐藏生命周期：

```text
03_Characters
  本轮角色与道具                  [world.RoundRoot]
    Characters                    [动物根：Character Tag / Layer 8]
    Interactables                 [物品根：Interactable Tag / Layer 9]
```

`04_Interactables`保留为场景级交互入口；当前每轮战斗角色和道具共用上述RoundRoot。道具、食物、篮球、板栗、摸鱼椅、臭气区、奖励球与兼容旧粪球均使用Interactables。ArenaItemSpawner仍在RoundRoot本体，原GetComponent与GetComponentsInChildren调用兼容。SetActive(false)同时隐藏全部战斗实体，换轮销毁整棵旧树；观众休息台归02_Environment，坐席动物仍在本轮角色组。

客机原名`客户端同步实体`也放在03_Characters下，内部同样建立Characters/Interactables。角色、物品、臭气和旧球代理按组挂载，原SetPresentationActive和ClearAll继续统一隐藏/销毁；网络字段与协议文件不变。

## 后续刷新

- Phase1ProjectBuilder创建新场景后调用整理器。
- LambBrightScene2DAuthoring创建/刷新Artwork时归02_Environment，并在结束时整理和标记全部装饰层。
- V11ProjectUpgrader从场景各根递归查找旧ArenaBoundaryComp，仅替换围墙对象，适配其已归组的层级，避免重复围墙；原Build和物理参数代码保留。
- AnimalEditPreviewAuthoring保持原临时预览方案；整理器跳过预览，不改其根挂载、五只动物或保存标记。

## 验证入口

- Editor：`ArenaAnimals.Editor.SceneHierarchyVerification.OrganizeVerifyAndBuild`，先保存/审计场景，再打验证Windows构建。
- 运行时：`-arenaSceneHierarchyTest <输出目录>`，检查Tag/Layer、实体父组、地面专用落地射线、统一隐藏与换轮清理。
- 核心：`-arenaSmokeTest`、`-arenaV11Test`、`-arenaSpecializedCombatTest`、`-arenaCameraIronTest`。
- 真实KCP：`Tools/Run-SpecializedCombat-Network-Validation.ps1 -RunName <新名称>`，保留原战斗检查并增加两端组/Tag/Layer断言。
- 保护审计：`Tools/Verify-SceneHierarchy-Compatibility.ps1`，验证公开API、54个Wrap、NetContracts、ArenaBoundaryComp与DynamicsManager碰撞配置。

CameraIron旧夹具已按当前本命食物规则修正：先囤满松鼠腮帮，再用TryConsumeDirectly验证原“铁胃冷却期间本命奶酪仍正常消化回血”。保留原伤害/冷却断言，没有为测试修改生产食物规则。

实测结果与文件清单见`Artifacts/scene-hierarchy-20261209/REPORT.md`。
