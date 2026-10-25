# Boss / NPC 首轮声线小样

> 开发记录署名：Shen Hanyang

日期：2026-10-25。用户要求「来敲定下boss和npc的声线」，试听后回复「bba」，已按展示顺序选定主教 B、骸 B、鸦 A。获选原音、试听文件、对应文本和散列见 [approval.json](approval.json)，后续制作遵从 [当前声线标准](../../../development/boss-npc-voice-current-directions.md)。本轮完成声线认可和参考登记，尚未批量配音或接入游戏。

| 角色 | A | B |
|---|---|---|
| 潮蚀主教·葛哈斯特 | [从容布道者](qwen-v1/bishop-a-listen.wav) | [溺水后的空壳](qwen-v1/bishop-b-listen.wav) |
| 骸 · 鸟嘴医师 | [干冷利落的医师](qwen-v1/doctor-a-listen.wav) | [疲惫而温和的医师](qwen-v1/doctor-b-listen.wav) |
| 鸦 · 摆渡人 | [粗粝的老船夫](qwen-v1/ferryman-a-listen.wav) | [带笑意的引路人](qwen-v1/ferryman-b-listen.wav) |

上表保留首轮两种候选，获选为 B/B/A；其余为试音历史。各生成元数据和原始配方中的 pending 状态保留生成时记录，当前认可状态以 approval.json 为准。

## 台词与来源

主教：手记带来了。人没有回来。这里坐过的人，不再点名。别看我的嘴。你不是也在听。

逐字来自 `Assets/_Project/Resources/Narrative/catalog.json` 的 `boss_arrival_01`、`boss_arrival_03`、`boss_trueform_01`、`boss_trueform_03`。

骸：肉还是热的。铁已经凉了。眼底全是血丝。脉倒很稳。铜屑卡在指缝里。先把手摊开。

鸦：绳还系着。雾里像有人等你。水退了。底下好像还有钟声。这一趟，船上少了一个等着回来的人。

两位 NPC 均逐字来自当前 `Assets/_Project/Runtime/Presentation/HomeFacilityController.NpcConversation.cs` 的 `NpcDialogue`。这是跨剧情阶段的试音串联，不是一段实际连续对话。生成前检查源文匹配，每份元数据记录源文件 SHA256。

## 生成与原音

- [完整声线设计与参数](recipe/voice-design.json)、[离线生成脚本](recipe/generate_auditions.py)、[检查脚本](recipe/verify_auditions.py)。
- 模型为已安装的 `Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign`；沿用本地下载记录 `E:/4122Game/tmp/qwen-voice-trial/model_download_manifest.json`，模型卡标记 Apache-2.0。未调用在线配音 API。
- RTX 4070 Laptop、BF16、SDPA。各候选元数据保存完整合成提示词、seed、包版本、源文／配方／脚本与原音／试听音 SHA256、用时及显存峰值。
- `qwen-v1/*-raw.wav` 为原始 float WAV；`*-listen.wav` 为 PCM24 试听版，保持原生 24 kHz 单声道，只整理首尾静音、加短静音边界及恒定增益。活动语音目标 -22 dBFS，采样峰值上限 -3 dBFS；不变调、不改速度，不加 EQ、混响或叠声。
- 复现时使用 `E:/4122Game/tmp/qwen-voice-trial/.venv/Scripts/python.exe` 运行生成脚本，以 `--output` 指向新的目录。已有候选拒绝覆盖。获选原始 WAV 和对应文本已登记为声音身份参考，后续再验证跨台词的 ICL 一致性。

## 验证边界

[检查报告](technical-verification.json)记录解码、采样率、声道、格式、时长、NaN/Inf、采样峰值、四倍过采样估计峰值及散列；[自动转写](asr/)使用本机 SenseVoice，不提供预期台词提示，出现不一致时再用本机 faster-whisper-medium 独立复核。

六段波形检查全部通过，时长分别为主教 A/B 10.08 / 11.02 秒、骸 A/B 10.16 / 12.52 秒、鸦 A/B 11.80 / 9.84 秒。活动语音 RMS 均为 -22 dBFS，采样峰值 -6.465 至 -3.308 dBFS，四倍过采样估计峰值最高 -2.914 dBFS。自动转写按无声调拼音筛查，六段各至少有一个识别器与预期读音序列一致；不是两个模型所有字词均一致，也不能据此确认声调正确。

「绳还系着」中的「系」按系绳的 jì 处理。首轮评分曾被拼音库默认的 xì 误报，检查脚本已加入该词组的语境读音，并对原录音及原识别结果重新评分；未改字幕、未用转写结果覆盖源文，也未为消除误报改造录音。

这些检查只筛查技术错误和疑似错漏字，不证明声线身份、表演自然度、情绪或所有发音合格。用户已试听选定 B/B/A；助手未进行主观试听，也未做游戏内混音验收。本次登记不涉及游戏代码／音频目录变更，不等于后续所有台词或游戏混音已获认可。
