# 哈基米商用双皮肤与双档机动验收

本次默认外观使用 `ArtReferences/Cat/` 的定稿纤细萌大眼原图。胖大橘原图继续保存在 `ArtReferences/Cat/Skins/FatOrange/`，没有覆盖归档。

## 五分钟体验

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，单人选择哈基米。进入「搞笑衣帽间」可看到免费纤细小橘与 180 摸鱼币解锁的「大橘为重」。已解锁皮肤重复切换不扣币；两套外观的血量、体重、碰撞、攻击和道具倍率一致。
2. 持续移动：前约 0.45 秒是轻巧四足慢步，再用约 0.14 秒进入 1.22 倍机动档，脚下显示白色漫画轮与小白烟。高速松手或转向超过 85° 会惯性滑行约 0.26 秒，踩地白烟与刹痕随后淡出。弱化、被抓、被扔、埋猫砂、累瘫等状态不会被高速档覆盖；激光追逐保留独立的 1.35 倍速度。
3. 第一、二次猫猫拳确实命中时观察眯眼小虎牙坏笑与得意甩尾；第三次过载优先显示累瘫。空格踹中后，等反向后空翻真正落地才出现 1.2 秒坏笑，踢空不会触发。
4. 菜单 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)` 提供「闲庭信步」「风火轮 → 急刹白烟」「戏耍得逞」「大橘为重」「纤细小橘」按钮。拿折凳后会直立高举，肩关节保持锁定，臂宽不膨胀、长度不超过 1.28 倍。胖皮肤点播是实验室预览，不扣钱、不偷偷解锁存档。
5. 双开同一版本 EXE：一端 Host、一端 Join `127.0.0.1`，双方都选哈基米，一端穿胖皮肤。准备开始后可通过右侧「衣帽间 / 猫皮肤」入口局中切换。另一端应同步看见贴图、风火轮、急刹和坏笑；三轮后领奖台保持各自最后外观，返回大厅不掉线。

## Inspector 参数

- `Assets/Resources/CatCombatTuning.asset`：`FastGearDelay`、`FastGearRamp`、`FastSpeedMultiplier`、`RunTurnAngle`、`RunSkidDuration`、`SkidEndSpeed`；表现参数 `SmugDuration`、`WheelRadius`、`WheelSpinSpeed`、`WheelSmokeInterval`、`TailWaveAmplitude`。
- `Assets/Resources/CommercialCatParts.asset` 与 `CommercialCatFatParts.asset`：各层 `Position / Size / ShoulderUV / GripUV`、直立头身和肩部坐标、全头表情和空白眼眶定位。默认 Profile 为 `Assets/Resources/Skins/Default_1004.asset`。
- `Assets/LuaScripts/UI/UI_Wardrobe.lua`：`CatSkinPrice` 为胖皮肤价格，`Present` 为衣帽间中文业务文案。价格/奖励规则未写进物理更新循环。

## 重切素材

覆盖对应两张同名原图，退出 Play 后执行 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin`。工具会分别重切瘦/胖两套，保留原白贴纸边，将完整表情头对齐双耳，再按透明脚底余量校准贴地。输出分别是 `Assets/GameAssets/Paper/CommercialCat/` 与 `CommercialCatFat/`。PNG 自动使用 Sprite、Full Rect、Bilinear、Clamp、Alpha Is Transparency 与无损压缩设置。

## 联机与兼容

皮肤使用独立可靠请求 `ClientCatSkinMsg`，房主根据实际连接归属选择槽位，不接受客户端指定别人的 EntityId。`LobbySlot / EntitySnapshot / PodiumRemainsSnapshot` 各带一个 `byte CatSkinId`；机动档、滑行剩余时间、坏笑时间和朝向随房主快照同步。只替换渲染资产，不重建物理实体，不更改卡牌/体力/1 秒抓扔。旧钱包可迁移，原头饰、余额和防重复领奖记录保留。联机双方需使用本次相同版本的包。

本次未修改 `Assets/XLua/Gen/`、围墙物理参数或全局时间缩放。局内动作按原权威 C# 物理流程执行，客户端只消费快照和既有可靠表现事件。

自动化入口：`CatMobilitySkinSmokeCheck`、`CatMobilityNetworkSmokeCheck`，以及 `Tools/Run-CatMobility-Network-Validation.ps1`。最终实测数与完整文件清单见 `Artifacts/cat-mobility-skins-20261208/REPORT.md`。