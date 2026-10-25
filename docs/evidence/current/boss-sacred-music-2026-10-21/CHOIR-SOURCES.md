# 真人多人齐唱音源（2026-10-21）

> 开发记录署名：Shen Hanyang

音色 ID：`gsc-choir`。作者/工程师：Shane Vincent（Freesound：ShangusBurger），演唱者为 GameSoundCon 2024 录音活动参与者。

## 许可依据

逐条来源页面均显示 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。页面说明原文：“This sound was recorded during the hour-long Walla Recording Session at GameSoundCon 2024 for the sole purpose of being published online for free under CC0.”

录音日期 2024-10-30，2024-11-06 发布，2026-10-21 核对。录音包：[MS-MKH435-Spirit](https://freesound.org/people/ShangusBurger/packs/42101/)。采用 Sennheiser MKH345-T（Mid）和 Aston Spirit（Side），MS 解码立体声。作者明确说明现场可能有轻微串音和房间反射。声音是多人同时演唱元音，非单人复制成团，也不是专业唱诗班的 SATB 分部录音。

使用公开 HQ MP3 预览，原作者 24-bit WAV 需登录，未声称获得无损原档。固定声音 ID 与 SHA-256 固定当前文件内容。全部音频仅保存在 `data/samples/gsc-choir/`，不会进入源码和发布包。

## 文件清单

| 声音ID | 元音 / 轮替 | 来源页 | 固定下载地址 | 字节 | SHA-256 | 根音 MIDI | 调音 cents | 起点偏移秒 |
| --- | --- | --- | --- | ---: | --- | --- | ---: | ---: |
| 764220 | aa / 1 | [来源](https://beta.freesound.org/people/ShangusBurger/sounds/764220/) | [HQ MP3](https://cdn.freesound.org/previews/764/764220_11744683-hq.mp3) | 177792 | `e0ad398fb809f5fb8ecf9ebcbf34f9adeee39a1ee856025a06f6dc1c5621399e` | 53 (F3) | -3 | 1.85 |
| 764221 | aa / 2 | [来源](https://beta.freesound.org/people/ShangusBurger/sounds/764221/) | [HQ MP3](https://cdn.freesound.org/previews/764/764221_11744683-hq.mp3) | 190656 | `3d4fba60e227fc03e899e67dca55dcdffac83abeadd26c57b9c1e6975462099e` | 53 (F3) | -12 | 2.05 |
| 764233 | oo / 1 | [来源](https://beta.freesound.org/people/ShangusBurger/sounds/764233/) | [HQ MP3](https://cdn.freesound.org/previews/764/764233_11744683-hq.mp3) | 207552 | `db58015f70f034ad925046761339dfbdcb9d6c74646cc90bd20d713912a1b8a6` | 53 (F3) | -11 | 2.2 |
| 764222 | eh / 1 | [来源](https://beta.freesound.org/people/ShangusBurger/sounds/764222/) | [HQ MP3](https://cdn.freesound.org/previews/764/764222_11744683-hq.mp3) | 168576 | `c923f9338ad8ee2857dce4181d1d95f1ac714a16bea295f6cdcfa2723119114c` | 53 (F3) | -21 | 2.05 |
| 764229 | mm / 1 | [来源](https://beta.freesound.org/people/ShangusBurger/sounds/764229/) | [HQ MP3](https://cdn.freesound.org/previews/764/764229_11744683-hq.mp3) | 199584 | `19ce854fd8d663ae4ed69a25941a0e089d244b0eee6c3f7c1dd607b6f5e2a672` | 53 (F3) | -3 | 0.8 |

## 实测与适用范围

对实际解码音频作 FFT 检查，基音约为 F3（174.6 Hz），同时存在混合声部的 F4 八度，非单独的女高音/男低音采样。各 take 的基音/前几次谐波有自然音准分散，按低次谐波的中心作轻微调音，不能用单个调音值修正所有演唱者。细表保存在制作目录的 choir-analysis.json。

推荐演奏 D3–D4（50–62），重要长音优先 F3 附近，低频根基交给管风琴，避免把整团下移一两个八度当男低音。aa 有两次独立演唱轮替，oo/eh/mm 各一次。削去源文件开头的等待，只用真实元音段；采用原始文件和播放器包络，不添加人工合唱振荡器。无循环点，乐句时值限制在移调后剩余的实际录音范围内。

本次用途：先为《潮蚀主教》圣乐战歌方向制作短样，参考《Miserere mei, Deus》的声部应答气质，原创旋律。技术检查不能保证唱诗班质感或审美达标，需实际试听。
