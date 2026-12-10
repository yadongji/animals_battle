# 大乱斗 · 五动物竞技场与渐进肉鸽

最新连续三阶段：**五动物专属纸片步态与空格技 → 战损残躯领奖台与十项持久化成就 → 六档动态音乐、刮碟与闪避混音**。实验室新增走路循环、专属技和音乐试听台；真实摸鱼切电梯音乐，受击刮碟回混战。[明早 5 分钟试玩清单、参数与存档/音乐包说明](docs/OVERNIGHT_MILESTONES_A_B_C.md)。报告和完整文件清单在 `Artifacts/overnight-validation`。

逐阶段回归：A 为 20 套 / 1031 项，B 为 20 套 / 1059 项，最终 C 为 **20 套 / 1101 项全部通过**，运行时 Warning / Error 为 0。真实 localhost KCP 双 EXE 另通过 Host 14 + Client 9 项；新增步态/残影、领奖台/眼珠及音乐/滤波/暖边热路径分别预热后连续 250 次实测 0 托管分配。Wrap 目录全部 54 个文件与 119 个既有公开方法签名保持。以下保留此前阶段记录。

本次完成 **角色喜剧实验室七项视觉精修**：小号侧插榴莲与避让血条、哈基米弓背炸毛尖牙、可辨识扁饼与转动眼珠、仰天打嗝和三条漫画气浪、弯腰干呕与绿烟、胸前破凳框和跳动红肿包、无文字焦糖棕立体粪球与小苍蝇。[逐项验收、Inspector 参数与自定义模型入口](docs/VISUAL_COMEDY_POLISH.md)。

本轮 **19 套 / 990 项全部通过，运行时 Warning / Error 为 0**。完整报告与文件清单位于 `Artifacts/visual-polish-validation`；新增专项 52 项，包含七张 Play 截图、预热后零托管分配检查及客户端纯视觉球代理验证。所有 Lua、预生成 Wrap、围墙弹性与碰撞体、伤害和一秒抓扔逻辑保持。以下保留此前各阶段记录。

本次新增 **3D 带刺大榴莲 + 破折凳套身**：榴莲第一次命中插头、1 秒后 E 拔下反砸，第二次命中或任一次投空落地爆成开口半壳、果肉与零毒伤臭气圈；8 秒未拔或宿主淘汰自动掉落。圈内鼠鼠回血、屎壳郎 0.28 秒连推、猫刨砂埋臭，熊猫被臭醒、海鸥暂禁起飞。折凳基础 3 耐久，最后一击命中套 4.5 秒无碰撞破框。实验室新增三个点播按钮和 DurianStinkCloud A/B/C 槽。[玩法、四步验收、模型替换及参数](docs/DURIAN_AND_BROKEN_CHAIR.md)。

本轮最终回归 **18 套 / 938 项通过，运行时 Warning / Error 为 0**；新专项 69 项覆盖真实 E 交互、两次命中、物种气圈、折凳套框、客户端快照及 Mirror 二进制收发。新臭气网格热循环预热后 250 次零托管分配。报告和完整修改清单在 `Artifacts/durian-chair-validation`。

上次追加 **哈基米刨猫砂**：气圈对猫零伤害，1.5 秒蹲下刨砂可被真实攻击 / 抓起 / 击飞打断；同一气圈不重复锁猫，完整刨完消除臭气并留 3 秒无碰撞土包。榴莲实体保留 1.0 倍正常物理砸击，不再有旧易伤 / 眩晕。实验室增加点播按钮、CatBuryLitter 第 9 槽与 A/B/C 扬砂候选，支持外置 cat/bury_* 音频。[四步验收与 Inspector 参数](docs/CAT_BURY_LITTER.md)。

刨猫砂阶段回归 **17 套 / 868 项全部通过，运行时 Warning / Error 为 0**；其中刨猫砂专项 37 项，含客户端可靠事件消费与预热后 250 次动作 / 纸片 / 沙尘循环零托管分配。完整报告和变更清单在 `Artifacts/cat-bury-validation`。

上一阶段回归：16 套 / 830 项全部通过，运行时 Warning / Error 为 0；联机测试 EXE 另通过 61 项专项。报告在 Artifacts/comedy-lab-validation。

