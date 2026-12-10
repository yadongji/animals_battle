# 三连 TNT 与边缘单人草丛

TNT（2504）现在为三次、零冷却的 Q 手榴弹。默认半径 1.45m、22 伤害、17 击退。鼠标地面点钳制为 1.2～8.5m，无落点时使用前方 5.2m；烟雾只在 Host 对方向偏斜一次。根据距离用 0.45～0.68s 解算抛物线，命中角色、现有围墙或到达地面即炸，保留自伤和焦黑。旧 TntFuse / TntThrowSpeed / TntThrowLift 字段保留给现有调用编译兼容，新弹道不再读取旧引信。

TntRadius 与 GlueRadius 默认均为 1.45。数值和草丛参数位于 Assets/Resources/ItemBattleTuning.asset，对应脚本默认值在 Assets/Scripts/Config/ItemBattleTuning.cs。TntMin/MaxRange、DefaultRange、Min/MaxFlight、Gravity、LandingHeight、HitRadius 可单独调。TntReserved 只限制地上未领走的包，库存与空中炸弹不再互锁；同一角色最多三颗在飞行，每次引爆直接在原池槽切为 Kind 8，不额外租爆炸槽。

经典圆盘三个草丛中心在 11.2m 外环，相隔 120°，半径 1.65m。学习桌隐藏草丛。只容一名存活地面角色隐身；第二人入草，两人均暴露。只剩一人时仍需满足“附近没有敌人”和“动作破隐计时已过”才能恢复隐身。敌人进入距草丛边缘 1.8m 内全局看破该草丛。攻击、右键投掷、Q 和成功 Space 技能破隐 0.8s。TNT 与草丛范围相交时炸秃 10s，显示黑印，计时后长回；安全半径小于等于草丛中心半径时枯萎。隐身不提供碰撞或伤害免疫。

本地自己为 0.35 纸片透明度（Alpha Cutout 的稳定网点裁剪）；对手身体、装备、姓名与血条隐藏。熊猫鼻涕泡、四颗及以上松鼠红色数字，以及臭气演出仍保留。AI、普通投掷软锁和电击枪目标选择不锁定隐身者；盲扔/TNT 等物理命中仍有效。

每丛预热四层细分纸片网格与三片飘叶，根部顶点固定，草梢采用错相正弦柔体弯曲。所有 Mesh、贴图、材质和属性块复用，销毁时释放自建原生资源。Resources/VFX/Bush_Lamb2D 贴图可替换程序化浓绿粗黑线兜底图，替换后重新进 Play / 构建生效。草丛及警示区无 Collider / Rigidbody，未修改围墙、地面或碰撞矩阵。

网络复用原 ActivePropSnapshot，不增加或重命名网络字段。Kind 4 的 Direction 为实际落点，Age/Remaining 为飞行时间；Kind 27 三个值槽承载三个草丛（OwnerId=单人占用者，Direction.x 的 1/2/4/8 位为枯萎/拥挤/隐身/地图禁用，y 为五人进入位掩码，z 为草叶抖动序号，Remaining=炸秃剩余，Age=抖动剩余）。草丛占用三个固定池槽，ActiveCount 继续只统计战斗道具，其他 29 槽正常复用。Client 只读状态和插值，不判伤或决定占用。

自动验收：Tools/Run-TntBush-Validation.ps1 -RunName <唯一名称> -SkipKnownArtBaselines -IncludeNetwork。

手测：

1. 选 TNT，移动鼠标或调整自由视角地面瞄点，快速按三次 Q；观察三颗高抛和 1.45m 红橙填充警示区，落地立即 BOOM。近距离投掷会伤到自己。
2. 走到圆盘最外圈三处草丛：自己半透明、外侧对手看不见姓名/身体；让第二位玩家挤进来、或靠近草边，双方显形。原地左键、右键、Q、Space 均短暂破隐。
3. 松鼠囤四颗进草，外侧还能看见红数；熊猫在草里睡觉，鼻涕泡仍露馅。向草里扔 TNT，观察炸秃黑印、暴露与十秒后恢复。
4. Editor Host + EXE Join 127.0.0.1，重复以上动作；缩圈吞没草丛后双方均无法再隐身。切到学习桌应没有可用草丛。

本任务报告：Artifacts/tnt-edge-bush-20261210/REPORT.md。
