# 《雾港低语》AI 神明语音提示词

2026-10-25 最终选择与清理：用户认可当前卡戎方案：“我觉得效果比我自己生成的号，你删除掉废案吧”。当前采用26段卡戎原录音覆盖79处字幕；旧ElevenLabs猫感供稿副本、Qwen/AudioLDM试音、Base扩展、修正小样及废弃交付包已删除，专用AudioLDM试验环境已移除。只保留历史文字/参数/哈希和当前工具仍需的清单、GUID记录；当前卡戎111条原音、成品、79处游戏资源和交付包完整保留。共享Qwen与ASR环境保留供其他角色使用。完整清理见[废案清理记录](../evidence/current/maw-retired-cleanup-2026-10-25/README.md)。

开发记录署名：Shen Hanyang。当前标准更新：2026-10-25。

2026-10-25 当前噬渊来源：已按用户要求从本机《Hades 1》提取111条卡戎原音，并从44个对话候选选26段完整录音接入噬渊79处字幕。默认/首句采用 `Charon_0016`（4.4620625秒）；选中素材原生32kHz mono、2.976–5.94815625秒，只做恒定增益和PCM24导出，保留完整时序，不拉长、拼接、循环、变调或加效果。401条其他角色映射和音频/meta、79处噬渊路径/GUID均保留，旧Qwen音频已按最终选择清理，保留历史参数与清单。卡戎录音是Supergiant第三方原音，不是AI原创或Apache授权模型产物；本轮未取得再分发许可，未执行公开发布。Unity EditMode8/8、PlayMode11/11已通过，包含实际输出、静音和首遇/后续对白切换；场景及音量设置前后保持一致。测试不等于逐句情绪获主观认可。见[卡戎原音本地接入](../evidence/current/maw-charon-local-2026-10-25/README.md)。

2026-10-25 最新小样反馈：用户说“3不行，1可以就是单词吼叫太短了。2也许也是太短”。本次展示①是 `02_A双气息剪辑.wav`（4.42秒，单声1.72/2.40秒）：原A剪辑质感可用，但每一声太短；②是 `03_原生成方式新低吼.wav`（0.96秒）：仅可能时长不足，尚未认可；③是 `04_空腔非人低吼.wav`（1.84秒）：明确淘汰。“单词吼叫”暂按“单次吼叫”理解，不是要求加入语言，详见[编号与反馈记录](../evidence/current/maw-nonhuman-revision-2026-10-25/README.md)。

用户随后改用新路线：“要不直接去哈迪斯1的本地文件里给卡戎的配音扒出来用了”，现已提取并在本地工程接入，具体状态以上文为准。4–6秒连续长吼（仅扩展A中部、保留原起音/收尾）仅为尚未制作的备选，长吼小样已暂停；若恢复，先验证无明显循环/拼接感，不能用多声短吼的总长代替每声持续长度。

2026-10-25 前一批验收：用户否决Qwen Base ICL扩展批次：“不行这像老爷子吼叫”。78条扩展的非人表演未被接受，不能继续视为合格音色或扩展基准；已完成的覆盖、ASR/声纹筛查与Unity测试只证明对应技术项目。此前“a效果很好，以此类推做出游戏对白需要的所有音效”针对展示选项A，实际文件 `qwen-b-rough-roar.wav`，2.4秒、24kHz mono，SHA256 `253d4bc267de2d94c6e28060138c3edecdb512acd5e49063e4ce76164e453979`。原A只保留历史认可记录，音频已按本次要求删除，不能把该认可延伸到被否决的整批Base变体。旧六段供稿/15种剪辑的“像猫”否决也继续有效。批次事实和路线差异见[被否决批次记录](../evidence/current/maw-qwen-production-2026-10-25/README.md)。

修正试听已在 `maw-nonhuman-revision-2026-10-25` 比较原A剪辑和原VoiceDesign路线，结果以上方最新反馈为准。原A通过带具体非人表演instruction的VoiceDesign生成；批量改用Base参考音频+拟声文本，没有携带这份instruction。参考声纹接近不代表呼气、嘶哑、口腔共鸣和非人表演方式都被保留。当前排除老年男性吼叫感、猫叫式滑音、咕噜和细尖尾音，仍要求巨大古老、低沉干燥粗粝、慢速且有意识。未经实际听感验证，不继续批量扩大。

2026-10-25 前一批历史：ElevenLabs生成燧日79句和噬渊78处非语言回应；用户后来提供燧日ZIP和六段渊音频并授权剪辑接入。燧日该批继续使用；噬渊随后经“像猫”反馈转向最新本地A。前一批生成/收件/接入记录保留于[历史批次](../evidence/current/eleven-deities-production-2026-10-25/README.md)，其中旧保护哈希不作为本轮新渊录音的验收条件。

