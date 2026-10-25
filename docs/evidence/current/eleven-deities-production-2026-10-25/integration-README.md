# 日与渊供稿接入记录

> 开发记录署名：Shen Hanyang

用户提供燧日 `ElevenLabs_Export_2026-10-25T04_32_22.zip` 与桌面 `渊/` 的六个 WAV，并明确授权“排列组合或者自己截断拼接来覆盖全对白”。两位当前全部对白及领取分支按角色+字幕精确绑定：燧日 80 条、噬渊 79 条。新增文件 157 个，另两条首遇继续直接引用原认可 Harbor WAV。原有 321 条目录及其音频、三神首遇音频均保留。

## 燧日

原 ZIP、79 份 MP3、解码 float、恒定增益成品、参数和转写均在 [sun-received](sun-received/README.md)。ZIP CRC 正常，无重复音频；按导出时间排序对应制作清单，以无提示转写交叉核对。文件没有内嵌 history ID，不能证明某个文件就是云端编号对应的候选代次。

原生 44.1 kHz 单声道，不裁剪、不变调、不改速、不加效果；只调恒定增益至活动 RMS -22 dBFS，成品 PCM24，4倍过采样估计 true peak 最高 -6.21 dBFS。

79 句中 78 句通过内容筛查。`sun_8339d0f8b36ea864` / “你却还肯望向这里。”两种识别器均把“肯”识别为“可”，不能据此认定实际读错，按用户供稿接入并保留明确复听标记。[待复听录音](sun-received/prepared/sun_8339d0f8b36ea864.wav)。未修改字幕，也未把此句记为筛查通过。

## 噬渊

六份原 WAV 原样保存在 `maw-received/original`，[sources.json](maw-received/sources.json) 记录文件哈希与源区间。用户提供的素材覆盖新增 78 个字幕意义；不会把中文字幕交给 TTS 念出。原有第一句6秒低吟另行保留。

短回应用单个完整气息，较长回应采用两个不同源的完整气息，间隔100–220ms。仅移除最外层低能量空白，保留40ms余量；每段首尾20ms淡入淡出，成品另留50/80ms缓冲。没有在高能量的气息中间强行切断，没有变调、拉伸或混响；原生48 kHz双声道PCM24，两级恒定增益，目标活动 RMS -22 dBFS。

[receipt.json](maw-received/receipt.json) 中78条映射共15种不同音频（68条单段映射、10条双段映射），有意复用完整素材，不是78种独立录制表演。每个字幕的源索引、源采样区间、输出区间、间隔、增益和成品哈希保存在metadata。成品1.61–4.66秒，4倍估计true peak最高 -5.58dBFS，所有接缝离散跃变为0。

曾用于试听准备的 `maw-received/samples/short.wav`、`single.wav` 与 `double.wav` 已按用户后续清理要求移除，原始路径与处理参数保留于收件清单；当时的剪辑检查不代表完成主观试听或情绪适配验收。

## 接入与检查

[integration-publication.json](integration-publication.json) 保存全部159个精确映射及实际WAV哈希；旧manifest快照和323个受保护音频哈希另存。只追加资源与目录，无需修改播放逻辑。`DialogueVoiceCatalog` 按规范角色和原文匹配，`HarborSoundscape` 共用现有语音源，精确映射优先于显式fallback。总目录480条。

独立复核已逐项确认：旧321映射完全保留，323个受保护音频哈希一致，159个映射无遗漏/冲突；全部渊成品可按记录源区间重建，全部日成品可从解码原音+恒定增益重建，最大误差低于PCM24的1LSB。4倍true peak、接缝及活动RMS独立复算与元数据一致。

Unity验证：EditMode目录测试6/6、完整对白播放fixture PlayMode10/10通过。包含159条神明覆盖、原生导入格式、精确录音优先于错误fallback、单一语音源、对白切换、暂停/恢复/关闭、静音保留字幕和声音停止。

新增日/渊在正式 `HarborSoundscape.BeginDivineEncounter` 播放API上采样，暂时静音其他AudioSource后，AudioListener的RMS窗口峰值分别0.07551、0.11152；渊静音对照为0，字幕仍显示。此项是实际最终混音输出证据，未声称完整HUD互动逐句试玩。验证前后均回到原boss场景、editMode、场景未dirty；用户Master/Voice仍为100%。详见 `editor-before.txt`、`editor-after.txt`、`editmode-results.json`、`playmode-results.json` 与 `runtime-output-probe.json`。

CLI的 `refresh --wait` 在资产刷新初期提前返回非零，之后同一operation状态确认ready、reloadObserved=true，Editor也为ready；PlayMode启动时CLI把domain reload误报aborted，未重复启动测试，后续实际Test Runner运行完成10/10。`wait-ready`的Unity2022限制诊断不适用于本项目Unity6，未因此改动编辑器或项目包。

实际输出采样和结构性测试不能代替对角色声线、自然度、情绪及重复密度的试听判断。未完成完整流程逐句主观试听。

复现工具：`tools/dialogue_voices/receive_eleven_sun.py`（收件/转写）、`receive_deities.py samples|prepare|publish`（噬渊剪辑及日/渊追加出版）。本轮现有文件和历史生成清单应保留，不应重新生成云端素材覆盖供稿。
