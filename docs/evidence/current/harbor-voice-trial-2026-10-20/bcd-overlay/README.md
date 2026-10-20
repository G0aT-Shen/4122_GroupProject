# 噬渊当前认可版：B、C、D 三层叠加

开发记录署名：Shen Hanyang

日期：2026-10-20。用户要求：“将bcd重叠在一起我听听效果”。台词为“献出理智，换取力量。”

**用户试听空间版后反馈：“你别说这样效果还真行”。** 当前认可的是本目录 `maw-bcd-overlap-space.wav` 的实际声音与配方：B+C+D 等权叠加，深渊嘶哑、兽性与多层神性共同构成噬渊声线，不是单独 B、C 或 D 获得新的独立认可。老 B 的 2026-10-18 历史认可保留。本轮接入结果见 [bcd-overlay/approved-integration.json](approved-integration.json)，游戏内听感仍待实际验证。

[播放三层空间版](maw-bcd-overlap-space.wav) · [三层干声](maw-bcd-overlap-dry.wav)

从 B、C、D 的原始干声制作。以 B 为节奏基准，依据低能停顿分为前句、停顿、后句；C、D 各段做保音高时长调整再重叠，避免后句约 0.3 秒的错位。这是分句包络对齐，不是逐字识别或同步。

三层分别调平有效片段 RMS 后以相同权重混合，全部居中。混合后统一调平电平；没有压缩、限制器、变调或额外怪兽音效。空间版统一加入 15% 暗色反射和约 1 秒名义衰减，约 4.60 秒；没有将三条已有混响再次堆叠。

这是用户明确要求且试听认可的三声部方案，覆盖本轮原先噬渊成品的单声部制作约束；其他神明仍保持各自独立方向。AI 未实际听音，包络与数值检查不能证明所有字音、伸缩伪影或游戏内混音合格，也不把用户对本次空间试听版的认可扩大为游戏内听感已验证。

[mix-recipe.json](mix-recipe.json)记录三条输入的 SHA256、分段边界、伸缩比例、混合权重和技术参数；[空间处理记录](maw-bcd-overlap-space.analysis.json)记录最终电平与格式；[技术核对](technical-verification.json)记录独立检查结果。`mix_bcd.py` 可在已有 Qwen 隔离 Python 环境运行，使用 librosa、numpy、soundfile 和上级 recipe 中的后期工具。已有输出不会被覆盖。

认可空间版 SHA256：`9ca780593048ab53346f5559cc05e458c5dea2600b9dccc13f062b19c1de7609`；24kHz、单声道、PCM24、约4.60秒。三个源声部和最终音频均应保留，以此次实际听感作为后续制作基准。生成阶段 `mix-recipe.json`、空间处理记录与技术核对中的未试听／未认可／未接入状态是当时快照，不重写；后续状态以本页和 [bcd-overlay/approved-integration.json](approved-integration.json)为准，游戏内混音仍待实际试听。
