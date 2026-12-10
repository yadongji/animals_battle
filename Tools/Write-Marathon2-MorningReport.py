"""Render the Chinese handoff from three published, verified milestone receipts."""
import argparse
import hashlib
import json
from datetime import datetime
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--project', type=Path, required=True)
project = parser.parse_args().project.resolve()
root = project / 'Artifacts/overnight-marathon-2'
data = {}
for milestone in ('M1', 'M2', 'M3'):
    directory = root / milestone
    overview = json.loads((directory / 'verification-overview.json').read_text('utf-8-sig'))
    integrity = json.loads((directory / 'published-integrity.json').read_text('utf-8-sig'))
    assert overview['passed'] and integrity['passed'], milestone
    data[milestone] = overview
package = project / 'Builds/SteamFriendsTest-480.zip'
digest = hashlib.file_digest(package.open('rb'), 'sha256').hexdigest().upper()
with (root / 'M3/build-manifest.json').open(encoding='utf-8-sig') as stream:
    manifest = json.load(stream)
assert any(e['path'] == 'Builds/SteamFriendsTest-480.zip' and e['hash'] == digest for e in manifest)
lines = [
    '# 通宵马拉松 2.0 · 晨间验收报告', '',
    f"完成时间：{datetime.now().astimezone().isoformat(timespec='seconds')}。M1 → M2 → M3 顺序完成，各阶段均先验证、备份，再发布主工程。", '',
    '工程：`E:\\大乱斗`；Unity `6000.3.29f1`。开发与构建在独立验证副本完成，没有强杀用户 Unity Editor。', '',
    '## 交付内容', '',
    '- **M1 商用哈基米**：内置 image_gen 生成两张原图及提示词记录，保留白贴纸边离线切出 8 身体部件与 8 个双耳对齐的全头表情，默认绑定 1004。四脚潜行、持物直立、揣手休息、三掌累瘫、蹬脸借力跳和激光追逐急刹均已接入。',
    '- **M1 战斗定位**：熊猫 2.35m > 哈基米 2.05m > 小动物 1.8m；猫空手 0.11s 防抖，1.2s 内三掌后累瘫 1.8s；空格在 4.1m 内蹬脸后反跳，冷却 3.5s；猫持物伤害 0.75x、投掷速度 0.85。激光笔 ID `2401`，左键按住照地，猫会追点并急转打滑。',
    '- **M2 磁力自爆气球 `2402`**：首次拿起开始 6s 引信，换手不重置；2.6m 内磁吸、电弧红闪和蜂鸣，接触或到时双向爆破。低伤害、高冲量；同冲量实测鼠鼠水平弹飞速度约熊猫四倍。',
    '- **M2 马桶搋子 `2403`**：右键砸中吸脸 2.2s；从侧/背面近战命中拖行 1s 后反向拔飞。抓人、额外受击、淘汰或超距会解除约束；吸脸可保留至领奖台。双地图稀疏道具池和实验室均已接入。',
    '- **M3 摸鱼币**：真实三轮结算按冠军 100 / 参与 50 / 奖状 30 发币，重复结算不重复入账。本地原子 JSON、独占锁、备份与有界比赛收据，无 Steam/服务器依赖。',
    '- **M3 衣帽间**：入口及联机大厅可开；纸板皇冠免费、博士帽 120、粉色蝴蝶结 150、头顶咸鱼 200。全五动物适配，血条避让，换皮后仍保留；大厅、战斗快照与残躯领奖台同步 `byte HatId`。', '',
    '## 自动化验收', '',
    '| 阶段 | 回归套数 | 回归断言 | KCP 大厅 | KCP 对战 | Steam 回退 | 宏组合 | 运行时警告 |',
    '|---|---:|---:|---:|---:|---:|---:|---:|',
]
for name, item in data.items():
    lines.append(f"| {name} | {item['regressionSuites']} | {int(item['regressionChecks'])} | {int(item['kcpLobbyChecks'])} | {int(item['kcpBattleChecks'])} | {item['steamFallbackChecks']} | {item['macroConfigurations']} | {item['runtimeWarnings']} |")
