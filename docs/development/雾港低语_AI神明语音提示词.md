# 《雾港低语》AI 神明语音提示词

开发记录署名：Shen Hanyang

日期：2026-10-18

用途：将三段偏机械的系统合成语音替换为有角色表演的中文神明声音。本文保留选角方向、生成提示词、准确台词与音频规格。2026-10-18，用户认可噬渊本地 B 方案：“b方案我觉得可行”。B 的空间试听版已原样接入游戏，作为噬渊声线与表演基准；燧日、缄夜仍需各自选角，游戏内混音尚待实际试听。

当前认可音源为 [B 空间试听版](../evidence/current/harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-space-listen.wav)，角色参考为 [B 原始干声](../evidence/current/harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-dry.wav)。[认可清单](../../tools/approved_harbor_voices.json)保存源文件、SHA256、用户反馈和生成记录；音频生成脚本会校验并保留该音源，避免旧系统语音覆盖。认可仅适用于噬渊，不能把该男声直接用于其他神明。

神明的权柄与性格依据[神明赐福系统](../../gdd/design/gdd/02_神明赐福系统.md)和[叙事与文案风格指南](../../gdd/design/gdd/07_叙事与文案风格指南.md)。以下性别和年龄感是本轮**声音选角建议**，用于区分角色；原设定没有明确神明的性别，不将声音选角写成已经确定的世界观事实。叙事中对三神的第三人称仍统一使用“祂”。

## 推荐的三神选角

| 神明 | 声音性别与年龄感 | 核心音色 | 表演中的神秘感 |
| --- | --- | --- | --- |
| 燧日 · The Kindled Sun | 男性，约 40–55 岁的成熟感 | 温厚、清晰的男中音，有胸腔共鸣，少量干燥颗粒 | 像隔着炽白光对一个人说话。确信火焰能净化一切，赐予之中藏着索取 |
| 缄夜 · The Muted Night | 女性，约 28–40 岁的成熟感 | 偏低的女中音，柔软、清冷、少量气声 | 仿佛已经站在玩家身后。贴近耳边的距离，始终保持情感上的疏离 |
| 噬渊 · The Devouring Maw | 男性，约 45–65 岁的成熟感 | 深沉的低男中音，粗粝细纹，字音仍完整清楚 | 像一个有无限耐心的存在，在确认一笔早已成立的交易。温和、饥饿、笃定 |

整体方向：**能听见一个有意识、有意图的存在正在说话。** 神秘感来自自然的呼吸、句中停顿、未说尽的意思和克制的情绪。三神音色应在干声条件下就能区分。

## 2026-10-18 反馈与联网选型

用户确认音乐问题已解决，当前神明语音仍有明显机械感。后续配音以自然中文韵律、清楚的台词意图和各神不同的角色表演作为验收依据；增加混响或压低声音不能代替干声质量。

本轮实际试听反馈：ElevenLabs 公开入口的 Martin Li 声线、原台词“献出理智，换取力量。”被用户判定“声音没有神明感，像主持人念稿子”，该候选淘汰。自然流畅的低男声本身不构成合格配音；噬渊必须有对玩家近距离开价的对象感、耐心与笃定的压迫感。后续小样同时保留干声和独立的空间效果版，以完整听感检验神性，避免再次交付主持人或宣传片旁白式表演。

原有 `tools/generate_harbor_voices.ps1` 使用 Windows `System.Speech` 的 Huihui、Yaoyao、Kangkang 声音，`tools/generate_harbor_audio.py` 再做降速、模拟气声和混响。此次由脚本核实了旧制作路线，未重新试听旧声音。噬渊现已替换为认可的 Qwen B；燧日、缄夜暂沿用旧素材，后续优先改善源声表演，再采用克制的空间处理。

本次访问官方资料核实的候选：

