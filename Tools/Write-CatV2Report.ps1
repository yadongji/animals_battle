param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop'
$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$dir=Join-Path $MainRoot 'Artifacts/cat-v2-stencil-20261208'
$cp=Join-Path $dir 'checkpoint'
$v=Get-Content -LiteralPath (Join-Path $cp 'verification-overview.json') -Raw|ConvertFrom-Json
$publication=Get-Content -LiteralPath (Join-Path $cp 'published-integrity.json') -Raw|ConvertFrom-Json
$cleanup=Get-Content -LiteralPath (Join-Path $dir 'cleanup.json') -Raw|ConvertFrom-Json
if(-not$v.passed-or-not$publication.passed-or-not$cleanup.passed-or-not$cleanup.temporaryProjectRemoved){throw 'Write the completion report only after validation, publication and cleanup'}
$source=@(Get-Content -LiteralPath (Join-Path $cp 'source-manifest.json') -Raw|ConvertFrom-Json)
$regression=@(Get-Content -LiteralPath (Join-Path $cp 'regression/summary.json') -Raw|ConvertFrom-Json)
$specific=$regression|Where-Object suite -eq 'cat-v2-stencil'
$zip=Get-Item -LiteralPath (Join-Path $MainRoot 'Builds/SteamFriendsTest-480.zip')
$lines=[Collections.Generic.List[string]]::new()
$text=@"
# 哈基米 v2 商用封板与 GPU 轮廓涂鸦验收

