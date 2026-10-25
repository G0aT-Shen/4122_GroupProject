# 噬渊本地无词吼声试验

> 开发记录署名：Shen Hanyang

**清理状态（2026-10-25）：用户最终认可卡戎版并要求删除废案。本目录旧音频、试听与旧交付ZIP已删除，原生成入口已退役；以下内容仅为历史记录，不再提供试听或音频回滚。JSON/MD/CSV及必要GUID记录保留。** 见[清理记录](../maw-retired-cleanup-2026-10-25/README.md)。

历史进度：用户曾认可上一答展示选项A（当时文件名为 **Qwen B / qwen-b-rough-roar.wav**），之后认为扩展仍像人类老者吼叫，改选卡戎原音并要求清理废案。试音 WAV 已删除，原参数JSON保留作历史快照；当前决定和资源见[卡戎音源记录](../maw-charon-local-2026-10-25/README.md)与[清理清单](../maw-retired-cleanup-2026-10-25/README.md)。AudioLDM样例未获采用。

2026-10-25，用户反馈本轮供稿剪辑“效果不够好，表现得和猫一样”，要求试验本地模型。此次完成两种模型各三段代表性小样，尚未替换Unity资源或批量覆盖对白。新的听感要求已记入神明语音当前标准。

## 已有Qwen VoiceDesign

使用本机现有 `Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign`，模型Apache-2.0。BF16、SDPA、RTX4070 Laptop GPU，本地推理。这里只提供元音/气息拟声输入，未输入对白；提示方向为巨大古老存在、低沉干燥粗粝、慢速有意识，避免猫叫式起伏、咕噜和尖细尾音。

| 小样 | 表演目标 | 秒数 |
|---|---|---:|
| `qwen-a-low-groan.wav`（已清理） | 一口长气息的低吟 | 10.32 |
| `qwen-b-rough-roar.wav`（已清理） | 短促粗吼 | 2.40 |
| `qwen-c-two-breaths.wav`（已清理） | 两段低吼 | 8.00 |

三段无提示SenseVoice识别结果均为空，见 `qwen-asr-screen.json`。这只能作为没有识别到词句的弱筛查，不保证实际没有语言，也不证明避免了猫叫或具备怪物质感。A在130token上限对应的10.32秒处结束，有可能是持续元音或采样上限截断，不能作为完整自然收尾已经验收。

## 本地音效模型对照

下载官方公开的 `cvssp/audioldm-s-full-v2` 至 `E:/4122Game/tmp/audio-sfx-trial/model`；6秒、100步、CFG3.5、FP16，本地GPU推理，无云端生成调用。官方README、commit与许可记录在 `audioldm-model-card.md` 和 `audioldm-source.json`。依赖安装在独立deps目录，不改动现有Qwen环境包。

**该模型为CC-BY-NC-SA-4.0非商用许可，本轮仅作本地研究/听感比较，不作为可直接商业发行业务素材的许可结论。**

| 小样 | 表演目标 | 秒数 |
|---|---|---:|
| `sfx-a-guttural.wav`（已清理） | 巨大怪物单次深喉吼声 | 6.00 |
| `sfx-b-ancient-groan.wav`（已清理） | 古老生物两声低吟 | 6.00 |
| `sfx-c-gravel-roar.wav`（已清理） | 粗粝低吼后延长咆哮 | 6.00 |

表中是提示词目标，未将其宣称为已经试听确认的实际效果。不同模型分别保留原生24kHz和16kHz单声道。

## 处理与边界

制作时曾对六段 WAV 与技术数据进行解码和峰值检查；音频现已按用户要求删除，参数、哈希和历史检查结果仍见 `verification.json`。不要将清理前的“完整保留”表述理解为这些试听文件当前仍在仓库。

未逐段主观试听，尚不能判定哪一段最像渊，尤其应比较：是否仍像猫/大型猫科、是否只是人类读元音或持续嗡鸣、是否具有干燥粗糙气息、能否作为有意识的慢速回应。这里只交付小样，不把技术通过或“没有ASR词句”当作听感通过。

复现：`tools/dialogue_voices/trial_maw_local.py qwen|download|audioldm`。本轮没有修改已发布的对话manifest、语音WAV或Unity播放代码。