早期接入决定：“就这样吧，现在敲定的是深渊和遂日，夜幕就还是用现有的本地模型参数吧”；随后授权“清理废案然后接入新语音”。噬渊现以本页顶部最新反馈为准；旧试音方向见[历史全文（旧版已备份）](../evidence/current/retired-content-cleanup-2026-10-25/README.md)。

| 角色 | 当前采用 | 游戏表现 | 参数与来源 |
| --- | --- | --- | --- |
| 噬渊 / 深渊 | Hades1卡戎第三方原音，26段完整录音已本地接入 | 79处无词回应与原字幕，默认Charon_0016；32kHz mono，完整2.976–5.948秒；Unity与听感验收不由接入状态代替 | [当前接入记录](../evidence/current/maw-charon-local-2026-10-25/README.md)、[此前小样反馈](../evidence/current/maw-nonhuman-revision-2026-10-25/README.md) |
| 燧日 / 遂日 | ElevenLabs 原创设计声线 #1，用户“那就第一个吧” | 中文“余火未熄，向光而行。” | [原始导出](../evidence/current/deity-voice-integration-2026-10-21/sources/sun-original.mp3)、[设计参数](../evidence/current/deity-voice-integration-2026-10-21/parameters/sun-design.json)、[TTS 参数](../evidence/current/deity-voice-integration-2026-10-21/parameters/sun-tts.json) |
| 缄夜 / 夜幕 | 现有本地 Qwen A「月下低语」 | 中文“别出声，它在听。”，现有文件逐字节保留 | [原干声](../evidence/current/deity-voice-integration-2026-10-21/sources/night-original-dry.wav)、[模型参数](../evidence/current/deity-voice-integration-2026-10-21/parameters/night-generation.json)、[空间参数](../evidence/current/deity-voice-integration-2026-10-21/parameters/night-space.json) |

三神音频的工程接入及固定源见[认可清单](../../tools/approved_harbor_voices.json)，但清单或已接入状态不代表噬渊Base扩展得到主观接受，最新否决以本页顶部和批次README为准。[早期接入报告](../evidence/current/deity-voice-integration-2026-10-21/README.md)及原参数JSON保留历史事实；不通过改写原参数、旧哈希或测试结果消除失败记录。

## 噬渊：始终以非语言低吟交流

用户连续反馈形成当前标准：慢速、强烈干燥嘶哑、巨大且有意识的非人怪物，参考《哈迪斯1》卡戎；排除压嗓、挤喉、气泡音、猫感及老年男性吼叫感。原A只保留历史认可记录，音频已按本次要求删除，Base扩展已被否决，不能将参考声纹接近或改写提示词等同于听感合格。

用户此前明确“噬渊以后就别说话了，后续就按卡戎的模式laiba”，此项持续有效。噬渊所有剧情均以非语言怪物低吟交流，由中文字幕承载台词含义；用低吟长度、停顿和强弱变化表达意图，不朗读中文或其他语言。当前使用卡戎已录制原音，无TTS输入；此前本地模型的气息拟声 `Hrrrraaaah...` 和English参数只是历史生成路由，不代表渊说英语。A原干声、拟声参考文本、seed和每条失败扩展参数继续保留。

以下为被本地A取代的ElevenLabs历史参数，供追溯：6 秒，prompt influence 0.6，loop=false，自动增强=false；网页未显示模型版本和 seed。旧提示词：

> Charon from Hades (2020) as a timbre reference: an ancient inhuman boatman gives two slow, hollow, breath-driven groans: Hhhrrraaaah ... hhhrrrruuuh. Vast dark resonance with a continuous dry sandpaper rasp. Weary, intelligent, uncanny, restrained. Open flowing rasp, no vocal-fry pops, bubbles, gurgling or squeezed human bass. Isolated creature vocal, no words, music, ambience or echo.

该旧OPUS和旧制作记录保留供回滚，不再作为当前默认音色。本轮新Qwen A与更早的Qwen B/BCD说话试音不同，勿按旧文件名判断身份。

## 燧日：自然开口，节奏稍快

用户要求“自然点，有种朗读腔，语速可以快点”，随后提供阿瑞斯参考，并选定重新设计的第一个声线。当前表演自然连贯、从容而有力量，正常至稍快的会话节奏；以温厚饱满音色体现神性，避免逐字拖长、宣传口号、仪式朗诵和刻意压嗓。参考未成功上传；本次是原创文字设计，不是阿瑞斯音频克隆。