本轮新增 **角色喜剧实验室（阶段 1）**：现有 9 个特效槽位 × A/B/C 候选、皮肤 Profile 热切换、默认隐藏头顶状态文字，改用纸片表情 / 卡通烟云 / 爱心 / 鼻涕泡表达。折凳高举后落拍压成可移动薄饼，再击飞可转成飞盘；主动吃专属食物先 1 秒鼓肚消化，再打嗝回血与轻震退。[实验室菜单、五条手测与参数](docs/COMEDY_LAB_PHASE1.md)。

实验室只在单人 Play 使用；退出 / 关闭窗口 / 停止 Play 会恢复正常速度，退出会重开原角色的正常选牌对局。战斗中的反馈不改 Time.timeScale，新增纸片 / 特效池热循环连续 250 次实测 0 托管分配。围墙与自由视角 / 虚化代码保持原样，既有 54 个 Wrap 和核对的 119 个公开方法签名保持。

上一轮已改为 **默认鼠标自由视角（25° / 9.5m）+ 近侧围墙透明虚化**，围墙弹性 / Collider / 弹射参数保留。**3009 残血铁胃**改为 ≤5 HP 或预计跌到濒危线时接飞来食物救场，2.5s 窗口后冷却 10/8/6s；主动偷吃共享冷却，榴莲 / 红花 / 五三不再常驻免伤。补齐鼠鼠、屎壳郎、猫等榴莲反应的因果飘字和真实球体成长。[四条手测、调参位置与规则](docs/CAMERA_AND_CRITICAL_IRON.md)。

上一轮 **15 套、762 项运行检查全部通过，运行时 Warning / Error 为 0**；热路径连续 250 次相机 / 围墙更新测得 0 托管分配。报告：`Artifacts/camera-iron-validation/release-final`。本轮完整回归与静态检查改用 `Artifacts/comedy-lab-validation`，完整修改清单也在该目录。

当前选牌为 **每轮 3 选 1、10 秒倒计时、跨轮累加、同名升至 Lv.3**。淘汰掉青蓝强化球，五人局剩两人时预警后降一次 5 秒金球。已移除定时随机空投与常驻肉鸽细线光环。[当前肉鸽规则、等级表与直接 Play 验收](docs/PROGRESSIVE_ROGUELIKE.md)。

最新 **14 套运行检查共 717 项全部通过**，运行时 Warning / Error 为 0；包括原有 655 项、渐进肉鸽专项 61 项，以及真正五动物三轮持续运行的新增阵容检查。报告和截图见 `Artifacts/progressive-validation/release-final`。

新增 **白闪后全身染红、夸张痛苦脸、按体重离地弹退、5 种动物独立攻击 / 道具 CD、45° 软瞄准、三格体力对应三档蓄力、头顶蓄力条与 2.5 秒专属食物整吞变形**。E 交互、1 秒抓扔与扔人有限距离保持原规则，扔人完全不受道具 CD 限制。[参数、弹道公式、替图与 Play 验收](docs/CHARGE_COMBAT_UPGRADE.md)。

当前已开放 **五种不重复动物、熊猫睡觉回血、KPI大球、应激哈气、海鸥叼物、五种专属食物与摸鱼椅子**。**E 拾取/抓人/交互，右键专职蓄力投掷，左键吃食物**。[P0-B 实测清单、食物规则和 Inspector 参数](docs/P0B_GAMEPLAY_AND_INTERACTION.md)。

上一版蓄力 / 整吞升级的 **655 项通过记录**保存在 `Artifacts/charge-validation/release-final`；P0-B 记录仍保存在 `Artifacts/p0b-validation/release-final`。

已加入 **场边休息台吃瓜 + CS 式观察者切视角**：淘汰后自动入座，左键/D 下一名、A 上一名、右键/空格全景、T 表情；单人观战按 Enter 立即按血量比例结算，正常进入下一轮五选三。[直接 Play 验收步骤与参数](docs/SPECTATOR_REST_BENCH.md)。

观察者阶段验证 **477 项全部通过**（观察者专项 62 项 + 原有 415 项），11 套运行检查警告／错误为 0，报告和截图见 `Artifacts/spectator-validation/verified`。

