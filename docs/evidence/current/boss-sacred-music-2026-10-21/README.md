# Boss 初相女高音增强版接入

开发记录署名：Shen Hanyang

日期：2026-10-21。用户要求将最新女高音增强完整版接入《雾港低语》，替换 Boss 初期音乐。

## 交付

替换 `Assets/_Project/Resources/Audio/Music/boss_initial.wav`。来源为 XSXB-Band 的 `exports/boss-sacred-full-vocal-lift-20261021-v1/mix-loop.wav`，不是旧小样、旧完整版或带尾音的 125.2 秒总混。三声部女高音、真人合唱、管风琴、战鼓；128 BPM，120 秒。沿用用户认可的教堂圣乐和紧迫、压迫的战歌方向，女高音突出度反馈持续适用。

将源 44.1 kHz / PCM16 双声道循环用周期 Fourier 带限插值转换为 48 kHz / PCM24，保持游戏既有格式与导入设置。不调增益、不改速度、不额外淡出，格式转换不增加原始分辨率。输出为工作室同目录 `mix-loop-game-48k24.wav`，复制到原资源路径；工作室源文件及歌曲工程保持原样。

新资源 SHA-256：`27fb94a7faab8246a12e7f7a137fa3e9f3372e279c92c6ebbf830a4c854d0a93`。

原 GUID `5971fce115034e5c8c961c3a045199c0` 与 `.meta` 字节保留；其他三首音乐及其 `.meta` 散列未变。仅修改该 WAV 和音乐目录 README / manifest，另增加本证据目录。播放代码、场景和既有打包产物未修改。

原文件、manifest、README 和 meta 备份于项目忽略目录 `tmp/boss-sacred-integration-20261021/original/`。

## 验证结果

- 磁盘读回：5,760,000 帧、48 kHz、24-bit、立体声、精确 120 秒。峰值 −3.0232 dBFS，无削波；重采样前后的重合采样点误差为 0。循环边界阶差 0.006842，小于附近波形差分的 99.9 百分位 0.035307；这是波形技术检查，不代替音乐性试听。
- Unity 6000.6.2f1 读回：Resources 正确解析同路径资源，GUID、120 秒长度、采样帧数、48 kHz、双声道及 Streaming / Vorbis quality 1 配置正确，后台加载开启。见 `unity-import-readback.txt`。
- 现有 `CampaignMusicAssetTests` 实际执行 4 项，通过 4 项，失败 0 项。见 `editmode-result.json`。
- 直接在真实 `DrownedPortL01_25D/Playable.unity` 的运行场景触发 Boss：第 1 阶段播放新曲；跳转到循环末端后已绕回开头并继续播放；第 2 阶段保持同一音乐源和新曲；第 3 阶段切换 `boss_transformed`（Veil）；击败后两路音乐均停止。见 `runtime-phase1.json`、`runtime-loop.json`、`runtime-phase2.json`、`runtime-phase3.json`、`runtime-stopped.json`。
- 最终运行检查中，新曲两个阶段与 Veil 的 `isPlaying=true`，播放采样位置推进，AudioSource 输出 RMS 分别约 0.0559、0.0949、0.0827，确认实际音频信号输出。验证期间临时启用运行实例的 `Application.runInBackground`，避免编辑器失去焦点时暂停更新；完成后退出运行并恢复原值 false。未修改项目设置或保存运行状态。

## 工具限制与未验证内容

CLI refresh 等待器报告请求仍在排队，另一个就绪诊断把 Unity 6 误判为“不是 Unity 2022”；后续编辑器 generation 1→2、就绪状态、导入日志与 AudioClip 实际读回确认已导入，未重复提交刷新。

CLI 的 PlayMode 指定方法、fixture、大小写和正则筛选均返回 0 个执行用例；检索测试列表能找到目标方法。不能将其“All tests passed”视为阶段测试通过，保留 `playmode-empty-filter-result.json` 与 `playmode-result.json` 作为异常记录。改为上述真实运行场景的直接触发、断言与信号读回来覆盖本次音乐接入；没有修改测试框架或声称 PlayMode 自动化用例通过。

Agent 未作主观听觉判断，最终混音与战斗听感仍需用户试听。本次接入的是 Unity 项目资源，未重新生成独立可执行构建。

## 来源

`SOPRANO-SOURCES.md` / `CHOIR-SOURCES.md` 保存已有来源与 CC0 说明。三条女高音是同一位女声的两条录音编配为主旋律、和声、应答，不能称为三名独立歌手。游戏只导入最终总混，没有导入采样库。`source-loop-report.json` 为本次采用源文件已有的循环报告；`audio-integration.json` 记录转换与副本散列。
