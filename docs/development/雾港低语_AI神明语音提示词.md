# 《雾港低语》AI 神明语音提示词

开发记录署名：Shen Hanyang

日期：2026-10-18；最新方向更新：2026-10-20

用途：将三段偏机械的系统合成语音替换为有角色表演的中文神明声音。本文保留选角方向、生成提示词、准确台词与音频规格。2026-10-18，用户认可噬渊本地 B 方案：“b方案我觉得可行”。2026-10-20，用户要求“深渊般的嘶哑感加上野兽的感觉”，随后要求 B、C、D 叠加试听，并反馈“你别说这样效果还真行”。**当前认可的是 B+C+D 等权叠加的实际空间试听版：深渊嘶哑、兽性与多层神性。** 老 B 保留历史认可，C、D 单独版本未获独立认可。燧日已于同日选定 A“圣光神谕”，缄夜随后选定 A“月下低语”，两次选择的用户原话均为“a吧”；三神游戏内混音尚待实际试听。

当前认可音源为 [BCD 三层空间试听版](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/maw-bcd-overlap-space.wav)，制作基准为[三层干声](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/maw-bcd-overlap-dry.wav)及[完整叠加配方](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/mix-recipe.json)，不能只用 B 或单独 C、D 代替。本轮接入结果见 [bcd-overlay/approved-integration.json](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/approved-integration.json)。[认可清单](../../tools/approved_harbor_voices.json)用于保存当前源文件、SHA256、用户反馈和生成记录，避免旧系统语音覆盖。认可仅适用于噬渊，不能把该声线直接用于其他神明。

燧日独立认可音源为 [A“圣光神谕”大厅空间试听版](../evidence/current/sun-voice-trial-2026-10-20/qwen-v1/sun-qwen-a-space-listen.wav)，温厚庄严、宏大正义光明；后续台词以 [A 原始干声](../evidence/current/sun-voice-trial-2026-10-20/qwen-v1/sun-qwen-a-dry.wav)作为身份参考，实际试听文件和[明亮大厅后期配方](../evidence/current/sun-voice-trial-2026-10-20/recipe/finish_sun_samples.py)作为制作基准。燧日本轮接入结果见 [approved-integration.json](../evidence/current/sun-voice-trial-2026-10-20/approved-integration.json)。两位神明保持独立身份，游戏内听感仍待实际验证。

缄夜独立认可音源为 [A“月下低语”轻空间试听版](../evidence/current/night-voice-trial-2026-10-20/qwen-v1/night-qwen-a-space-listen.wav)：黑夜女神，神秘、清冷，疏离静谧的成熟女中音。后续台词以 [A 原始干声](../evidence/current/night-voice-trial-2026-10-20/qwen-v1/night-qwen-a-dry.wav)作为身份参考，以实际试听文件和 [12% 轻空间后期配方](../evidence/current/night-voice-trial-2026-10-20/recipe/finish_night_samples.py)作为制作基准。[认可记录](../evidence/current/night-voice-trial-2026-10-20/approval.json)与[本轮接入报告](../evidence/current/night-voice-trial-2026-10-20/approved-integration.json)保存选择和验证状态；B“永夜神谕”未选用。

神明的权柄与性格依据[神明赐福系统](../../gdd/design/gdd/02_神明赐福系统.md)和[叙事与文案风格指南](../../gdd/design/gdd/07_叙事与文案风格指南.md)。2026-10-20，用户明确将缄夜声音方向定为“黑夜女神，神秘，清冷”，并试听选定 A“月下低语”的成熟女中音与疏离静谧演绎。其他未明确的性别和年龄感属于声音选角建议；原设定没有明确神明的性别，不据声音选角擅改世界观或 GDD。叙事中对三神的第三人称仍统一使用“祂”。

## 推荐的三神选角

| 神明 | 声音性别与年龄感 | 核心音色 | 表演中的神秘感 |
| --- | --- | --- | --- |
| 燧日 · The Kindled Sun | 男性，约 40–55 岁的成熟感 | 已认可 A“圣光神谕”：开阔饱满、明亮温暖的成熟男声，字音清晰 | 温厚庄严，宏大、正义、光明；有威严且坚定的神明宣告感 |
| 缄夜 · The Muted Night | 用户明确的黑夜女神方向；成熟女声 | 已认可 A“月下低语”：偏低柔和的成熟女中音，神秘、清冷 | 疏离、静谧，近距离而克制的女神提醒；以实际认可音频保持身份，B 未选用 |
| 噬渊 · The Devouring Maw | 男性，约 45–65 岁的成熟感 | B+C+D 三层等权叠加，低沉如深渊，显著嘶哑，带野兽般的胸喉共鸣 | 古老、饥饿、有意识的神明正在开价；兽性与多层神性共存，中文仍可辨 |