| 方案 | 已核实能力 | 用于本项目的判断 |
| --- | --- | --- |
| [Qwen3-TTS](https://github.com/QwenLM/Qwen3-TTS) | 1.7B VoiceDesign 可用自然语言设计声音；官方提供 Voice Design then Clone 流程，将设计出的参考片段交给 Base 延续角色音色；支持中文 | 已完成官方运行时的本地部署，噬渊 B 获用户认可。设计原创声线不需先找真人录音。Base 的跨句声线延续尚未安装或验证 |
| [ElevenLabs Eleven v4](https://elevenlabs.io/v4) 与 [Voice Design](https://elevenlabs.io/voice-design) | 当前 TTS 官方页面为 v4，支持表演标签；声音设计页面仍标注 v3，可描述音色、年龄感、节奏和表达方式。中文有[独立官方介绍](https://elevenlabs.io/text-to-speech/chinese) | 云端质量对照候选。按[价格页](https://elevenlabs.io/pricing)，免费层用于试验，Starter 起包含商用许可；不能把免费试验素材直接当成已有商用许可的交付 |
| [MiniMax Speech 2.8](https://platform.minimaxi.com/docs/api-reference/speech-t2a-http) 与 [Voice Design](https://platform.minimax.io/docs/api-reference/voice-design-design) | 中文合成、情绪参数、停顿及部分发声标签；音色设计返回可复用的 voice_id | 中文云端对照候选，需要账号或 API，合成按量收费，音色设计另有首次使用费用。音色描述不等于任意逐句表演指令；2.8 不支持文档中仅适用于 2.6 的 whisper 情绪参数 |
| [IndexTTS-2.5](https://huggingface.co/IndexTeam/IndexTTS-2.5) | 参考音色与情绪解耦，支持情绪参考、情绪向量与时长控制；官方模型卡标注 NVIDIA GPU、约 6GB 显存 | 有合适参考音色时再比较。采用[自定义许可](https://github.com/index-tts/index-tts/blob/main/LICENSE)，发行时需落实条款；其低显存模式会跳过文本情绪解释模型，不能把约 6GB 理解为所有功能均可直接使用 |

Qwen3-TTS 的 [VoiceDesign](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign) 与 [Base](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-Base) 模型卡标注 Apache-2.0。官方未给出此次查到的最低显存保证；本机为 RTX 4070 Laptop、约 8GB 总显存，已完成下述 VoiceDesign 实测，不能将该结果当作所有模型配置的最低显存保证。

若纯文字生成难以达到需要的停顿与意图，可比较[真人表演再换声](https://elevenlabs.io/voice-changer)：先录制自己的或已获授权的表演，再转换角色音色。该路线保留表演节奏与情绪，效果仍以中文实际样例为准。

推荐首个试验使用噬渊原台词“献出理智，换取力量。”，比较 2–3 个候选干声，再制作轻空间效果。先检查低沉时的清晰度、自然重音与耐心交易感，通过试听再扩展到三神及更多台词。首次调研仅完成实现核查和官方资料调研；后续实际试验状态如下。

### 本地试音进展

用户随后要求实际试验，并提出用 Ollama 部署。核对时 Ollama 的原生 TTS [支持请求仍未完成](https://github.com/ollama/ollama/issues/1234)，Qwen3-TTS 请求被以[重复请求关闭](https://github.com/ollama/ollama/issues/13857)，不能将普通 Qwen3 聊天模型当作语音模型。本机未发现 Ollama 安装。实际采用官方 `qwen-tts` 独立本地推理，在 `E:/4122Game/tmp/qwen-voice-trial/` 建立隔离环境，未安装 Ollama。

- 官方 VoiceDesign 与内置语音 tokenizer 权重约 4.52GB，逐文件校验通过。
- 本机 RTX 4070 Laptop 实际生成通过：BF16、SDPA，模型加载约 4.3 秒，PyTorch 峰值显存分配约 4070MiB（不是全系统显存总占用）。
- A“近距离开价”干声 3.68 秒，生成约 14.4 秒，未选用；B“沉静的古老存在”干声 3.52 秒，生成约 12.9 秒，用户已认可，作为噬渊的制作基准。
- 各自保留原始干声、独立的轻空间版和调平音量的试听副本。后期为 15% 暗色反射、约 1 秒名义衰减，不变调；试听副本按相同有效片段 RMS 对齐，未通过压缩提高压迫感。
- [试音与记录](../evidence/current/harbor-voice-trial-2026-10-18/README.md)包含全部文件、认可记录与配方归档。已将 B 空间试听版原样复制为游戏 `whisper_maw.wav`，保留原 `.meta`；24kHz、单声道、PCM24、约 4.60 秒，字幕自动显示约 4.95 秒。Unity 资源加载与既有音频资产测试通过（12 个资产）；未实际试听游戏内混音。合成进程结束后已释放模型占用。
- 后续噬渊新台词应以认可的 B 原始干声为身份参考，验证官方 Base 参考音频流程后再扩展。保存的 seed 412202 与完整提示词用于追溯，不保证换台词后的音色一致；不以重复 VoiceDesign 生成替代声线一致性检查。

## 怎样交给语音 AI

1. 使用支持中文表演、声线设计或角色配音的生成工具。把下方“声线与表演提示词”放进风格/描述栏，把“实际朗读文本”单独放进台词栏。
2. 尚未选角的神明先用同一条主录音台词比较候选音色；噬渊直接沿用已认可的 B 基准。选定后保存工具提供的 voice ID、预设或参考音频，后续句子沿用同一身份。固定种子只在工具支持时使用，它本身不保证角色一致。
3. 同一声线分别生成“平静赐福”和“低理智靠近”两种表演。后者只增加距离感与潜在威胁，保持可理解的普通话与相同音色。
4. 先取得清晰干声。若工具支持音效或后期，再另交一份轻空间效果版本；始终保留原始干声。
5. 提示词、括号中的动作说明、文件名、角色名标签不朗读。只有台词栏中的文字需要出声。工具不支持独立风格栏时，在总提示词中明确区分“导演说明”和“唯一需要朗读的文本”。

## 1. 燧日：男性，温厚而不可亲近的神性

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“燧日”设计并表演一段中文角色配音。

声音为成熟男性，听感约40至55岁，温厚清晰的男中音，带自然胸腔共鸣和一点干燥的沙砾感。祂代表太阳、灼烧与净化。表现一个平静、古老、确信火焰能够净化一切的存在，面对玩家时有所保留；祂知道赐予的火终究要付出代价。

用自然普通话，以能够清晰发声的低音量说话。句子内部有真实的轻重变化，保留少量自然呼吸；“余火”稍有温度，“未熄”慢慢落稳，中间停约0.3至0.5秒；“向光而行”像一句平静但不容讨价还价的允诺。尾音收住，留下未说出口的条件。整体约3至5秒，以自然表演为先。

生成一位演员的一条完整表演，干声、居中、近讲、安静录音环境。输出有生命感的角色声音。排除播音腔、广告腔、朗诵腔、鼓舞式英雄演讲、逐字等时念读、每句相同的音高曲线、机械断句、持续夸张气声、强制降八度、电子声和厚重混响。不添加配乐、火焰、钟声或环境声音。不朗读这段说明，仅朗读另附台词。
```

### English voice-direction prompt

```text
Original male deity voice for Whisper of the Drowned Port. Mature, perceived age 40-55. A warm, clear baritone with natural chest resonance and a little dry grain. The Kindled Sun embodies sunlight, burning and purification. Speak natural Mandarin Chinese quietly, with serene certainty that fire will cleanse everything and the sense that this gift has an unspoken price. Keep human breath, subtle stress changes and conversational phrasing. Give the first clause a trace of warmth, pause naturally for 0.3-0.5 seconds, then deliver the second as a calm, irrevocable promise. Restrained ending, no uplift into a heroic slogan. Aim for a natural 3-5 second performance. One actor, centered dry voice, quiet recording, no music or effects. Avoid robotic cadence, equal syllable timing, announcer diction, theatrical chanting, excessive breathiness, artificial octave drops or heavy reverb. Speak only the separately supplied Chinese line; never read the directions or character label.
```

### 实际朗读文本：当前游戏直接替换版

```text
余火未熄，向光而行。
```

文件名：`whisper_sun.wav`。当前字幕已使用这句，重新表演后可保持原文接入。

低理智表演附加说明：保持同一男中音，温度略退，听起来更靠近。第二小句略短、略轻，像祂已经听见玩家没有说出口的请求；不要提高音量或改成怒吼。

## 2. 缄夜：女性，贴近而疏离的低声

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“缄夜”设计并表演一段中文角色配音。

声音为成熟女性，听感约28至40岁，偏低的女中音，清冷、柔软、稳定，带少量自然气声。祂代表黑夜、隐匿与沉眠。呈现一个似乎已站在玩家身后的存在：距离很近，情感很远，知道周围有什么，却只愿意说极少的话。

使用自然普通话，轻声且保留声带发声，让字词完整、清楚。开头“别出声”像私下说的一句低声提醒，克制、平稳；停约0.35至0.6秒，再把“它在听”说得更轻、更确定，重心落在“听”，尾音自然消失。保留一次细微自然换气，不要每个字都带气。整体约2.5至4秒，不拉长元音来凑时长。

神秘感来自近距离和未说明的危险。生成一位演员的一条完整表演，干声、居中，无左右耳切换。排除甜妹腔、幼态声、撒娇、性感喘息、ASMR口水音、鬼片尖叫、舞台朗诵、机器人念字、过分标准的客服语调、持续漏气和过多颤音。不要加入重混响、回声、配乐、风声或其他声音。不朗读导演说明，只朗读另附台词。
```

### English voice-direction prompt

```text
Original female deity voice for Whisper of the Drowned Port. Mature, perceived age 28-40. A soft low mezzo voice, cool and steady, with only a trace of natural breath. The Muted Night is close to the listener but emotionally distant, aware of a presence she refuses to explain. Speak natural Mandarin quietly with supported, intelligible phonation. The first clause is a private, controlled warning; pause naturally for 0.35-0.6 seconds. Make the second clause softer and more certain, with restrained emphasis on the final word. Keep one subtle breath and natural syllable timing. Aim for 2.5-4 seconds without stretching vowels. One centered dry voice. No stereo ear switching, music, ambience or added effects. Avoid robotic delivery, customer-service diction, cute or childish tones, erotic breathing, ASMR mouth sounds, constant airy leakage, horror shrieks, melodrama or heavy echo. Speak only the separately supplied Chinese line, not these instructions.
```

### 实际朗读文本：当前游戏直接替换版

```text
别出声，它在听。
```

文件名：`whisper_night.wav`。此处保留现有字幕原文；“它”保持未知对象的模糊指代，不在配音中补充解释或姓名。

低理智表演附加说明：保持同一女声，让第一个小句近乎平静地贴近，停顿略延长，末句带一点“早已被发现”的确定感。不要加入笑声、突然变调或尖叫。

## 3. 噬渊：男性，耐心而饥饿的交易者

本节为选角导演方向；已认可 B 的实际生成提示词、seed 和环境参数以 [maw-qwen-b-dry.json](../evidence/current/harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-dry.json) 为准，试听音频是最终表演参照。

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“噬渊”设计并表演一段中文角色配音。

声音为成熟男性，听感约45至65岁，深沉的低男中音，有自然厚度、少量粗粝纹理和缓慢的呼吸。祂代表吞噬、暗潮与交易。像一个拥有无限耐心的存在，笃定玩家迟早会答应；祂的温和里藏着饥饿，声音有意志、有思考。

使用自然普通话，音量偏低，字音仍清楚，保留人声的中频与辅音。把“献出理智”说成一个看似轻描淡写的条件，重心轻落在“献出”；停约0.3至0.5秒，再把“换取力量”说得稍慢，像确认已经谈妥的价格。“力量”轻收，留下满足感，不做戏剧化大笑。整体约3至5秒，句内有自然速度变化。

生成一位演员的一条完整干声，居中、近讲，保留自然呼吸。排除怪兽咆哮、恶魔吼叫、夸张反派腔、失真嘶吼、强制降八度、全程喉音、过重低频、电子声、合唱式叠音、机器人节拍和宣传片旁白。不要加水声、低频轰鸣、配乐、重混响或反向回声。不朗读导演说明，只朗读另附台词。
```

### English voice-direction prompt

```text
Original male deity voice for Whisper of the Drowned Port. Mature, perceived age 45-65. A deep low baritone with natural weight, a little rough grain and slow, quiet breath. The Devouring Maw is an infinitely patient negotiator, certain the listener will eventually accept. Suggest restrained hunger beneath courtesy. Speak natural Mandarin softly with clear consonants and human midrange detail. Make the first clause an understated condition, pause for 0.3-0.5 seconds, then let the second clause settle slightly slower, as if confirming an agreed price. A faint satisfaction at the ending, without laughter. Aim for a natural 3-5 seconds. One actor, centered dry recording, no music or effects. Avoid robotic pacing, monster growls, demonic shouting, villain caricature, constant vocal fry, octave lowering, boomy sub bass, distortion, layered voices or trailer narration. Speak only the separately supplied Chinese line; do not read the instructions.
```

### 实际朗读文本：当前游戏直接替换版

```text
献出理智，换取力量。
```

文件名：`whisper_maw.wav`。已使用认可的 B 空间试听版完成同文案声线升级，字幕原文保持一致。

低理智表演附加说明：沿用同一音色，减少解释感，略微靠近麦克风，让“献出”更轻、“力量”更有满足感。危险来自祂的耐心与确定，不改变成怪物嗓音。

## 通用负面提示词

有独立 Negative Prompt 输入框时直接复制；没有该输入框时将其作为导演说明的末段。

```text
Robotic TTS, synthetic cadence, equal syllable duration, monotone, repetitive pitch contour, unnatural word breaks, missing consonants, slurred Mandarin, announcer voice, customer-service voice, advertising voice, trailer narration, theatrical chanting, exaggerated villain acting, monster growls, shouting, screams, childish voice, seductive panting, ASMR mouth clicks, constant breath leakage, excessive vibrato, artificial octave drop, electronic vocoder, heavy distortion, clipping, boomy sub bass, multiple speakers, overlapping voices, background music, environmental sounds, heavy reverb, long echo, reading the instructions, reading the character label, added words.
```

## 可选：更含蓄的台词候选

以下是**新文案建议**，用于声线选角或下一轮叙事润色，尚未写入游戏。使用这些句子替换主录音时，需要同时修改字幕；不要把它们当成目前已经触发的剧情。

| 神明 | 赐福时的短句候选 | 低理智时的短句候选 |
| --- | --- | --- |
| 燧日 | 借来的火，还认得你。 | 火还亮着。你呢。 |
| 缄夜 | 你的影子，比你先到。 | 刚才的脚步，多了一声。 |
| 噬渊 | 留下一点。其余的，给我。 | 你空出的地方，正好。 |

首次名讳交付句已经在叙事指南定稿。未来录制时按原文逐字表演，不在本轮重写：

- 燧日：「名字给你。用它叫我，我会听见。」
- 缄夜：「把黑暗叫作缄夜。别把它叫作夜。」
- 噬渊：「叫得出我的名字，你就已经欠了我。」

名讳读音参考：燧日 **suì rì**；缄夜 **jiān yè**；噬渊 **shì yuān**。上述定稿中有些句子本身不含神名，按现有文案录制，不擅自添加自报姓名。

## 神秘感的后期方向

首先选定一条自然的干声表演，再制作可选的空间版本。以下是后期制作建议，不要求语音生成模型精确执行毫秒或频率参数。

| 角色 | 可选空间处理 |
| --- | --- |
| 燧日 | 低湿度、暗色石厅反射，约0.8–1.2秒尾音；干声保持在前方，听感有高处传来的距离 |
| 缄夜 | 很轻的暗色短反射，约0.3–0.6秒；干声靠近，少量扩散延伸到两侧，保持中央对白清晰 |
| 噬渊 | 较暗、较深的空间，约0.7–1.1秒；削弱混响的浑浊低频，保留本体的清晰字头与颗粒 |

空间版先尝试约8%–15%的湿声，以对白清晰为准。如果需要“另一个存在”的暗影，可在后期加入极轻、听不出第二套台词的尾部反射；不要让三位神共用一层明显的电子低八度。语音生成阶段仍交付单一声线，方便重做混音。

## 交回游戏的文件规格

先交付以下三个核心文件即可：

```text
whisper_sun.wav
whisper_night.wav
whisper_maw.wav
```

- 推荐保留模型最高质量的原生 WAV，核心干声优先单声道。已认可的噬渊 B 使用原生24 kHz、24-bit PCM、单声道，直接导入游戏；其他制作工具可使用48 kHz。不要仅靠重采样或转码宣称提升质量。
- 完整保留台词，单句通常2.5–5秒；开头约50–100毫秒余量，结尾保留自然呼吸与收音。自然表达优先，不强拉伸到指定秒数。游戏字幕时长会随音频长度调整。
- 保留清晰、无配乐、无环境声的干声；可选空间版另存 `whisper_sun_wet.wav` 等，避免覆盖干声。
- 每条另外保留2–3个候选 take，并保存对应角色声线ID/预设和生成提示词。交付时标明推荐take。
- 三条之间主观响度接近，无破音、截字、爆音、明显电流声或强烈齿音。先保留至少约3 dB峰值余量，不依靠激进限幅把三个角色压成相同的音色。
- 使用原台词时可替换现有 `Assets/_Project/Resources/Audio/Harbor/` 中的同名文件，并保留 `.meta`；使用候选新台词时要同步 `HarborSoundscape.WhisperText`。噬渊 B 已接入，认可源文件与原始干声保留在证据目录；后续替换需同步认可清单，避免旧脚本覆盖。

## 挑选结果时的五项检查

1. 只听无混响干声，能否区分燧日对净化的确信、缄夜的疏离、噬渊的交易感。
2. 呼吸、重音和停顿是否服务于句意，是否存在每个字一样长、每句一样起伏的问题。
3. 普通话每个字都能听清；低声播放时仍能理解，不需要靠字幕猜台词。
4. 连听五遍是否仍自然，是否出现夸张气声、口水音、假低音或反复突兀的停顿。
5. 放入已有海潮与战斗音效中，角色意图和关键词仍然可辨，空间效果保持克制。

配套背景音乐见[AI配乐提示词](雾港低语_AI配乐提示词.md)。神明语音、环境声与BGM保持独立文件，便于游戏分别控制音量、暂停和触发时机。
