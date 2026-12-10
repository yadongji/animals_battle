# 哈基米 v6：红铃铛圆头 · 七部件立身

默认1004直接读取用户定稿的 `ArtReferences/Cat/Cat_Cel_ChibiRoundHead_v6.png` 和 `Cat_Cel_PureRoundHead_Expressions_8_v5.png`。原图不改写，不生图。

## 重生成

Unity菜单 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin`。默认套件 `CommercialCatParts.asset` 保持相同GUID与ArtId，Default_1004自动沿用。胖橘套件及原PNG不参与重切。

七件为Head_Blank、Belly、ArmL、ArmR、LegL、LegR、Tail。Exterior flood只去外部米色，完整保留白色贴纸边和奶白毛。八表情均为1024画布，按圆头上半外廓统一缩放和平移，避免用吐舌/泪滴包围盒对齐。

## 装配与参数

`CommercialCatParts.asset`：Quadruped=false、UseArticulatedCat=false；HairTuft.Texture/Sprite为空。默认不生成肘/膝下节，沿用熊猫同一套LayeredPaperRig基础骨骼、肩约束与冻结领奖台流程。8个兼容槽中仅7个可见。

| 部件 | 本地Z |
|---|---:|
| Head | -0.014 |
| Belly | -0.008 |
| ArmL / ArmR | +0.004 / +0.005 |
| LegL / LegR | +0.006 / +0.007 |
| Tail | +0.014 |

头部Y由正常表情的实际下沿和躯干项圈中央上沿自动计算，略重叠白边以消除空隙；金铃铛位于下巴下方。手臂根部藏在肚皮后侧，沿用ShoulderUV/GripUV与最大1.28长度约束；短腿根部被Belly遮挡，离线烘焙16个足底点实现贴地。

Inspector微调：Head/Belly Position、Size；ArmL/ArmR Size、ShoulderUV、GripUV；LegL/LegR Position、Size；Tail Position、Size；HeadCrownY。重生成坐标保存在CommercialCatAuthoring的ExtractStandingDefault中。

## 保留的表现与玩法

慢走短腿交替、高速高频小跑、三层残影/速度线/白烟、急刹、猫拳、累瘫、蹬脸、激光、刨猫砂、弱化拖步、表情与休息猫团全部继续走原权威玩法和快照。站立猫动画只在LayeredPaperRig里叠加姿态，既有胖橘仍走自己的四脚布局。没有修改战斗数值、Lua、网络协议、生成Wrap或全局时钟。

## 五分钟手测

1. Phase1Greybox → 实验室 → 哈基米：圆头接红项圈，金铃铛完整，七件无下节关节；与熊猫对比0.85展示梯队。
2. 慢走/高速/急刹：短腿倒腾、尾巴S摆、三层透明残影与脚下白烟；不出现车轮。
3. 拿折凳/榴莲/搋子、举人、抱头与拔榴莲：双肩锁定，手臂单节高举，身体和脚保持立身连接。
4. 点头顶搋子并急停：皮碗贴圆颅顶，木棍后甩再过冲回弹；睡觉/休息仍显示蜷缩团子，无西瓜。
5. 连拍三掌累瘫、空格蹬脸、激光催眠，切胖橘后切回；双开Host/Join核对皮肤、动作、头饰/挂件与领奖台。