整体方向：**能听见一个有意识、有意图的存在正在说话。** 自然呼吸、语义重音和句中停顿应服务于各神不同的存在感；燧日允许正面昂扬、庄严投射与开阔的宣告，不统一要求三神都贴耳、低音量或只暗示未说出的条件。三神音色应在干声条件下就能区分。

## 2026-10-18 反馈与联网选型

用户确认音乐问题已解决，当前神明语音仍有明显机械感。后续配音以自然中文韵律、清楚的台词意图和各神不同的角色表演作为验收依据；增加混响或压低声音不能代替干声质量。

本轮实际试听反馈：ElevenLabs 公开入口的 Martin Li 声线、原台词“献出理智，换取力量。”被用户判定“声音没有神明感，像主持人念稿子”，该候选淘汰。自然流畅的低男声本身不构成合格配音；噬渊必须有对玩家近距离开价的对象感、耐心与笃定的压迫感。后续小样同时保留干声和独立的空间效果版，以完整听感检验神性，避免再次交付主持人或宣传片旁白式表演。

原有 `tools/generate_harbor_voices.ps1` 使用 Windows `System.Speech` 的 Huihui、Yaoyao、Kangkang 声音，`tools/generate_harbor_audio.py` 再做降速、模拟气声和混响。此次由脚本核实了旧制作路线，未重新试听旧声音。噬渊在 2026-10-18 以认可的 Qwen B 替换旧素材，2026-10-20 最新认可更新为 BCD 三层空间版；燧日也于 2026-10-20 独立选定 A，接入结果见其本轮记录。缄夜于同日独立选定 A“月下低语”，本轮以实际认可试听源接入，状态见[缄夜接入报告](../evidence/current/night-voice-trial-2026-10-20/approved-integration.json)。三神分别保留各自认可表演与独立空间处理。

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
- A“近距离开价”干声 3.68 秒，生成约 14.4 秒，未选用；B“沉静的古老存在”干声 3.52 秒，生成约 12.9 秒，用户当时认可，作为 2026-10-18 版本的制作基准。
- 各自保留原始干声、独立的轻空间版和调平音量的试听副本。后期为 15% 暗色反射、约 1 秒名义衰减，不变调；试听副本按相同有效片段 RMS 对齐，未通过压缩提高压迫感。
- 2026-10-18 的[试音与记录](../evidence/current/harbor-voice-trial-2026-10-18/README.md)保留 B 的认可、配方与当时接入结果：B 空间试听版逐字节复制为游戏 `whisper_maw.wav`，保留原 `.meta`；24kHz、单声道、PCM24、约 4.60 秒，字幕自动显示约 4.95 秒。旧 B 当时的 Unity 资源加载与既有音频资产测试通过（12 个资产）；未实际试听游戏内混音。这些历史检查不作为本轮 BCD 接入验证。合成进程结束后已释放模型占用。
- B 原始干声保留为历史版本及当前三层配方中的一个源声部；2026-10-20 的 C、D 小样按下述新方向重新生成，并参与最终认可的 BCD 叠加版。后续台词应以当前三层实际音频与配方检验整体身份，若尝试官方 Base 参考音频流程，须另行验证。保存的 seed 412202 与完整提示词用于追溯，不保证换台词后的音色一致；不以重复 VoiceDesign 生成替代声线一致性检查。

### 2026-10-20 噬渊方向更新：深渊嘶哑与兽性

用户原话：“这个神明应该是那种深渊般的嘶哑感加上野兽的感觉，你再试试。”这更新了噬渊本轮试音的验收方向：仅有低沉、少量沙砾感或礼貌交易感已不足，干声就应听见显著的嘶哑、深处传来的厚重感和兽性喉腔共鸣。祂仍是能理解并提出交易的神明，中文台词必须完整可辨；有意的兽性发声不等于数字削波、失控乱吼或把字压糊。

本轮先用同一句“献出理智，换取力量。”比较两个强度，分别保留干声和独立空间试听版：

| 候选 | 本轮制作目标 | 判断重点 |
| --- | --- | --- |
| C · 深渊嘶哑 | 显著的有机嘶哑，厚重胸喉共鸣，低吼融入发声，兽性受控 | 比 B 明显更接近深渊与野兽，同时保持句意、辅音与自然停顿 |
| D · 强兽性 | 在 C 的方向上增强粗粝、胸喉震动与低吼共鸣，让庞大掠食者的存在感更明显 | 更强的兽性仍能说清每个字，不演成无意识咆哮，不以过载失真增加强度 |

