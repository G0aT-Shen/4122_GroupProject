# 奈特·沃德：本地主角声线小样

> 开发记录署名：Shen Hanyang

日期：2026-10-24。用户要求：用本地声音模型给主角生成声线。

2026-10-24 后续决定：用户选择第一版 A「清冷克制的调查员」，并确认扩充主角和缄夜的全部对白。选择及原音哈希见 [approval.json](approval.json)，后续制作见 [全对白扩充记录](../dialogue-voice-expansion-2026-10-24/README.md)。以下保留初轮试音记录；其中“待认可／未扩充”的描述只代表初轮状态，当前以本段和后续记录为准。

本轮已用本机 Qwen3-TTS VoiceDesign 生成两个原创男声候选。当前只完成试音和技术检查，尚未得到用户试听认可，未接入游戏，也没有批量生成台词。音色年龄是试音假设，不改动人物设定。

| 候选方向 | 试听文件 | 时长 | 原始模型输出 |
|---|---|---:|---|
| A：清冷克制的调查员 | [A 干声试听](qwen-v1/nate-a-listen.wav) | 9.74 秒 | [float WAV](qwen-v1/nate-a-raw.wav) |
| B：疲惫而坚韧的调查员，略带沙哑 | [B 干声试听](qwen-v1/nate-b-listen.wav) | 12.32 秒 | [float WAV](qwen-v1/nate-b-raw.wav) |

表中描述是生成方向，实际音色与表演由试听判断，不代表主观验收结论。

## 台词与表演范围

> 是他的笔迹。最后一页，停在钟楼下。字在你座前。写字的人呢？听见，不算答应。

逐字取自当前 `Assets/_Project/Resources/Narrative/catalog.json` 的 `home_arrival`、`boss_arrival_02`、`boss_trueform_04`。三个情境用于比较辨认线索、克制追问和坚定拒绝时的表现；它们是试音串联，不是一段新增剧情。

人物依据是现有的奈特·沃德／纳撒尼尔·埃利亚斯·沃德，称号“传奇调查员”；保持现有的短句、低情绪浓度和观察者语气。三神的神性、怪物低吟等既有要求不移用到主角身上。

## 生成与复现

- 模型：`Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign`；本地目录 `E:/4122Game/tmp/qwen-voice-trial/models/Qwen3-TTS-12Hz-1.7B-VoiceDesign`。
- 使用已安装的本地环境，设置离线模式，无在线配音 API。模型来源沿用本地下载记录 `E:/4122Game/tmp/qwen-voice-trial/model_download_manifest.json`；本地模型卡标记 Apache-2.0。
- GPU：RTX 4070 Laptop；BF16；SDPA。A seed `41222401`，B seed `41222402`。
- [完整提示词与生成设置](recipe/voice-design.json)、[生成脚本](recipe/generate_protagonist.py)、[A 实际运行参数](qwen-v1/nate-a-listen.json)、[B 实际运行参数](qwen-v1/nate-b-listen.json)。元数据保存软件版本、用时、显存峰值及原音和试听音的 SHA256。
- 原始输出保存为 24 kHz 单声道 float WAV；试听版为 24 kHz 单声道 PCM24 WAV，只作静音边界整理和恒定增益，活动语音 RMS 分别为 -22.00 / -22.24 dBFS。未加混响、配乐、EQ、变调、调速或叠声。
- 复现时使用新目录，脚本拒绝覆盖已有候选。相同 seed 与提示词不保证换台词后仍有稳定声纹；用户选定方向后，保留本轮原音为身份参考，再验证跨台词一致性。

```powershell
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' `
  'E:\4122Game\4122_GroupProject\docs\evidence\current\protagonist-voice-trial-2026-10-24\recipe\generate_protagonist.py' `
  --output 'E:\4122Game\tmp\qwen-voice-trial\nate-rerun-01'
```

## 检查结果与边界

[技术检查报告](technical-verification.json)：两份文件可解码，采样率、声道、PCM24 格式正确；无 NaN、Inf 或削波，原始输出也未触顶。A/B 采样峰值 -3.231 / -3.000 dBFS，四倍过采样估算峰值 -3.173 / -2.821 dBFS；最长低于 -48 dBFS 的连续静音不足一秒。首尾静音边界、SHA256 和输入台词与当前剧情目录的一致性检查通过。输出时长明显低于 420 token 对应的约 35 秒上限，未发现触及长度上限的迹象。

没有进行主观试听、ASR 转写或游戏内混音验收；技术检查不证明发音无误、台词完整、情绪合格或音色符合角色。用户试听需重点判断：是否像主角、是否有念稿腔、沙哑是否自然、追问与拒绝是否克制而有意图。选定前保持候选状态。

运行时提示缺少 SoX 和 flash-attn；本次走 SDPA 与 soundfile 导出路径，两份样本已成功生成并通过上述检查，未为该提示额外安装软件。
