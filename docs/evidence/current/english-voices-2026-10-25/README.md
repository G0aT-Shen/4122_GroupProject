# 英文角色配音制作与接入

> 开发记录署名：Shen Hanyang

2026-10-25 已发布 **401 条英文录音，共 1671.70 秒（27 分 51.70 秒）**；加上沿用的 79 条噬渊非语言录音，英文目录精确覆盖中文目录的全部 **480 个角色／原文组合**。当前 [英文运行清单](../../../../Assets/_Project/Resources/Audio/Dialogue/en/manifest.json) 标记 `production_state: complete`、`planned_mappings: 480`。结果见 [发布记录](publication.json)、[技术核验](technical-verification.json) 和 [完整制作计划](production-plan.json)。

| 角色 | 新英文录音 | 参考依据 |
|---|---:|---|
| 奈特·沃德 | 192 | 原认可 A「清冷克制的调查员」干声 |
| 缄夜 | 80 | 原认可 A「月下低语」干声，保留原 12% 轻空间配方 |
| 燧日 | 80 | 当前已认可并接入的燧日首句声线 |
| 潮蚀主教 | 32 | 本轮用户明确选择的英文 B「空冷布道者」干声 |
| 骸 | 12 | 原认可中文 B「疲惫而温和的医师」干声 |
| 鸦 | 5 | 原认可中文 A「粗粝的老船夫」干声 |
| 噬渊 | 0（复用 79 处） | 原已认可的完整非语言录音；字幕翻译，声音保持无词 |

所有英文有词录音均在本机由 Qwen3-TTS-12Hz-1.7B-Base 生成，使用参考音频与对应文本作 ICL 延续，不把 seed 当作固定声纹。推理、ASR 与检查均使用本地模型，没有调用云端语音服务。英文成品为原生 24 kHz、单声道、PCM24；保留 float 原音、seed、实际合成文本、参考 SHA256、成品 SHA256、模型版本及逐句参数。除缄夜沿用原空间处理外，只整理外层静音和恒定增益，不改变音高、速度，不增加角色变声。

用户试听首批英文小样指出「主教声线和骸一样，按照原来设定做出差异化」。原主教跨语言克隆被否决，随后用户明确「采用 B，按此扩展主教台词」。英文主教因此改用本轮获选 B 的**英文原始干声和英文文本**，中文主教 B 不变。选择、两条对照样音及精确哈希见 [主教修正记录](bishop-revision/README.md) 与 [认可记录](bishop-revision/approval.json)。正式 32 条的最低新 B 参考余弦为 0.96590，每条均比骸参考更接近新 B，最小差值为 0.01884；这些指标只用于筛查漂移，不证明主观辨识度。

最终 [六角色串听](six-character-english-preview.wav) 按顺序包含奈特、缄夜、**获选英文 B 的正式主教首句**、骸、鸦、燧日。位置与字幕见 [轨道记录](preview.json)。初版包含被否决主教的小样合集保存在 `history/initial-six-character-preview/`，不作为当前交付。

自动内容筛查与人耳验收分开记录：

- 401 条全部经过不提供目标台词的本地 ASR；使用 faster-whisper small 初筛，疑点再由 medium／SenseVoice 独立复核。最终 **392 条**以无提示识别、常见缩写展开及明确同音拼写归一通过。`welled/weld`、`grown/groan`、`son/sun`、`knight/night`、`to/too/two`、`allowed/aloud` 等仅处理不可从声音分辨的拼写，不把否定、时态或相近但不同的神名发音归一。
- **9 条**的剩余差异全部位于三神专名。先要求至少一个无提示结果核对通过专名外的所有词，再仅提供 `Kindled Sun; Muted Night; Devouring Maw` 词典作复核，未提供整句目标台词。每条保留原始无提示转写、实际提示词及结果；这是专名拼写辅助筛查，不能宣称这 9 条无提示逐词通过，也不能凭它证明每个专名读音已获人耳认可。见 [ASR 汇总](asr-summary.json) 和 [限定词典记录](limited-lexicon-summary.json)。
- 16 条制作过重录，最终采用其中 15 条新 take；另一条保留原 take，因为其专名外的无提示识别更完整，见 [取舍记录](take-selection.json)。旧 take、参数与 ASR 都在 `history/`。两句将 `I've`／`didn't`／`can't`／`they're` 在合成输入中展开为完整形式，确保助动词与否定清晰；字幕与含义不改，见 [合成输入修正](../../../../tools/dialogue_voices/english-synthesis-overrides.json)。

发布前已核对：480 个现行译文完全一致；401 条原音／成品／ASR／参考哈希一致；全部 WAV 有效且为目标采样率、声道和格式；样本峰值不超过 -3 dBFS，四倍过采样估算峰值低于 -1 dBFS。中文 480 个录音资源及中文目录的 **481 个保护哈希全部保持不变**。英文新资源写入 `Audio/Dialogue/en/`，噬渊映射保持原资源路径，原中文目录未被替换。

Unity 的实际字幕、语言切换、静音、暂停恢复及最终 AudioListener 输出检查由主任务独立完成，见 [本地化运行证据目录](../localization-2026-10-25/)。本配音制作流程没有操纵 Unity，也没有逐句人工试听全部 401 条；自动识别、声纹指标和运行测试均不能代替完整自然度、情绪与混音的听感验收。

复现入口为 [英文生成工具](../../../../tools/dialogue_voices/generate_english.py) 与 [核验／发布工具](../../../../tools/dialogue_voices/english_pipeline.py)。本机合成环境为 `E:/4122Game/tmp/qwen-voice-trial/.venv`，ASR 环境为同目录 `asr-venv`；模型在 `models/` 与 `asr-models/`。生成默认两条一批并可按哈希断点续作；指定 `--ids ... --attempt N` 重录时先归档旧 take。顺序为 `generate_english.py` → `english_pipeline.py asr` → 必要时 `asr --medium`／`asr --sense`／限定 `lexicon` → `publish` → `preview`。发布门禁要求全部映射齐全且没有未解决的 `review`；ASR 必须对应当前录音哈希，不能用旧转写批准重录。
