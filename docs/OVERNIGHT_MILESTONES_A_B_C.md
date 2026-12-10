# 五动物步态、残躯领奖台与动态音乐

## 明早醒来 5 分钟快速试玩验收清单

打开 `Assets/Scenes/Phase1Greybox.unity`，Play，然后打开 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)`。

| 时间 | 操作 | 看 / 听什么 |
| --- | --- | --- |
| 0:00—1:15 | 进入实验室，依次切五只动物，点「循环走路步态演示」与「释放当前动物空格专属技」，可开 0.5x | 熊猫晃肚子和黑白翻滚球；屎壳郎倒车扭屁股、推球起跳；鼠鼠猫腰碎步与低伏残影；哈基米神经质小跳、弓背炸毛惊跳；海鸥傲慢伸脖摇摆、起飞扑腾。拍扁、睡觉、刨砂、打嗝等特殊姿态优先。 |
| 1:15—2:15 | 展开「动态 BGM 与混音试听台」，点六种状态，再点「测试唱片刮碟切回」；边点撞墙/消化边拉混音滑块 | 六种不同曲风、0.3s 淡变；语音/重击/打嗝压低音乐，结束后恢复。滑块立即生效并保存到混音资产。 |
| 2:15—3:15 | 退出实验室，选一张牌开打，靠近场边摸鱼椅按 E 坐下；等 AI 来拍，或点 `ArenaAnimals/Validation/Interrupt Local Rest (实击打断摸鱼)` | 电梯音乐 + 极淡金色暖边，远处战斗声柔和；真正受击后立刻起身眩晕、刮碟、暖光散开与混战曲回归。此菜单走真实 DamagePipeline，仅作 Editor 验收。 |
| 3:15—4:30 | 用 `ArenaAnimals/Validation/Finish Current Round (按当前血量结算本轮)` 快速结束 R1 / R2，每轮再选一张牌；R3 正常互拍、拔榴莲反砸、坐椅等 | 快进只调用既有按血量结算，不绕过三轮积分 / 逐轮选牌。可按现有 Enter 规则跳过已经被淘汰的观战。 |
| 4:30—5:00 | 结束 R3，查看前三名领奖台、个人奖状与新解锁条，打开右上「成就墙」，再点再玩三轮 | 榴莲、破框和红肿包、绿脸、扁饼眼珠保留；下方结算不遮脸；十项成就有独立进度与累计统计。重开会清理领奖台、恢复正常镜头。 |

若希望完整慢慢打，直接让三轮正常进行即可；上面的 Editor 快进菜单只是为了五分钟内核对完整闭环。

## A：步态与空格技参数

`Assets/Resources/AnimalComedyMotionTuning.asset`：

- `Gaits` 的五个条目按 AnimalId 区分：Frequency、Bounce、Sway、Stretch、Lean、SideLag。熊猫低频大幅、鼠鼠高频猫腰、海鸥大幅摇摆；屎壳郎纸片朝向与实际移动反向；猫有周期性受惊跳。
- PandaRollDuration=0.75、PandaRollSpeed=13、PandaRollDamage=12、PandaRollKnockback=17、PandaRollCooldown=1.2。伤害仍走 DamagePipeline，肉鸽免击飞仍可拦截，单次翻滚不重复结算同一对手。
- BeetleHopSpeed=4.8、CatHopSpeed=3、GullTakeoffHeight=0.8；CatStartleHop / CatStartlePeriod / CatHissHop 调猫的小跳与惊跳。猫的物理离地和纸片跳高会补偿，避免叠成过高的弹射。
- 手持武器时空格仍格挡。三格体力、攻击/投掷 CD、E 交互、右键蓄力、1 秒抓扔、撞墙连弹及所有 Lua 卡牌/反应规则保留。

实验室循环通过同一输入队列驱动物理，不把空输入与脚本移动叠加两遍。客户端步态使用 Host 快照速度，不开启本地物理。

## B：战损与成就

`MatchPodiumPresenter` 在角色被淘汰清理前缓存最后外观，最终根据累计积分展示前三名。登台对象只有渲染网格与挂件，不复活角色、不改 HP 或既有刚体参数；领奖期间隐藏冻结的原战斗对象，重开恢复并清理表现副本。

首批十项：chair_master、cat_litter_pro、durian_pass、pinball_king、frisbee_ace、burp_blast、panda_bulldozer、beetle_gatling、chair_slacker、iron_miracle。统计来自实际命中、完成、反砸、碰撞、回复和卡牌触发事件；未完成 / 无实际臭气圈的刨砂不计铲屎成绩。实验室不刷正式成就。

本地存档：`Application.persistentDataPath/arena_achievements.json`，含解锁、进度和累计统计。原子写入使用临时文件、`.bak` 备份和短时文件锁；本机 Host/Client 共用档案时合并数据。`ISteamAchievementSink` 可接 Steam 成就；默认不会调用任何 Steam 成就服务。

## C：音乐与混音

`Assets/Resources/ArenaAudioMixProfile.asset` 可在 Inspector 或实验室实时调节：

| 参数 | 默认 |
| --- | --- |
| BaseVolume | 0.34 |
| DuckRatio | 0.38，即降低 38%，保留 62% |
| DuckAttack / DuckRelease | 0.06s / 0.4s |
| CrossfadeDuration | 0.3s |
| IntenseSpeedMultiplier | 1.15 |
| UiLowPassCutoff | 1200 Hz，关闭后恢复 22000 Hz |
| ChillRemoteCombatGain | 0.55，距本地玩家 3m 以外的战斗声 |
| WarmEdgeAlpha | 0.055 |
| EnableProceduralFallback | true |

自动优先级：领奖台 → 狂欢 → 被举起/锁血/狂推球压力 → 被打断后的短促混战 → 坐椅/睡觉 → 最后 20 秒或两人决赛 → 日常。实验室试听是局部表现覆盖，退出后回到自动状态。

曲库位于 `Assets/StreamingAssets/Music/`，六目录为 normal、intense、chill_slack、boss_threat、carnival、podium；支持多首 `.wav/.ogg/.mp3`，进入状态随机选曲。按 F9 与语音包同时重载。无外部曲目时使用六套预烘焙程序化循环，普通帧不合成音频、不读目录。新演出与音乐均不写全局 Time.timeScale。

## 验证与文件清单

| 验证 | 结果 |
| --- | --- |
| 里程碑 A | 20 套 / 1031 项通过 |
| 里程碑 B | 20 套 / 1059 项通过 |
| 最终 A+B+C | 20 套 / 1101 项通过，其中综合专项 111 项 |
| 真实 localhost KCP 双进程 | Host 14 项、Client 9 项通过 |
| MultiplayerTest EXE | 综合专项 111 项通过，与 Windows 版 Assembly-CSharp.dll 哈希相同 |
| 编译矩阵 | xLua/Mirror：开/开、关/开、关/关、开/关，均无 C# 编译错误；主工程实际宏编译通过 |
| 上述运行报告 | Warning / Error 均为 0 |
| 热路径 | 步态/残影、领奖台/眼珠/星星、音乐双轨/闪避/低通/暖边：各预热后 250 次，0 托管字节 |
| 静态保护 | 96 个保护文件、Wrap 目录全部 54 个文件（含元数据）、119 个既有公开方法签名保持；围墙及场景物理、镜头碰撞/虚化方法保持 |

综合专项报告目录中有五种空格动作、战损领奖台、成就墙、真实摸鱼暖光截图，以及六个 `music_*.wav` 兜底配乐预览。Pinball 的统计阈值由事件测试覆盖，实际弹射物理由既有 Wall-Slam 套件覆盖；真实网络另覆盖超大快照的可靠分片与客户端伤害拒绝。

`Tools/Run-Overnight-Validation.ps1` 运行新专项与所有旧运行套件；`-Milestone A/B/C` 可重验某个阶段，`-Only overnight` 单跑综合专项。每次使用新 RunName 保留旧报告。测试成就存档写到对应报告目录，不改玩家正式存档。

`Tools/Run-Overnight-Network-Validation.ps1` 启动真实 localhost Host/Client 两个 EXE，临时使用 UDP 17779，检验分槽、双人发牌、输入、表情、新翻滚、三轮结算、战损领奖台、客户端音乐与权威隔离。正常游戏端口仍为 7777。拥挤粪球快照超过 KCP 不可靠包上限时改用可靠分片；普通 25Hz 快照继续不可靠发送，发送数组按数量复用。

最终报告、截图、六段配乐 WAV、完整改动清单与源码哈希在 `Artifacts/overnight-validation/`。旧文件及构建在 `Artifacts/overnight-backup/` 与对应 `Builds/*-before-overnight/` 保留。新增协议字段要求联机双方使用同一新版本；验证构建覆盖 Mirror，主工程原有宏设置沿用。
