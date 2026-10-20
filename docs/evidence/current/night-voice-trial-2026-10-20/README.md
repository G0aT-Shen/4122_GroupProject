# 缄夜已认可声线 A：月下低语

开发记录署名：Shen Hanyang · 2026-10-20

用户要求：“来定下缄夜，关键词：黑夜女神，神秘，清冷”。本轮制作两个独立声线小样，用户试听后于 2026-10-20 选择 **A“月下低语”**，原话：“a吧”。B“永夜神谕”未选用。台词保持 **“别出声，它在听。”**，其中“它”维持未知对象的指代。

| 候选 | 导演方向 | 轻空间试听 | 干声试听 |
| --- | --- | --- | --- |
| A · 月下低语（已认可） | 偏低柔和的成熟女中音，疏离、静谧，近距离的清冷提醒 | [A 空间版 · 3.00秒](qwen-v1/night-qwen-a-space-listen.wav) | [A 干声 · 2.32秒](qwen-v1/night-qwen-a-dry-listen.wav) |
| B · 永夜神谕（未选用） | 清澈冷冽的成熟中女声，从容高贵，具有克制的神谕威仪 | [B 空间版 · 3.64秒](qwen-v1/night-qwen-b-space-listen.wav) | [B 干声 · 2.96秒](qwen-v1/night-qwen-b-dry-listen.wav) |

表内描述保留生成时的导演目标，A 的实际试听文件已由用户选定。两版为不同的单人表演，不进行叠声。此次认可只更新缄夜，燧日 A 与噬渊 BCD 认可音源保持各自基准。

## 当前认可与接入

实际认可源为 [night-qwen-a-space-listen.wav](qwen-v1/night-qwen-a-space-listen.wav)，71999 帧、2.999958 秒、24kHz、单声道、PCM24，SHA256：`122fe44de227d5a354e4f0ea71361ee3c1285b67fa20404fb791c845a5ce4e5f`。游戏中的 `whisper_night.wav` 以这个真实试听文件作为本轮原样接入源，不能用未调平的空间版或重新生成的同 seed 音频替代。

后续台词以 [A 原始干声](qwen-v1/night-qwen-a-dry.wav)作为身份参考，以实际认可试听文件和 [finish_night_samples.py](recipe/finish_night_samples.py)的 12% 轻暗色空间、0.6 秒名义 RT60 为制作基准。保留疏离静谧的成熟女中音、黑夜女神的神秘与清冷，不混入 B 声线。

最终认可状态见 [approval.json](approval.json)，原样接入及 Unity 验证状态见 [approved-integration.json](approved-integration.json)。生成阶段 JSON 保持历史快照，不将其中的待选状态重写为认可后的状态。游戏内混音仍待实际试听。

## 生成与后期

- 使用已有本地 `Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign`，没有新增模型下载。原创生成声线，无第三方参考录音；模型卡许可为 Apache-2.0。
- RTX 4070 Laptop，BF16／SDPA。模型加载 3.687 秒，A seed 412240，B seed 412241；原始干声分别为 2.32／2.96 秒，生成分别为 7.344／9.235 秒。PyTorch 峰值分配最高约 4093.7 MiB，不代表全系统显存占用；生成进程已退出。
- 原始干声保留为 24kHz、单声道、PCM24。完整实际导演指令、版本和推理参数见 [A 元数据](qwen-v1/night-qwen-a-dry.json)、[B 元数据](qwen-v1/night-qwen-b-dry.json)。自然表达优先，没有为凑时长拉伸。
- 两版采用同一个轻暗色空间：12% 湿声、0.6 秒名义衰减、27／43／73ms 早期反射、50ms 漫反射起点、350–6500Hz 房间频段。保留中央干声，无变调、叠声、干声均衡或压缩；具体参数和文件指标分别保存在 `*.analysis.json`。
- 试听副本按相同有效片段 RMS 调平，保留峰值余量，无压缩或限制器。这是便于比较的数值对齐，不是 LUFS 或主观等响保证；见 [试听电平记录](qwen-v1/listening-levels.json)。

## 检查与选择范围

[技术核对](technical-verification.json)已通过，覆盖生成阶段 8 个 WAV 的实际格式、时长、有限样本、非静音、削波和 SHA256，以及当时已有认可音源的保护检查。AI 未实际听音，未核验全部字音或表演；用户随后试听选定 A。生成阶段尚未进行 Unity 导入，该阶段检查不代替本轮接入验证，当前状态见 [approved-integration.json](approved-integration.json)。神明事件触发和游戏内混音仍需实际体验验证。

认可后的 [Unity 导入验证](unity-verification.json)已通过：Resources 加载成功，24kHz 单声道、71999 帧，GUID 保留；解码样本与认可源的 16 位量化完全一致，磁盘 WAV 仍与实际认可的 PCM24 试听文件逐字节相同。[现有音频资产测试](unity-audio-test-result.json)通过，1 个 EditMode 测试覆盖 12 个音频资产，未运行全套测试或 PlayMode 测试。独立文件复核也通过，燧日与噬渊保持原认可音源。

## 复现

[recipe](recipe/)保留生成入口、通用生成器、空间后期、检查脚本、依赖锁定和模型下载校验清单。使用已有隔离环境并输出到新目录，脚本拒绝覆盖已有候选：

```powershell
$nightOutput = Join-Path 'E:\4122Game\4122_GroupProject\docs\evidence\current\night-voice-trial-2026-10-20' ('outputs/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' 'E:\4122Game\4122_GroupProject\docs\evidence\current\night-voice-trial-2026-10-20\recipe\generate_night_samples.py' --model 'E:\4122Game\tmp\qwen-voice-trial\models\Qwen3-TTS-12Hz-1.7B-VoiceDesign' --output $nightOutput
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' 'E:\4122Game\4122_GroupProject\docs\evidence\current\night-voice-trial-2026-10-20\recipe\finish_night_samples.py' $nightOutput
```

同一 seed 仅用于追溯，不保证换台词后的角色身份一致。后续以已认可 A 的实际音频作为参考，另行检查跨句声线一致性；保留当前认可源，不以重新生成冒充同一音源。