lines += [
    '', '三个 Windows 包的构建均为 Errors 0 / Warnings 0。七种宏组合：全开、Steam/Fizzy 关闭、仅 Steam、仅 Fizzy、Mirror 关闭、xLua 关闭、全部关闭，编译诊断均为 0。', '',
    'M3 另保留实际调用 Steam 初始化但初始化失败后回退 KCP 的检查，见 [初始化失败回退证据](M3/steam-init-fallback/steam-fallback-result.json)。跳过 Steam 初始化的回退路径也独立通过。', '',
    'M3 初次三个测试进程与宏编译并发时，P0-B 出现一次 Unity 原生 JobTempAlloc 寿命警告。未过滤或屏蔽日志，该轮不计通过；P0-B 独立复核 80 项零警告，随后采用串行全量回归。默认测试并发已改为 1，失败与独立复核日志保留在 [诊断目录](M3/stress-diagnostics/)。这不是宣称修复了 Unity 原生分配器；报告表格仅统计最终无警告验收轮次。宏组在完整运行前已通过，C# 源码随后保持不变，见 macro-source-proof.json。', '',
    '**绑定与物理保护**：54 个 `Assets/XLua/Gen/` 文件哈希全部保持不变；既有公开方法签名未改；未新增 CSharpCallLua 强类型委托；围墙物理源码、BoxCollider、弹性和反弹力度未改；没有新增实验室以外的全局 Time.timeScale 写入。', '',
    '**GC 计量范围**：新增猫骨骼/累瘫蒸汽、激光表现、气球红闪与电弧、吸盘位置/拖行约束/爆炸池、头饰跟随等热路径分别经预热后连续 500 次计量为 0 B。现有熊猫与领奖台 GC 断言仍通过。资源初始化、一次性切图、存档、离散结算及 UI 文本更新不属于该热路径窗口，不把它表述为整个 Unity PlayerLoop 的全帧零分配。', '',
    '证据：[M1](M1/verification-overview.json) · [M2](M2/verification-overview.json) · [M3](M3/verification-overview.json)。每阶段目录含完整日志、逐项断言、宏编译、构建清单与发布后哈希复核。', '',
    '## 资源和参数入口', '',
    '- 猫原图与提示词：`ArtReferences/Cat/`；透明切图：`Assets/GameAssets/Paper/CommercialCat/`；默认套件：`Assets/Resources/CommercialCatParts.asset`，绑定 `Default_1004.asset`。覆盖同名原图后用 Commercial Cat 的切图菜单重新提取，不需改骨骼代码。',
    '- 猫拳、累瘫、蹬脸、激光范围/转向阈值：`Assets/Resources/CatCombatTuning.asset`。攻击距离：`ArenaTuning` 的逐动物 MeleeReach，原全局字段继续作为倍率兼容旧测试。',
    '- 气球引信/磁吸/爆破和搋子吸脸/拖行/弹飞：`Assets/Resources/ChaosPropTuning.asset`。',
    '- 衣帽价格、奖励与中文文案：`Assets/LuaScripts/UI/UI_Wardrobe.lua`。币与衣帽账户：`Application.persistentDataPath/arena_wardrobe.json`；`.bak` 是上次原子替换备份。测试存档已隔离，不污染真实账户。',
    '- 实验室增加猫拳/蹬脸/激光/揣手、8 个猫脸、气球爆破、搋子吸脸/拖行及四种头饰按钮。', '',
    '## 快速手测', '',
    '1. 打开 `Phase1Greybox.unity`，切哈基米，进入喜剧实验室：循环四脚步态 → 拿折凳直立 → 三掌累瘫 → 蹬脸反跳 → 激光红点急转，确认旧熊猫老板、肉球翻滚、肚皮和呆毛仍正常。',
    '2. 实验室点气球与搋子按钮；对比熊猫/鼠鼠爆破距离。投中吸脸后观察 2.2s 解除，背面吸住后观察 1s 拖行和反向弹飞；E 抓起可立即解除拖行。',
    '3. 入口打开衣帽间，先免费佩戴皇冠；完成三轮后查看领奖台下方发币与余额，再解锁头饰。关闭并重启游戏，确认余额、所有权和佩戴保留；检查领奖台头饰贴头。', '',
    '## 两位好友 Steam 跨网实测（3 步）', '',
    '1. 两台电脑分别登录不同 Steam 账号，互为好友。双方完整解压最新 `Builds/SteamFriendsTest-480.zip`，保留 exe 同级 `steam_appid.txt`（480）和 `steam_api64.dll`，从解压目录运行 exe。',
    '2. 房主把建房传输切到 **Steam 好友 P2P** 后创建房间，点 **邀请 Steam 好友**。好友在 Steam 聊天接受邀请；也可将房间码填入加入栏。大厅确认真实昵称、选动物/地图/头饰，客机准备后房主开战。',
    '3. 对照右上真人数量与 Ping，互拍、抓扔砸墙、猫蹬脸/激光和双道具；跑完三轮，检查双方各自金币与带头饰领奖台，再点 **返回准备大厅** 不断线换图重开。', '',
    '本轮自动化没有两个不同 Steam 账号/跨网设备；**真实 Steam 跨网连通仍需上述两台电脑手测**。已完成真实 KCP 双进程同步及 Steam 不可用回退，不能将其等同于已完成 Steam 跨 NAT 实测。', '',
    '本机双开：传输均选 KCP，Editor/第一个 EXE 创建房间，第二个 EXE 加入 `127.0.0.1`；不要让同一 Steam 账号的两个进程同时承担 Steam P2P 两端。', '',
    '## 最终好友包与备份', '',
    f'- 最新包：`{package}`；{package.stat().st_size / 1024 / 1024:.1f} MiB。',
    f'- SHA-256：`{digest}`。',
    '- exe 同级 AppID 480 与原生 DLL 已检查；Windows / MultiplayerTest / SteamFriendsTest 三个构建的源文件和发布目标都逐文件校验。',
    '- 源码备份：`Artifacts/overnight-marathon-2/backups/M1`、`M2`、`M3`；旧构建保留为 `Builds/*-before-marathon2-M1/M2/M3`。', '',
    '## 修改/新增文件清单', '',
    '以下列出非 meta 的代码、资源与工具；完整含 meta 的 SHA-256 清单分别在各阶段 `source-manifest.json`，同一文件可跨阶段继续改进。', '',
]
for milestone in ('M1', 'M2', 'M3'):
    entries = json.loads((root / milestone / 'source-manifest.json').read_text('utf-8-sig'))
    lines += [f'### {milestone}', '']
    for entry in entries:
        if not entry['path'].endswith('.meta'):
            lines.append(f"- {'修改' if entry['existed'] else '新增'} `{entry['path']}`")
    lines.append('')
lines += [
    '## 截图', '',
    '- [衣帽间中文界面](M3/regression/wardrobe/01-wardrobe-panel.png)',
    '- [橘猫四脚与头饰](M3/regression/wardrobe/02-hat-species-1004.png)',
    '- [三轮结算、领奖台头饰与摸鱼币](M3/regression/wardrobe/03-podium-coin-reward.png)',
    '- [吸脸搋子](M2/regression/chaos-props/03-clean-lab-face-suction.png)',
    '- 商用猫八表情和各种机制截图见 M1/regression/commercial-cat/。', '',
]
(root / 'MORNING_REPORT.md').write_text('\n'.join(lines), encoding='utf-8')
(root / 'STATUS.json').write_text(json.dumps(dict(status='complete', completed=['M1','M2','M3'],
    completedAt=datetime.now().astimezone().isoformat(), finalPackage=str(package), packageSha256=digest,
    regressionSuites=data['M3']['regressionSuites'], regressionChecks=data['M3']['regressionChecks'],
    generatedBindingsUnchanged=54, steamCrossNetworkManualTestPending=True), ensure_ascii=False, indent=2), encoding='utf-8')
print(root / 'MORNING_REPORT.md')
