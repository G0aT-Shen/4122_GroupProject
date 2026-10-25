# 主角与缄夜全对白配音扩充

> 开发记录署名：Shen Hanyang

日期：2026-10-24。全量配音已生成并接入项目。最终 [发布清单](publication.json)、[技术检查](technical-verification.json)、[制作统计](production-summary.json)、[Unity EditMode 4/4](unity-final-editmode.json)、[Unity PlayMode 15/15](unity-final-playmode.json) 均已保存。

用户选择主角试音 A，并明确本轮覆盖“主角和缄夜的全部对白”。主角以已认可 A 原音作为声纹参考，缄夜以原本地 A 干声作为参考，使用本地 Qwen3-TTS-12Hz-1.7B-Base 延续角色身份。参考来源、哈希及全部对白位置见 [production-plan.json](production-plan.json)。

清单包含 267 处发言、265 个独立角色／文本组合：主角 185 条、缄夜 80 条。264 条需要生成；缄夜第一句直接映射至原 `Audio/Harbor/whisper_night`。原句在当前目录没有句末句号，只有标点差异，不重新生成或替换该 WAV。

本轮 264 条新录音共 805.22 秒（约 13 分 25 秒），已发布到 `Assets/_Project/Resources/Audio/Dialogue/`；完整 [播放映射](../../../../Assets/_Project/Resources/Audio/Dialogue/manifest.json) 与当前对白目录一致。11 条做过重录／正音，旧 take 保留在 `history/`。全部新录音通过自动音节筛查，18 条使用 medium 复核，另有一条由独立的中文 SenseVoice 识别复核；声纹余弦指标最小 0.96441、中位 0.98788。这些是自动指标，不能代表声调、情绪或主观听感已合格。

[首次会面对话串听](night-first-meeting-preview.wav) 为导出对白拼接的 9.51 秒样段，包含缄夜原有第一句、主角回答和缄夜新对白，不是游戏录屏或游戏混音验收。[轨道与时间位置](preview.json) 已保存。

## 制作与检查方法

1. 使用官方的“Voice Design then Clone”流程，把原创参考音与精确文本构建为可复用声纹提示。依据：[Qwen 官方说明](https://github.com/QwenLM/Qwen3-TTS#voice-design-then-clone)。模型权重先下载并校验 SHA256，推理时启用离线模式，不调用在线配音或转写 API。
2. 先扩展两位角色各两句，核对声纹与音节，再生成其余对白。原始音频在 `raw/`，成品在 `prepared/`，每条参数在 `metadata/`。新台词的声纹相似度只是一项自动筛查，不能替代人耳判断。
3. 主角保持干声；缄夜使用与原认可版本逐采样一致的空间 IR 配方。只做恒定增益、边界静音与缄夜既有空间效果，不作变调或调速。
4. 用本地 faster-whisper small 作无文本提示的转写，比对繁简归一后的音节；任何音节差异均进入复核。同音异字不当成声音错误。差异项再用本地 medium 独立转写；仍有差异时重生成或作明确正音处理，不改字幕来迁就错误。个别疑点用另一模型架构的 [SenseVoice](https://k2-fsa.github.io/sherpa/onnx/sense-voice/index.html) 无文本提示地交叉检查；本轮保留一条有效复核结果，未把它当作整批替代方案。
5. 发布前检查全清单覆盖、原音和成品哈希、采样率／声道／格式、浮点有效性、峰值与四倍过采样估算峰值，并保留现有三神原音哈希。
6. Unity 复用原有单一语音声源与音乐压低通路，精确匹配角色和文本；验证字幕时长、暂停、隐藏后续播、神明对白抢占、静音、换句、死亡和重开。

## 文件与复现

- [当前制作标准](../../../development/local-dialogue-voice-current-standards.md)
- [生成与发布工具](../../../../tools/dialogue_voices/prepare.py)：同目录的 `generate.py`、`verify_text.py`、`review_asr.py`、`publish.py` 分别负责合成、初筛、复核和发布。
- [原神明音频保护哈希](protected-original-voices.json)
- [发布后三神原音保护复核](protected-originals-final-verification.json)：燧日、缄夜、噬渊均未改变。
- [缄夜空间配方比对](processing-verification.json)：新旧 IR 逐采样相同。
- 运行环境：`E:/4122Game/tmp/qwen-voice-trial/.venv`；独立转写环境：`E:/4122Game/tmp/qwen-voice-trial/asr-venv`。模型位于同一临时工作目录的 `models/` 和 `asr-models/`。
- 生成工具支持断点恢复。重做时显式传 `--ids ... --attempt N`；旧 take 与记录先存入 `history/`，元数据作为原子提交标志，未提交的任务可以重新生成。

```powershell
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' tools/dialogue_voices/prepare.py
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' tools/dialogue_voices/generate.py --batch 2
& 'E:\4122Game\tmp\qwen-voice-trial\asr-venv\Scripts\python.exe' tools/dialogue_voices/verify_text.py
& 'E:\4122Game\tmp\qwen-voice-trial\asr-venv\Scripts\python.exe' tools/dialogue_voices/review_asr.py --medium
& 'E:\4122Game\tmp\qwen-voice-trial\.venv\Scripts\python.exe' tools/dialogue_voices/publish.py
```

## 复核与体验边界

独立复核核对了全部对白分支和批次参考，发现并修复：字幕重绘重复起音、神明插话丢失旧句进度、旧测试使用不兼容的 NUnit 断言、生成重做中断后的提交标志，以及短句转写漏检。测试最初还错误假定家中自动播放旧 `home_arrival`；已改为通过真实的调查记录接口触发同文案，保留对实际字幕和声音行为的断言。

本轮没有逐句人工试听；转写、声纹相似度及自动运行测试不代表每句表演或游戏混音已获得主观认可。原参考音色已由用户认可，扩展对白仍需在实际体验中判断自然度、情绪与混音。
