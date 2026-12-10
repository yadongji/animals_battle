# 哈基米 v2 封板与实时轮廓涂鸦

默认身体源图为 `ArtReferences/Cat/Cat_Cel_CharacterSheet_v2.png`；表情仍为 `Cat_Cel_HeadExpressions_8_v1.png`。胖橘归档与 180 币解锁规则保持独立。重切入口：退出 Play，执行 `ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin`。切图检查会拒绝触碰裁切边界的部件，避免截掉关节封口或白边；八张完整表情头继续按双耳配准。

## 装配规范

- 本地 +X 永远朝右；Flip 为 0° 朝右、180° 朝左。两套猫的头和前肢在 +X，后腿和尾巴在 -X。不要通过反转输入修正素材布局。
- `CommercialCatParts.asset` / `CommercialCatFatParts.asset` 的 `UprightLegLPosition`、`UprightLegRPosition` 控制直立时脚掌收拢，`UprightTailPosition` / `UprightTailScale` 控制尾巴贴回臀部。与头、躯干、锁定肩关节共用同一个直立混合进度。
- 原有 `CatCombatTuning.asset` 的 0.45 秒提速、1.22 倍高速档、85° 转向阈值、0.26 秒急刹及 1.2 秒坏笑参数保留；衣帽间、快照和领奖台继续使用既有 `CatSkinId`。

## 涂鸦渲染

动物 PaperStandee 主 Pass 在 alpha clip 后写 Stencil 的最低位（Ref/ReadMask/WriteMask = 1），不占用其他模板位。透明涂鸦共用 `PaperStainStencil.mat`，使用 Equal、LEqual、微小深度偏移与 Alpha 混合；Built-in 与 URP 各有独立兼容 Pass。

由于所有动物共用 Ref 1，单靠模板相等会借用别人的轮廓。涂鸦同时采样其所属身体部件当前贴图的 alpha，形成第二道裁切。墨迹旋转使用 UV，所属部件轮廓坐标不旋转。涂鸦与所属网格严格共面，依靠 Shader 深度偏移避免闪烁；前后面门控避免透明度重复叠加。分层角色在 Head/Belly 的 Art 下各预建前后四层，随晃肚、换脸、变形、翻面一起运动；单纸片跟随 Standee，并为前后独立表情层各保留四层。使用缓存 Mesh/MaterialPropertyBlock，不调用 Renderer.material，不因涂鸦状态切换材质。

原有橡皮擦短时擦除材质机制继续兼容。`CreateFrozen` 为领奖台按相同部件贴图与裁切材质重建留痕。每次实验室 Demo 开始前清空所有预览动物的 StainMask，避免跨演示串场。

StudyDesk 的离散表现事件使用 128=红叉、129/130/131=三色颜料、132=擦除；原 28..31 保留给猫蹬脸/累瘫/激光急刹/爪印，不再相互污染。Lua 仍负责命中规则，C# 只消费可靠事件并渲染。

## 五分钟手测

1. 单人选择哈基米，左右移动：头始终朝移动方向，连续移动约半秒出现风火轮；松手或大转向查看白烟急刹。猫拳前两掌命中、蹬脸落地后查看小虎牙坏笑。
2. E 拿折凳、榴莲或搋子：猫直立，双后脚在腹部正下方、尾根贴臀；投出后四脚重新落地。衣帽间解锁/换「大橘为重」，重复检查。
3. 实验室分别点「闲庭信步 / 风火轮急刹 / 戏耍坏笑 / 大橘为重」；先泼颜料再换任意 Demo，确认旧红叉和颜料清空。
4. 五种动物依次泼三色颜料/画红叉，再翻面、压扁、拿物直立；墨迹应紧贴身体，轮廓外无悬空色块。橡皮擦清除后检查领奖台仍按最后状态保存。
5. 同版本双开 Host/Join，双方选哈基米、一端用胖皮肤；局中换肤、急刹、坏笑与涂鸦应同步，三轮后领奖台保持外观并能不断线回大厅。

## 验证范围与目录

`CatV2StencilSmokeCheck` 检查朝向、两套皮肤三类持物的四肢/尾巴连接、锁肩、实际 GPU 读回零轮廓溢出、共享模板被其他物体写入时不串色、领奖台裁切、Demo 清理及预热 500 次热路径分配。`CatStencilShaderAudit.Verify` 可独立绘制当前可用管线 Pass；本次额外用本机 Unity 17.3 SDK 原始 HLSL 验证 URP Pass，不迁移主工程的 Built-in 管线，也不发布临时 SDK 包。

独立验证只使用 `E:\大乱斗-validation-tmp`。验证通过后覆盖最新构建、核对发布哈希并删除该临时目录；不创建 `Builds/*-before-*` 备份。结果、截图、完整文件清单保存在 `Artifacts/cat-v2-stencil-20261208/`。

本机 GTX 1050 Ti 在 D3D12 测试结束后的原生清理阶段出现退出异常，同一程序强制 D3D11 正常退出。三个 Windows 构建入口统一将 D3D11 设为包内首选、D3D12 保留为次选，并在构建结束后恢复 Editor 原图形设置。最终回归使用发布包默认 D3D11，不将 D3D12 清理异常计为通过。好友 ZIP 生成入口也直接覆盖当前 ZIP，不再积累带时间戳的旧包。