最新修复：**拼多多致死保护限时 2.5 秒，破盾后冷却 12 秒且可正常击杀，缩小下限 0.65x；熊猫空手三连加入 0.45m 前扑、胸口宽掌风、第三下金红重拍及空挥音效**。[直接 Play 验收步骤与参数位置](docs/PDD_PALM_REPAIR.md)。

本次 **54 项专项 + 原有 361 项，共 415 项实机检查全部通过**，10 套运行检查警告为 0。报告与截图见 `Artifacts/pdd-palm-validation/release`。

已接入 **头顶血条／延迟白条、局部姿态顿帧、方向震屏、闪白果冻、打击火花与飘字、程序化连击音效、8 张牌触发光环，以及熊猫快平投／鼠鼠慢高抛**。[打击感、血条和投掷倍率 Inspector 调参说明](docs/COMBAT_JUICE_UPGRADE.md)。普通命中与砸墙反馈均保持全局时间和物理步长继续运行。

本次打击感升级新增 **67 项**实机检查，连同原 **294 项**共 **361 项全部通过**，Windows 构建零错误，运行警告／错误为 0。报告与截图见 `Artifacts/juice-validation`。

Unity **6000.3.29f1 LTS**，工程目录 `E:\大乱斗`。当前为 v1.1 带围墙、1 秒限时抓扔的可玩原型；改动和 Inspector 参数见 [v1.1 改造说明](docs/V1_1_COMBAT_CHANGES.md)。

默认 Play 已升级为 **5 人、三轮积分吃鸡、每轮 12 秒五选三、8 张实战 Lua 肉鸽、15 秒空投／2 秒预警及最后 30 秒围墙内缩**。下一轮可重新选牌或保留上轮搭配；三轮后停留在积分总结算。[完整试玩、牌效、参数和验证说明](docs/P0A_SESSION.md)。

已接入可持久化的 3D 模型／动画替换系统。角色 Prefab 位于 `Assets/GameAssets/Prefabs/Animals`；拖入模型后点击 **Apply Model Preview** 即可在编辑模式适配。[三步换模型与参数说明](docs/MODEL_REPLACEMENT.md)。

主相机已升级为可实时调参的第三人称相机：**F1 低角度跟随、F2 自由视角、Esc 释放鼠标**。参数都在 **Main Camera → Arena Third Person Camera**；包含围墙球形防遮挡、抓人 FOV 和砸墙反馈。[相机操作、参数与文件清单](docs/THIRD_PERSON_CAMERA.md)。

当前默认采用 **3D 圆盘 + 2.5D 纸片立牌**：双面 Cutout 光照／真实阴影、0.12s 翻面、状态切图、蹦跶挤压、悬浮武器三段挥砍与漫画刀光。已附程序化白边占位图，直接 Play 可用。[三步换 PNG、导入设置与参数位置](docs/PAPER_VISUALS.md)。纸片撞墙只暂停自身外观 0.15s，保持全局时间与物理继续运行。

已加入 **Body／Face 独立换脸、翻面防抖、速度驱动脚步、轻重角色刹停区别、熊猫急转弯痛苦漂移、香蕉皮一秒眩晕三拍摔倒，以及外围立体书场景立牌**。[漂移阈值、FaceQuad 对齐、自定义 PNG 与修改清单](docs/PAPER_COMEDY_UPGRADE.md)。

## 直接试玩

双击 `开始试玩.cmd`，或运行 `Builds/Windows/大乱斗.exe`。

开发时双击 `打开Unity项目.cmd`，打开 `Assets/Scenes/Phase1Greybox.unity` 后点击 Play。也可通过菜单 **ArenaAnimals → Create Phase1 Greybox Scene** 重建白模场景（会提示保存当前修改）。

| 操作 | 按键 |
| --- | --- |
| 移动、朝向 | WASD、鼠标指向 |
| 空手三连击／武器攻击／吃食物 | 鼠标左键 |
| 拾取／抓人／场景交互／换物 | E；抓人优先，持物时可放下换取 |
| 投掷 | 道具：按住右键瞄准后松开；抓人：1 秒内再次按右键或 E 立即扔出，或按住瞄准后松开 |
| 闪避／鼠鼠滑铲／持凳格挡 | 空格或左 Shift |
| 问号表情 | T |
| 重开 | R |
| 切换低角度跟随／自由视角 | F1 / F2；也可在相机 Inspector 的 Mode 下拉框切换 |
| 自由视角释放鼠标／恢复捕获 | Esc／点击场地；窗口、弹窗、结算时自动释放 |

