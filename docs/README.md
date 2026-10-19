# 现行文档索引

> 开发记录署名：Shen Hanyang

核对日期：2026-10-19。下表指向当前实现、制作标准和开发记录；已废弃方案从当前版本移除，历史通过 Git 追溯。

| 要查的内容 | 当前入口 |
| --- | --- |
| 材料分类与目录规则 | [目录与归档规范](目录与归档规范.md) |
| 如何运行与操作 | [仓库 README](../README.md) |
| 已实现功能和当前限制 | [当前项目基线](current-baseline.md) |
| 主角战斗操作与调参 | [潮钩杖战斗流程](../gdd/design/gdd/09_潮钩杖战斗流程.md) |
| 当前动作、像素特效、拖尾与遮挡 | [动作接入](evidence/current/ca01-video-trial-2026-10-18.md)、[特效接入](evidence/current/pixel-vfx-trial-2026-10-18.md)、[轨迹修复](evidence/current/weapon-trace-fix-2026-10-18.md)、[遮挡修复](evidence/current/foreground-occlusion-fix-2026-10-18.md) |
| 声景、神明语音与音乐 | [声景实现](evidence/current/harbor-audio-2026-10-18.md)、[音乐接入与试听](evidence/current/game-music-2026-10-18/README.md) |
| 试玩战斗时长、Boss 真身回血 | [当前节奏标准](development/encounter-pacing-2026-10-18.md)、[计时与回归](evidence/current/encounter-pacing-2026-10-18/README.md) |
| UI Toolkit HUD 与设置 | [UI / QA 实现](development/role6-local-implementation.md)、[样式表修复](evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md) |
| 六房PPU48图层替换与blessing预检 | [接入说明](development/room-art-ppu48-import.md)、[验证范围](evidence/current/room-art-import-validation-2026-10-19.md) |
| 敌人美术到位后的战斗修改 | [后续建议与验收](development/enemy-combat-followup-2026-10-16.md) |
| 原主角撬棍动作、免费战斗特效与三神赐福表现 | [免费素材接入](development/免费角色与赐福特效.md) |
| 从建库至今的完整过程、反馈返工、验证和报告引用 | [完整开发记录与交接](handoffs/DEVELOPMENT.md) |
| 52个正式提交、原始作者及已删除早期资料 | [提交与历史证据索引](handoffs/development-history-index.md) |
| 游戏企划总纲 | [主企划书](../gdd/design/gdd/00_游戏企划书_主文档.md) |
| 系统细节 | 主企划书索引中的 01–08 文档 |
| 美术质量与资产规格、生图提示 | [Art Bible](../gdd/design/art/像素美术与UI风格圣经.md)、[CA-01 动画规格](../gdd/design/art/HUSHED_CA01_ANIMATION_SPEC.md)、[高精度 AI 起稿提示词](../gdd/design/art/概念图与视觉锚点.md) §0.7 |
| 六周范围 | [Demo 必做清单](../gdd/production/Demo必做清单.md) |
| Must 实况、当前任务板与 San 接口 | [Must 任务板与接口收口](../gdd/production/Must任务板与接口收口.md) |
| 六人分工和周计划 | [六周开发计划](../gdd/production/六周开发计划.md) |
| 2026-10-05 至 2026-10-11 六人任务 | [六人下周分工](../gdd/production/六人+2026-10-05至2026-10-11+分工.md) |
| 本周核心交付与其他成员待办 | [协作交接清单](handoffs/2026-10-05至2026-10-11-协作交接清单.md) |
| seed 房图、奖励与 UI 接口 | [房图与赐福接口](development/房图与赐福接口.md) |
| 数值与流程核算 | [Demo 数值与流程核算](../gdd/production/Demo数值与流程核算.md) |
| 开发契约、架构规划 | [开发规范](../gdd/开发文档_最终版.md)、[技术架构](../gdd/Unity技术架构与ADR.md) |
| 质量门和课程交付 | [测试计划](../gdd/质量门与测试计划.md)、[发布清单](../gdd/production/发布清单与课程交付.md) |
| 有效决策 | [ADR 索引](decisions/README.md) |
| 对外分享的 PDF / XLSX / PPT | [导出材料索引](exports/README.md) |
| 本轮同步、废案清理与完整测试 | [同步验证](evidence/current/repository-sync-2026-10-18/README.md) |
| 最新自动测试 | [当前验证](evidence/current/README.md) |
| 入口碰撞和窗口适配 | [专项验证](evidence/entrance-alignment-2026-09-29.md) |

实现现状以代码、场景和运行证据为准；企划中的目标不代表已完成。范围冲突按现行 Must 清单及有效 ADR 收口，美术冲突按 Art Bible 收口。

同主题文档直接更新原文件，不追加“最终版2”“最新交接”等副本。测试结果按固定路径覆盖；删除过期文件时修复引用。历史版本通过 Git 恢复，旧导出不再作为当前入口。
