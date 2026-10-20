# 噬渊已认可声线与接入记录 · 2026-10-18

> 历史记录说明（2026-10-20 更新）：本页保留 B 在 2026-10-18 的认可、接入与验证经过，以下“当前结论”和 B 身份参考均属于当时状态。用户已于 2026-10-20 试听 B+C+D 等权叠加空间版并反馈“你别说这样效果还真行”，最新认可基准更新为深渊嘶哑、兽性与多层神性。请以[本轮制作记录](../harbor-voice-trial-2026-10-20/README.md)和[BCD 认可版](../harbor-voice-trial-2026-10-20/bcd-overlay/README.md)为当前索引；本轮接入结果见 [bcd-overlay/approved-integration.json](../harbor-voice-trial-2026-10-20/bcd-overlay/approved-integration.json)。B 的历史认可不取消，C、D 单独版本未获独立认可，游戏内听感仍待实际验证。

> 开发记录署名：Shen Hanyang

台词：**献出理智，换取力量。**

**当前结论：用户已认可 B，原样接入游戏。** 2026-10-18 用户反馈：“b方案我觉得可行”。B 作为噬渊的声线与表演基准；认可的空间试听版已逐字节复制到 `Assets/_Project/Resources/Audio/Harbor/whisper_maw.wav`，保留 `.meta` 和 GUID。燧日、缄夜需保持各自身份，不能直接套用该声线。游戏内混音尚未实际试听。

用户明确淘汰 ElevenLabs 公开页面的 Martin Li 预览：“声音没有神明感，像主持人念稿子。” 该失败预览、未采用的 A 候选及接入前备份已从活跃目录移除；本目录保留已认可的 B、生成依据与接入证据。

## 已认可的本地声线

采用 Qwen 官方 `Qwen3-TTS-12Hz-1.7B-VoiceDesign`，原创声线设计，无真人录音输入。B 的导演目标为“沉静的古老存在”，声线与本次空间试听版本已获用户认可。

| 候选 | 试听空间版 | 对照干声 | 原始干声时长 |
| --- | --- | --- | --- |
| B：沉静的古老存在（已认可） | [播放 B](qwen-v1/maw-qwen-b-space-listen.wav) | [B 干声](qwen-v1/maw-qwen-b-dry-listen.wav) | 3.52秒 |

没有 `-listen` 后缀的 WAV 是原始生成或后期结果。每条原始干声旁的 JSON 记录台词、提示词、随机种子、版本和耗时。`*.analysis.json` 记录后期与技术检查，`listening-levels.json` 记录试听副本的统一增益。保持种子用于复现，不将其当作跨句音色一致性的保证。

B 空间版增加15%暗色反射及约1秒名义衰减；未变调、未添加配乐、未叠第二套台词。试听副本将有效片段RMS对齐到-24dBFS，保留原有动态；这不是LUFS测量或主观等响判断。

## 实际运行

- 本机RTX4070 Laptop 8GB完成推理，BF16/SDPA。
- B 单句生成约12.9秒，PyTorch峰值分配4070MiB；该数字不包含其他程序及全部驱动占用。
- 输出24kHz、24-bit PCM、单声道。试听副本峰值均低于-4.5dBFS，未发现非有限样本或数字削波。
- 文件/数值检查通过；用户认可 B 的试听方向。以上不等于已验证游戏内混音，尚未在实际触发与战斗环境中试听。

## 已认可素材与接入验证

- [认可清单](../../../../tools/approved_harbor_voices.json)记录认可范围、原始干声、生成元数据及 SHA256。`generate_harbor_audio.py` 在写入前验证认可音源并保存其字节快照，跳过旧系统语音处理，保留认可文件的原始字节与 `.meta`。
- [接入记录](approved-maw-integration.json)：游戏文件与 B 空间试听版 SHA256 均为 `1ea5e213480493112f382a3fd9f9e48bc4c8163f8d83d05ba456cd89bfaff110`；约 4.60 秒、24kHz、单声道、PCM24。
- Unity 单文件重导入后，`Resources.Load` 与运行中的 `HarborSoundscape` 缓存确认引用新片段；字幕按片段时长加 0.35 秒，预计约 4.95 秒。未触发新的神明事件或试听游戏混音。
- 重新导入更新后的测试文件并完成编译后，直接调用既有 NUnit 方法 `HarborAudioAssetTests.ShippedAudioResolvesAtRuntimeWithStreamingSeaAndLowLatencyShortClips` 通过，覆盖12个资产。未跑全量测试或 PlayMode 测试；检查结束时 Unity 为 EditMode，未编译或更新。

## 复现与维护

隔离环境与模型位于 `E:/4122Game/tmp/qwen-voice-trial/`，无系统Python修改。运行：

```powershell
& 'E:\4122Game\tmp\qwen-voice-trial\run-sample.ps1' -Take b
```

输出至该目录的 `outputs/时间戳/`，生成 B 的干声、空间版与试听副本。生成结束自动退出并释放模型；需要GPU推理时留出显存。

同目录的 `generate_samples.py` 保存本轮导演提示词；`postprocess_deity.py` 处理空间；`prepare_listening.py` 调平试听音量。`requirements-local-lock.txt` 保存环境版本，`model_download_manifest.json` 保存官方文件校验信息。环境为qwen-tts 0.1.1、torch 2.9.1+cu128、transformers 4.57.3；模型许可证见[官方模型卡](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign)。

本次生成与后期脚本、依赖锁定和模型校验清单已归档到 [recipe](qwen-v1/recipe/)，无需复制模型权重。B 的 seed 为412202，完整实际提示词见 [生成记录](qwen-v1/maw-qwen-b-dry.json)。重新运行仅生成新候选，不替换已认可音源。

后续新台词以 [B 原始干声](qwen-v1/maw-qwen-b-dry.wav)作为身份参考，优先验证官方 Base 参考音频流程；Base 模型尚未安装或测试。同一 seed 或提示词不能保证跨句声线一致，扩展时需检查是否仍像同一个噬渊。

## 在线及Ollama路线核查

- 魔搭官方演示要求登录，HuggingFace官方演示返回游客额度用尽；没有通过其他接口规避限制。
- ElevenLabs公开中文页面实际生成了一条2.77秒预览，用户已淘汰；其页面未暴露具体合成模型版本，不能把这条结果认定为指定的v4模型表现。
- [Ollama TTS请求](https://github.com/ollama/ollama/issues/1234)仍开放，[Qwen3-TTS请求](https://github.com/ollama/ollama/issues/13857)因重复关闭。当前实际部署为官方Qwen语音推理程序，不是Ollama模型；普通Qwen3聊天模型不承担音频生成。
