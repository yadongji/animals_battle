# 鸡哥腰侧运球、松鼠轻跳与猫自动抓挠

## 篮球

1005持有2005且未举人时，AnimalCarryComp.ItemHoldPosition改用BasketballWeapon.WaistPosition，通用爪子组件保持Idle，由LayeredPaperRig单独驱动右手。腰侧位置按真实脚底、视觉尺寸与本地纸片朝向计算；不修改HandAnchor/CarryAnchor和其他物品的高举规则。

静止夹球，移动速度大于0.35时以3.2次/秒在地面与掌高之间运球，每次触地用预建球体压扁/回弹，并复用ArenaCombatAudio已有拍球音与8个音源，音量0.10。左手护胸、右手追踪球上缘，肩关节仍用原固定支点和1.28倍长度上限。球的LateUpdate排在纸片朝向更新之后、爪子和骨骼之前，避免下一帧才追上球。

客机复用既有Holder/IsHeld与PresentationVelocity；Mirror会话使用NetworkTime.time对齐运球节拍，单人使用unscaledTimeAsDouble。没有新增网络字段，物理碰撞、暴扣、三次投掷弹跳与空格护球突进不变。

Inspector：Resources/AllStarCombatTuning.asset → 1005组：BallWaistRight=.44、BallWaistForward=.14、BallWaistHeight=.56；BallDribbleGroundHeight=.27、BallDribbleHandHeight=.80、BallDribbleFrequency=3.2、BallDribbleSpeedThreshold=.35、BallDribbleVolume=.10。高度随实际视觉尺寸适配，球触地压扁时球心会跟随球半径轻微降低。

## 松鼠

PaperBillboardVisual相位系数为0.42，高度0.19、roll7、前倾-6~4。落步压缩与尘土触发同样按0.42相位检测波谷；LayeredPaperRig的肚皮弹簧、四肢和整体姿态共用慢相位，保持SyncAttachmentsToBelly(false)。闲置小跳周期3.5秒、幅度0.03，尾巴摆频为移动10/闲置4.8。

原Prefab保存BounceFreq=5，叠加原步态Frequency=1.9会继续过快。现有两份松鼠Prefab和PaperVisualAuthoring生成默认BounceFreq统一为3.5，AnimalComedyMotionTuning的1003 Frequency=1.1，正常满移速下实际跳频为3.5×1.1×0.42×2≈3.234次/秒。加速增益仍按原速度比例推进步态。

## 猫

Host战斗Tick开启自动巴掌：存活可行动、空手、未举人/过载/刨砂/蹬脸/追激光且攻击冷却就绪，寻找平面MeleeReach×0.95以内、高差≤1.8的最近合法敌人，面向目标后复用TryAttack。不需要AttackPressed输入；手动左键仍走同一防抖、体力、三连拍与1.8秒过载。其他技能和道具伤害规则不改。

三段空手巴掌的Sweep击退力均为0，伤害和第三下短晕保留。主机自动扫描不会在客机运行。

StainMask仍是原int字段，未修改NetContracts：bit0~3保持红叉/三色颜料；bit4、5、6为左脸、右脸、胸腹三组黑边红色三爪痕，依次叠加。ApplySnapshot只将原&15扩为&127。命中通过防御/无敌和Lua结算后、扣血前记录抓痕，保证致命一击已被淘汰快照与领奖台捕获；可靠Cue133/134/135补充即时表现，既有状态快照也完整携带。

共用原GPU模板/主人alpha双重裁剪材质，贴合Head/Belly或原单卡/FaceQuad，不换材质；12个新正反面贴片预先创建，旧0~15层索引保留。猫爪贴图只程序化生成一次并共享。爪印排序略高于颜料，确保染色后仍清晰。橡皮擦原入口清除全部七位，轮次重建与实验室清理不变。CreateFrozen复制三组正反面贴片。

Inspector：Resources/CatCombatTuning.asset：EnableInstinctSlaps、InstinctReachMultiplier=.95、InstinctHeightTolerance=1.8；SlapDebounce=.11、OverloadWindow=1.2、OverloadDuration=1.8保留。旧InstinctRange字段保留兼容，自动攻击现在按实际近战距离倍率判定。

## 五分钟体验

1. Phase1Greybox点Play确认选牌，鸡哥空格召球：站住看右腰夹球，WASD移动看上下运球和右手拍球，停止恢复夹球；继续测试暴扣、右键三弹球与空格护球冲撞。
2. 切松鼠持续直走，观察约3下/秒、0.19米的软弹跳与慢尾摆；停下等待低频小跳。囤栗子/重击吐栗子照旧。
3. 切猫，完全不点攻击键，靠近敌人：自动三巴掌、目标原地挨挠、猫过载喘气；看两侧脸及胸腹依次增加鲜红三爪痕。用橡皮擦可全部擦掉，染料原有三色与红叉可继续叠加。
4. 双开同版Host/Client重复前三项，核对客机腰侧球、运球、松鼠步态、抓痕及过载。结算观察残躯保留抓痕。

专项：-arenaCharacterFeelTest <输出目录>。真实KCP：Tools/Run-CharacterFeel-Network-Validation.ps1 -RunName <新名称>（端口17804）。兼容审计：Tools/Verify-CharacterFeel-Compatibility.ps1。具体结果、完整文件清单与已知旧测试基线见Artifacts/dribble-squirrel-scratch-20261209/REPORT.md。