C、D 已生成干声、空间版与调平音量的试听副本，见[本轮试听与制作记录](../evidence/current/harbor-voice-trial-2026-10-20/README.md)。用户随后要求“将bcd重叠在一起我听听效果”，试听[BCD 三层空间版](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/maw-bcd-overlap-space.wav)后反馈：“你别说这样效果还真行”。该实际叠加版本成为当前认可基准；不是 C 或 D 单独通过认可。先按此完整基准扩展后续台词并核对一致性；这项反馈仅更新噬渊，不改变燧日与缄夜的独立选角要求。

当前制作基准：B 的分句节奏作为参照，C、D 保音高调整各分句时长后对齐；三个源声部各自调平有效片段 RMS，再以各 1/3 权重、全部居中叠加，统一加入 15% 暗色反射和约 1 秒名义衰减。三层干声约 3.52 秒，认可空间版约 4.60 秒；不变调，不增加动物音效，不通过数字过载制造嘶哑。分句对齐不代表逐字同步；实际声音与[配方](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/mix-recipe.json)优先于文字描述。本轮接入结果见 [bcd-overlay/approved-integration.json](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/approved-integration.json)，游戏内听感仍待实际验证。

## 怎样交给语音 AI

1. 使用支持中文表演、声线设计或角色配音的生成工具。把下方“声线与表演提示词”放进风格/描述栏，把“实际朗读文本”单独放进台词栏。
2. 尚未选角的神明先用同一条主录音台词比较候选音色；噬渊以已认可的 BCD 三层实际音频与配方作为整体身份参照。分别保存源声部、工具提供的 voice ID、预设或参考音频，后续句子复核三层组合后的完整听感。固定种子只在工具支持时使用，它本身不保证角色一致。
3. 同一声线可分别生成“赐福”和“低理智”两种表演，保持可理解的普通话与相同身份。具体表演按各神方向执行；燧日以已认可 A 的原始干声为身份参考，保持宏大、正义、光明，不强制改成贴耳低语。
4. 先取得清晰干声，再另交独立空间版本；燧日沿用已认可的明亮大厅配方，缄夜沿用已认可 A 的 12% 轻空间、0.6 秒名义衰减配方。始终保留原始干声，空间不能遮住台词。
5. 提示词、括号中的动作说明、文件名、角色名标签不朗读。只有台词栏中的文字需要出声。工具不支持独立风格栏时，在总提示词中明确区分“导演说明”和“唯一需要朗读的文本”。

## 1. 燧日：男性，宏大、正义、光明的神明宣告

### 2026-10-20 选角认可：A“圣光神谕”

用户原话：“现在我们来敲定燧日的声线，这个得是宏大的正义的光明的”。本轮燧日据此更新为开阔饱满、明亮温暖的成熟男声，威严、坚定，有神明宣告感。允许正面昂扬、庄严的声音投射，以及独立的明亮大厅空间；宏大感来自发声支撑、语义和气度，不能只提高音量、堆混响或变成主持人、宣传片和喊口号。

本轮制作同一句“余火未熄，向光而行。”的两个代表性小样，分别保留干声与空间试听版，归档于 `docs/evidence/current/sun-voice-trial-2026-10-20/`。用户试听后于 2026-10-20 选择 A，原话：“a吧”。

| 燧日候选 | 目标方向 | 对比重点 |
| --- | --- | --- |
| A · 圣光神谕（温厚庄严，已认可） | 明亮温暖、饱满开阔，古老神明从容赐福，以温厚与庄严照亮听者 | 后续以实际认可空间试听版与原始干声复核温度、神性和坚定感 |
| B · 烈日裁决（恢宏威严，未选用） | 更辉煌坚实、恢宏威严，像烈日从高处宣告不可动摇的裁决 | 保留选角对照，不作为燧日当前身份参考 |

实际认可音源为 [sun-qwen-a-space-listen.wav](../evidence/current/sun-voice-trial-2026-10-20/qwen-v1/sun-qwen-a-space-listen.wav)，约 4.64 秒、24kHz、单声道、PCM24。后续台词以 [A 原始干声](../evidence/current/sun-voice-trial-2026-10-20/qwen-v1/sun-qwen-a-dry.wav)作为身份参考，以此次真实试听文件和 [finish_sun_samples.py](../evidence/current/sun-voice-trial-2026-10-20/recipe/finish_sun_samples.py)的 18% 明亮大厅、1.5 秒名义衰减为制作基准。本轮接入验证见 [approved-integration.json](../evidence/current/sun-voice-trial-2026-10-20/approved-integration.json)，游戏内混音仍待实际试听。

