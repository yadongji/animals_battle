# 2501 液体胶质感与脱粘保护

Q槽次数2、CD4秒和原输入协议保持不变。释放时留下半径1.45米、寿命4秒的胶池，同时自己涂胶4秒。涂胶者与其他存活对手接触会附加短脉冲减速，包含正在咬人的柴柴。

同一目标的胶池、多个胶池和多个涂胶者接触共用一个累计预算：实际处于减速状态最多2秒，立即解除减速和胶水造成的闪避限制，并进入1.5秒脱粘保护。保护期间所有胶水来源无效，结束后才允许再次粘住。短暂离胶不刷新预算；完全离胶1.5秒也会恢复预算。单次ApplySlow传入长时长同样受预算限制。

## Inspector 参数

选择 `Assets/Resources/ItemBattleTuning.asset`。

| 字段 | 默认值 | 用途 |
| --- | --- | --- |
| GlueRadius / GluePoolDuration | 1.45 / 4 | 地面半径与寿命 |
| GlueDuration | 4 | 角色涂胶持续时间 |
| GlueSlowMaxDuration / GlueUnstickDuration | 2 / 1.5 | 累计减速预算与保护时长 |
| GlueSlowPulse | 0.18 | 胶池、身体接触施加的短脉冲 |
| GlueContactPadding / GlueContactHeight | 0.2 / 1.8 | 双方碰撞半径之和以外的接触余量、最大高度差 |
| GluePandaSlow | 0.32 | 1001黑帮大熊猫速度倍率 |
| GlueShibaSlow | 0.42 | 1002嘴硬柴柴速度倍率 |
| GlueSquirrelSlow | 0.72 | 1003冰河松鼠速度倍率 |
| GlueCatSlow / GlueRoosterSlow | 0.52 / 0.52 | 1004圆头耄耋、1005篮球鸡哥速度倍率 |
| GlueLiquidAlpha / GlueBubbleAlpha | 0.24 / 0.3 | 共享液体材质及透明小泡不透明度 |

旧字段GlueSlowMultiplier保留供未知物种回退；五个正式角色由GlueSpeedFor读取各自动物字段。普通移动、熊猫滚球、鸡哥突进、碰碰车和雪球均沿用同一倍率。

液体为扁平圆润水渍，使用一份共享Standard Fade透明材质、复用MaterialPropertyBlock、两道细亮泽边与八个透明小泡；末尾0.35秒淡出。切换池槽用途会恢复原材质，切轮最后一个使用者销毁时释放胶水专属材质。释放/刷新不创建额外池对象。

## 咬人兼容与网络

柴柴先涂胶再咬、或先咬后Q涂胶，都在当帧更新为配置的5次挣脱。普通第三方伤害、击退或短Stun不会震掉涂胶咬合；死亡、被举起、坐椅与最大咬合时长的安全解除保持。涂胶到期恢复1次和原受击松口。

所有接触扫描、累计预算和保护计时仅Host/Solo执行。客户端继续接收原GlueSlowRemaining、GlueRemaining与ActiveProps，不增加网络字段；保护时收到零减速，结束后若仍有有效来源则收到新减速。模型、骨架、围墙和碰撞矩阵均未改动。

## 快速手测

1. Phase1Greybox开局选强力胶水，Q释放：地上应是透出地面纹理的乳白冰蓝薄水渍、细亮环和透明小泡。
2. 换不同动物踩入胶池，比较熊猫最慢、松鼠最灵活；站满2秒后应解除粘滞，1.5秒内不会被同池续上。
3. 涂胶后离开原地胶池，贴近其他角色验证身体粘胶；多个涂胶者夹住同一目标也不能绕过2秒上限。
4. 柴柴先涂胶再咬，或咬住后Q，均需配置的5次挣脱；第三方普通重击不震掉，涂胶结束恢复原规则。
5. 两端同版本EXE，Host/Join 127.0.0.1：客机Q后房主受减速，双方看到相同解除、保护后再粘和最终消失。

`Tools/Run-GlueLiquid-Validation.ps1 -RunName <新名称> -IncludeNetwork` 跑14套单机与4组KCP，另可跑PickupFood/ChairChestnut网络脚本。专项记录500次预热后逻辑与视觉分配；GC结论仅针对实际采样的热路径。

当前柴柴前扑与普通1次/胶水5次挣脱规则见 [SHIBA_POUNCE_CAT_BALANCE.md](SHIBA_POUNCE_CAT_BALANCE.md)。
