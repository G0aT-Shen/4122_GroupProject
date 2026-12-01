# 游戏音乐素材

> 开发记录署名：Shen Hanyang

2026-10-18：供当前游戏内试听使用。运行时资源路径为 `Audio/Music/<文件名，无扩展名>`。

| 文件 | 曲名与用途 | 时长 |
| --- | --- | --- |
| `exploration.wav` | 微光与齿轮 — 探索 | 80.000000 秒 |
| `combat.wav` | 逆潮破阵 — 普通／精英战斗 | 80.000000 秒 |
| `boss_initial.wav` | 潮蚀主教 · 圣裁逼近（女高音增强版） — Boss 变身前持续战斗 | 120.000000 秒 |
| `boss_transformed.wav` | C.U+ - Veil — Boss 变身后持续战斗 | 175.238104 秒 |

四首文件都是双声道、48 kHz、24-bit PCM WAV；导入设置为 Streaming / Vorbis quality 1、保留采样率、不转单声道、不归一化、预载音频数据及后台加载。`manifest.json` 记录完整来源路径、SHA-256、采样帧数与 GUID；复制后源文件和游戏内副本的 SHA-256 已逐一核对相同。

前三首为 XSXB-Band 制作的原创游戏循环，原引擎输出为 44.1 kHz / 16-bit，交付格式转换不会增加原始分辨率。仅导入最终总混，未将乐器采样或分轨加入游戏。

《Veil》由用户选择并授权本机试玩使用，非原创曲。来自桌面原 MP3 的音量匹配副本（整体 −8.95 dB），完整时长保留；用于 Boss 变身后的持续战斗，播放结束后完整重播，未进行循环接缝剪辑。原 MP3 保持不变，转码不会恢复有损编码细节。

## 2026-10-21 Boss 变身前音乐替换

采用用户指定的最新三声部女高音增强版：128 BPM、120 秒，女高音圣咏、真人合唱、管风琴与战鼓。对应工作室 `boss-sacred-full-vocal-lift-20261021-v1/mix-loop.wav`，由周期带限重采样转换为 48 kHz / 24-bit 交付副本 `mix-loop-game-48k24.wav`。不改变总混增益；转换不增加原始分辨率。保留 `boss_initial.wav.meta` 的 GUID 和原有 Streaming 导入配置。

Boss 第 1、2 阶段持续使用该曲，第 3 阶段切换《Veil》。女高音为 f-r-a-g-i-l-e 的两条录音编成三个声部，合唱由 Shane Vincent（ShangusBurger）在 GameSoundCon 2024 录制。原录音均以 CC0 公开发布。[女高音来源](../../../../../gdd/design/art/SOPRANO-SOURCES.md) · [合唱来源](../../../../../gdd/design/art/CHOIR-SOURCES.md)

## 2026-12-02 循环衔接

《Veil》原文件、时长和 Streaming 导入设置保留。运行时在尾部与开头使用两部音源，按 DSP 时钟重叠 1.2 秒等功率淡化，避免整首结束后直接跳回开头。10.8 秒的接缝小样与波形分析见[第四阶段验证记录](../../../../../docs/evidence/improvement-step4-2026-12-02/README.md)；尚待用户主观试听。