完整生成与配方见[燧日本轮记录](../evidence/current/sun-voice-trial-2026-10-20/README.md)，生成期 JSON 状态保留历史快照，不重写为认可后的状态。此处的“正义、光明”是声音与表演要求；世界观中燧日的太阳、灼烧与净化权柄保持原设定，不凭声线要求另行断言祂在叙事中的善恶，也不把“隐藏代价”设为每句表演的唯一重心。噬渊已认可的 BCD 方案保持独立。

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“燧日”设计并表演一段中文角色配音。

声音为成熟男性，听感约40至55岁，明亮温暖的男中音，开阔、饱满、厚实，有充足自然胸腔支撑与通透共鸣。祂代表太阳、灼烧与净化。听感宏大、正义、光明，像一位古老神明从高处向听者宣告神谕；温厚而威严，从容、坚定，具有照亮前路的力量。

使用自然、完整可辨的普通话，发声开阔且有支撑，允许庄严投射与正面昂扬，保持适度音量。“余火”温暖而有生命力，“未熄”坚定落稳；中间自然停约0.3至0.5秒；“向光而行”像神明给出的庄严指引，重心自然落在“光”，句尾坚定收束，不刻意藏起未说出的条件。句内有真实轻重与速度变化，保留少量自然呼吸。整体约3至5秒，以完整表演为先，不拖长每个字制造恢宏。

