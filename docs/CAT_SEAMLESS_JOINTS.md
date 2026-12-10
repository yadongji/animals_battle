# 哈基米 v5：无缝肢体与前后层级

保留现有 v5 原画、圆头八表情、身体比例和胖橘皮肤。运行菜单 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin` 可以复现本次处理。

## 离线切图

`CommercialCatJointCutter.cs` 是 `CommercialPandaAtlasUtility` 的 Editor 部分，由 `ExportPureRoundCat` 调用：

- 上臂/大腿全周剥离中性色贴纸白边，保留外侧黑轮廓及橘毛；黑边抗锯齿转成透明度边缘，避免残留灰白光晕。
- 小臂/小腿仅去顶端及关节重叠区白边，保护下半段白手套与贴纸外边。
- 肩/臀、肘/膝接头的闭合黑线用源图中邻近的内部橘毛色填补，保持开放接口；不会改写原画。
- 小腿上方重复的大腿膨出裁成膝部小圆帽，重新校准近端 UV，保留脚爪；足底轮廓支撑点重新烘焙。
- `Assets/GameAssets/Paper/CommercialCat/CatJointFusionAudit.json` 记录四件的去白、补色、修剪和白爪保留数量。

## 骨骼与渲染层级

骨骼的真实父子铰点精确重合。下节渲染子节点独立后移0.001，避免把骨骼铰点挪开来凑层级。冻结领奖台直接保留这些局部变换。

| 层 | Rig Root 本地 Z |
|---|---:|
| Head | -0.020 |
| NearFrontUpper / NearHindThigh | -0.011 |
| NearFrontLower / NearHindShin | -0.010 |
| Torso | 0.000 |
| FarFrontUpper / Lower | +0.008 / +0.009 |
| FarHindThigh / Shin | +0.010 / +0.011 |
| Tail | +0.014 |

远腿色调保持0.85，左右翻面沿用现有深度补偿。站立、奔跑、过载及68°直立持物使用同一套层级。

Inspector 调整位置为 `CommercialCatParts.asset` 的四段 Size、ShoulderUV / GripUV、Position.z，以及四肩髋和 UprightShoulder / UprightLeg / UprightTail 坐标；Authoring 中保存同样的值，下次重切不会覆盖回旧装配。

## 复查

1. 实验室选默认哈基米，近看肩胸与臀腿接头，无内部白圈。
2. 慢走/高速奔跑/急刹，观察肘膝不裂开、不叠双膝，脚爪白边保留。
3. 拿折凳/榴莲/食物进入直立小碎步，再放下；近腿全程压在肚皮底沿前面。
4. 左右翻面、切胖橘再切回默认、上领奖台，检查层级与原有机制。
