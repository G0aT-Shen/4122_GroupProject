# 八向移动与渡船过场：实机证据

> **历史证据：** 返工后的新动作与剪辑见[最新证据](../movement-ferry-revision-2026-11-09/README.md)，本目录原录像不能冒充返工后结果。

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1。本目录当前证据对应[本批完成报告](../../../development/movement-ferry-completion-2026-11-09.md)。

| 证据 | 证明范围 |
| --- | --- |
| [movement-runtime-review.mp4](movement-runtime-review.mp4) | 703张实际GameView帧、固定60fps模拟；8向冲刺、3向真实输入跑步、生产墙碰撞。不是性能帧率测量。 |
| [冲刺近景](movement-dash-game-contact.jpg)、[跑步近景](movement-run-game-contact.jpg) | 原始游戏画面裁切；动作本体、朝向、武器和拖尾检查。 |
| [movement-runtime-validation.json](movement-runtime-validation.json) | 各方向源片映射、约2.8位移和峰值4残影；生产墙样例约0.215单位后停止、峰值0残影。 |
| [sequence-runtime-review.mp4](sequence-runtime-review.mp4) | 实际GameView自然调查→档案、登船→落座→真实对话→离港→抵达、死亡→归家→起身、出口UI→墨潮换房。按日志实时差构建VFR；无声音轨。 |
| [sequence-game-contact.jpg](sequence-game-contact.jpg)、[sequence-runtime-validation.json](sequence-runtime-validation.json) | 逐阶段画面、实际声源clip/isPlaying/RMS、控制与世界提交。出口样例布置有一次明确标记debugSetup的跳转，仅为换房样例布置，不是正常过场。 |
| [death-home-runtime-join.jpg](death-home-runtime-join.jpg)、[death-home-registration.jpg](death-home-registration.jpg) | C10→C01实际连播边界；固定整段配准前后。无黑闪，但局部生成纹理／姿势仍不同，不称逐像素无缝。 |
| [exit-icon-runtime.jpg](exit-icon-runtime.jpg) | 最终真实可通行宝箱房门口，固定144像素锚点上的12帧符号，目的地仍由实际UI提供；遵守原有场景排序和HUD保留区。 |
| [playmode-final-results.json](playmode-final-results.json) | 最终相关集成22通过／0失败；包含首次扩大回归3项旧时序断言失败及修正说明；不是项目全量。 |
| [marker-final-results.json](marker-final-results.json) | 最后提高出口锚点后的2项固定位置／场景排序回归，独立于前22项运行。 |
| [ferry-voice-output-probe.json](ferry-voice-output-probe.json) | 同一鸦原音在真实BeginNpcDialogue中隔离其他声源测AudioListener；有声RMS>0、静音对照0、采样位置推进，所有mute恢复。未人工试听。 |
| [runtime-movies.json](runtime-movies.json) | 8份正式影片文件SHA256；源片保留，C10配准单独记录。 |

movement-runtime-frames与sequence-runtime-frames保留实际JPEG、capture.csv及完成／恢复标记。截图录制前后使用Temp/CSharpConsole/AgentScratch内隔离进度路径；没有以正式用户存档布置测试。

## 认可样板与历史证据

[dash-ne-review.mp4](dash-ne-review.mp4)是用户认可的NE第二版原速＋慢放＋游戏近景；[dash-ne-gameplay.mp4](dash-ne-gameplay.mp4)、[接触表](dash-ne-contact-sheet.jpg)与[实测](dash-ne-validation.json)保留。它曾是临时预览，现已进入正式资源库，最新正式八向录像以上表为准。

更早dash-trail-review.mp4（如存在）只证明旧四正向素材沿8方向移动和拖尾，不代表8套独立方向动画；已否决闪现与NE双参考尝试为历史，不作为合格结果。原始生成与加工参数见[当前制作源目录](../../../../gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md)。

本批未执行完整人工战斗整局、全图门口逐一检查、多比例／手柄整局、逐句试听或Windows构建与独立重启恢复。实际抽帧和自动测试不替代用户美术／游戏体验认可。
