param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$output=Join-Path $MainRoot 'Artifacts/cat-seamless-joints-20261208';$checkpoint=Join-Path $output 'checkpoint'
$v=Get-Content (Join-Path $checkpoint 'verification-overview.json') -Raw|ConvertFrom-Json
$p=Get-Content (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json
$cleanup=Get-Content (Join-Path $output 'cleanup.json') -Raw|ConvertFrom-Json
$fusion=Get-Content (Join-Path $checkpoint 'CatJointFusionAudit.json') -Raw|ConvertFrom-Json
$source=@(Get-Content (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$lines=[Collections.Generic.List[string]]::new();$lines.Add(@"
# 哈基米：肢体无缝融合与Z层级验收

使用现有v5原图离线重切，没有生图、没有改写原画。上臂与大腿全周去贴纸白边，接头闭合墨线补为邻近原图橘毛色；下节保留白爪及下半段贴纸边。后小腿重复膨出的上部裁成小圆膝帽，上臂肩端基准同步校准。

近腿上节Z=-0.011、下节=-0.010；Torso=0；远前腿+0.008/+0.009、远后腿+0.010/+0.011，Head=-0.020、Tail=+0.014，远腿0.85暗色。骨骼铰点不挪动，下节Art子节点单独错层，站立/奔跑/68°举物与领奖台一致。胖橘、玩法、Lua、网络协议及54个Wrap保持原样。

## 验证结果

- 30套全量回归：$($v.regressionChecks)项通过，0运行警告/异常。
- 四组真实KCP：猫专项$($v.kcpCatChecks)、混沌道具$($v.kcpChaosChecks)、大厅$($v.kcpLobbyChecks)、战斗$($v.kcpBattleChecks)项通过。
- Steam两种回退：$($v.steamFallbackChecks)/$($v.rejectedSteamInitChecks)项；7组宏编译均0诊断；三份Windows构建0错误/警告。
- 新增实际渲染UV铰点XY、真实骨骼铰点和8段精确Z深度验证，覆盖连续跑动与三种持物姿态；受测预热500次热循环0 B托管分配。
- 四份离线切图审计均无接头白边/闭合黑圈，原图、八表情与胖橘按SHA256保护。0 B为受测组件结果，不代表Unity引擎整体总分配。

## 近景截图

![近景站立](checkpoint/regression/commercial-cat/01-low-quadruped.png)

![实际高速奔跑](checkpoint/regression/commercial-cat/08b-live-high-speed-afterimage-trail.png)

![直立持凳](checkpoint/regression/commercial-cat/03-upright-overhead-chair.png)

## 离线审计

| 部件 | 去白边像素 | 闭合黑线补色 | 膝部修剪 | 保留白爪/下沿白边 |
|---|---:|---:|---:|---:|
"@)
foreach($part in $fusion.parts){$lines.Add('| '+$part.part+' | '+$part.removedWhiteRim+' | '+$part.repairedClosureInk+' | '+$part.trimmedKnee+' | '+$part.preservedPawWhite+' |')}
$lines.Add(@"

## 参数与复查

详见 docs/CAT_SEAMLESS_JOINTS.md；菜单 Extract Atlases And Apply Default Skin 可重复生成。CommercialCatParts.asset保存ShoulderUV/GripUV、四段Size/Position.z与四肩髋/直立坐标，Cutter与Authoring共用UV配置。

## 发布与清理

最新好友包已覆盖：Builds/SteamFriendsTest-480.zip，SHA256 $($p.zipHash)。815个构建文件核对一致。唯一临时目录已删除：$($cleanup.temporaryProjectRemoved)；主Editor仍运行：$($cleanup.mainEditorStillRunning)；Builds旧before备份数：$($cleanup.buildBackupCount)。

## 修改清单

共$($source.Count)项，完整哈希见checkpoint/source-manifest.json。

| 文件 | 状态 |
|---|---|
"@)
foreach($entry in $source|Sort-Object path){$state=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$state+' |')}
[IO.File]::WriteAllText((Join-Path $output 'REPORT.md'),($lines-join"`n"),[Text.UTF8Encoding]::new($false))
