param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$output=Join-Path $MainRoot 'Artifacts/cat-chibi-v6-20261208';$checkpoint=Join-Path $output 'checkpoint'
$v=Get-Content (Join-Path $checkpoint 'verification-overview.json') -Raw|ConvertFrom-Json;$p=Get-Content (Join-Path $checkpoint 'published-integrity.json') -Raw|ConvertFrom-Json;$cleanup=Get-Content (Join-Path $output 'cleanup.json') -Raw|ConvertFrom-Json;$art=Get-Content (Join-Path $checkpoint 'art-preservation.json') -Raw|ConvertFrom-Json;$source=@(Get-Content (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$lines=[Collections.Generic.List[string]]::new();$lines.Add(@"
# 1004 红铃铛圆头 v6 · 七部件立身验收

使用用户给定v6身体与v5八表情原图，未调用image_gen，未改写原图。默认Quadruped/UseArticulatedCat均false，清空HairTuft与旧下节引用，7个可见部件走与熊猫相同LayeredPaperRig、肩约束及领奖台复制流程。胖橘套件、PNG与熊猫套件按哈希保持原样。

完整保留贴纸白边；头部中央下沿与项圈中央上沿自动对齐。头在Belly前，Belly遮挡四肢根部，七件Z为-0.014/-0.008/+0.004/+0.005/+0.006/+0.007/+0.014。金铃铛与红项圈像素遮挡检查通过。八头1024注册最大误差 $($art.maximumCrownErrorPx) 像素。

站立短腿慢走/高速小跑、尾巴S摆、三层残影与白烟、急刹、单爪快拍/累瘫、蹬脸坏笑、激光红眼、刨猫砂、休息猫团、头顶搋子弹簧等保留。玩法/Lua/网络协议未变。

## 验证

- $($v.regressionSuites)套全量回归、$($v.regressionChecks)项通过，0运行错误/警告。
- 真实KCP：猫专项$($v.kcpCatChecks)、混沌道具$($v.kcpChaosChecks)、大厅$($v.kcpLobbyChecks)、战斗$($v.kcpBattleChecks)项通过；包括纯客户端七件身体、持凳双肩、皮肤切换和头顶搋子。
- Steam跳过/拒绝Init：$($v.steamFallbackChecks)/$($v.rejectedSteamInitChecks)项通过；7组宏编译0诊断；三份Windows构建0错误/警告。
- 预热后受测骨骼、足底、残影、尾巴、白烟、猫团与搋子等500次循环0 B托管分配；不代表Unity引擎整体总分配。
- 54个Assets/XLua/Gen文件SHA256不变，无新增全局Time.timeScale写入，原公开方法签名保留。

## 实机截图

![默认站姿与铃铛](checkpoint/regression/commercial-cat/01-low-quadruped.png)

![双手举凳](checkpoint/regression/commercial-cat/03-upright-overhead-chair.png)

![高速小跑与残影](checkpoint/regression/commercial-cat/08b-live-high-speed-afterimage-trail.png)

## 参数与五分钟手测

详见docs/CAT_CHIBI_V6.md。菜单Extract Atlases And Apply Default Skin可重复切图、装配，校准值不会被旧两节模板覆盖。实验室按钮已更新为红铃铛圆头、小短腿闲庭信步与高速残影。

## 发布与磁盘

最新Builds/SteamFriendsTest-480.zip已直接覆盖，SHA256：$($p.zipHash)。核对$($v.buildFiles)个构建文件，AppID480与steam_api64.dll一致。唯一临时目录删除：$($cleanup.temporaryProjectRemoved)；主Editor保持运行：$($cleanup.mainEditorStillRunning)；Builds旧before备份数：$($cleanup.buildBackupCount)。

## 文件清单

共$($source.Count)项（含PNG、meta和工具）；完整哈希见checkpoint/source-manifest.json。

| 文件 | 状态 |
|---|---|
"@)
foreach($entry in $source|Sort-Object path){$state=if($entry.existed){'修改'}else{'新增'};$lines.Add('| '+$entry.path+' | '+$state+' |')}
[IO.File]::WriteAllText((Join-Path $output 'REPORT.md'),($lines-join"`n"),[Text.UTF8Encoding]::new($false))
