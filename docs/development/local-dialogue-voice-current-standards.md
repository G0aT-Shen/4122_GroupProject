# 本地角色配音当前标准

> 开发记录署名：Shen Hanyang

更新：2026-10-28。现行中文、英文目录各覆盖480个角色／原文组合。英文新增401条有词录音，噬渊79处沿用相同无词音；历史批次的265／307／321覆盖数不再作为当前总数。

## 角色与固定参考

| 角色 | 当前制作依据 | 处理与表演 |
| --- | --- | --- |
| 奈特·沃德 | 用户选定A「清冷克制的调查员」的[原始干声](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/protagonist-voice-trial-2026-10-24/qwen-v1/nate-a-raw.wav) | 人类说话自然、指代明确，帮助玩家理解发现和意图；改词同步重配，保留克制而非故作晦涩 |
| 缄夜 | 本地A「月下低语」的[原干声](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/sources/night-original-dry.wav) | 成熟女中音，清冷神秘、近而疏离；不甜、不娇、不沙哑。保留12%轻空间、0.6秒名义衰减、IR seed=4122400；原认可首句字节不变 |
| 燧日 | ElevenLabs原创设计声线#1及已接入供稿 | 温厚饱满、从容有力量，正常至稍快会话；避免逐字拖长、口号、朗诵和压嗓 |
| 噬渊 | 用户最终选定的Hades 1卡戎原音 | 始终无词，字幕承载含义；低沉、干燥粗粝、缓慢且有意识，排除猫感和老年男性吼叫 |
| 主教、骸、鸦 | [Boss与NPC声线标准](boss-npc-voice-current-directions.md) | 中文B／B／A；英文主教使用另行认可的英文B，其他角色沿用各自认可参考 |

三神固定参考、音源与处理记录以[认可清单](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/tools/approved_harbor_voices.json)为制作记录。燧日设计voice ID为vo6aaYLyhvdV8HxILC8S，设计seed=223283、loudness=0.5、guidanceScale=5.2；中文原TTS为Eleven v4、stability=0.5、similarity=0.75。原始提示词、设计和TTS参数分别见[设计参数](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/parameters/sun-design.json)与[TTS参数](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/parameters/sun-tts.json)。

缄夜初始VoiceDesign为Qwen3-TTS-12Hz-1.7B、seed=412240、BF16、SDPA、Chinese、max_new_tokens=180。原始指令和空间配方见[生成参数](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/parameters/night-generation.json)、[空间参数](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/parameters/night-space.json)及[逐采样配方](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/parameters/finish_night_samples.py)。后续扩句使用认可干声作Base ICL参考，不能仅凭同一seed或提示词认定声纹一致。

## 噬渊现行素材

从本机Hades 1提取的111条卡戎原音中，26段完整录音覆盖79处字幕。默认及首句为Charon_0016（4.4620625秒）；选中录音原生32kHz mono、2.976–5.94815625秒，只做恒定增益及PCM24导出，保留完整时序，不变调、不拉长、不循环、不拼接。保持79处资源路径与GUID。

这是Supergiant第三方原音，不是AI原创或Apache模型产物；目前仅为已授权的本机试玩素材，尚未取得再分发许可。来源、选择和映射见[当前接入记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/maw-charon-local-2026-10-25/README.md)。旧ElevenLabs猫感供稿、Qwen Base批次、AudioLDM及修正小样已退役，不再列为待制作方向或合格扩展参考；历史失败事实见[清理记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/maw-retired-cleanup-2026-10-25/README.md)。

## 扩展、映射与播放

- 本地Qwen3-TTS Base以获选原音和对应文本作ICL延续。先做一条真实扩展核对身份与表演，再批量；原始float WAV、参数、seed、参考／成品SHA256与转写结果保留。
- 原生24kHz单声道适用于本地生成的有词角色；不将其强制套到44.1kHz燧日供稿或32kHz卡戎录音。只整理外层静音和恒定增益；除缄夜认可空间外不追加变调、变速、混响或叠声。
- 每条录音精确绑定角色与当前原文；修改原文后不得误播旧录音。多音字辅助只改合成输入并记入synthesis_text，不改字幕：如“拓片”读tà piàn、“同一家系”读xì。
- 中英文按独立目录选择，英文缺录音不能回退为中文口语；噬渊仅翻译字幕。英文参考选择与排版标准见[本地化标准](localization-current-standards.md)。
- 剧情字幕覆盖配音时长。随句切换，菜单遮挡时暂停，被神明或NPC打断后按原字幕位置恢复；跳过、关闭、死亡、离房及新局清理旧句，静音仍保留字幕。
- Boss交锋逐句手动继续，整段暂停战斗，最后一句释放本段暂停；主角／神明／Boss共用左侧立绘位置，按发言者切换，Boss立绘继续留空。
- 2026-11-09 用户最新明确顺序：旧版登船→入座→真实对白窗口→启程，台词与原录音沿用。登船、入座不提前配音，窗口显示并完成一帧呈现后才开始对应录音；启程结束摆渡人对白，但不全局静音，探索BGM正常继续。战斗、Boss战和对白期间的原音乐选择／混音保留。继续到准备页、关闭对话、启程或组件停用时，同时取消待播协程与正在播放的对白，避免迟到一帧的旧句重新开声。

## 混音与验收

2026-12-02 用户要求人物语音翻倍。中英文、主角、神明、NPC 和 Boss 共用的 `HarborSoundscape` 语音源增加固定 ×2（+6.0206 dB）后级增益；保留原有燧日 +3 dB、受击压低及用户音量／静音设置。增益作用在 AudioSource 音量控制之后，避免其 0–1 上限使高音量语音无法翻倍；原始录音、音乐、环境、音效及自带完整混音的影片不改。

用户反馈燧日偏小，当前中英文共享对白通路对燧日（含“遂日”别名）提高3dB：正常源增益-3→0dB，受击压低-9→-6dB，原录音与用户音量偏好保留。已测代表句最终输出约提升3dB，不能仅以活动RMS相同认定听感平衡，见[混音修正](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/sun-mix-camera-framing-2026-10-25/README.md)。

实际可闻验收同时检查本机保存音量、AudioSource增益和AudioListener最终输出；clip已加载或isPlaying不能证明能听见。静音对照和临时偏好必须在finally中恢复，不强制覆盖用户主动选择的音量。机器转写、声纹指标、资源覆盖和运行测试只作技术筛查；逐句自然度、读音、情绪、非人表演及游戏混音仍需实际试听。

最新完整英文制作、原音哈希与筛查边界见[英文接入记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/english-voices-2026-10-25/README.md)；角色／原文运行映射以Assets/_Project/Resources/Audio/Dialogue中的中英文manifest为准。
