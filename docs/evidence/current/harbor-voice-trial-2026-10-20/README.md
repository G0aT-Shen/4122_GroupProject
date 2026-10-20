# 噬渊深渊嘶哑与兽性试音 · 2026-10-20

开发记录署名：Shen Hanyang

**当前结论：2026-10-20 用户已认可 B+C+D 等权叠加的实际空间试听版。** 用户先提出“这个神明应该是那种深渊般的嘶哑感加上野兽的感觉，你再试试”，随后要求“将bcd重叠在一起我听听效果”，试听后反馈：“你别说这样效果还真行”。当前制作基准为深渊嘶哑、兽性与多层神性，实际认可音频和配方见下方叠加记录；不是单独 B、C 或 D 的认可。本轮接入结果见 [bcd-overlay/approved-integration.json](bcd-overlay/approved-integration.json)，游戏内听感仍待实际验证。

台词：**献出理智，换取力量。**

## 试听

下表是生成方向，不能作为已达到主观听感的结论。C、D 均由本地 Qwen3-TTS VoiceDesign 重新设计，保留原始干声；两者不承诺是同一身份的不同表演。空间版使用相同轻空间处理，方便比较源声是否满足要求。

| 候选 | 目标 | 空间试听版 | 干声试听版 | 干声／空间版时长 |
| --- | --- | --- | --- | --- |
| C · 深渊嘶哑 | 显著嘶哑、粗砂质感，受控的兽性喉腔共鸣 | [播放 C](qwen-v2/maw-qwen-c-space-listen.wav) | [C 干声](qwen-v2/maw-qwen-c-dry-listen.wav) | 3.12／4.20 秒 |
| D · 强兽性 | 更强的粗粝喉音、胸喉震动与非人掠食者感 | [播放 D](qwen-v2/maw-qwen-d-space-listen.wav) | [D 干声](qwen-v2/maw-qwen-d-dry-listen.wav) | 4.08／5.16 秒 |

[原 B 对照](../harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-space-listen.wav)保留 2026-10-18 的历史认可；C、D 是本轮源声部候选，用户未分别认可其独立版本。最新认可落在下面的 BCD 三层空间版，中文仍须可辨，有清楚的交易意图。

### B、C、D 叠加试验

用户随后要求“将bcd重叠在一起我听听效果”。按 B 的节奏对齐两小句，将三条干声调平并各以 1/3 权重居中叠加，再统一添加轻空间感：[播放已认可叠加版](bcd-overlay/maw-bcd-overlap-space.wav)。用户试听后于 2026-10-20 反馈：“你别说这样效果还真行”。[叠加记录](bcd-overlay/README.md)保留实际配方与检查。**这三个声部共同构成噬渊当前认可的深渊嘶哑、兽性与多层神性。** 本轮明确允许三声部，覆盖原先噬渊成品的单声部约束；其他神明方向独立不变。本轮接入结果见 [bcd-overlay/approved-integration.json](bcd-overlay/approved-integration.json)。

## 制作与验证

- 本地模型：`Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign`，原有隔离环境，无新增模型下载。
- RTX 4070 Laptop，BF16／SDPA。模型加载约 4.49 秒；C 生成约 7.17 秒，D 约 8.00 秒；PyTorch 峰值分配约 4079 MiB，不代表全系统显存占用。进程已结束。
- 24kHz、单声道、PCM24。保留干声、空间原版和各自的试听副本，共 8 个 WAV。
- C、D 独立候选的空间处理：15% 暗色反射、约 1 秒名义衰减，不变调、不叠加第二声部、不加动物音效。最终认可 BCD 版另按三层配方制作，不把已带混响的候选再次叠加。没有通过数字过载制造嘶哑。
- 试听副本采用统一增益，将有效片段 RMS 对齐到 -24dBFS；保留动态，无压缩或限制器。这不是 LUFS 或主观等响判断。
- C、D 的 8 个 WAV 独立检查均非空、非静音、样本有限，无 PCM24 满幅削波。试听副本峰值最高约 -4.77dBFS。逐文件 hash、格式与数值核对见 [technical-verification.json](qwen-v2/technical-verification.json)，其中游戏仍为 B 的记录是生成阶段快照；最新接入以 [bcd-overlay/approved-integration.json](bcd-overlay/approved-integration.json)为准。
- 用户已实际试听并认可 BCD 空间版；AI 仅进行文件、配方和数值核对，没有实际听音或语音识别核对，不能声称自行验证了全部字音或伸缩伪影。游戏内混音仍待实际试听；本页不将旧 B 的 Unity 检查当作本轮接入验证。

## 复现

[recipe](recipe/)归档实际生成脚本、旧生成器副本、后期脚本、依赖锁定与官方模型校验清单。实际提示词、seed、包版本和耗时分别见 [C 元数据](qwen-v2/maw-qwen-c-dry.json)与 [D 元数据](qwen-v2/maw-qwen-d-dry.json)。C seed 为 412220，D 为 412221；seed 不保证跨台词身份一致。

```powershell
& 'E:\4122Game\4122_GroupProject\docs\evidence\current\harbor-voice-trial-2026-10-20\recipe\run-auditions.ps1' -Take both
```

默认在本目录 `outputs/时间戳/` 生成新文件，不覆盖本轮候选或游戏音源。后续以已认可的 BCD 实际空间版及 [mix-recipe.json](bcd-overlay/mix-recipe.json)为整体角色基准，保留三个源声部并验证跨台词的一致性。生成时元数据中的“未认可／未接入”字段保持历史原状，后续认可与接入状态以本页和 [bcd-overlay/approved-integration.json](bcd-overlay/approved-integration.json)为准。
