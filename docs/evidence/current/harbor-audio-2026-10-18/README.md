# 雾港声音身份：素材与试听验收

开发记录署名：Shen Hanyang

日期：2026-10-18

后续更新：噬渊已换成用户认可的 [Qwen B 空间版](../harbor-voice-trial-2026-10-18/README.md)。本目录的试听混音、QA 和下述三神制作说明保留替换前的历史状态，其中旧 Kangkang 噬渊不代表当前游戏音源；本轮未重新生成整包或历史试听。

已生成 12 个正式 WAV：28 秒无缝海潮、木梁/绳索摩擦、远钟、三种黄铜钩锁拉动、三种重机械释放，以及日、夜、噬三神的短低语。所有资产位于 [Audio/Harbor](../../../../Assets/_Project/Resources/Audio/Harbor)，其导入参数和 GUID 已随 `.meta` 保存。

## 试听

[35 秒试听 WAV](listening-preview.wav) 用项目运行时计划的衰减值混音。它用于检查声音层次；实际游戏内的声源触发、战斗强度和设置变化仍需在 Unity 中验证。

| 时间 | 内容 |
| --- | --- |
| 0–3 秒 | 海潮与远近层次 |
| 3 秒 | 远钟进入 |
| 8.4 秒 | 木梁/绳索轻响 |
| 12.5、13.25、14 秒 | 钩锁拉动三种变化 |
| 15.2、16.1、17 秒 | 重机械释放三种变化 |
| 19 秒 | 日神：「余火未熄，向光而行。」 |
| 24 秒 | 夜神：「别出声，它在听。」 |
| 28.5 秒 | 噬神：「献出理智，换取力量。」 |

试听的海潮增益为 −10 dB × 0.7，语音增益为 −3 dB × 0.8；语音播放时海潮进一步平滑压低 7 dB。机械变体分别示范 −10/−8/−5 dB × 0.8 的增益。完整提示点与混音指标保存在 [preview-cues.json](preview-cues.json)。

## 信号与导入检查

全部正式源文件为 48 kHz、16-bit PCM。钩锁动作是单声道，环境与低语是双声道。海潮使用 Unity Streaming / Vorbis（质量 0.85），短声音使用 Decompress On Load / PCM；关闭导入归一化，保留源文件电平关系。

| 素材 | 时长 | 峰值 dBFS | RMS dBFS |
| --- | ---: | ---: | ---: |
| sea_loop | 28 秒 | −6.0 | −18.0 |
| harbor_creak | 3.9 秒 | −9.0 | −23.3 |
| distant_bell | 7.3 秒 | −6.0 | −22.5 |
| hook_pull_01–03 | 0.340–0.382 秒 | −5.0 | −24.6 至 −23.4 |
| hook_release_01–03 | 0.620–0.662 秒 | −4.0 | −24.1 至 −23.4 |
| whisper_sun | 3.340 秒 | −3.5 | −17.0 |
| whisper_night | 2.734 秒 | −3.5 | −17.0 |
| whisper_maw | 3.004 秒 | −3.5 | −17.0 |

自动信号检查通过：没有削波采样，最大 DC 均低于 0.0002，所有素材峰值不高于 −3 dBFS。海潮使用周期 FFT 噪声与整周期包络，无头尾静音；边界样本步幅 −32.17 dBFS，低于普通相邻样本变化的 P99（−21.98 dBFS）。头尾各 100 ms 的 RMS 为 −15.32 / −15.71 dBFS，没有拼接电平跳变。试听文件峰值 −7.51 dBFS，无削波。

数据、SHA-256 与重建种子均保存在 [signal-qa.json](signal-qa.json)，正式资产中也附有 [manifest.json](../../../../Assets/_Project/Resources/Audio/Harbor/manifest.json)。RMS 只是信号能量指标，不当作 LUFS 或主观响度验收。此次素材工序验证源 WAV 的数值完整性，不宣称已完成耳机、扬声器的人工听音验收；Unity 解码后的接缝和最终听感也应以实际播放为准。

## 来源与重建

环境、远钟和机械声音由项目自行编写的 NumPy 合成算法生成，未使用下载录音。海潮组合周期带限噪声、低频水体、泡沫与缓慢起伏；钟声组合非整数泛音与远距离反射；钩锁组合变化的棘轮瞬态、金属泛音与低频机械回弹。

三神语音来自本机已安装的 Microsoft Windows `System.Speech` 中文合成声：日神 Microsoft Huihui，夜神 Microsoft Yaoyao，噬神 Microsoft Kangkang。后期保留可辨认的中文干声，加入按原人声频谱激励的气声、轻微速度调整、柔化峰值与暗色短反射。它们是合成低语，不是真人录音。微软语音软件不随项目分发；这些输出不标记为 CC0，也不伪称拥有第三方录音许可证。源 TTS WAV 保留在 [source-voices](source-voices) 供追溯，重建效果受系统语音版本影响。

重建步骤（从项目根目录运行）：

```powershell
./tools/generate_harbor_voices.ps1
python ./tools/generate_harbor_audio.py
```

Python 只需要 NumPy，无需 scipy、外部 DAW、MCP 音频服务或云端密钥。脚本使用固定种子 `412220261018`；保留源 TTS WAV 时，重新运行 Python 将产生相同的音频散列。脚本在写入 WAV 后立刻执行信号检查，并更新试听与清单。
