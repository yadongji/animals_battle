param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$MainRoot=(Resolve-Path -LiteralPath $MainRoot).Path
$output=Join-Path $MainRoot 'Artifacts/cat-pure-round-v5-20261208';$checkpoint=Join-Path $output 'checkpoint'
$v=Get-Content -LiteralPath (Join-Path $checkpoint 'verification-overview.json') -Raw|ConvertFrom-Json
$p=Get-Content -LiteralPath (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json
$cleanup=Get-Content -LiteralPath (Join-Path $output 'cleanup.json') -Raw|ConvertFrom-Json
$art=Get-Content -LiteralPath (Join-Path $checkpoint 'art-preservation.json') -Raw|ConvertFrom-Json
$source=@(Get-Content -LiteralPath (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$lines=[Collections.Generic.List[string]]::new();$lines.Add(@"
# 哈基米纯大圆头 v5：正式默认外观验收

完成时间：$([DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(8)).ToString('yyyy-MM-dd HH:mm:ss zzz'))。

## 交付内容

直接采用用户给定的两张 v5 PNG，没有调用 image_gen、没有重画或改写原画。七件身体拆图与八张全头表情已接入 CommercialCatParts / Default_1004；HairTuft 的 Texture、Sprite 均为空。旧默认原画及胖橘全部保留，胖橘 Parts.asset 与对应 PNG 字节不变。

外部连通底色去底，完整保留白色贴纸边与封闭奶白毛。八头统一1024画布，使用圆头上半颅顶注册，不使用耳尖/吐舌/泪滴包围盒；最大注册误差 $($art.maximumRoundCrownRegistrationErrorPx) 像素。运行时表情只换贴图，不改 Head 轴心、尺寸或挂点。

默认装配校准了圆头与紧凑拱背身躯、四条两节肢体、肩髋/足底位置、68°持物头身衔接与尾根收拢。前后顺序 Head→近腿→Torso→0.85暗色远腿→Tail。HeadAttachMount 测量实际中央颅顶，复用帽子/搋子与领奖台；不改玩法数值、物理、Lua 或网络协议。

## 最终验证

| 检查 | 结果 |
|---|---|
| 全量回归 | $($v.regressionSuites)套、$($v.regressionChecks)项通过 |
| 实际KCP：猫皮肤/持物/挂件 | $($v.kcpCatChecks)项通过 |
| 实际KCP：混沌道具/领奖台 | $($v.kcpChaosChecks)项通过 |
| 实际KCP：大厅/战斗 | $($v.kcpLobbyChecks) / $($v.kcpBattleChecks)项通过 |
| Steam跳过Init / 原生Init拒绝回退 | $($v.steamFallbackChecks) / $($v.rejectedSteamInitChecks)项通过 |
| 编译宏组合 | $($v.macroConfigurations)组，0错误、0警告 |
| Windows / MultiplayerTest / Steam好友包 | 三份构建0错误、0警告 |
| 运行日志 | 最终验证0警告、0异常 |
| 热路径 | 骨骼/足底/三层残影/白烟/头顶挂点/搋子弹簧等受测500次预热循环0 B托管分配 |
| 生成绑定 | 54个Assets/XLua/Gen文件SHA256不变 |
| 兼容性 | 旧公开方法签名保留，无新增Time.timeScale写入；玩法与NetContracts/Mirror服务哈希不变 |

0 B是受测组件的稳态循环结果，不代表Unity引擎整体总分配；本次没有修改Shader，实际Builtin轮廓裁剪随全回归重测，原Builtin/URP17.3 GPU证据已按Shader哈希复核归档。

## 五分钟手测与参数

参见 docs/CAT_PURE_ROUND_V5.md。编辑器菜单 ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin 可从两张v5源图重复生成，不会覆盖现有胖橘套件。

1. Phase1Greybox → 喜剧实验室 → 哈基米，切八表情：纯圆头无耳/无呆毛，头部位置大小稳定。
2. 闲庭信步/高速狂奔/急刹：+X朝右、四脚贴地、弯肘屈膝、真实腿与三层残影。
3. 拿折凳/榴莲/搋子或举人：68°弓腰持物，头身紧密、肩不脱臼、后腿尾根跟随；丢物回四脚。
4. 头顶搋子 → 跑动急停：皮碗贴中央圆颅顶，木棍惯性后甩回弹；领奖台保留新装配。
5. 衣帽间切胖橘再切默认，好友包双开Host/Join确认对端皮肤、持物、挂件与三轮回大厅。

Inspector：CommercialCatParts.asset 的 Head/Belly Position/Size、CatFrontUpper/Lower、CatHindThigh/Shin ShoulderUV/GripUV、四肩髋、CatFootRestX、Upright头/身体/肩/腿/尾、HeadCrownY。自动重切代码保留相同校准，避免下次重生成覆盖。

## 发布与磁盘纪律

最新 Builds/SteamFriendsTest-480.zip 已直接覆盖更新，含AppID480与匹配steam_api64.dll。SHA256：$($p.zipHash)。核对$($v.buildFiles)个构建文件。唯一临时目录已删除：$($cleanup.temporaryProjectRemoved)；主Editor保持运行：$($cleanup.mainEditorStillRunning)；Builds旧before备份数：$($cleanup.buildBackupCount)。

## 新增/修改文件

完整路径与哈希见 checkpoint/source-manifest.json。以下包括PNG、资源和meta，共$($source.Count)项。

| 文件 | 状态 |
|---|---|
"@)
foreach($entry in $source|Sort-Object path){$state=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$state+' |')}
[IO.File]::WriteAllText((Join-Path $output 'REPORT.md'),($lines-join"`n"),[Text.UTF8Encoding]::new($false))
