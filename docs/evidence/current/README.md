# 当前验证记录

> 开发记录署名：Shen Hanyang

核对日期：2026-10-18。Unity 6000.6.2f1；入口 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 最新完整复验

本轮GitHub同步前在当前工程完成全量测试：**EditMode111/111、PlayMode74/74，共185项通过，0失败、0跳过**。结果、编辑器状态、ASE重建一致性、废案清理和验证边界见[本轮同步验证](repository-sync-2026-10-18/README.md)。本轮未重新打包，也未人工混音试听或实战试玩。

## 当前增量证据

| 内容 | 实际验证与记录 |
| --- | --- |
| 六房PPU48导入兼容（2026-10-19） | [验证范围](room-art-import-validation-2026-10-19.md)：兼容编译及14项独立尺寸规则测试通过；Unity真实导入/目标版本验收未执行，不替代下方既有完整测试 |
| 战斗节奏与真身回血 | [最终规则与计时](encounter-pacing-2026-10-18/README.md)：生命24/96/720，首次240→480并锁P3，真实三连固定靶125.29秒、P3持续62.82秒；专项10/10 |
| 四首状态音乐 | [接入与试听方法](game-music-2026-10-18/README.md)：实际状态切曲、双音源、同局续播、新局归零、独立音量 |
| 海港环境、武器音与三神低语 | [声景接入](harbor-audio-2026-10-18.md)及[认可的噬渊B](harbor-voice-trial-2026-10-18/README.md) |
| HUD样式修复 | [专项](campaign-ui-stylesheet-fix-2026-10-18.md)：EditMode1/1、PlayMode6/6，1470×684与640×480实际Game View和真实鼠标交互 |
| 前景遮挡修复 | [专项](foreground-occlusion-fix-2026-10-18.md)：SortingGroup脚底排序、实际轮廓采样，EditMode8/8、PlayMode33/33，柱前／柱后同位置对比 |
| 当前视频动作 | [动作接入](ca01-video-trial-2026-10-18.md)：36段／387帧，独立蓄力和释放 |
| 当前像素特效 | [特效接入](pixel-vfx-trial-2026-10-18.md)：55组／385帧、PPU48、二值透明 |
| 武器拖尾 | [轨迹修正](weapon-trace-fix-2026-10-18.md)：逐帧贴合Sprite与端点，当前12段／144帧 |
| 旧视觉资源与分支删除 | [制作阶段清理验证](legacy-visual-cleanup-2026-10-18.md)，后续废案清理见本轮同步验证 |

专项测试的数量不能相加当作一次全量运行。试装报告中保留的技术过程以其日期为准，当前不再提供F9/F10及旧版还原入口。

## 较早基线与适用范围

| 阶段 | 当时结果与证据 |
| --- | --- |
| UI / QA原交付（2026-10-18） | [EditMode103/103、PlayMode43/43、Windows x64/Mono构建与无图形启动](role6-review-validation.md)；构建早于后续音乐、动作和Boss增量 |
| 视觉清理隔离工程（2026-10-18） | [EditMode106/106、PlayMode61/61](legacy-visual-cleanup-2026-10-18.md)；不替代本轮全量185项 |
| 主角战斗重做（2026-10-16） | [EditMode83/83、PlayMode30/30](player-combat-rework-2026-10-16.md) |
| 沉水广场地表细节（2026-10-05） | [EditMode83/83、PlayMode23/23与实机](combat-tilemap-rebuild-2026-10-05.md) |
| 当时潮钩杖与透明修复（2026-10-05） | [EditMode83/83、PlayMode22/22](ca01-tidehook-2026-10-05.md)，旧源包已移出当前版本 |
| 入口Tilemap（2026-10-04） | [EditMode83/83、PlayMode15/16](entrance-tilemap-rebuild-2026-10-04.md)；当时旧攻击帧断言失败，后续修正 |
| 项目审核（2026-10-04） | [EditMode80/80、PlayMode15/16](project-audit-2026-10-04.md)，保留当时的失败和覆盖边界 |
| 入口物理与窗口（2026-09-29） | [36组走路冲撞、36组冲刺、后门与6种视口比例](../entrance-alignment-2026-09-29.md) |

未完成范围以[当前基线](../../current-baseline.md)为准。自动测试和声源游标不能替代实际混音、走位战斗、完整赐福叠加、多分辨率／手柄、正式敌人与Boss及完整Demo体验验收。

没有编辑器打开时可用Unity Test Framework批处理；不要同时打开同一工程的两个编辑器，不附加提前退出测试的`-quit`：

```powershell
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform EditMode -testResults <结果绝对路径>/editmode-results.xml -logFile <日志绝对路径>
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform PlayMode -testResults <结果绝对路径>/playmode-results.xml -logFile <日志绝对路径>
```