先生成一位演员的一条完整干声，居中、安静录音环境，保留开阔自然的发声，不强制贴耳近讲。神明的宏大感应在干声中成立，明亮大厅空间另行处理。排除主持人播报、广告腔、宣传片旁白、喊口号、失控喊叫、逐字等时念读、每句相同的音高曲线、机械断句、持续夸张气声、强制降八度和电子声。不添加配乐、火焰、钟声或环境声音。不朗读这段说明，仅朗读另附台词。
```

以上作为已认可 A“圣光神谕（温厚庄严）”的导演方向，实际表演以试听文件为准。B 选角时另加“声音更辉煌坚实，增加自然胸腔支撑、威严与庄严投射，像烈日高处宣告不可动摇的裁决；保持光明与正义感，中文仍自然清晰，不提高成喊叫，不读成宣传口号”，B 未选用。实际生成使用的完整提示词、seed 与文件信息由本轮试音记录保存。

### English voice-direction prompt

```text
Original male deity voice for Whisper of the Drowned Port. Mature, perceived age 40-55. A bright, warm, full-bodied baritone with open resonance and natural chest support. The Kindled Sun embodies sunlight, burning and purification. Convey grandeur, justice and radiance through a majestic, firm divine proclamation, with warmth and ancient composure. Speak natural, clearly intelligible Mandarin with supported projection and a positive, solemn lift at a moderate level. Let the first clause feel alive and unwavering, pause naturally for 0.3-0.5 seconds, then deliver the second as a luminous, authoritative guidance, stressing the idea of light and settling the ending firmly. Keep natural breath, stress and changing syllable timing. The performance need not be a close-ear whisper or imply a hidden price in every phrase. Aim for a natural 3-5 seconds. One centered dry actor performance in a quiet recording; create a separate bright, spacious hall version afterward. Grandeur must already exist in the dry delivery. No music or ambience. Avoid host or newsreader diction, advertising, trailer narration, slogan chanting, uncontrolled shouting, robotic cadence, equal syllable timing, excessive breathiness, artificial octave drops or electronic processing. Speak only the separately supplied Chinese line; never read the directions or character label. This describes vocal character and performance, not a change to the deity's narrative morality.
```

The selected voice is A, “Holy Light Oracle”, as heard in the approved spatial listening file. For the unselected B audition, the added direction was: “Make the mature voice more radiant, substantial and majestic, with stronger natural chest support and solemn projection, as if the sun is pronouncing an unwavering judgment from above. Preserve the sense of justice and light, natural Mandarin and clear words. Do not turn it into shouting or a promotional slogan.”

### 实际朗读文本：当前游戏直接替换版

```text
余火未熄，向光而行。
```

文件名：`whisper_sun.wav`。当前字幕已使用这句；当前认可源为 A 大厅空间试听版，保持原文。本轮原样接入与验证结果见 [approved-integration.json](../evidence/current/sun-voice-trial-2026-10-20/approved-integration.json)。

低理智表演附加说明：以已认可 A 原始干声为参考，保持同一明亮、饱满的成熟男声，以更集中的坚定感给出指引，仍保留光明与庄严，不自动改成贴耳低语、阴暗威胁或怒吼。新表演须与当前认可声音复核身份一致性。

## 2. 缄夜：黑夜女神，神秘、清冷

### 2026-10-20 选角认可：A“月下低语”

用户原话：“来定下缄夜，关键词：黑夜女神，神秘，清冷”。这是缄夜当前的声线验收方向，优先于早先将偏低女中音、贴耳低声或情感疏离作为统一要求的建议。干声应能听见一位成熟女神的存在：安静而有分量，清冷、神秘，掌握听者尚不知晓的事；自然中文与清楚台词是基础。神性不依靠单纯压低音高、持续漏气或堆混响制造，也不套用燧日的光明宣告或噬渊的兽性层叠。

本轮用原台词“别出声，它在听。”制作两个代表性方向，每个候选是一位独立演员的一条完整源声表演，分别保留干声与同样轻空间的试听版，不将 A、B 叠加。用户试听后于 2026-10-20 选择 A，原话：“a吧”。当前认可为 A“月下低语”，B“永夜神谕”未选用。

| 缄夜候选 | 目标方向 | 对比重点 |
| --- | --- | --- |
| A · 月下低语（疏离静谧，已认可） | 疏离、静谧的冷月低女中音；克制、从容，少量自然气息 | 以实际认可音源复核成熟女神的存在感、清冷与神秘；贴近感不变成 ASMR |
| B · 永夜神谕（清冽威仪，未选用） | 清澈、冷冽的中女声，声音更有支撑，带克制的神谕威仪 | 保留选角对照，不作为缄夜当前身份参考 |

实际认可音源为 [night-qwen-a-space-listen.wav](../evidence/current/night-voice-trial-2026-10-20/qwen-v1/night-qwen-a-space-listen.wav)，71999 帧、2.999958 秒、24kHz、单声道、PCM24；SHA256：`122fe44de227d5a354e4f0ea71361ee3c1285b67fa20404fb791c845a5ce4e5f`。后续台词以 [A 原始干声](../evidence/current/night-voice-trial-2026-10-20/qwen-v1/night-qwen-a-dry.wav)作为身份参考，以实际试听文件和 [finish_night_samples.py](../evidence/current/night-voice-trial-2026-10-20/recipe/finish_night_samples.py)的 12% 轻暗色空间、0.6 秒名义 RT60 为制作基准。

两版实际试音、完整生成指令与后期配方见 [2026-10-20 缄夜声线记录](../evidence/current/night-voice-trial-2026-10-20/README.md)。8 个 WAV 的生成阶段文件与样本检查已通过；最终认可状态以 [approval.json](../evidence/current/night-voice-trial-2026-10-20/approval.json)为准，原样接入与 Unity 验证状态见 [approved-integration.json](../evidence/current/night-voice-trial-2026-10-20/approved-integration.json)，游戏内混音仍待实际试听。生成阶段 JSON 保留当时快照，不重写为认可后的状态。

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“缄夜”设计并表演一段中文角色配音。

声音为成熟女性，是一位神秘、清冷的黑夜女神。祂代表黑夜、隐匿与沉眠；安静、从容、稳定，有超越凡人的存在感，仿佛知道听者尚未察觉的事，却只需极少的话便能让对方屏息。保留自然声带支撑和完整字音，清冷不等于没有生命的机械声，神秘不依靠持续气声或夸张阴森腔。

使用自然普通话，轻声且有分量，让字词完整、清楚。“别出声”是女神从容而确定的提醒，克制、平稳；中间自然停约0.35至0.6秒，再把“它在听”说得更轻、更笃定，重心自然落在“听”，尾音干净收束。它指向原文中未说明的未知对象，不能替换为女神自己或补充解释。句内轻重和速度自然变化，保留少量自然呼吸，不要每个字都带气。整体约2.5至4秒，以自然完整表演为先，不拉长元音来凑时长。

本条候选生成一位演员的一条完整表演，干声、居中。女神身份、神秘与清冷应在干声中成立；空间效果另行处理，不预先叠层。排除甜妹腔、幼态声、撒娇、性感喘息、ASMR口水音、鬼片尖叫、舞台朗诵、主持人或客服腔、机器人念字、持续漏气和过多颤音。不用人工降八度或左右耳切换。不要加入重混响、回声、配乐、风声或其他声音。不朗读导演说明，只朗读另附台词。
```

A“月下低语”演绎附加说明（已认可）：“采用疏离静谧的冷月低女中音，柔和而有自然支撑，少量气息，像女神在安静夜色中给出近距离提醒；情感克制，保留从容的分量，不变成普通耳语或性感气声。”实际表演以认可音源为准。

