# 哈基米 · 刨猫砂

1004 进入榴莲臭气圈不再掉血或被旧 Stun 循环锁住，而是面向臭源，蹲下连续刨砂 1.5 秒。直接被榴莲命中仍按原始物理伤害结算（1.0 倍，移除旧 1.6 倍毒伤及额外眩晕），随后诱发刨砂。该动作不显示状态文字，使用专注嫌弃脸、身体急促前倾摆动、向后扬砂与沙沙声表现。

## Play 验收

1. 打开 `Assets/Scenes/Phase1Greybox.unity`，Play 后打开 `ArenaAnimals/Comedy Effect Lab (角色喜剧实验室)`，进入实验室，点 **哈基米·狂刨猫砂 (1.5s)**。按钮会自动切猫、生成真实臭气圈；观察 1.5 秒蹲下刨砂，圈消失后原地留一个无碰撞土包，约 3 秒消退。
2. 右侧选 **CatBuryLitter**，点 **同台并排对比 (A/B/C)**；三只猫同时展示沙粒、沙尘和扬砂弧线候选。可拖入 CustomPrefab，调整挂点、偏移、Scale、Duration，试播后保存正式候选。游戏内会复用预热对象，不逐帧创建特效或材质。
3. 回到正常对局，猫在臭气圈内刨砂时无法自由移动或攻击，但可被 E 抓起，仍按原 1 秒窗口右键扔出。普通物理命中、击飞、抓起等立即取消刨砂，不生成土包；不会清除真正攻击施加的 Stun / Thrown 或改变弹射冲量。同一个臭气圈一生只对同一只猫诱发一次，比至少 5 秒免疫更严格，避免被打断后马上重锁。另一圈可重新诱发。
4. 用榴莲直接砸猫：保留正常扣血、红闪、物理击退，并开始刨砂；刨砂期间再受榴莲实体或其他攻击命中只打断，不立即重开。最新榴莲规则已将实体与气圈分开：鼠鼠进气圈回血，屎壳郎进气圈无 CD 连推；实体命中都正常受伤，见 [3D 榴莲说明](DURIAN_AND_BROKEN_CHAIR.md)。实验室退出后恢复 1.0 倍速度和正常对局。

## Inspector 参数

| 位置 | 字段与默认值 |
| --- | --- |
| `Assets/Resources/P0BGameplayTuning.asset` | `CatBuryDuration = 1.5`，`CatLitterMoundDuration = 3` |
| 角色 VisualRoot 内 `PaperBillboardVisual` | `BuryCrouchY = 0.72`，`BuryForwardLean = 22`，`BuryPawFrequency = 14`，`BuryRockAngle = 7` |
| `Assets/Resources/ComedyVfxCatalog.asset` → `CatBuryLitter` | `Candidates[0..2]` 的 Prefab / AttachPoint / LocalOffset / Scale / Duration；`ActiveIndex` 选择正式方案 |
| 猫的 `FaceExpressionSet` | 新增 `BuryLitter` 表情槽，空槽安全回退 Normal；默认配置已填专注嫌弃脸 |

外置音频放在 `Assets/StreamingAssets/VoicePacks/cat/bury_*.wav/.ogg/.mp3`。F9 重载后优先播放；没有外置资源时播放内置节奏摩擦声。动作结束或中断立即停止。复用现有可靠 AbilityReaction 事件同步开始、中断、完成；客户端只播放代理动作、特效和声音，不执行气圈清除或伤害结算。

## 检查与变更记录

运行 `Tools/Run-CatBury-Validation.ps1` 执行新专项及所有历史套件；`-Only cat-bury` 单跑新专项。`Tools/Verify-CatBury-SourcePolicy.ps1` 核对原有 Wrap、公开签名、相机 / 围墙源文件、场景物理与 Lua 打包副本。`Tools/Verify-CatBury-MacroCompile.ps1` 验证关闭 xLua，追加 `-NoPlugins` 验证同时关闭 xLua / Mirror。

结果及截图在 `Artifacts/cat-bury-validation/`，逐项修改清单在 `changed-files.txt`。原文件备份在 `Artifacts/cat-bury-backup`，原 Windows / MultiplayerTest 构建保留为 `Builds/Windows-before-cat-bury` 和 `Builds/MultiplayerTest-before-cat-bury`。

完整回归 17 套、868 项全通过，运行时 Warning / Error 为 0。新增专项 37 项，覆盖真实气圈、1.5 秒完成、攻击 / 击飞 / 抓起中断、至少 5 秒不重触发、土包回收、实体与气体伤害区别、客户端可靠事件接收、实验室 A/B/C 与退出恢复；预热后 250 次新增动作 / 纸片 / 沙尘循环实测 0 托管字节。物理围墙和相机源文件完整不变，54 个 Wrap、119 个既有公开方法签名保持。联机检查范围是测试 EXE 和客户端事件消费，不代表双进程 KCP 对战实测。

Windows 与 MultiplayerTest 构建均成功、C# 编译错误为 0，两个 EXE 的运行时程序集 SHA256 一致；联机测试 EXE 另跑 37 项新专项全通过、无运行时警告或错误。关闭 xLua、同时关闭 xLua / Mirror 的两条编译路径通过；实验室窗口创建与候选 ActiveIndex 保存 / 重导入 / 还原检查通过。
