# 潮蚀主教 P2／P3 移动接入

开发记录署名：Shen Hanyang · 2026-11-18

用户提供的两段 Jimeng 视频已完整解码并接入正式 Boss 生成路径。五秒短片是 P2，共 121 帧，末帧时间戳 5 秒；十秒片是 P3，共 241 帧，末帧时间戳 10 秒。两段均包含 N／S／E。全部阶段的 W 使用 E 的步态及待机并 flipX。

| 阶段 | 上 N | 下 S | 右 E | 左 W |
| --- | --- | --- | --- | --- |
| P2 | 源帧 [21,41)，20 帧 | [56,76)，20 帧 | [97,117)，20 帧 | 镜像 E |
| P3 | [19,61)，42 帧 | [134,163)，29 帧 | [192,231)，39 帧 | 镜像 E |

源帧索引从 0 开始，右端不含。切向实际发生在 P2 的第 50／90 帧、P3 的第 74／170 帧；未套用提示词的 0–3／3–6／6–10 秒时间表。原片有音轨，但游戏只导入透明图像。

`BishopMovement` 与 `BishopMovementFrames` 替代此前仅支持 P1 的类；保留脚下根锚、物理位移驱动、停止／碰墙待机、暂停保持、方向滞回和镜像规则。自然血量阈值切换 P2／P3，真身回血后维持 P3。导入为 256²、PPU96、Point、无压缩／MipMap、FullRect、Pivot(128,20)。根缩放(1.72,1.72,2)、碰撞半径0.48及原有战斗行为未作本轮修改。

| 证据 | 验证范围 |
| --- | --- |
| [素材四方向预览](processed-preview.mp4) | 固定尺寸、固定根点，P2／P3 各 N／S／E／镜像 W；不是游戏录像 |
| [正式房正常镜头](runtime-game.mp4)／[同帧放大](runtime-close.mp4) | P2 N／S／E／W，随后 P3 N／S／E／W；各48帧，共16秒。放大版是同一录像的固定裁切 |
| [八段实录抽样](runtime-contact.png)／[含HUD截图](game-view.png) | 已查看正常镜头、P3近景和HUD图，检查比例、方向、全身入镜、脚下位置及镜像 |
| [PlayMode结果](tests.json) | 7/7通过，含三阶段资源、实际追逐、停止／暂停、碰墙、W镜像、阈值切图及真身回血、组件禁用恢复 |
| [运行断言](runtime.json)／[逐帧状态](runtime-frames.json) | 八段分别实际移动2.91–2.97单位，均停为对应idle，全Sprite矩形入镜，W为flipX |
| [素材检查](asset-checks.json) | 176张新PNG，尺寸／二值透明／透明RGB／无裁边／安装SHA；P1现有素材对照 |
| [MCP导入检查](import-state.json)／[最终连接](mcp-final-state.json)／[恢复记录](restored.json) | 当前项目、Unity6000.6.2f1、三阶段资源就绪、未编译失败、退出Play、场景未脏、原叙事和时间设置恢复 |

录像采用真实 Boss 房和原正常镜头参数；固定高生命玩家，临时隔离叙事与存档、关闭接触伤害和Boss攻击，以单独核验行走。相机渲染不含Overlay UI，因此另存含HUD截图。未进行完整人工战斗、全图遮挡巡检或Windows构建。

24fps录像与50Hz物理步不一一对应：P3 N录到39/42个Sprite，其余方向录到全部所选Sprite；不能将采样帧数当作逐帧播放无遗漏的证明。首次采样因要求每个索引均在24fps录像出现而中止，保留在 `runtime-attempt-01.json`；最终成功记录来自独立的 `runtime-02` 目录。

素材质量限制：P2腿部动作幅度较小，尤其E；生成片的少量轮廓／材质闪动保留，未用插帧或重绘伪造动作。最终步态观感仍待用户判断。源视频、完整PTS、逐帧处理及导出参数见[制作目录](../../../../gdd/design/art/source/bishop_p2_p3_movement_2026_11_17/processed/README.md)。

复现入口：`tools/process_bishop_p2_p3_movement.py` 的 inspect／clean／export／install／runtime_review／validate。实机协程保留为 `capture.cs.txt`，通过 MCP 编译执行，不可放进Assets。
