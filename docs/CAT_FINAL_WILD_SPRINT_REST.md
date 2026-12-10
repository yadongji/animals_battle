# 哈基米表现封板：街头野猫、红眼、狂奔残影与蜷缩猫团

只改 1004 外观表现和对应验证，不修改战斗数值、输入、体力、肉鸽、1 秒抓扔或网络协议。默认身体继续使用 v2；胖橘归档原图和全部 16 张旧贴图保留。

## 美术来源与重切

使用内置 image_gen 精修默认 8 格头图的 Normal / LaserHypnosis 两格，并生成 `ArtReferences/Cat/Cat_RestBall_v1.png`。提示词记录：`ArtReferences/Cat/Generation_Prompts_FinalWildSprintRest_20261208.txt`；原始生成候选及此前头图保存在同目录 `Edits/`。离线合成只接回两格内部的表情区域，宽羽化边缘保留原头型、双耳坐标及白边；另外六格原始像素与六张导出 PNG 均检查完全不变。

正常重切仍执行 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin`，它使用当前已定稿的头图，不会自动重套历史候选。只有明确点 `Apply Two Final Generated Face Edits` 才重做两格合成。猫团子使用相同 exterior flood keying，保留奶白口鼻和白贴纸边，透明结果为 `Assets/GameAssets/Paper/CommercialCat/Cat_RestBall.png`。

## 运行表现

- 日常全头为半眯挑衅小歪嘴；激光追逐全头为鲜红同心靶环大瞳孔。出爪坏笑、累瘫、炸毛、熏晕、抱头、扁饼干六格不重画。
- 0.45 秒提速、1.22 倍机动档和原急刹物理完全保留。高速与激光追逐时四条真实腿保持渲染，按 2.8 倍相位快速交替；身躯压低前倾。已移除原圆轮、轮廓圈和辐条几何。
- 三层预分配的八部件姿态残影留在世界空间、沿实际位移方向拖尾，快速透明淡出；两条水平速度线和旧白烟/刹痕继续复用。残影使用独立透明 Shader，不投影、不写动物模板，不影响精确涂鸦。保留旧 `WheelsVisible / WheelLegsVisible` 只读接口返回 false，内部权威 `IsWheelRunning` 继续作为既有高速状态标志，不改变联机字段。
- 坐椅子与场边观战直接显示独立猫团子、隐藏全部八个骨架图层及旧西瓜；骨架仍缓存，起身/受击下一次表现更新立即恢复。猫团子按原头顶接口刷新血条/名字/表情挂点，也可使用原模板涂鸦与橡皮擦。

## Inspector 参数

`Assets/Resources/CatCombatTuning.asset`：

- `SprintLegFrequency`（2.8）、`SprintForelegAngle`（30°）、`SprintHindlegAngle`（38°）、`SprintBodyLean`、`SprintBodyLowering`。
- `AfterimageInterval`（0.045s）、`AfterimageLifetime`（0.17s）、`AfterimageSpacing`、`AfterimageAlpha`（0.20）、`SpeedLineLength`。
- `RestBallBreathFrequency`、`RestBallBreathAmount`；旧 `WheelRadius / WheelSpinSpeed` 仅为字段兼容保留，`WheelSmokeInterval` 继续控制白烟节拍。

`CommercialCatParts.asset / CommercialCatFatParts.asset`：`RestBallTexture / RestBallSize / RestBallBottomUV`。默认头的 Z=-0.014，前肢 Z=+0.004/+0.005，奔跑肩关节锁定、臂宽不膨胀。

## 五分钟手测

1. 单人选哈基米，实验室点「猫脸·欠揍街头野猫」「猫脸·鲜红激光靶环瞳」，再看其余六表情未变。
2. 点「极速四腿狂奔残影→急刹白烟」，用 0.5x 慢放看四腿交替、前爪始终在脸后；画面没有车轮，身后三层猫影淡出并有两条水平白线。
3. 实际 E 坐摸鱼椅，或点「蜷缩毛球猫团子」，转到椅子正面观察卷尾猫团的呼吸。E/移动起身，再被攻击打断休息，均应恢复原四脚。先被淘汰坐休息席，也显示同一猫团而非西瓜。
4. 双开同版本 Host/Join，一端选默认猫、另一端胖橘，实际拿激光笔按住左键引猫；另一端看红眼与残影同步，坐椅/受击/淘汰坐席同步，无需新协议字段。
5. 用折凳/榴莲/搋子检查直立锁肩，泼颜料后换 Demo 确认旧污渍清空；完成三轮看领奖台和返回大厅。

完整测试数、文件修改清单、Shader GPU 读回与好友包哈希见 `Artifacts/cat-wild-sprint-rest-20261208/REPORT.md`。验证只使用 `E:\大乱斗-validation-tmp`，发布核对后立即删除；不创建旧构建备份。
