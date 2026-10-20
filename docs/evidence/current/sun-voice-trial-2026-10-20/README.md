# 燧日已认可声线 A：圣光神谕

开发记录署名：Shen Hanyang · 2026-10-20

**2026-10-20 用户试听后选择 A，原话：“a吧”。** 当前认可的是 A“圣光神谕”的实际大厅空间试听版，温厚庄严，宏大、正义、光明；B“烈日裁决”未选用。用户最初要求：“现在我们来敲定燧日的声线，这个得是宏大的正义的光明的”。本轮原样接入与验证结果见 [approved-integration.json](approved-integration.json)，游戏内混音仍待实际试听。

台词：**余火未熄，向光而行。**

## 试听

用户已试听并认可 A；下面的制作方向保留选角依据，不代表 AI 自行实际听音。两版使用相同大厅与试听电平，便于比较声线本身。

| 候选 | 制作方向 | 大厅空间试听 | 干声试听 | 干声／空间时长 |
| --- | --- | --- | --- | --- |
| A · 圣光神谕（已认可） | 温厚庄严，明亮温暖，给予光明与指引 | [播放已认可 A](qwen-v1/sun-qwen-a-space-listen.wav) | [A 干声](qwen-v1/sun-qwen-a-dry-listen.wav) | 3.04／4.64 秒 |
| B · 烈日裁决（未选用） | 恢宏威严，胸腔支撑更坚实，坚定宣告正义 | [播放 B](qwen-v1/sun-qwen-b-space-listen.wav) | [B 干声](qwen-v1/sun-qwen-b-dry-listen.wav) | 3.20／4.80 秒 |

认可音源为 `qwen-v1/sun-qwen-a-space-listen.wav`，约4.64秒、24kHz、单声道、PCM24。后续台词以 [A 原始干声](qwen-v1/sun-qwen-a-dry.wav)作为身份参考，以真实试听文件和 [finish_sun_samples.py](recipe/finish_sun_samples.py)中18%明亮大厅、1.5秒名义衰减的实际参数作为制作基准；B 不作为当前角色参考。同一 seed 不能替代跨台词的身份一致性检查。

判断重点：开阔饱满、光明与正义感，古老神明的威严和坚定，普通话自然可辨。避免主持人念稿、广告宣传、喊口号或单纯提高音量。燧日与噬渊独立选声；本轮没有套用噬渊嘶哑兽性与三层叠加配方，也不凭选声改写世界观善恶。

## 实际制作

- 使用已有本地 `Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign` 与隔离环境，无新增模型下载。RTX 4070 Laptop，BF16／SDPA。
- A seed 412230，生成约 5.77 秒；B seed 412231，生成约 6.36 秒。模型加载约 2.55 秒，PyTorch 峰值分配约 4067 MiB，不代表全部显存占用；生成进程已退出。
- 两种独立声线均保留原始单声道干声，24kHz、PCM24。实际完整导演指令和环境记录见 [A 元数据](qwen-v1/sun-qwen-a-dry.json)、[B 元数据](qwen-v1/sun-qwen-b-dry.json)。
- 明亮大厅：18% 湿声、约 1.5 秒名义衰减，45／69／97／139ms 早期反射，70ms 漫反射起点，房间频段 240–6500Hz。相同确定性反射用于两版，干声不做均衡、压缩、变调或叠声，不加音乐或其他音效。
- 听音副本用统一增益对齐有效片段 RMS 到 -24dBFS，峰值最高约 -8.83dBFS。保留动态，不用限制器；这不是 LUFS 测量或主观等响保证。

## 验证范围

[技术核对](technical-verification.json)覆盖全部 8 个 WAV：实际格式、时长、有限样本、非静音、满幅削波与 SHA256，全部通过。该文件中噬渊仍匹配 BCD、燧日尚未替换的内容是生成阶段快照；认可后的原样接入与验证结果见 [approved-integration.json](approved-integration.json)。噬渊 BCD 的声音及独立身份不变。

认可后的 [Unity 导入验证](unity-verification.json)已通过：Resources 可加载，24kHz 单声道、4.639958 秒，GUID 保留；Unity 解码样本与认可源的 16 位量化完全一致，磁盘 WAV 仍与认可的 PCM24 试听文件逐字节相同。[现有音频资产测试](unity-audio-test-result.json)通过，1 个 EditMode 测试覆盖 12 个音频资产，未运行全套测试或 PlayMode 测试。

用户已实际试听并认可 A。AI 未实际听音、未做语音识别，不能声称自行核验了全部字音、表演或游戏内听感；未触发游戏内神明事件，游戏内混音仍待实际试听。

## 复现

[recipe](recipe/)保留生成入口、通用生成器、明亮大厅后期、工具函数、依赖锁定和模型校验清单。使用现有环境生成到新目录，再处理空间与试听电平：

```powershell
$sunOutput = Join-Path 'E:\4122Game\4122_GroupProject\docs\evidence\current\sun-voice-trial-2026-10-20' ('outputs/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' 'E:\4122Game\4122_GroupProject\docs\evidence\current\sun-voice-trial-2026-10-20\recipe\generate_sun_samples.py' --model 'E:\4122Game\tmp\qwen-voice-trial\models\Qwen3-TTS-12Hz-1.7B-VoiceDesign' --output $sunOutput
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' 'E:\4122Game\4122_GroupProject\docs\evidence\current\sun-voice-trial-2026-10-20\recipe\finish_sun_samples.py' $sunOutput
```

相同 seed 仅用于追溯，不保证改台词后的声线身份一致。后续保留 A 原始干声与真实认可试听文件，按既有大厅配方制作并检查跨句身份。生成期 JSON 中的未试听／未认可／未接入字段保留当时快照，不重写；后续认可与接入状态以本页和 [approved-integration.json](approved-integration.json)为准。