B“永夜神谕”演绎附加说明（未选用）：“采用清澈冷冽的中女声，较 A 更通透、发声更有支撑；以克制的神谕威仪体现成熟黑夜女神。提醒仍安静、自然，保持清冷与神秘，不提高成喊叫，不读成舞台朗诵或威吓命令。”

### English voice-direction prompt

```text
Original mature female deity voice for Whisper of the Drowned Port. The Muted Night is a mysterious, cool and composed goddess of night, concealment and sleep. She has a quiet but unmistakable divine presence, aware of something the listener does not yet understand. Convey mystery and coolness through natural supported phonation, composure and precise intent; not a lifeless monotone, constant airy leakage or exaggerated sinister acting. Speak natural, clearly intelligible Mandarin quietly, with weight. The first clause is a calm, certain warning; pause naturally for 0.35-0.6 seconds. Make the second clause softer and even more certain, with restrained emphasis on the final word. Preserve the supplied unknown third-person referent; do not change it into the goddess herself or explain it. Keep subtle natural breath and varied syllable timing. Aim for a natural 2.5-4 seconds without stretching vowels. Generate one centered dry actor performance for this candidate; mystery, coolness and the presence of a mature goddess must already exist in the dry voice. Process the light space separately, without layering candidates. No stereo ear switching, music, ambience, artificial octave drops or added effects. Avoid robotic delivery, host or customer-service diction, cute or childish tones, erotic breathing, ASMR mouth sounds, constant airy leakage, horror shrieks, stage declamation, melodrama or heavy echo. Speak only the separately supplied Chinese line, not these instructions.
```

For the selected A, “Moonlit Whisper”, append: “Use a soft, naturally supported low mezzo voice, like a distant cool moon. Quiet, restrained and composed, with only a trace of breath and an intimate warning. Preserve the weight of a mature goddess; avoid ordinary breathy whispering or sensual delivery.” The actual approved listening file is the performance reference.

For the unselected B, “Eternal Night Oracle”, the added direction was: “Use a clear, cool, crystalline mid-range female voice with more supported clarity than A. Convey restrained oracular authority and the presence of a mature goddess of night. Keep the warning quiet, mysterious and natural; avoid shouting, stage declamation or an aggressive command.”

### 实际朗读文本：当前游戏直接替换版

```text
别出声，它在听。
```

文件名：`whisper_night.wav`。当前认可源为 A“月下低语”轻空间试听版，本轮以实际试听文件原样接入，结果见 [approved-integration.json](../evidence/current/night-voice-trial-2026-10-20/approved-integration.json)。此处保留现有字幕原文；“它”保持未知对象的模糊指代，不在配音中补充解释或姓名。

低理智表演附加说明：以已认可 A 原始干声为参考，保持同一女声、成熟女神身份与疏离静谧的清冷演绎，第一个小句克制而平静，停顿可略延长，末句带一点“早已被发现”的确定感。保持认可演绎的贴近感；不要加入笑声、突然变调或尖叫。新表演须与当前认可声音复核身份一致性。

## 3. 噬渊：深渊嘶哑、兽性与 BCD 多层神性

本节保留 C、D 源声部的导演方向，最终制作采用 2026-10-20 已认可的 B+C+D 等权叠加空间版。三个源声部可以分别生成清晰干声，再按实际配方对齐、叠加与统一加空间；“源声部单独生成”不构成噬渊最终成品必须单声部的限制。B 的实际生成提示词、seed 和环境参数仍以 [maw-qwen-b-dry.json](../evidence/current/harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-dry.json) 为准，C、D 各自元数据保持生成时记录。

### 可直接复制的中文提示词

```text
为原创黑暗海港奇幻游戏《雾港低语》的神明“噬渊”设计并表演一段中文角色配音。

声音为成熟男性，听感约45至65岁，低沉、厚重，像从深渊底部传来。嗓音有显著的有机嘶哑和粗粝颗粒，发声中带野兽般的胸喉震动与低吼共鸣。祂代表吞噬、暗潮与交易，是古老、饥饿、具有意志与思考的神明；兽性始终受祂的意识控制，祂知道自己正在向玩家索取什么。

使用自然普通话，低音量但发声有重量。嘶哑和兽性共鸣必须在干声中就能听见，同时保留中频、辅音和完整字音。把“献出理智”说成一个沉着而危险的条件，重心落在“献出”；停约0.3至0.5秒，再把“换取力量”说得稍慢，像深处的掠食者确认已经谈妥的价格。“力量”带克制的饥饿与满足，不做戏剧化大笑。整体约3至5秒，句内有自然速度变化，不靠逐字拖长制造低沉。

为三层成品先生成这一源声部的一条完整干声，居中、近讲，保留自然呼吸；最终允许 B、C、D 三声部按认可配方叠加。允许有意、受控的兽性喉音与低吼纹理；不添加独立的咆哮、吼叫或呼吸音效。排除无意识乱吼、吞掉字音的嘶吼、夸张反派腔、数字削波与过载破音、强制降八度、过重低频、电子声、失控错位的台词堆叠、机器人节拍和宣传片旁白。不要加水声、低频轰鸣、配乐、重混响或反向回声。不朗读导演说明，只朗读另附台词。
```

