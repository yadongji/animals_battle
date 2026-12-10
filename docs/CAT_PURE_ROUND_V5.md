# 1004 哈基米：纯大圆头 v5 正式默认套件

默认切图只读取用户定稿的 `ArtReferences/Cat/Cat_Cel_PureRoundHead_Articulated_v5.png` 和 `Cat_Cel_PureRoundHead_Expressions_8_v5.png`。原图不改写、不生图。原有圆头飞机耳、尖耳与胖橘原画保留。

Unity 菜单 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin` 可重复重切。仅更新默认 `CommercialCatParts.asset`；已有 `CommercialCatFatParts.asset` 与胖橘 PNG 不参与重生成。

## 切图与头部对齐

- Exterior flood keying 只移除外部连通米色，保留封闭奶白毛和不透明白贴纸边。
- 右侧独立拆件为 Head_Blank、Torso、NearFrontUpper/Lower、NearHindThigh/Shin、Tail。HairTuft 的 Texture、Sprite 都为空。
- 空白头和 8 个全头表情均为 1024×1024。使用上半圆颅顶墨线拟合统一缩放和平移，不使用旧耳尖、眼睛、泪滴或吐舌的包围盒。直接从原始裁片重采样，避免多次缩放模糊。
- `Assets/GameAssets/Paper/CommercialCat/RoundHeadRegistration.json` 记录颅顶坐标与误差；表情不会改变运行时 Head 的尺寸、轴心或挂点。

## Inspector 校准位置

`Assets/Resources/CommercialCatParts.asset`：

- Head / Belly 的 Position、Size：圆头与紧凑拱背身躯比例。
- CatFrontUpper/Lower、CatHindThigh/Shin：Size、ShoulderUV、GripUV；ContactHull 由离线切图烘焙，用于真实不透明脚掌贴地。
- CatFrontShoulder、CatFarFrontShoulder、CatHindHip、CatFarHindHip、CatFootRestX：四脚肩髋与落脚位置。
- UprightHeadPosition、UprightBellyPosition、UprightShoulderL/R、UprightLegL/RPosition、UprightTailPosition：68°弓腰持物时的完整联动装配。
- FarLegTint=0.85。前后层级为 Head → 近腿 → Torso → 远腿 → Tail。肩/肘的局部盖边使用同色毛块衔接，源图其余白边不变。
- HeadCrownY：从正式空白头中央颅顶测量。HeadAttachMount 在 Head 子级随动，帽子与搋子复用此基准。

## 五分钟手测

1. 打开 Phase1Greybox，进入角色喜剧实验室切哈基米。看纯圆头无耳、无呆毛，连续切换八表情应无头部缩放或轴心跳动。
2. 点闲庭信步、高速狂奔/急刹：四脚向右前进，向左翻面；肘膝自然弯曲、脚掌贴地，狂奔仍有真实腿、透明残影与白烟。
3. 拿折凳、榴莲、搋子并举人：躯干约68°直立弓腰，头身贴合、肩不脱节、后腿与尾巴同步收拢。丢物立即回四脚。
4. 点头顶搋子并奔跑急停：红皮碗贴圆头正中央，木棍后仰再前甩回弹；淘汰与领奖台保留相同挂点和新分层。
5. 衣帽间切「大橘为重」再切默认；双开好友包 Host/Join 127.0.0.1，确认对端默认/胖橘、持物、挂件与三轮回大厅正常。
