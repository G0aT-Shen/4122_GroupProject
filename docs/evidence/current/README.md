# 验证索引与适用边界

> 开发记录署名：Shen Hanyang

更新：2026-10-28。每份记录只证明其日期、源码和测试方式覆盖的内容；较早测试数不代表最新版重跑全量，专项与重复子集不能相加。当前功能与未验收范围见[项目基线](../../current-baseline.md)，实现过程见[开发时间线](../../handoffs/DEVELOPMENT.md)。

## 最近的验证

| 内容 | 结果及原始记录 |
| --- | --- |
| 2026-10-28渡口分段深度 | [渡口修正](home-quay-depth-2026-10-28/README.md)：PlayMode16/16；重导入后2项重叠复验，实际相机像素对照与共享纹理检查 |
| 2026-10-28全部地图不透明前景 | [前景验证](opaque-spatial-occlusion-2026-10-28/README.md)：EditMode7/7、PlayMode14/14；该轮未发现的岸墙固定层级问题由上项补足 |
| 2026-10-28现行地图导入 | [导入核查](room-art-import-2026-10-28/README.md)：9项回归、5项正式资源副本与故障注入；不等于重建场景／完整玩法验收 |
| 最近一次全量，2026-10-25 | [本地化与全量结果](localization-2026-10-25/README.md)：EditMode294/294；PlayMode首轮229/230，修正后单项通过，230个不同测试最终通过 |
| 本轮目录与文档清理 | [清理清单、保留材料与静态检查](workspace-cleanup-2026-10-28/README.md)：没有新跑Unity测试或试玩 |

10月28日改动在真实Unity6000.6.2f1隔离工程中编译／运行，主编辑器当时仍保留用户Play状态；不能声称主编辑器已经热重载或人工走遍所有地图。本轮清理后隔离工程已删除，小量独有材料保留于清理记录。

## 功能证据入口

| 范围 | 原始证据 |
| --- | --- |
| 中英界面与完整英文配音 | [本地化](localization-2026-10-25/README.md)、[英文制作](english-voices-2026-10-25/README.md) |
| 医生改造、档案目录与存档 | [家与存档](home-archive-save-refactor-2026-10-25/README.md)、[统一分栏](home-directory-refactor-2026-10-25/README.md) |
| 全部档案正文及双人对白 | [档案制作](archive-documents-doctor-2026-10-25/README.md)、[全文](archive-documents-doctor-2026-10-25/full-script.md) |
| 所选新座堂与封窗配件 | [座堂重制](boss-cathedral-rebuild-2026-10-25/README.md)、[窗口镜头及燧日增益](sun-mix-camera-framing-2026-10-25/README.md) |
| 现行配音与最终输出 | [主角清晰版](protagonist-clarity-boss-dialogue-2026-10-24/README.md)、[主角／缄夜](dialogue-voice-expansion-2026-10-24/README.md)、[Boss／NPC](boss-npc-voice-production-2026-10-25/README.md)、[静音修复](voice-audibility-fix-2026-10-24/README.md) |
| 三神认可音源及制作参数 | [认可与原音](deity-voice-integration-2026-10-21/README.md)、[燧日／噬渊制作](eleven-deities-production-2026-10-25/README.md) |
| 图标、机关和主角立绘 | [整合验证](generated-content-integration-2026-10-24/README.md) |
| 多局剧情与组合对白 | [多局叙事](multirun-narrative-2026-10-22/README.md) |
| 角色可读性与幻视动画 | [同站位比较](character-readability-2026-10-22/README.md)、[不透明追逐幻视](san-apparition-animation-2026-10-22/README.md) |
| San崩溃、固定提示和低San表现 | [San接入](occlusion-san-2026-10-22/README.md)；其中0.42淡出已被现行不透明前景覆盖 |
| Canvas启动与赐福流程 | [启动和会面](hades-boon-flow-2026-10-21/README.md)、[NPC接续](home-npc-proximity-2026-10-21/README.md) |
| 家图、家具和渡船 | [家图验证](home-integration-2026-10-20/README.md) |
| 11套地图与单向6–8房 | [玩法接入](room-expansion-gameplay-2026-10-20/README.md)、[单向路线](forward-only-2026-10-20/README.md) |
| 组员原始交付与后续补做 | [交付整合](member-delivery-2026-10-20/README.md) |
| 当前战斗时长与四首音乐 | [战斗节奏](encounter-pacing-2026-10-18/README.md)、[音乐接入](game-music-2026-10-18/README.md) |
| 36段视频动作、像素特效、拖尾 | [动作](ca01-video-trial-2026-10-18.md)、[特效](pixel-vfx-trial-2026-10-18.md)、[轨迹](weapon-trace-fix-2026-10-18.md) |
| 入口与沉水广场制作 | [入口](entrance-tilemap-rebuild-2026-10-04.md)、[沉水广场](combat-tilemap-rebuild-2026-10-05.md) |
| 历史Windows构建 | [UI／QA原交付](role6-review-validation.md)，早于当前版本，不能当作最新版打包结果 |
| 上轮废案移除与恢复备份 | [清理原始记录](retired-content-cleanup-2026-10-25/README.md) |

较早的审核、试装和失败结果保留供追溯，不能按其中旧步骤操作当前项目。认可原音、制作参数、授权来源和仍被工具读取的输入继续保留。旧行为和排期的现行替代已列在[清理记录](workspace-cleanup-2026-10-28/README.md)。

尚未完成逐句人工试听、最新版Windows构建／独立重启恢复、手柄整局、人工正常战斗整局及完整美术体验验收；画面采样、声源信号和自动测试不代替这些检查。
