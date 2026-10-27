# 雾港环境、机械与神明声音接入

> 开发记录署名：Shen Hanyang

日期：2026-10-18（Asia/Shanghai）；工程 Unity 6000.6.2f1。

## 已接入的体验

- 新增 12 个声音资产：28 秒循环海潮、木绳摩擦、远钟、三种回钩机械声、三种重机械释放、三神中文低语。
- 海潮连续跨房间播放，庭院、室内、Boss 使用不同增益。探索时稀疏播放木绳与远钟；战斗、菜单、受伤和神明说话时压低环境层。结算保留很轻的海潮，组件停用时全部停止。
- 潮钩杖第二段触发回钩，第三段和 Q 释放触发机械展开。声音绑定原有攻击有效窗口，每挥触发一次；四声部池、三个变体与独立随机数避免同一声音连续重复，不改变招式伤害、碰撞或游戏随机结果。
- 获得赐福时播放所属神明的声音，并在 HUD 底部显示字幕。低于 50 理智时，非战斗探索中间隔 42–58 秒可能再次听到已持有神明的低语。暂停设置会冻结语音与字幕，恢复后续播；死亡、通关和重开清理旧语音。
- 设置增加“海港环境音量”“神明低语音量”。原有总音量和音效音量继续有效，低语静音保留字幕。环境系统独立于 HUD，禁用/重新启用界面不会叠加海潮。

音频使用现有 Unity AudioSource 和有界脚本分组管理，没有引入第三方中间件或编辑 Mixer 文件。当前素材生产使用现有 Python/NumPy 和本机 Windows 中文语音合成，不需要新装软件、MCP 或云服务。声音是原创合成环境/机械与处理后的 Microsoft TTS，未使用下载录音；详细来源、源语音和重建方式见[素材说明](harbor-audio-2026-10-18/README.md)。

## 可直接交付

- [35 秒声音试听](harbor-audio-2026-10-18/listening-preview.wav)，按当前游戏增益演示环境、机械与三神声音；不是现场录屏音轨。
- [配乐 AI 提示词](../../development/music-current-standards.md)：探索、战斗、Boss 三版英文完整提示词，中文说明、负面词、同主题变奏与分轨/循环要求。BGM 留待用户交给专业音乐 AI 生成，当前没有配乐音频接入。
- [声音清单](../../../Assets/_Project/Resources/Audio/Harbor/manifest.json)记录每个素材的时长、采样率、峰值、RMS、来源和散列。

## 验证

Unity 导入与域重载完成；在实际工程中确认全部 12 个资源可用，短音效为 Decompress On Load / PCM，28 秒海潮为 Streaming / Vorbis。

| 验证 | 结果 |
| --- | --- |
| EditMode HarborAudioAssetTests | 1/1；run `d8bf5efa-ea98-4196-927d-7dbc3a5a4a3b` |
| PlayMode HarborAudioPlayModeTests + CampaignUiPlayModeTests | 13/13，0 失败/跳过；run `3d31a177-d68e-41fd-906c-d06c1265e1df` |
| 源音频信号检查 | 12 项全部通过，48 kHz PCM16，峰值不高于 −3 dBFS，无削波；两次重建散列一致 |
| 海潮循环边界 | 步幅 −32.17 dBFS，小于正常相邻采样变化 P99；无头尾静音 |
| 35 秒示范混音 | 峰值 −7.51 dBFS，无削波 |
| 实际 Playable 场景 | 海潮输出有效；随后在探索状态观察到木绳、远钟同时正常播放，采样主输出非零，见[运行读回](harbor-audio-2026-10-18/runtime-audio.txt) |

PlayMode 覆盖三神实际资源与字幕、旧赐福服务解绑、新一局换绑、独立音量即时静音、死亡/停用清理、音源数量上限、机械变体路由、暂停续播，以及原有 6 项 Campaign UI 回归。检查与测试恢复原有偏好，不改变用户的声音设置。

额外旧 CombatPlayModeTests 的筛选调用返回 0 项，未计入通过数；本轮不是全量战斗测试或 Windows 打包验证。真实输出采样证明音频链路工作，不代表完成耳机/扬声器的人工听感验收。源文件的循环检查不替代压缩解码后的主观试听。

## 重建与替换

先运行 `tools/generate_harbor_voices.ps1` 生成本机中文语音源，再用带 NumPy 的 Python 运行 `tools/generate_harbor_audio.py`。当前机器的可用解释器是 `C:/Users/Lenovo/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`，系统 PATH 的 `python` 目前只是 Windows 商店占位入口。

专业制作后可直接替换 `Resources/Audio/Harbor/` 中的同名 WAV，保留 `.meta`，再执行 Unity 刷新。低语文案修改时同时更新 `HarborSoundscape.WhisperText`，以保持字幕一致。游戏逻辑文件在本次修改前的快照位于 `tmp/harbor-audio-baseline-2026-10-18/`，该目录是本机回溯材料，不是运行依赖。