上述提示词可用于 C 的导演方向。D 可在声线描述后追加：“进一步增强有机嘶哑、胸喉震动和野兽低吼共鸣，让巨大的深渊掠食者感更明显；保持同一条中文完整表演，所有字音仍清楚，音量和数字失真不增加。”本轮实际执行的完整提示词分别以 [C 生成记录](../evidence/current/harbor-voice-trial-2026-10-20/qwen-v2/maw-qwen-c-dry.json)和 [D 生成记录](../evidence/current/harbor-voice-trial-2026-10-20/qwen-v2/maw-qwen-d-dry.json)为准。

### English voice-direction prompt

```text
Original male deity voice for Whisper of the Drowned Port. Mature, perceived age 45-65. Deep and weighty, as if emerging from an abyss, with pronounced organic hoarseness, coarse rasp, beast-like chest and throat resonance, and a controlled low growl woven into speech. The Devouring Maw is an ancient, hungry god with awareness and intent, calmly offering a dangerous bargain. Its animal presence is governed by intelligence. Speak natural Mandarin at low volume with clearly audible consonants, full syllables and useful midrange detail. The rasp and beast-like resonance must already be present in this dry source stem. Stress the offering in the first clause, pause naturally for 0.3-0.5 seconds, then deliver the second slightly slower, as a vast predator confirming an agreed price. Restrained hunger and satisfaction at the end, without laughter. Aim for a natural 3-5 seconds. Generate this centered dry source performance without music, ambience or separate roaring effects. The final approved character combines B, C and D at equal weights using the saved alignment and spatial recipe; three planned layers are intentional. Allow organic growl texture; avoid unintelligible roars, swallowed words, robotic pacing, villain caricature, digital clipping, overloaded distortion, artificial octave lowering, boomy sub bass, electronic processing, uncontrolled mistimed speech overlap or trailer narration. Speak only the separately supplied Chinese line; do not read the instructions.
```

For D, append: “Increase the organic hoarseness, chest and throat vibration, and beast-like growl resonance for a stronger sense of a vast abyssal predator. Keep every Mandarin syllable intelligible within one complete performance; do not increase loudness or digital distortion.”

### 实际朗读文本：当前游戏直接替换版

```text
献出理智，换取力量。
```

文件名：`whisper_maw.wav`。当前认可源为 BCD 三层空间试听版，字幕原文保持一致。本轮接入结果见 [bcd-overlay/approved-integration.json](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/approved-integration.json)。

低理智表演附加说明：沿用 BCD 组合后的整体音色、兽性强度与多层神性，减少解释感，略微靠近麦克风，让“献出”更轻、“力量”更有饥饿的满足感。保留有意识神明的耐心与确定，不额外升级为乱吼或糊字。

## 通用负面提示词

有独立 Negative Prompt 输入框时直接复制；没有该输入框时将其作为导演说明的末段。噬渊有意的嘶哑、兽性喉音、受控低吼共鸣与按配方对齐的 BCD 三声部属于已认可方向，不作为通用排除项；需要排除的是失控错位、使台词不可辨的重叠。燧日与缄夜仍按各自提示词保持独立音色与原单声部方向，不额外加入这些特征。

燧日允许宏大、正义、光明的正面昂扬与庄严宣告，明亮大厅空间可以独立制作；排除的是主持人／宣传片式念稿、口号式表演及遮盖台词的混响，不是所有有力投射或大厅反射。缄夜以已认可 A 的黑夜女神、神秘、清冷与近讲静谧演绎为基准；噬渊的既定层叠配方不因此改变。

