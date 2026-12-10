# 冰河松鼠：贪心吞板栗与公敌徽章

原自动囤积规则保留：路过本命板栗自动塞嘴、最多5颗、拾取不回血、重击仍会吐出可拾取板栗。E 消耗嘴里全部库存，回血1/2/3/4/5颗分别为4/10/16/22/30。

`Assets/Resources/AllStarCombatTuning.asset` 的“1003 E 吞下全部板栗”分组提供 `NutSwallowHeal1…5`、`NutAlarmThreshold=4`、`NutAiTargetWeight=.75`。最后一个值乘以AI原距离评分（越低越优先），默认是轻度提高追击意愿。

E优先级：起身只起身；已举着人时仍优先扔人，保持1秒窗口；自己头顶榴莲已可拔时优先拔榴莲；然后才吞库存，最后普通拾取/场景交互。普通眩晕/休息/被举/网缚等不可行动状态不能吞。满血也可主动吞掉库存，但不会超过血量上限。车内E也走同样的Carry交互路径。

Q/LB仍释放随身恶搞道具，左键仍攻击，右键仍投掷，不会误吞库存。吞咽复用原Cue54双手塞嘴与咔嘣音，另用可靠Cue115显示“一口吞 N 颗! +实际回血 HP”；实际回血经Lua `AnimalRules` 的Action20与原DamagePipeline结算，自然触发绿色回血飘字。

头顶徽章复用WorldHealthBarView的5槽位池，显示板栗贴图+缓存数字，4～5颗变大红色并放大轻抖。徽章错开本地E键提示的横向位置。只在本地表现事件增加一个计数字段；网络继续复用原EntitySnapshot.StoredNuts，NetContracts、输入命令和Mirror消息完全未改。纯客户端无法自己吞库存或回血。

热路径没有每帧数字拼字符串；数字与E提示预缓存，位置/抖动用值类型，换轮复用同一批UI对象。吞咽短文字只在实际操作的离散事件生成。

手测：选1003→残血路过板栗确认不回血→囤3颗看普通徽章→囤至4/5颗看红色公敌警报→E吞下看回血、腮帮回落、徽章消失。再试满库存时Q、左键、右键均不吞；坐椅子E只起身，头顶榴莲可拔时E先拔；让敌人重拍，确认板栗照常散落。双开Host/Join检查另一端看见相同数字、红警报、回血和清零。

自动化：`Tools/Run-SquirrelGreed-Validation.ps1 -RunName <唯一名称> -IncludeNetwork`，包含新单机/两进程KCP及Batch1、Batch2、核心回归；完整结果见 `Artifacts/squirrel-greedy-feast-20261209/REPORT.md`。