完成时间：$([DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('yyyy-MM-dd HH:mm:ss zzz'))。

已发布到 E:\大乱斗。默认身体正式使用 Cat_Cel_CharacterSheet_v2.png，8 表情头使用既有 v1；胖橘归档保留为独立「大橘为重」皮肤。未修改原始定稿图、战斗数值、围墙弹性、输入协议或预生成 xLua Wrap。

## 完成内容

1. 离线重切 8 身体部件与双耳对齐的 8 全头表情，完整保留白边。裁切检查拒绝碰到 ROI 边界的部件，防止截断圆润接缝；Default_1004 继续绑定原 GUID 的 CommercialCatParts，无需重新拖配置。
2. 瘦/胖猫统一 +X 朝右、Flip 0° 朝右/180° 朝左；头/前肢位于 +X，尾/后腿位于 -X。直立时头、肚子、锁定双肩、左右后脚和尾根同步混合，折凳/榴莲/搋子举起后不脱节。保留慢步、风火轮、急刹、1.2 秒得逞坏笑及 180 币胖橘皮肤的联机/领奖台路径。
3. PaperStandee 主 Pass alpha clip 后写模板最低位 Ref 1。新透明 StainStencil 材质使用 Equal、LEqual、Offset，并额外采样所属部件 alpha 防止借用其他动物的模板。涂鸦网格与身体严格共面，UV 旋转墨迹而不旋转轮廓，前后面门控防止重复混色。分层 Head/Belly、旧单纸片及独立脸部均复用缓存层；领奖台复制同样裁切。原橡皮擦擦除机制保留。
4. 每次实验室 Demo 清除所有预览角色旧 StainMask。修复旧 StudyDesk 涂鸦 28..32 与猫技能事件冲突，Lua 改发独立可靠表现编号 128..132，未改 Mirror 协议或 xLua 绑定。

## 验证结果

| 项目 | 最终结果 |
|---|---|
| 单机回归 | $($v.regressionSuites) 套 / $($v.regressionChecks) 项，全部通过 |
| 新猫 v2 / Stencil 专项 | $($specific.checks) 项通过，五动物正常/压扁/斜视、猫左右翻面/直立、其他模板物体干扰、领奖台 GPU 读回均无轮廓外变化像素 |
| 真实 KCP 猫皮肤/机动/涂鸦 | $($v.kcpCatChecks) 项通过 |
| 真实 KCP 大厅与重开 | $($v.kcpLobbyChecks) 项通过 |
| 真实 KCP 战斗 | $($v.kcpBattleChecks) 项通过 |
| Steam 跳过初始化回退 | $($v.steamFallbackChecks) 项通过 |
| Steam 原生拒绝初始化回退 | $($v.rejectedSteamInitChecks) 项通过 |
| 宏组合编译 | $($v.macroConfigurations) 组通过，无 C# 编译警告/错误 |
| Windows / MultiplayerTest / SteamFriendsTest | 三个构建均 0 错误、0 警告 |
| 最终运行回归 | 0 警告、0 异常，进程正常退出 |
| 受测热路径 | 预热后骨架 + 活跃涂鸦连续 500 次更新，托管分配 0 B；既有各专项继续检查对应表现热路径 |
| xLua / 方法兼容 | $($v.unchangedGeneratedBindings) 个 Gen 文件哈希不变，$($v.preservedPublicSignatures) 个受影响文件内既有公开方法签名保留 |

Shader 专项实际执行 Built-in 与 URP 17.3 SDK 主 Pass，各绘制 2160 个墨迹像素、轮廓外变化 0。证据含最终 Shader 源文件哈希。URP 测试使用本机 Unity 安装器附带的原始 HLSL，仅在临时项目构造 Shader 头文件验证环境，验证后移除并恢复 Packages；主工程保持 Built-in，没有进行整项目 URP 迁移。热路径 0 B 指受测组件循环，不代表 Unity 全引擎所有模块的总分配。

### 图形接口兼容记录

本机 GTX 1050 Ti / 驱动 32.0.15.8180 的 D3D12 路径在断言完成后的原生退出清理阶段发生异常/停滞；同一程序强制 D3D11 正常退出。未把该 D3D12 结果记为通过。三种 Windows 构建入口统一采用 D3D11 首选、D3D12 次选，并在打包后恢复 Editor 原图形设置。最终全量回归验证的是发布包默认 D3D11。失败记录与对比实验在 diagnostics 中保留。

## 五分钟手测与 Inspector

1. Phase1Greybox 点 Play 选哈基米，左右走确认头在行进方向；持续移动约 0.45 秒出现风火轮，急停/转向超过 85° 看约 0.26 秒白烟滑行；猫拳命中和蹬脸落地看小虎牙坏笑。
2. E 拿折凳/榴莲/搋子：直立时后脚在腹下、尾根贴臀、双肩不脱节。右键投出后恢复四脚。衣帽间用 180 摸鱼币解锁「大橘为重」，或在实验室免费点播胖橘预览。
3. 实验室点泼颜料/红叉，再切任意 Demo 确认清空；五动物翻面、压扁、持物直立时涂鸦不伸出轮廓。三轮后看领奖台保留皮肤与最后留痕。
4. 两端使用本次同版本包，KCP Host + Join 127.0.0.1，双方选猫、一端用胖橘；局中换肤、风火轮、滑行、坏笑、涂鸦同步；三轮后回大厅不断线。
5. CommercialCatParts / CommercialCatFatParts：调 Head/Belly/四肢 Position、Size、UprightLegL/RPosition、UprightTailPosition/Scale。CatCombatTuning：FastGearDelay、FastSpeedMultiplier、RunTurnAngle、RunSkidDuration、SmugDuration、WheelRadius/SpinSpeed/SmokeInterval；StudyDeskPresentationResources 的 StainStencilMaterial 为共享涂鸦材质。完整说明见 docs/CAT_V2_STENCIL.md。

## 最新好友包与磁盘清理

- 包：Builds/SteamFriendsTest-480.zip，$([Math]::Round($zip.Length/1MB,2)) MiB，含 AppID 480 和匹配 steam_api64.dll。
- SHA256：$($publication.zipHash)
- 发布文件均已逐项核对哈希；直接覆盖最新三个构建及 ZIP，不生成旧包备份。
- 唯一临时目录 E:\大乱斗-validation-tmp 已删除：$($cleanup.temporaryProjectRemoved)。此前任务遗留的嵌套验证副本已清理：$($cleanup.previousCloneRemoved)。旧 Builds/*-before-* 已清理 $(@($cleanup.removedOldBuildBackups).Count) 项。
- 用户主 Unity Editor 保持运行：$($cleanup.mainEditorStillRunning)。未强杀主 Editor，未改全局战斗时间缩放。

## 新增/修改文件完整清单

以下 $($source.Count) 项包含资源及 Unity meta。PandaLayeredParts 仅由新通用直立字段触发序列化补全，不更改熊猫姿态、美术或战斗值。

| 文件 | 状态 |
|---|---|
"@
$lines.Add($text)
foreach($entry in $source|Sort-Object path){$status=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$status+' |')}
$lines.Add("`n原始结果：checkpoint/verification-overview.json、source-policy.json、regression/summary.json、kcp-*/summary.json、shader-audit/result.json、published-integrity.json、cleanup.json。")
[IO.File]::WriteAllText((Join-Path $dir 'REPORT.md'),($lines -join "`n"),[Text.UTF8Encoding]::new($false))