```text
Robotic TTS, synthetic cadence, equal syllable duration, monotone, repetitive pitch contour, unnatural word breaks, missing consonants, slurred Mandarin, host or newsreader diction, customer-service voice, advertising voice, trailer narration, slogan chanting, exaggerated villain acting, unintelligible roaring, uncontrolled shouting, screams, swallowed words, childish voice, seductive panting, ASMR mouth clicks, constant breath leakage, excessive vibrato, artificial octave drop, electronic vocoder, overloaded digital distortion, digital clipping, boomy sub bass, uncontrolled mistimed speech overlap that obscures the words, background music, environmental sounds, reverb that obscures speech, distinct echo repeats that blur words, reading the instructions, reading the character label, added words.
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

燧日以已认可 A 的原始干声和明亮大厅空间版为基准；缄夜以已认可 A 的原始干声和轻空间试听版为基准。噬渊采用已认可的 BCD 三层组合与统一空间处理，按实际音频和配方作为制作基准。以下提示不要求语音生成模型精确执行毫秒或频率参数。

| 角色 | 可选空间处理 |
| --- | --- |
| 燧日 | 认可 A 配方：18%明亮大厅湿声、1.5秒名义衰减，45／69／97／139ms早期反射；保留中央干声、温厚庄严与开阔投射，不加叠声 |
| 缄夜 | 认可 A 配方：12%轻暗色空间、0.6秒名义RT60，27／43／73ms早期反射，50ms漫反射起点，350–6500Hz房间频段；中央单声部，保留贴近、清冷与静谧，不叠声 |
| 噬渊 | 认可 BCD 配方：三个调平、分句对齐的干声等权居中混合，再统一加15%暗色反射、约1秒名义衰减；保留嘶哑、兽性、多层神性与清晰台词 |

燧日按此次实际认可试听文件及 `finish_sun_samples.py` 参数复现，保留原始干声与明亮大厅空间版；缄夜按实际认可的 A 试听文件及 `finish_night_samples.py` 参数复现，保留 A 原始干声，不混入未选 B。噬渊保留 B、C、D 三份源声部、对齐后的三层干声与认可空间版，方便复现和重做混音；不把三条已有混响的空间版再次堆叠。不要让三位神共用一层明显的电子低八度。

## 交回游戏的文件规格

先交付以下三个核心文件即可：

```text
whisper_sun.wav
whisper_night.wav
whisper_maw.wav
```

- 推荐保留模型最高质量的原生 WAV，核心干声优先单声道。当前认可的噬渊 BCD 空间版为24 kHz、24-bit PCM、单声道；其他制作工具可使用48 kHz。三声部全部居中混合与单声道输出不冲突。不要仅靠重采样或转码宣称提升质量。
- 完整保留台词，单句通常2.5–5秒；开头约50–100毫秒余量，结尾保留自然呼吸与收音。自然表达优先，不强拉伸到指定秒数。游戏字幕时长会随音频长度调整。
- 保留清晰、无配乐、无环境声的干声；可选空间版另存 `whisper_sun_wet.wav` 等，避免覆盖干声。
- 每条另外保留2–3个候选 take，并保存对应角色声线ID/预设和生成提示词。交付时标明推荐take。
- 三条之间主观响度接近，无破音、截字、爆音、明显电流声或强烈齿音。先保留至少约3 dB峰值余量，不依靠激进限幅把三个角色压成相同的音色。
- 使用原台词时可替换现有 `Assets/_Project/Resources/Audio/Harbor/` 中的同名文件，并保留 `.meta`；使用候选新台词时要同步 `HarborSoundscape.WhisperText`。噬渊当前认可 BCD，源声部、最终音频与配方保留在证据目录；本轮接入结果见 [bcd-overlay/approved-integration.json](../evidence/current/harbor-voice-trial-2026-10-20/bcd-overlay/approved-integration.json)。后续替换需同步认可清单，避免旧脚本覆盖；游戏内听感仍待实际验证。

## 挑选结果时的五项检查

1. 只听无混响干声，能否听见燧日宏大、正义、光明且坚定的宣告，区分缄夜成熟女神的神秘、清冷存在感，以及噬渊 BCD 组合中深渊般的嘶哑、兽性、多层神性和有意识的交易感；再比较各自空间版的完整表现。
2. 呼吸、重音和停顿是否服务于句意，是否存在每个字一样长、每句一样起伏的问题。
3. 普通话每个字都能听清；低声播放时仍能理解，不需要靠字幕猜台词。
4. 连听五遍是否仍自然，是否出现夸张气声、口水音、假低音或反复突兀的停顿。
5. 放入已有海潮与战斗音效中，角色意图和关键词仍然可辨，空间效果保持克制。

配套背景音乐见[AI配乐提示词](雾港低语_AI配乐提示词.md)。神明语音、环境声与BGM保持独立文件，便于游戏分别控制音量、暂停和触发时机。
