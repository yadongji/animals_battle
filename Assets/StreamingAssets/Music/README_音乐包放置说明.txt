动态卡通音乐包（可选：不放任何音乐也有六套程序化循环配乐）

将 .ogg / .mp3 / .wav 放入以下子目录：
normal       日常轻松拨奏 / 轻爵士
intense      最后 20 秒或双人决赛的追逐曲
chill_slack  坐椅子、熊猫睡觉的温柔电梯音乐
boss_threat  狂推粪球、被举起、拼多锁血的滑稽大号心跳
carnival     金球狂欢疯跑
podium       残躯领奖台凯旋小号

每个目录可放多首，进入状态时随机挑选。建议音量与响度保持接近，循环首尾平滑。
运行中按 F9：与角色语音包一起重新扫描，无需重新打包或重启。
EXE 目录在“大乱斗_Data/StreamingAssets/Music/”或“ArenaAnimals_Data/StreamingAssets/Music/”。
混音：Resources/ArenaAudioMixProfile.asset；Play 时打开 ArenaAnimals/Comedy Effect Lab 的“动态 BGM 与混音试听台”。
只在状态切换、重载时读文件，普通帧复用 AudioSource、滤波器和已加载的片段。
