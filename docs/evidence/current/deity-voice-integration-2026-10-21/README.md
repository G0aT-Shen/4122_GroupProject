# 三神语音最终接入与废案清理

噬渊材料清理增量（2026-10-25）：本批已过时的噬渊独立音频已按用户最终选择删除；其他角色、混合试听与文字证据保留。当前噬渊采用卡戎原音，见[清理记录](../maw-retired-cleanup-2026-10-25/README.md)。

开发记录署名：Shen Hanyang。日期：2026-10-21。

已按用户“清理废案然后接入新语音”执行：噬渊采用 ElevenLabs 认可低吟 #1，燧日采用 ElevenLabs 认可声线 #1，夜幕／缄夜保留现有本地 A「月下低语」及原模型参数。用户桌面下载的噬渊原音已保存，旧试音已移出当前制作目录。用户随后明确“噬渊以后就别说话了，后续就按卡戎的模式laiba”：今后所有噬渊剧情同样使用非语言低吟与中文字幕，不再推进说话版本。

| 角色 | 当前游戏文件 | 来源与身份 | 原生格式 / 时长 |
| --- | --- | --- | --- |
| 噬渊 | [当前集成音源](../../../../Assets/_Project/Resources/Audio/Harbor/whisper_maw.wav) | 现行音源已更新为用户选定的卡戎式非语言低吟；中文字幕表达“献出理智，换取力量。”本报告中的 Sound Effects 第四轮 #1 仅为历史来源。 | 当前资源参数见[卡戎音源记录](../maw-charon-local-2026-10-25/README.md) |
| 燧日 | [whisper_sun.wav](selected/whisper_sun.wav) | 原创 Voice Design #1；中文“余火未熄，向光而行。” | 44.1kHz、单声道、PCM24 / 3.08245 秒 |
| 缄夜 | [whisper_night.wav](selected/whisper_night.wav) | Qwen A「月下低语」；中文“别出声，它在听。”，文件与此前相同 | 24kHz、单声道、PCM24 / 2.99996 秒 |

## 声线和参数

- 噬渊：[当时生成快照](parameters/maw-generation.json)。原 OPUS 与旧选中 WAV 已按用户 2026-10-25 的清理要求移出活动仓库，逐项记录见[清理清单](../retired-content-cleanup-2026-10-25/README.md)。素材 ID cDwKXVmZPr5qJjfEj21L 及其参数仅用于追溯历史制作；当前声源与用法见[卡戎音源记录](../maw-charon-local-2026-10-25/README.md)。
- 燧日：[原始 MP3](sources/sun-original.mp3)、[设计快照](parameters/sun-design.json)、[TTS 快照](parameters/sun-tts.json)。已保存 voice ID **vo6aaYLyhvdV8HxILC8S**；Eleven v4、stability 0.5、similarity 0.75、Chinese override，无标签和附加效果。用户认可的是设计声线第一个；本次接入其 TTS take 1，没有将 take 选择额外记成用户认可。
- 缄夜：[本地原干声](sources/night-original-dry.wav)、[生成快照](parameters/night-generation.json)、[空间参数](parameters/night-space.json)、[音量记录](parameters/night-listening-levels.json)、[空间脚本](parameters/finish_night_samples.py)。模型 Qwen3-TTS-12Hz-1.7B-VoiceDesign，seed 412240、BF16、SDPA、Chinese、max_new_tokens 180；保留 12% 轻空间和 0.6 秒名义衰减。得墨忒耳／ElevenLabs 克隆路线已取消，预览及参考归档。

参数目录中的 JSON 是生成时原始快照，旧路径、尚未认可、未导出或未接入标记按当时状态保留。当前三神决定见[最终决定记录](selection-and-integration.json)、[当前制作标准](../../../development/local-dialogue-voice-current-standards.md)和[认可清单](../../../../tools/approved_harbor_voices.json)；旧噬渊源文件已依清理清单移除。

## 接入与清理

实际运行文件位于 [Audio/Harbor](../../../../Assets/_Project/Resources/Audio/Harbor)。通过 Unity live Editor 替换噬渊与燧日 WAV，保留三神所有原始 .meta 与 GUID，夜幕 WAV 逐字节不变。现行认可清单指向卡戎音源记录中的固定文件；音频生成器重建时校验 SHA256 并原样复制。

两条新导出仅按既有夜幕试听方法作恒定增益调平：有效块 RMS 目标 −24dBFS，噬渊 −1.42126dB、燧日 −9.44876dB。保留原生采样率和声道；不调速、变调、加混响或压缩动态。PCM24 是压缩原件的解码副本，不表示提升原编码质量。[准备记录](audio-preparation.json)保存各文件峰值、时长、哈希及处理量。

当时7个旧试音目录共355文件、129,709,355字节移至docs/evidence/archive。2026-10-25再次清理时，旧试音已移入本地可恢复ZIP，完整路径见[清理记录](../retired-content-cleanup-2026-10-25/README.md)。旧内容包括：旧噬渊 Qwen B／BCD、燧日 Qwen A/B、缄夜试音、三轮 ElevenLabs 试音及得墨忒耳参考／克隆预览。当前目录只保留最终音源、参数与本轮证据。[清理清单](cleanup-report.json)列出移动路径；[旧配音方向全文（旧版已备份）](../retired-content-cleanup-2026-10-25/README.md)保留历史，不再作为当前标准。

## 验证与边界

- [Unity 导入验证](unity-import-verification.json)：三条 Resources 音频均加载成功，格式、帧数和时长正确，GUID 与 .meta 不变，PCM 解码误差在 16bit 量化容差内。
- [EditMode 1/1](editmode-result.json)：既有音频资产测试覆盖 12 个资源；[PlayMode 7/7](playmode-result.json)：三神赐福选择对应录音及字幕，静音保留字幕，暂停保留播放位置与字幕时钟，死亡停止语音，重开不会重复绑定或叠加声源。0 失败、0 跳过；这是专项结果，不是全量项目复验。
- 另在实际 Playable 场景分别触发三神赐福：三条正确音频均进入播放状态、pitch=1，中文字幕可见且无文本溢出。运行触发与字幕记录为本目录的 maw/sun/night-runtime-*.json；[噬渊画面](maw-subtitle-1280.png)、[燧日画面](sun-subtitle-1280.png)是当前 Game View 的屏幕捕获，输出缩放至 1280×720，不代表重新设置该分辨率布局。
- 运行检查先从空场景进入 Play Mode，再禁用叙事持久化后加载 Playable，使用种子赐福和临时 presentation pause 保留字幕。未改用户进度；[编辑器与设置已恢复](runtime-editor-restore.json)，临时导入的截图资产已移出 Assets。
- [最终完整性检查](final-integrity.json)：只有噬渊、燧日 WAV 和 Harbor manifest 改变，夜幕、其他环境／机械音及所有 .meta 字节保持不变；认可加载器、来源哈希和文档链接有效。

已检查两张实际字幕画面，没有字幕截断或覆盖本轮画面中的主要 HUD。未主观试听游戏混音、未正常手工整局、未打新独立构建；测试和截图不代替用户听感认可。

prepare_selected_voices.py、stage_manifest.py、archive_trials.py、finalize_records.py及依赖旧试音存在性的verify_final.py已于2026-10-25共同退役。当前音频重建入口仍为tools/generate_harbor_audio.py，读取tools/approved_harbor_voices.json中的固定selected音源；原音及参数目录保持完整。本次清理重新核对这些固定源的SHA256，没有运行全包重建。
