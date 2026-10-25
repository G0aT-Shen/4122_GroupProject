# 噬渊：Base扩展批次历史与主观否决

> 开发记录署名：Shen Hanyang

**清理状态（2026-10-25）：用户最终认可卡戎版并要求删除废案。本目录旧音频、试听与旧交付ZIP已删除，原生成入口已退役；以下内容仅为历史记录，不再提供试听或音频回滚。JSON/MD/CSV及必要GUID记录保留。** 见[清理记录](../maw-retired-cleanup-2026-10-25/README.md)。

**最新验收结论：用户否决本批扩展：“不行这像老爷子吼叫”。78条Base ICL扩展未被接受，不能作为合格非人表演或继续批量制作的基准。** 原A此前单独获认可，仍保留为历史认可参考；不能把原A的认可推及全部扩展。此结论来自用户听感反馈，本记录的独立复核只检查代码、参数及既有技术证据，没有声称完成主观试听。

用户明确选择：“a效果很好，以此类推做出游戏对白需要的所有音效”。上一答展示的A实际是 `qwen-b-rough-roar.wav`（2.4秒），不是按文件名排序的 `qwen-a-low-groan.wav`。认可原音SHA256为 `253d4bc267de2d94c6e28060138c3edecdb512acd5e49063e4ce76164e453979`，原始float参考SHA为 `2e157b1e823a6751c611c3e3735b878df9161135029444b43bfa32904a4c844a`；[selection.json](selection.json) 记录该对应关系与原话。

历史技术接入已完成：79条独立录音，总181.36秒（约3分钟），曾覆盖全部噬渊会面和领取分支并替换游戏录音。原A精确字节保留；其余401条角色映射及音频不变。EditMode8/8、PlayMode11/11通过，包含真实神明UI首遇/后续会面、精确对白切换与最终输出/静音对照。旧78个猫感资源已备份并退出Resources。这些是接入和数值检查的历史结果，不能覆盖后来“像老爷子吼叫”的否决，也不能据此将本批写成已获接受。

## 路线差异与修正依据

| 项目 | 历史认可A | 本批78条扩展 |
| --- | --- | --- |
| 模型与调用 | `Qwen3-TTS-12Hz-1.7B-VoiceDesign` / `generate_voice_design` | `Qwen3-TTS-12Hz-1.7B-Base` / `generate_voice_clone` |
| 非人表演条件 | 显式instruction要求巨大古老非人、极低稳定共鸣、干燥砂纸嘶哑、开放喉腔、粗吼、下降收尾，并排除词句/猫感等 | A原始float参考、`ref_text=Hrrrraaaah...`、`x_vector_only_mode=false`；没有携带VoiceDesign的非人表演instruction |
| 拟声与时长 | 单次 `Hrrrraaaah...`，2.4秒 | 多组ah/uh/uu元音、问号、双气息和时长分组；这些是模型输入差异，不是已验证表演能力 |
| 随机参数 | seed41222511；显式设置non_streaming及130 token上限，原快照没有记录完整采样默认值 | 多个seed及修复偏移，显式temperature/top-k/top-p/repetition等；不能假设与原A采样过程相同 |
| 后期 | 只施加恒定增益，保留整段 | 外层静音裁剪、4ms边界淡化、恒定增益；没有变调、变速、叠声或空间效果 |
| 验收 | 用户曾明确说A效果很好 | 用户明确否决其“像老爷子吼叫” |

从记录可确认，批量制作改变了模型、条件输入与采样过程，并非在原VoiceDesign表演指令下继续制作。最值得先验证的解释是：Base保留了参考的一部分说话人特征，却未保留使A成立的具体非人发声方式；拟声元音变化也可能让模型回到人类发声习惯。这是结合流程差异和用户反馈提出的诊断假设，尚未通过逐段听感或声学实验定位具体丢失环节。

参考声纹cosine最低0.91556衡量的是嵌入相似度，既没有验证“怪物感”，也没有区分年龄感或人类演员吼叫。ASR空转写或拟声拼写只说明识别器没有稳定给出句子；24kHz/mono、峰值、重建误差和播放正常也不回答声音是否非人。两条路线同为24kHz mono，而获批A在本批中保留精确原字节；当前证据不支持把否决归因于采样率或格式转换。

下一轮先在 `maw-nonhuman-revision-2026-10-25` 生成少量修正试听，优先原A剪辑与原VoiceDesign路线，验证排除老年男性吼叫感且保留低沉、干燥粗粝、巨大有意识的非人表现后再扩展。原A、全部失败/selected音频、原参数、ASR、哈希和测试证据均保留。本次状态与诊断更新只改文档，没有修改游戏、音频或历史参数，也不表示修正小样已获认可。

## 范围与制作

当前剧情79个唯一噬渊文本全部覆盖：普通/环境/跨神会面55处，以及领取、重复领取、父亲死讯后、封窗后各6处。每个角色+原字幕精确绑定一个selected音效，仍以无词吼声表达，中文字幕承担含义，不把中文对白送入TTS。原A直接用于首句和默认Harbor声音，78条扩展通过本机 `Qwen3-TTS-12Hz-1.7B-Base` 的ICL参考音频+拟声文本延续；原A由本地VoiceDesign生成，模型均为Apache-2.0。未采用AudioLDM试音或旧ElevenLabs猫感供稿。

