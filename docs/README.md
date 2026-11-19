# 现行文档索引

最新入口：[11 月 7–19 日开发汇总](development/repository-sync-2026-11-19.md)；新存档开场、主教 P1/P2 攻击、三阶段移动与变身，以及已验证范围和剩余缺口见该记录。

2026-11-17当前缺项见[敌人、Boss与完整体验核查](development/game-gap-audit-2026-11-17.md)：已结合当前源码和正式场景受控运行，逐项区分未制作、原型行为、已接入待体验验收；包含Boss前摇追击与隔墙伤害问题。

当前主角移动看[最新精度／色调／比例报告](development/movement-cohesion-fix-2026-11-09.md)与[八向审片](evidence/current/movement-cohesion-fix-2026-11-09/review.html)。用户已认可展示的移动整体效果，部分AP机械臂银灰仍是单独记录的细节缺口。

当前过场看[摆渡与地图内归家报告](development/local-map-sequences-2026-11-09.md)及[医生动画接入](development/doctor-animation-integration-2026-11-09.md)。[身份修正报告](development/movement-identity-correction-2026-11-09.md)保留移动返工过程。

> 开发记录署名：Shen Hanyang

更新：**2026-11-19**。当前功能和缺口查[项目基线](current-baseline.md)，历次用户反馈、实现与贡献归属查[完整开发时间线](handoffs/DEVELOPMENT.md)，渡船时序与回家查[当前报告](development/local-map-sequences-2026-11-09.md)。过期周计划和被完整替代的方案已移除。

| 内容 | 当前入口 |
| --- | --- |
| 如何运行与操作 | [仓库README](../README.md) |
| 实际已实现内容和未验收范围 | [当前项目基线](current-baseline.md) |
| 开始菜单→家→关卡→返家 | [核心流程](core-flow.md) |
| 六周Demo范围 | [范围约束](scope-freeze.md)、[Must清单](../gdd/production/Demo必做清单.md)、[任务和San契约](../gdd/production/Must任务板与接口收口.md) |
| 潮钩杖三连、蓄力与两次冲刺 | [战斗流程](../gdd/design/gdd/09_潮钩杖战斗流程.md)、[战斗节奏](development/encounter-pacing-2026-10-18.md) |
| 主角死亡／交互／义肢八向动作 | [32 段运行接入与当前验收标准](development/actionpack04-runtime-integration-2026-11-07.md) |
| 移动／冲刺与渡船过场 | [当前过场报告](development/local-map-sequences-2026-11-09.md)、[审片与验证](evidence/current/local-map-sequences-2026-11-09/README.md)、[移动制作标准](../gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md)；[前轮剪辑历史](development/movement-ferry-revision-2026-11-09.md) |
| HUD、场景提示和San幻视 | [玩法呈现标准](development/gameplay-presentation-current-standards.md) |
| 房图、奖励、三神共存及San | [房图与赐福接口](development/房图与赐福接口.md)、[San设计](../gdd/design/gdd/03_San值系统.md) |
| 家、医生改造、档案和存档 | [家与存档标准](development/home-archive-save-current-standards.md)、[义肢战斗接入](development/义肢战斗接入.md) |
| 多局叙事、线索门槛与对白 | [剧情接入](development/剧情接入方案.md)、[多局完整稿](development/story-walkthrough-multirun-2026-10-22.md)、[档案正文](evidence/current/archive-documents-doctor-2026-10-25/full-script.md) |
| 新游戏前情动画设计 | [当前分镜](../gdd/design/gdd/10_新游戏开场分镜.md)、[Three.js全程样例](../gdd/design/prototypes/opening-threejs/README.md)：126秒，仅英文；只在信件与手记等纸面文字用钢笔字，旁白/标题/控件用常规字体；巨鱼掠影与据点概览，旁白[]，全程静音 |
| 所有地图的不透明遮挡 | [前景标准](development/foreground-occlusion-current-standards.md)、[全图验证](evidence/current/opaque-spatial-occlusion-2026-10-28/README.md)、[渡口修正](evidence/current/home-quay-depth-2026-10-28/README.md) |
| 房间PPU48导入和重建 | [导入核查](evidence/current/room-art-import-2026-10-28/README.md)、[地图源稿](../gdd/design/art/source/room_expansion_2026_10_20/README.md)、[制作工具](../tools/README.md) |
| 座堂、铜管、封窗及镜头 | [座堂当前标准](development/chapel-pipe-current-standards.md)、[新图接入](evidence/current/boss-cathedral-rebuild-2026-10-25/README.md) |
| UI与神明赐福界面 | [赐福呈现](development/神明赐福界面方案.md)、[图标接入](evidence/current/generated-content-integration-2026-10-24/README.md) |
| 中英文切换与当前配音 | [本地化标准](development/localization-current-standards.md)、[声音标准](development/local-dialogue-voice-current-standards.md)、[认可音源记录](evidence/current/deity-voice-integration-2026-10-21/README.md) |
| 音乐与Boss神性／压迫感 | [当前音乐标准](development/music-current-standards.md)、[Boss初相标准](development/boss-initial-music-current-standards.md)、[音乐来源](../Assets/_Project/Resources/Audio/Music/README.md) |
| 赐福战斗表现接口 | [18条事件接口](development/赐福战斗表现接口.md) |
| 正式敌人到位后的工作 | [后续战斗与验收](development/enemy-combat-followup-2026-10-16.md) |
| 世界、系统与叙事真源 | [主企划书](../gdd/design/gdd/00_游戏企划书_主文档.md)、[叙事风格](../gdd/design/gdd/07_叙事与文案风格指南.md) |
| 美术规格与制作输入 | [Art Bible](../gdd/design/art/像素美术与UI风格圣经.md)、[主角动作规格](../gdd/design/art/HUSHED_CA01_ANIMATION_SPEC.md)、[提示词与源稿](../gdd/design/art/概念图与视觉锚点.md) |
| 开发契约、架构与决策 | [开发规范](../gdd/开发文档_最终版.md)、[技术架构](../gdd/Unity技术架构与ADR.md)、[有效ADR](decisions/README.md) |
| 原始测试、截图和验证边界 | [验证索引](evidence/current/README.md) |
| 课程交付与历史汇报 | [发布清单](../gdd/production/发布清单与课程交付.md)、[历史提交索引](handoffs/development-history-index.md) |
| 目录与本轮清理 | [维护规范](目录与归档规范.md)、[清理结果](evidence/current/workspace-cleanup-2026-10-28/README.md) |

设计目标不等于已实现，自动测试不等于用户认可体验。新增内容先完成代表性小样，认可后扩展；新反馈更新原标准，避免平行“最终版”。
