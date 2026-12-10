# 头顶搋子与圆头飞机耳两节猫

此版本按顺序完成头部挂点/搋子、新原画、两节骨架。战斗伤害仍走原 DamagePipeline；1 秒抓扔、体力、肉鸽和围墙弹射参数不变。

## 统一挂点与搋子

`AnimalVisualRig.HeadAttachMount` 是真实头顶子节点，分层角色归属于 `LayeredPaperRig.Head`，单卡归属于纸片旋转节点，3D 外部模型可归属于人形 Head 骨或模型层级。换模型前会临时把挂点连同已吸附物移到物理根下，重建后再绑定，避免销毁挂件。休息猫团另有 `RestHeadAttachUV`，不会把搋子插到盘卷尾巴顶上。

投掷或近战命中 2403 都在伤害结算中开启 2.6 秒头顶吸附，皮碗底面固定，木棍绕独立 HandleSpringPivot 受速度/加速度驱动二阶阻尼摆动，最大 52°。旧 AttachFace / BeginDrag / PhysicsDrag / ApplyRemote 方法签名与旧快照字段保留；BeginDrag 兼容入口转为吸头，IsDragged 永远 false，原拖行物理已取消。死亡前先捕获挂件标志，领奖台重建同一头部挂点和红皮碗/木棍。

Inspector：`Assets/Resources/ChaosPropTuning.asset` 的 FaceDuration、FaceMoveMultiplier、HandleSpringFrequency、HandleSpringDamping、HandleMaxLean、HandleVelocityGain、HandleAccelerationGain。旧 Drag 字段只为兼容保留。

## 商用默认猫

- 正式源图：`ArtReferences/Cat/Cat_Cel_RoundHead_Expressions_8_v2.png`、`Cat_Cel_ArticulatedParts_v3.png`、`Cat_RestBall_v1.png`。内置 image_gen 生成与精修，提示词保存在同目录两份 Generation_Prompts_RoundHead* 文件。
- 新图使用 FBE7D0 纯平外部底色；只对连通外部底色标准化，不更改白边与被白边包围的奶白毛色。熏晕凹脸仅从生成候选合入第六格，另外七格不变。
- 原 v1/v2 猫原图保留，旧猫团与原头/身体另归档到 `Archive/PreRoundHead/`；胖橘原图、原有 16 张 PNG 不变，并拥有独立旧猫团贴图。
- 日常重切：`ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin`。它读取当前正式源图，不重新覆盖生图候选。只有显式点 Apply Generated Hollow Cheeks And Flat Source Mattes 才重新合成候选。

## 两节骨骼与调参

`CommercialCatParts.asset.UseArticulatedCat=true`，熊猫/胖橘为 false。原八个骨节点和所有公开接口保留；四个下肢节点为近/远 FrontLower 与 HindShin，真正挂在上节骨下。近腿位于 Torso 前，远腿在后且为 0.86 色调；Head 最前，Tail 最后。上节肩髋端去除局部贴纸/墨线盖边，允许同色重叠，外围白边保留。

`ArticulatedCatRig` 用解析两骨 IK 固定肩髋，肘膝自然弯折；四肢宽度/长度不等比膨胀。低速轻抬爪，高速伸前腿、蹬后腿、二阶弹簧脊柱伸缩，三层完整姿态残影含下腿。站立持物时 Torso 旋转 68°、后腿收拢、尾根移至臀部并摆尾平衡；主客端都读取已有持物表现状态。全部是客户端可重建的表现，无新增网络字段。

Inspector：`CommercialCatParts.asset` 的 CatFrontUpper/Lower、CatHindThigh/Shin（Size、ShoulderUV/GripUV）、CatFrontShoulder/CatHindHip 及 Far 对应坐标、TorsoArtOffset、UprightTorsoAngle、UprightHead/Shoulder/Leg/TailPosition、FarLegTint。`CatCombatTuning.asset` 继续调狂奔频率、残影与烟尘节拍。数据由 CommercialCatAuthoring 保持默认生成值。

## 五分钟验收

1. 实验室各切五只动物，点「搋子啵吸头顶 · 惯性甩棍」，看皮碗不滑、棍子后仰；奔跑急停观察前甩回弹。实际用搋子从背后近战，角色仍可行动且不被拖行，2.6 秒恢复。
2. 切默认哈基米，逐看八表情：圆头低平飞机耳、红色靶环瞳、深凹绿脸、空白眼眶转眼珠；坐椅与观战猫团头型一致。
3. 点「两节弯肘屈膝 · 闲庭信步」和高速残影循环，0.5× 看真实肘膝弯折、近远腿遮挡、脚底白烟及脊柱伸缩。左右走各一次，确认 +X 朝右无太空步。
4. 依次拿折凳、榴莲、搋子并举人，检查躯干立起约68°，肩固定、后腿和尾根没有留在旧坐标；换胖橘检查原皮肤不变。
5. 同包 Host/Join 127.0.0.1 双开，远端看举凳和搋子头顶吸附；三轮后检查领奖台保留搋子、两节下腿及胖橘，再回大厅重开。

完整最终检查数、修改清单和包哈希见 `Artifacts/head-mount-round-cat-20261208/REPORT.md`。独立验证仅使用 `E:\大乱斗-validation-tmp`，通过发布后立即删除；不在 Builds 内创建旧版本备份。