使用A原始干声和拟声参考文本 `Hrrrraaaah...`，`x_vector_only_mode=false`，English只作为拟声输入的模型路由，不给角色新增英语台词。按短应答、探问、稳态回应、长回应、死讯/冷淡回应和威慑分配元音、气息段数、标点与停顿；Base接口没有VoiceDesign的表演instruction，不声称单靠语义标签就能精确实现情绪。最终听感仍须实际试听判断。

原始float、成品PCM24、每条参考哈希、拟声输入、真实seed、模型参数与参考声纹指标均保留。成品保持原生24kHz单声道，活动RMS目标-22dBFS并留true-peak余量；扩展只整理外层静音、4ms首尾淡化和恒定增益，不变调、不改速度、不加混响、不叠声。A直接保留已认可试听版原字节。

最终成品0.86–5.04秒；最高4倍过采样估计true peak为-4.24054dBFS，参考声纹cosine最低0.91556。独立复核确认79个不同成品hash、5条长回应均≥2.8秒、所有扩展可按记录raw区间+gain+fade重建（误差小于PCM24一个量化单位），无削波/非有限值/接缝跳变问题。指标是筛查，不代表主观声线或情绪验收。

候选若拖到token上限或超出对应回应的时长范围，不发布；保留失败raw与原因后重试。短应答成品不超过3.2秒，长回应至少2.8秒、最多7.5秒，其余类别上限4.5–5.5秒，按成品时长验收。个别早期长回应不足2.8秒已纳入重做。重试是技术/表现缺陷修复，交付仍每处只含一个selected结果。

## 内容筛查与听感边界

SenseVoice无提示筛查逐条保留：空转写、可辨拟声、h/r/元音的歧义拼写分别记录，不把 `he/her/hu` 一类强行当成“已证明没有语言”。对歧义部分另用Whisper-small无提示复查，原结果在 `independent-asr.json`。识别器可能把低吟写成单个英语词或重复字母；出现明显潜在词感的片段已加入 `repair-overrides.json` 重做，旧结果按哈希归档在 `attempts`，不会冒充当前成品的识别结果。

自动转写不能证明粗粝质感、非猫感、自然度或对白情绪合格；参考声纹数值也不是主观试听。本轮用户先认可A，随后否决这批78条扩展；不能将扩展继续记作“仅待认可”而忽略已有否决。

最终SenseVoice分组为43条空转写、13条拟声转写、23条h/r/元音歧义拼写，当前没有超出这三类的待修复项；23条歧义不是“已证明没有任何语言”。`independent-asr.json` 逐条标明是否匹配当前selected，修复后的6条另在 `independent-asr-repaired.json` 对应当前hash复查；旧who/HELLO读取均标记为已被取代，当前复查结果为拉长的拟声字母。

## 接入、备份与验证

当前发布入口为 `tools/dialogue_voices/produce_maw_local.py`；完整输入见 `production-plan.json`，各条实际处理见 `metadata`。新扩展使用 `Audio/Dialogue/maw_local_*`；默认Harbor仍使用 `whisper_maw` 路径并保留原Unity GUID，内容替换为A。对白总目录仍480条，其中其他角色401条映射和WAV原样保留。Sun/Night的认可记录与音频不变。

旧78个猫感WAV和meta在查找字符串/GUID引用并备份后退出Resources，避免继续打包；旧Harbor声、完整目录与认可清单另存于 `previous`。旧批次的哈希/验证JSON保留为历史，未改旧证据来伪装当前仍使用旧录音。旧 `receive_deities.py` 不再作为当前噬渊发布器。

技术检查见 `technical-verification.json`，发布记录见 `publication.json`；Unity目录/认可A字节断言、导入格式与播放检查见 `editmode-results.json`、`playmode-results.json`。实际音频输出使用 `AudioListener.GetOutputData` 及静音对照，详见 `runtime-output-probe.json`；另经真实神明会面UI首遇/后续会面切换测试。场景与保存音量在验证前后记录于 `editor-before.txt` / `editor-after.txt`，不覆盖用户偏好。

实际混音输出窗口RMS峰值：燧日0.07551、新噬渊0.08028；渊静音对照为0且字幕保留。验证后仍为原 `DrownedPortL01_25D/Playable` 场景、未dirty、editMode，用户Master/Voice均100%。重建器 `load_approved_voices()` 的只读校验也通过，新Maw基准不会因重建而恢复旧Eleven素材。刷新CLI提前返回时通过同一operation的ready/reloadObserved及Editor40代ready确认完成，未重复触发刷新。

本批历史文件（扩展已被否决，供追溯）：`噬渊_A音色_全对白79条.zip` 与 `分类试听.wav` 已按清理清单删除；[对白与资源清单](对白音效清单.csv)及[清理记录](../maw-retired-cleanup-2026-10-25/README.md)保留。分类试听原顺序为历史认可A、短应答、探问、长回应、冷淡回应、威慑，时间位置见 `分类试听索引.json`。压缩包当时只含每处一个selected WAV及对应清单，不含失败候选；selected表示历史选用版本，不表示当前获用户接受。
