# 人物语音翻倍与提交源码解压修复

> 开发记录署名：Shen Hanyang

2026-12-02 用户要求人物语音翻倍，并修复 Windows 解压源码时的 `0x80010135` 路径过长错误。

`HarborSoundscape` 的唯一人物语音源增加 `CharacterVoiceGain` 音频滤镜，在线性样本上固定 ×2（+6.0206 dB），避免 AudioSource 的 0–1 音量上限截断增益。中英文主角、NPC、Boss 和神明沿用现有通路；燧日原有 +3 dB、受击压低、静音和对白暂停／恢复逻辑保留。没有修改原录音、音乐、音效、环境声或影片完整混音。

[对白／本地化 PlayMode 回归](playmode-result.json)为 22/22 通过，0 失败、0 跳过。新增测试在正式场景人物语音源上播放低电平标准信号，与相同音量的未处理参考源比较 AudioListener 实际输出。音量设为 100% 时，输出 RMS 从 0.0100006265 到 0.0199999996，比例 1.99987466；静音输出为 0，字幕保留。见[输出测量](doubled-output.json)。这是客观输出验证，没有声称人工逐句试听。

源码提交改为短文件名 `Source.zip`，Unity 的 Assets、Packages、ProjectSettings 等直接位于 ZIP 根目录，默认解压后的 `Source` 文件夹就是工程根目录。后续打包检查默认解压完整路径长度、CRC、构建输入哈希和工程内本地依赖。

Windows x64 非 Development 构建于北京时间 03:02:24 成功，耗时 26.32 秒，0 错误、13 警告，见[构建结果](candidate-build.json)。构建前曾遇到 Bee 互斥锁及直接在 REPL 调用构建导致的编译任务异常；编辑器重新编译后，在编辑器正常延迟回调中完成构建。未交付失败构建。实际 `Whisper.Runtime.dll` SHA256 为 `dd8e4726215fe34d6432d104732165d07a5776142279b72497b846b3429dc25e`，包含本次 `CharacterVoiceGain` 类型。
