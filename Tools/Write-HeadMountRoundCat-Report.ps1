param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$output=Join-Path $MainRoot 'Artifacts/head-mount-round-cat-20261208';$checkpoint=Join-Path $output 'checkpoint'
$v=Get-Content -LiteralPath (Join-Path $checkpoint 'verification-overview.json') -Raw|ConvertFrom-Json
$p=Get-Content -LiteralPath (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json
$cleanup=Get-Content -LiteralPath (Join-Path $output 'cleanup.json') -Raw|ConvertFrom-Json
$art=Get-Content -LiteralPath (Join-Path $checkpoint 'art-preservation.json') -Raw|ConvertFrom-Json
$source=@(Get-Content -LiteralPath (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$tests=@(Get-Content -LiteralPath (Join-Path $checkpoint 'regression/summary.json') -Raw|ConvertFrom-Json)
if(-not$v.passed-or-not$p.passed-or-not$cleanup.passed-or-not$art.passed){throw 'Validation, publication, art and cleanup must all pass'}
$lines=[Collections.Generic.List[string]]::new();$body=@"
# 头部挂点、头顶搋子与圆头飞机耳两节猫验收

发布回 E:\大乱斗，完成时间 $([DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('yyyy-MM-dd HH:mm:ss zzz'))。

## 按顺序完成的三项升级

1. **HeadAttachMount 与头顶搋子**：五动物均有复用头顶 Transform；分层角色在真实 Head 下，单卡在纸片旋转层，外部人形模型优先绑定 Head 骨。热换模型先移出挂点再重接，保持物理根只有原 Rigidbody/Collider。2403 投掷/近战都在 DamagePipeline 结算中吸头顶 2.6s，轻减速与受惊，取消吸背拖行。红皮碗固定，木棍绕独立支点做二阶阻尼弹簧惯性，默认最大52°，急停前甩并衰减回弹。旧方法签名、网络字段和遗留节点名保留，旧拖行接口不再运行拖行物理。淘汰时保存挂件标志，领奖台按同一规范重建。
2. **新商业原画**：内置 image_gen 生成圆馒头/鹅蛋头、侧平飞机耳、浅奶油橘的新8表情、7件两节拆件表及统一休息猫团；没有竖尖耳、文字或投影。离线只标准化外部连通底色为 FBE7D0，保留白边/奶白毛。熏晕深凹脸颊经单格精修，第六格以外7格像素不变（外部底色归一化除外）。耳位注册最大误差 $($art.maximumAirplaneEarErrorPx) /1024像素。旧尖耳 v1/v2 原画、旧猫团归档保留；胖橘原图与原有16张PNG保持原字节，独立保留旧猫团。
3. **真实两节猫骨骼**：仅默认猫开启 UseArticulatedCat。四条腿都有上节+真实子级下节，解析IK固定肩髋，肘膝弯曲；顺序为 Head→近腿→Torso→0.86暗色远腿→Tail。近侧肩髋端移除局部墨线/贴纸盖边，同色叠合。慢走轻抬爪、高速前探后蹬与二阶弹簧脊柱伸缩；3层完整残影包含下腿。持物时躯干真实旋转68°、后腿收拢、尾根迁移并摆尾，远端读取已有持物表现缓存。足底使用离线烘焙16个透明轮廓支撑点校正，不读取运行贴图；爪子不穿地，根物理不变。休息猫团、八表情、猫拳/蹬脸/激光打滑、胖橘、涂鸦与领奖台均兼容。

## 最终验证

| 检查 | 结果 |
|---|---|
| 全量回归 | $($v.regressionSuites)套、$($v.regressionChecks)项通过，0运行警告/异常 |
| 新猫 / 搋子 / 抓握 | $(($tests|Where-Object suite -eq 'commercial-cat').checks) / $(($tests|Where-Object suite -eq 'chaos-props').checks) / $(($tests|Where-Object suite -eq 'carry-grip-slam').checks)项通过 |
| 真实KCP猫专项 | $($v.kcpCatChecks)项，含远端68°举物、真实肘膝、近战吸头顶、原快照寿命同步、红眼/残影/猫团、胖橘与三轮回大厅 |
| 真实KCP混沌道具/领奖台 | $($v.kcpChaosChecks)项，通过原M1~M3实际网络长流程 |
| 真实KCP大厅 / 战斗 | $($v.kcpLobbyChecks) / $($v.kcpBattleChecks)项通过 |
| Steam跳过Init / 原生Init拒绝 | $($v.steamFallbackChecks) / $($v.rejectedSteamInitChecks)项通过 |
| 宏组合 | $($v.macroConfigurations)组，0 C#错误/警告 |
| Windows / Multiplayer / Steam好友构建 | 3个均0错误、0警告，测试进程正常退出 |
| 热路径 | 预热后二节骨骼/落脚/36槽残影/白烟/速度线、猫团呼吸、头部挂点/木棍弹簧等受测500次循环均0 B托管分配 |
| xLua | $($v.unchangedGeneratedBindings)个Gen文件SHA256完全未动，$($v.preservedPublicSignatures)个既有公开方法签名保留，无新增未生成Lua委托 |
| 物理 / 协议 | ArenaBoundaryComp、NetContracts、MirrorSteamNetService源码哈希不变；无新增Time.timeScale写入 |

GPU动态轮廓裁剪沿用原Shader，此次实际Builtin下再次验证全部动物、左右翻面、直立、拍扁、胖橘、冻结领奖台的像素不溢出。此前Builtin/URP17.3的Shader读回证据一并归档并核对源码哈希一致；未宣称把本工程迁移成URP。0 B指受测组件热循环，不代表整个Unity引擎的总分配。

开发过程中发现并修复了透明Quad包围盒不适合两节足底验收、真实脚掌约4cm穿地、3D换模根级挂点，以及远端持物缓存适配。最终足底检查使用实际alpha像素且保持原0.04×视觉比例误差阈值；没有放宽断言或隐藏错误。初轮诊断保存在 diagnostics，最终绿色证据在 checkpoint。

## 原画、提示词与调参

模式：内置 image_gen，无CLI/API回退。

- ArtReferences/Cat/Cat_Cel_RoundHead_Expressions_8_v2.png
- ArtReferences/Cat/Cat_Cel_ArticulatedParts_v3.png
- ArtReferences/Cat/Cat_RestBall_v1.png
- 提示词：Generation_Prompts_RoundHeadArticulated_20261208.txt、Generation_Prompts_RoundHead_HollowRefinement_20261208.txt（同目录）
- 透明PNG与切图Manifest：Assets/GameAssets/Paper/CommercialCat/。旧图：ArtReferences/Cat/Archive/PreRoundHead/，胖橘：Skins/FatOrange/及CommercialCatFat/。

ChaosPropTuning.asset：FaceDuration、FaceMoveMultiplier、HandleSpringFrequency/Damping、HandleMaxLean、HandleVelocityGain/AccelerationGain。

CommercialCatParts.asset：UseArticulatedCat、CatFrontUpper/Lower、CatHindThigh/Shin（Size、ShoulderUV/GripUV及烘焙ContactHull）、CatFrontShoulder/CatHindHip和Far坐标、TorsoArtOffset、UprightTorsoAngle及Upright头/肩/腿/尾坐标、FarLegTint、RestHeadAttachUV。CatCombatTuning仍调狂奔/残影/烟尘。常规重切菜单 Extract Atlases And Apply Default Skin 只读取当前正式原图，不重套历史生图候选。

## 五分钟手测

1. 实验室切五只动物，点「搋子啵吸头顶 · 惯性甩棍」，跑动急停看皮碗固定、棍子后仰再前甩；实际近战背后命中应吸头而不拖行，2.6秒后恢复。
2. 默认哈基米逐看8表情及坐椅猫团，确认圆头低平飞机耳、鲜红靶环瞳、深凹绿脸；切胖橘应保留旧皮肤。
3. 点「两节弯肘屈膝 · 闲庭信步」/高速残影，0.5×看真实肘膝、近远遮挡、脊柱伸缩和贴地爪。左右走确认+X朝右。
4. 拿折凳/榴莲/搋子或举人，检查68°弓腰直立、肩不脱臼、后腿与尾根跟随；丢掉后回四脚，坐椅/受击/淘汰休息正常。
5. 最新包双开Host/Join 127.0.0.1，远端看举凳及头顶吸附；三轮后领奖台保留搋子、两节下腿、胖橘/颜料，再回准备大厅。

## 发布与磁盘

最新Builds/SteamFriendsTest-480.zip已覆盖，AppID480及匹配steam_api64.dll，SHA256：$($p.zipHash)。$($v.buildFiles)个发布构建文件核对一致。主Editor保持运行：$($cleanup.mainEditorStillRunning)；唯一临时目录已删除：$($cleanup.temporaryProjectRemoved)；Builds旧before备份数：$($cleanup.buildBackupCount)；本次映射诊断保留文件数：$(@($cleanup.retainedMappedFiles).Count)。

## 新增/修改文件清单

共$($source.Count)项（含PNG/配置/meta）。通用PartSet扩展使原资源补写默认字段，熊猫/胖橘不启用两节骨骼。

| 文件 | 状态 |
|---|---|
"@;$lines.Add($body)
foreach($entry in $source|Sort-Object path){$state=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$state+' |')}
[IO.File]::WriteAllText((Join-Path $output 'REPORT.md'),($lines-join"`n"),[Text.UTF8Encoding]::new($false))
