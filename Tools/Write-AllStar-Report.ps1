param([string]$MainRoot='E:\大乱斗')
$ErrorActionPreference='Stop';$task=Join-Path $MainRoot 'Artifacts/all-star-combat-20261208';$checkpoint=Join-Path $task 'checkpoint';$v=Get-Content (Join-Path $checkpoint 'overview.json') -Raw|ConvertFrom-Json;$cleanup=Get-Content (Join-Path $task 'cleanup.json') -Raw|ConvertFrom-Json;$files=@(Get-Content (Join-Path $checkpoint 'source-manifest.json') -Raw|ConvertFrom-Json)
$text=@"
# 全明星五角色战斗验收

已完成正式名单：1001 黑帮大熊猫、1002 嘴硬柴柴、1003 冰河松鼠、1004 圆头耄耋、1005 篮球鸡哥。配置源、Resources/Lua生成表、大厅、HUD、图鉴同步更新。

柴柴3秒1.35倍充气、伤害/击退增益与霸体、漏气和CD、重击嘴硬笑、E/攻击拆椅、Lua竹笋0.5秒火箭均接入房主权威。旧Beetle/Seagull类名与公开签名保留，不改生成Wrap。松鼠食物与栗子囤货硬上限5，同物不刷层，重击撒出物理拾取物，致死击杀前在圆盘实际受击点撒出；分层头与单卡网格均支持腮帮膨胀。

鸡哥拒拿所有非篮球IWeaponItem并踢开；补齐通用配置武器接口。2005源配置正式改为篮球；召球、暴扣、铁山靠、三连弹跳砸头及落盘销毁完整同步。角色基础缩放与临时充气分别同步，家具报废状态/位置支持迟加入恢复。身体倾角走root、头尾肩绑定Belly，双肩最终约束，领奖台保留整体倾角。

## 验收

- $($v.runtimeSuites)套完整回归，共$($v.runtimeChecks)项通过；编译0 Error/0 Warning，运行0 Warning，完整退出日志0异常。
- 真实KCP五组共$($v.kcpChecks)项通过：
"@
foreach($entry in $v.kcp){$text+='- '+$entry.suite+'：'+$entry.checks+"项。`n"}
$text+=@"

- Steam无初始化/初始化失败回退各27项通过，7组宏编译全通过。真实Steam跨网仍需两台不同账号电脑，以上不替代好友跨网实测。
- 原生xLua LuaFunction实测通过：新配置武器的继承属性访问及AddBonusDurability调用正常，无需重生成Wrap。
- 新增骨骼/计时器/腮帮网格及纯客户端表现预热后500次循环0 B托管分配；不表示Unity引擎和所有离散事件整体零分配。
- 54个Assets/XLua/Gen文件SHA256不变，$($v.preservedPublicSignatures)个原公开方法签名保留；围墙碰撞/弹性/反弹参数原样，未增加全局Time.timeScale写入。
- 原始美术PNG/JPG未改写；保留胖橘套件与熊猫素材。当前默认猫使用主工程现有美术初始化器提供的套件，不重新生图。

## 体验与参数

详细五分钟手测、Inspector参数和网络契约见docs/ALL_STAR_COMBAT.md。重点测试：两人同选柴柴独立充气、吃竹笋撞墙、拆毁摸鱼椅；松鼠囤食挨打撒栗子与客户端蹦跳；鸡哥拒拿折凳/铅笔/橡皮/搋子、暴扣/三连弹/铁山靠；三轮打完不断线回大厅。

## 发布

已覆盖最新Builds/SteamFriendsTest-480.zip，包含AppID480和steam_api64.dll。SHA256：$($v.zipSha256)。核对$($v.buildFiles)个构建文件。未新增源码或构建备份；验证目录已删除：$($cleanup.temporaryProjectRemoved)；残留验证目录：$($cleanup.residualValidationDirectories)；主Editor保持运行：$($cleanup.mainEditorStillRunning)。

## 修改/新增文件

共$($files.Count)项；完整SHA256见checkpoint/source-manifest.json。

| 文件 | 类型 |
|---|---|
"@
foreach($file in $files|Sort-Object path){$kind=if($file.existed){'修改'}else{'新增'};$text+="`n| "+$file.path+' | '+$kind+' |'}
[IO.File]::WriteAllText((Join-Path $task 'REPORT.md'),$text,[Text.UTF8Encoding]::new($false))