左侧按钮可切换全部五种动物，或切换 2 人／5 人白模混战；切换会重开。5 人模式使用五种不重复动物；玩家选哪种，AI 就补齐其余四种。

## 已实现

- Rigidbody 移动、体重抗击退、环形弹性围墙、仅血量归零淘汰；三格体力、0.8 秒恢复延迟和喘气硬直。
- 三连击末段眩晕、1 秒抓扔窗口及头顶进度条、按力量／体重计算的有限扔人距离、砸墙 28 点／双方砸人各 18 点；投掷预览与实际初速度共用弹道解，±18° 软辅助，无飞行追踪。
- 熊猫困意睡眠、近战唤醒冲击波；鼠鼠高速轻体重和短暂无敌滑铲。
- 2 耐久折凳横扫／主动正面格挡／旋转投掷、香蕉皮、榴莲与 4 秒臭气圈、可碰撞转移的红花债务。
- 八个刷新锚点、地面四件刷新上限、最小间距、高价值唯一及 1.5 秒预告。
- SoloHost 本地回环、共享输入驱动 4 个 AI、每轮 120 秒、三轮排名积分 5/3/2/1/0；超时按存活者剩余生命比例、EntityId 稳定排名，三轮总分相同可并列冠军。
- 真实 xLua、缓存的战斗委托、Lua 反应矩阵、Lua HUD 业务；构建打包 Lua TextAssets，不依赖源工程路径。

## 配置与构建

双击 `ConfigData/gen_configs.bat`：先按 Luban XML 校验字段／类型／唯一 ID／表间引用，再生成 `Assets/Scripts/Config/Gen`、`Assets/LuaScripts/Config/Gen` 与运行时 JSON。参数调节位于 `Assets/Resources/ArenaTuning.asset`。

当前使用随项目附带的 XML schema 导出器；**没有把它冒充为原生 Luban CLI**。安装 Luban/.NET 后可运行 `gen_configs.bat --luban`，独立输出到 `Artifacts/Luban` 供后续替换适配，目前这条原生 CLI 路径尚未实机验证。

编辑器菜单 **XLua → Generate Code** 生成桥接代码；**ArenaAnimals → Pack Lua For Build** 更新构建脚本。批量构建入口：`ArenaAnimals.Editor.Phase1ProjectBuilder.BuildWindows`。

`Artifacts/smoke-result.json` 保存原型回归结果，`Artifacts/v11-smoke-result.json` 保存新增规则专项结果；`Artifacts/v11-preview.png` 为当前运行截图。

当前 Windows 构建成功，编译错误为 0；**38 项喜剧专项、35 项纸片、24 项相机、36 项换模运行时、36 项原型战斗、41 项 v1.1 专项，共 210 项实机检查通过**。结果位于 `Artifacts/ComedyRuntime`、`PaperRuntime`、`CameraRuntime`、`VisualRuntime`、`BaselineRuntime`、`V11Runtime`。纸片 Shader 此前另通过独立 URP 17.3 Windows Player 双面／阴影实测，报告在 `Artifacts/PaperURP`。此前 14 项编辑器换模预览检查见 `Artifacts/visual-editor-result.json`。

P0-A 本次重跑原 210 项全部通过，新增 **71 项原生 xLua／选牌 UI／物理集成检查 + 13 项三轮 AI 实测，共 294 项**。三轮 AI 在真实计时、随机牌与空投下自动进入总结算，总计 33 积分，无运行警告／错误。报告、选牌及总结算截图见 `Artifacts/p0a-validation`；关闭 `ENABLE_XLUA` 的 Stub 编译也已通过，记录在 `Artifacts/p0a-stub-compile.txt`。

## 后续阶段

尚未实现剩余三种动物、牌表中其余 8 张牌、完整表情轮盘与音效、Mirror／Steam P2P。相关原始骨架按条件宏保留，默认不启用；当前默认运行本地回环，不能据此宣称已支持联机。

本机 Unity 2022.3.75f1 属于扩展支持版，现有许可证无法启动，因此实际工程使用已验证可启动的 Unity 6 LTS。
