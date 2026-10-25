# 噬渊：Hades 1 卡戎原音本地接入

用户已认可本方案并要求清理废案。当前卡戎原音、成品、79处映射和交付包保留；旧音频备份已删除，见[清理记录](../maw-retired-cleanup-2026-10-25/README.md)。

开发记录署名：Shen Hanyang。日期：2026-10-25。

用户决定：“要不直接去哈迪斯1的本地文件里给卡戎的配音扒出来用了”。已从本机安装的《Hades 1》提取卡戎原音，并选用26段完整对话录音覆盖噬渊79处发言。中文字幕保留为含义，不口述；默认/首句采用 `Charon_0016`，4.4620625秒。当前是本地工程接入，未执行构建、上传或公开发布。

## 来源与处理

原始游戏是 Supergiant Games 的《Hades 1》，Steam app 1145360。音库位于 `D:/steam/steamapps/common/Hades/Content/Audio/FMOD/Build/Desktop/VO.fsb`，SHA256为 `131bef49abdf5759188427683227f06e6ae4e47d4e1400fd6ee05088c115b040`。使用本机游戏自带 `x64/fmod.dll`（FMOD 2.01.07）解码，没有下载素材或修改游戏安装文件。

音库共有19597个子声音，其中111个 `Charon_*` 原始录音提取到 [外部原音目录](E:/4122Game/ReferenceAudio/Hades1_Charon_2026-10-25/README.md)。对照原游戏NPC脚本识别出44个对话候选，排除受击组后按现有噬渊对白意图选用26段；每处字幕精确绑定一个完整录音，允许不同字幕复用相同cue。79处不代表79种独立表演。

选中音频保留原生32kHz单声道和完整时间序列，时长2.976–5.94815625秒；79处映射的时长合计288.607秒（含复用）。只做恒定增益及PCM24导出，不裁剪、变调、变速、拉长、循环拼接、叠声或新增效果。恒定增益以活动RMS −22dBFS为目标，并保留峰值余量；原float解码中16条超过0dBFS，没有先削波再降音量。

这些录音属于第三方《Hades 1》原音，不是本项目原创、Qwen生成或Apache模型产物。提取与本地使用没有取得再分发权；目前未记录音频再分发许可，也未进行公开发布。

## 本地接入与检查记录

`publication.json` 记录已替换全部79处噬渊录音，其资源路径和Unity GUID保留；其余401条角色映射及对应WAV/meta哈希保留，总目录仍为480条。默认Harbor和认可清单已指向当前卡戎来源。`previous/` 现保留上一批meta、完整Dialogue/Harbor清单和认可清单；旧Qwen音频已按用户要求删除，历史否决及哈希记录保留。

`preparation.json` 记录111条原音均已完成恒定增益导出，成品最高4倍过采样估计true peak为−3.0999986dBFS，所有成品均可由原始float与记录增益在PCM24量化误差内重建。脚本确认源哈希、原生格式、完整帧数与映射覆盖。这些结果不证明语气或主观听感已验收；助手未声称完成逐条主观试听。

Unity验证已完成：EditMode 8/8、PlayMode 11/11通过，包含当前卡戎默认录音、全部79处精确映射、首遇/后续神明UI、切句、实际AudioListener输出及静音保留字幕。新噬渊输出窗口RMS峰值0.06020，静音对照为0；场景、dirty状态、Master/Voice设置在前后完全一致。源Hades音库哈希也保持一致。见 `editmode-results.json`、`playmode-results.json`、`runtime-output-probe.json`、`final-verification.json`。这些技术结果不等于逐句情绪已主观验收。

| 文件 | 用途 |
| --- | --- |
| `plan.json` | 111条原音来源、44个对话候选、26段选择与79处精确映射 |
| `噬渊对白对应表.csv` | 字幕含义、卡戎cue、完整时长、资源路径和成品SHA256 |
| `metadata/` | 每条原始/成品哈希、原生格式、恒定增益、时长与来源 |
| `prepared/` | 111条增益整理后的PCM24音频；只有选择的26段用于79处映射 |
| `preparation.json` | 重建、峰值和数量检查 |
| `publication.json` | 本地接入状态及其他角色保护结果 |
| `噬渊_卡戎原声_79处对白.zip`、`delivery.json` | 每处一条的本地交付包；79份WAV逐条与当前游戏资源hash一致，ZIP CRC通过 |
| `previous/` | 接入前meta与目录快照；旧音频已清理，GUID验证仍读取meta |

制作入口：`tools/dialogue_voices/extract_local_charon.py`、`tools/dialogue_voices/prepare_charon_maw.py`。

## 保留的反馈依据

此前六段ElevenLabs供稿/剪辑被评价“像猫”；原本地A单独获认可，但Base ICL扩展被否决“像老爷子吼叫”。后续修正试听中，展示①（`02_A双气息剪辑.wav`）质感可用，但每一声1.72/2.40秒太短；②（0.96秒的新短吼）仅可能时长不足，未获得明确认可；③（空腔新方向）明确淘汰。详细记录见 [上一轮试听](../maw-nonhuman-revision-2026-10-25/README.md)。

原A延长4–6秒的方案转为尚未制作的备选。本轮直接选用卡戎完整原录音，没有把数个短吼拼长，也不根据字幕长度推定原声的具体情绪。
