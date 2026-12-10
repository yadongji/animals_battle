# 分层纸片底座与《魔鬼学习桌》

Unity 6000.3.29f1。默认仍为经典圆盘；`Phase1Greybox.unity` 直接 Play，按 Esc 释放鼠标后点击右上角地图按钮即可切换。Host 决定地图，Client 按快照显示，按钮只读。普通局切图会重新开局；实验室切图保留当前点播角色。

## 五分钟手测

1. **0:00–1:00 分层肚子**：打开 `ArenaAnimals > Comedy Effect Lab (角色喜剧实验室)`，进入实验室，选择大熊猫，点击「试看大熊猫分层弹簧晃肚子」。观察独立头、躯干、四肢、尾巴及表情层；移动时肚子滞后回弹，点「1s 消化 → 打嗝」时只有肚子明显鼓胀。拿折凳或举人时独立手臂跟随抓握。旧抱头、翻滚、拍扁、食物变形仍可分别点播。
2. **1:00–2:00 熏晕**：点「榴莲熏晕」。先看原有彩虹干呕，结束后约 2.2 秒脸颊凹陷发绿、蚊香眼、低头拖脚，移动速度为正常 60%；随后恢复。新状态不禁止空中攻击。
3. **2:00–3:00 桌面与机关**：点「魔鬼学习桌」。观察暖木纹、方格草稿纸、台灯、课本与尺子边界。贴墙旋转镜头，仍保持距离且遮挡墙段透明；砸墙连续弹射手感不变。点「触发书塔倒塌」看三击后沿线多人压扁，10 秒散开消失。点「吹风机空中乱斗」，用鼠鼠/熊猫对比高度，再把鼠鼠拍扁，观察扁饼干飘得更高；半空仍可挥拍和投掷。
4. **3:00–4:00 留痕与擦除**：点「泼水彩颜料」「留红叉印」，转动角色检查正反面；点「橡皮擦除」，颜料和叉印清空，躯干局部半透明 3 秒后恢复。实际局内用 E 拾取 2301 铅笔，左键两下断裂；2302 颜料管右键蓄力投掷，命中基础伤害 3；2303 橡皮擦可左键拍或右键投。实战集齐三色解锁【年度调色盘】，实验室沿用原有防刷成就规则。
5. **4:00–5:00 恢复与对照**：点「经典圆盘」确认桌面机关隐藏、地板与围墙显示恢复，旧抓扔/弹墙继续工作，再切回学习桌。打开本次自检截图 `Artifacts/study-desk-validation/full-regression/study-desk/09-palette-preserved-podium.png`，对照确认分层残躯、颜料、红叉及【年度调色盘】奖状的最终显示。

延伸实战验收：退出实验室，在学习桌打完整三轮，最后一轮给角色留下三色颜料与红叉再结算；领奖台应保留这些留痕与旧榴莲/折凳/扁饼干演出，BGM 正常进入领奖台。下方快速自检会自动快进三轮，覆盖同一条正式结算路径。

## 商用拆层美术接入

1. 将透明 PNG 导入 Unity。独立纹理使用 Texture Type = Default、Alpha Source = Input Texture Alpha、Alpha Is Transparency = On、Wrap Mode = Clamp；建议 Bilinear、Mip Maps = On，最终按平台选择压缩。也可使用 Sprite (2D and UI)，支持紧密/旋转图集 UV；每个部件的 Sprite 优先于 Texture。建议在源美术中统一绘制白边。
2. `Create > ArenaAnimals > Layered Paper Part Set` 创建配置。填写 Head、Belly、ArmL/R、LegL/R、Tail 七个身体部件和 Faces 表情集，合计八个显示节点。Position 是部件脚底轴心，Size 为米；ReferenceSize 为整套立绘参考尺寸，FacePosition/FaceSize 对齐原有双面表情。为同一动物建立不同 PartSet 即为不同皮肤。
3. 将配置拖到 `AnimalSkinProfile.LayeredParts`；沿用现有皮肤切换入口热替换。Panda 默认配置为 `Resources/PandaLayeredParts.asset`，默认皮肤为 `Resources/Skins/Default_1001.asset`。编辑同一 PartSet 的位置后，在 VisualRoot 的 LayeredPaperRig 组件上下文菜单点 **Apply Layered Part Set Preview** 刷新。初始化只生成缺失资源，不覆盖手动配置或 PNG。

## 参数位置

| 内容 | 位置与参数 |
|---|---|
| 二阶弹簧肚子 | `Resources/PandaLayeredParts.asset`：BellySpringFrequency、BellyDamping、BellyWalkLag、DigestionInflation；所有部件 Position/Size、FacePosition/FaceSize |
| 熏晕后虚弱 | `LuaScripts/Combat/StudyDeskRules.lua` 的 ActionId 13：SpeedMultiplier = .6、SpeedDuration = 2.2；C# 只执行 Lua 输出 |
| 书塔/风口 | `Resources/StudyDeskTuning.asset`：TowerHits/Height/Width/FallDuration/Lifetime、VentRadius/Height/UpSpeed/Acceleration/PancakeMultiplier |
| 地图与刷新 | `ConfigData/Datas/arena_maps.json`：4005；UI/快照 mapId 1，经典 mapId 0 对应 4000；改表后运行 `Tools/GenerateConfigs.ps1` |
| 三件道具 | `ConfigData/Datas/items.json`：2301/2302/2303；`Resources/PaperItemVisualCatalog.asset` 贴图与尺寸 |
| 美术资源 | `Resources/StudyDeskPresentationResources.asset`：红叉、颜料、木纹、方格纸、书脊、弱化表情、共享擦除材质 |
| 留痕与擦除 | `PaperStainOverlayComp`：4 位遮罩（红叉/青/洋红/黄），本轮角色销毁时重置；橡皮擦 3s 在 Lua 事件中发起 |

## 架构与回归

新道具和书塔状态统一经过 DamagePipeline，规则分派位于 StudyDeskRules.lua，复用已有 AnimalEffects.Action/Cue 的 Wrap。C# 只保留物理、组件时钟、渲染与事件/快照桥。新增快照同步地图、书塔、颜料遮罩、擦除剩余时间和虚弱剩余时间；Client 不运行风口力、书塔命中或伤害。分层与留痕共用材质和属性块，不改角色 Rigidbody/Collider，也不改变全局时间。

`Tools/Run-Overnight-Validation.ps1 -Only study-desk -RunName 自定义唯一目录名` 可运行新自检；省略 Only 运行完整回归。`Tools/Verify-StudyDesk-SourcePolicy.ps1` 检查 Wrap、既有 API、围墙/撞墙/抓扔核心和原配置记录保持不变。完整修改清单和运行证据发布到 `Artifacts/study-desk-validation/`。