已保存声线 **雾港·燧日·已认可1·20261021**，voice ID **vo6aaYLyhvdV8HxILC8S**。设计分享参数 seed=223283、loudness=0.5、guidanceScale=5.2；网页滑块显示值另存 JSON，不混同两套数值。

本次接入该声线的单句 TTS take 1：Eleven v4，stability=0.5，similarity=0.75，Chinese override，无标签、无附加效果。用户选定的是声线 #1；take 1 由本次接入授权采用，没有另一次用户 take 选择记录。后续台词沿用该 voice ID 并核对实际表演。原设计提示词：

> An original male sun-deity voice in native Mandarin Chinese. Mature, cultivated low baritone, typical speaking pitch around 95-110 Hz, dense velvety chest resonance, round resonant vowels, subtle natural grain and clear consonants. Controlled self-possession and effortless authority; warm, composed and quietly powerful. Speak directly to one person in connected, unforced Mandarin at a normal to slightly brisk conversational pace. Treat the short line as sincere confident guidance. Small natural changes in pitch and stress; a brief conversational comma, settled ending. Divine weight comes from timbre and ease, without ceremonial recitation. One dry studio voice. Avoid reading-aloud cadence, grandiose announcements, slogans, stretched syllables, dramatic pauses, shouting, forced bass, vocal fry, monster rasp, breathy whisper, music, ambience and echo.

## 缄夜：保留本地 A「月下低语」

黑夜女神，神秘、清冷，疏离静谧的成熟女中音。模型 Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign，本机路径 E:/4122Game/tmp/qwen-voice-trial/models/Qwen3-TTS-12Hz-1.7B-VoiceDesign；seed=412240、BF16、SDPA、Chinese、max_new_tokens=180。完整原始指令：

> 原创黑夜女神的声音，成熟的女性，清冷、神秘、静谧，有古老神明的从容。偏低的女中音，音质柔和细腻、圆润稳定，带一线银白月光般的清澈冷色，极少而自然的气声，保留清晰实声，不甜、不娇、不沙哑。仿佛无边黑夜有了意识，在寂静中只对眼前的一个人说话；声音近，情感疏离，知道黑暗里的一切，从容笃定，女神的存在感来自沉静和不可揣测。使用自然普通话完整说出另附台词，别出声是低而平稳的提醒，不紧张不惊恐；中间自然留白约半秒，再将它在听说得轻一些、更确定，重心微落在听，尾音安静收住。自然的字词重音与句内快慢，不要逐字拖长。单一演员，居中的近讲干声。不朗读这些说明，不添加字句。不要客服播报、主持朗诵、动画少女腔、撒娇、性感喘息、ASMR口水音、持续漏气、鬼片威胁、尖叫、气泡音、电子变声、合唱、混响、配乐或环境声。

后期保留已认可的 12% 轻空间、0.6 秒名义衰减、IR seed=4122400 和原试听版音量；[完整空间配方](../evidence/current/deity-voice-integration-2026-10-21/parameters/finish_night_samples.py)、[音量记录](../evidence/current/deity-voice-integration-2026-10-21/parameters/night-listening-levels.json)已保存。当前游戏 WAV 与接入前完全相同。

得墨忒耳参考、提取素材与 ElevenLabs 克隆预览均为废案，已归档。用户曾认可克隆预览音色，但最终选择现有本地模型；该克隆未作为正式声线接入。

## 后续制作与验收

- 新内容先做代表性小样，核对身份与表演后再扩展；燧日、缄夜制作口述台词，噬渊始终制作非语言低吟并配中文字幕。seed 和提示词本身不保证跨片段一致。
- 三神保持独立身份，噬渊的慢速粗粝要求不推广至其他神明。
- 燧日保持原处理；噬渊当前优先核对本机Hades1卡戎素材，不继续扩展③或被否决Base批次。A持续延长方案仅为尚未制作的备选；各批次的格式、处理及失败记录保留为历史，不能作为审美通过的依据。
- 中文字幕在静音时仍保留；噬渊字幕表达低吟的含义。
- 资源加载、格式、赐福触发、字幕、暂停／静音／死亡／重开检查保留为技术历史；用户已否决Base扩展的实际声音，修正小样须先验证听感再扩展。

权柄与叙事以[神明赐福系统](../../gdd/design/gdd/02_神明赐福系统.md)和[叙事与文案风格指南](../../gdd/design/gdd/07_叙事与文案风格指南.md)为准，不根据选角擅改世界观；第三人称仍用“祂”。
