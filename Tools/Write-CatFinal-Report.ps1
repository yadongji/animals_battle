param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$output=Join-Path $MainRoot 'Artifacts/cat-wild-sprint-rest-20261208';$checkpoint=Join-Path $output 'checkpoint'
$v=Get-Content -LiteralPath (Join-Path $checkpoint 'verification-overview.json') -Raw|ConvertFrom-Json
$p=Get-Content -LiteralPath (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json
$cleanup=Get-Content -LiteralPath (Join-Path $output 'cleanup.json') -Raw|ConvertFrom-Json
$art=Get-Content -LiteralPath (Join-Path $checkpoint 'art-preservation.json') -Raw|ConvertFrom-Json
$source=@(Get-Content -LiteralPath (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$runtime=@(Get-Content -LiteralPath (Join-Path $checkpoint 'regression/summary.json') -Raw|ConvertFrom-Json)
$commercial=$runtime|Where-Object suite -eq 'commercial-cat'
if(-not$v.passed-or-not$p.passed-or-not$cleanup.passed-or-not$art.passed){throw 'All validation, publication and cleanup must pass'}
$lines=[Collections.Generic.List[string]]::new();$text=@"
# 1004 哈基米最后表现封板验收

完成时间：$([DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('yyyy-MM-dd HH:mm:ss zzz'))。已发布回 E:\大乱斗。

## 四项表现

1. 默认小橘猫的 Normal 为半眯挑衅小歪嘴，LaserHypnosis 为鲜红同心靶环瞳孔。内置 image_gen 完成创作，离线仅合入两格内部表情区域，保留原双耳、外轮廓、白边及暖米色背景。其他六格原图像素和六张导出 PNG 的 SHA256 完全不变；胖橘归档全部 PNG 及两套身体部件不重画。
2. 移除圆形车轮/轮廓圈/辐条几何；真实四条腿高频交替（默认 2.8 倍）且头部 Z 始终在前爪前方。三层八部件姿态残影预分配，按实际位移方向留在世界空间并透明淡出；两条水平速度线和连续小白烟配合冲刺，保留原急停/转向刹痕与物理滑行。旧公开接口保留，权威高速状态与协议字段不改。
3. 新画 Cat_RestBall_v1：四爪藏起、长尾盘身、半眯警惕野猫脸。坐摸鱼椅或淘汰入座均显示猫团子并轻柔呼吸，隐藏八层旧骨架和西瓜；起身/受击立即恢复。头顶挂点跟随真实猫团子高度，原模板涂鸦也可贴在猫团子上。
4. 三轮吃鸡、肉鸽、体力、1 秒抓扔、战斗数值、胖橘解锁、领奖台、成就、BGM 保留；实验室按钮更新为狂奔残影/红眼/蜷缩猫团。主工程仍为 Built-in，保留上次已验证的 Windows 默认 D3D11，不更改主 Editor 图形配置。

## 验证

| 项目 | 结果 |
|---|---|
| 全量回归 | $($v.regressionSuites) 套 / $($v.regressionChecks) 项，全部通过 |
| CommercialCatSmokeCheck | $($commercial.checks) 项，覆盖红眼、四腿、无圆轮、三层残影、前爪层级、椅子/受击/观战猫团、零分配 |
| 实际 KCP 猫专项 | $($v.kcpCatChecks) 项；Host/Client 实际验证激光红眼、残影、坐椅、受击起身、淘汰坐席、胖橘切换、三轮及回大厅 |
| 实际 KCP 大厅 / 战斗 | $($v.kcpLobbyChecks) / $($v.kcpBattleChecks) 项通过 |
| Steam 跳过 Init / 原生拒绝 Init | $($v.steamFallbackChecks) / $($v.rejectedSteamInitChecks) 项通过 |
| 宏组合编译 | $($v.macroConfigurations) 组，0 C# 错误/警告 |
| 三个 Windows 构建 / 最终运行回归 | 0 编译错误、0 构建警告、0 运行警告/异常；测试进程正常退出 |
| 资源锁定 | 原图六格 + 六张已注册运行贴图完全不变；8 个默认身体部件及 $($art.untouchedArchivedPngs) 张胖橘资产/原图哈希不变 |
| xLua 与方法 | $($v.unchangedGeneratedBindings) 个 Gen 文件 SHA256 未动；$($v.preservedPublicSignatures) 个受影响文件内既有公开方法签名保留 |
| 受测热循环 | 预热后狂奔/三层残影/速度线/烟尘 500 次、呼吸 500 次均 0 B 托管分配 |

Builtin 与 URP 17.3 SDK 实际 GPU Pass 读回：残影颜色强度随 alpha 从 64 降到 20；残影不写动物 Stencil（墨迹变化 0 像素），身体/涂鸦对照 2160 像素有效。没有把残影当成动物轮廓模板。主工程没有迁移 URP；SDK 头文件仅用于临时隔离验证，测试后恢复 Packages。0 B 指受测组件热循环，不代表整个 Unity 引擎所有模块的总分配。

## 原画、提示词与重切

- 内置工具模式：image_gen；未使用 CLI 或 OpenAI API fallback。
- 默认源头图：ArtReferences/Cat/Cat_Cel_HeadExpressions_8_v1.png。
- 新猫团源图：ArtReferences/Cat/Cat_RestBall_v1.png；透明结果 Assets/GameAssets/Paper/CommercialCat/Cat_RestBall.png。
- 完整两条提示词：ArtReferences/Cat/Generation_Prompts_FinalWildSprintRest_20261208.txt。
- 原始生成候选及此前头图：ArtReferences/Cat/Edits/。合成审计 Cat_FinalExpressionEditAudit.json，另外六格像素变化为 0。
- 常规重切：ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin。只有显式点 Apply Two Final Generated Face Edits 才重新合成历史两格候选。

## Inspector 与五分钟手测

CatCombatTuning.asset：SprintLegFrequency、SprintForelegAngle / SprintHindlegAngle、SprintBodyLean / SprintBodyLowering、AfterimageInterval / Lifetime / Spacing / Alpha、SpeedLineLength、RestBallBreathFrequency / Amount。CommercialCatParts / CommercialCatFatParts：RestBallTexture / Size / BottomUV。所有新字段只控制表现；旧 WheelRadius / WheelSpinSpeed 为兼容保留，不再创建圆轮。

1. 实验室点「猫脸·欠揍街头野猫」「鲜红激光靶环瞳」，再检查其他六表情保持原样。
2. 点「极速四腿狂奔残影→急刹白烟」，用 0.5x 看四腿交替、头在前爪前方、三层透明猫影与两条水平线，无车轮。
3. 点「蜷缩毛球猫团子」，或 E 坐椅子，从椅子正面看尾巴盘身和呼吸；移动/E 起身、受击、淘汰坐休息台均检查无西瓜且恢复正确。
4. 同版本双开 Host / Join 127.0.0.1，两端看实际激光、冲刺、坐椅和受击同步；保持一端胖橘，三轮后领奖台与回大厅正常。
5. 拿折凳/榴莲/搋子检查直立锁肩；泼颜料后切 Demo 检查清空，猫团子也可正常留痕。详细操作见 docs/CAT_FINAL_WILD_SPRINT_REST.md。

## 发布与目录纪律

最新好友包：Builds/SteamFriendsTest-480.zip（AppID 480 与匹配 steam_api64.dll），SHA256：$($p.zipHash)。$($v.buildFiles) 个构建文件已核对哈希。主 Editor 保持运行：$($cleanup.mainEditorStillRunning)；唯一临时目录已删除：$($cleanup.temporaryProjectRemoved)；Builds 旧 before 备份数：$($cleanup.buildBackupCount)。本次保留的映射诊断文件数：$(@($cleanup.retainedMappedFiles).Count)。

## 新增/修改文件清单（含资源与 meta）

共 $($source.Count) 项。通用 PartSet 新字段使 PandaLayeredParts.asset 补写默认序列化字段，没有改熊猫美术或姿态值。

| 文件 | 状态 |
|---|---|
"@;$lines.Add($text)
foreach($entry in $source|Sort-Object path){$status=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$status+' |')}
[IO.File]::WriteAllText((Join-Path $output 'REPORT.md'),($lines-join"`n"),[Text.UTF8Encoding]::new($false))
