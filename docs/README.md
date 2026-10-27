# 现行文档索引

更新：2026-10-28。项目现行范围以[当前基线](current-baseline.md)为准；按日期整理的实现、用户反馈、验证与限制见[完整开发时间线](handoffs/DEVELOPMENT.md)。

2026-10-28：[现行房间导入核查与修复](evidence/current/room-art-import-2026-10-28/README.md)。正式六房已采用PPU48／4096；修复两个现行入口的平台覆盖残留和构建前源图检查，9项导入回归及5项正式资源副本／故障注入验证通过。

2026-10-25 最新：[中英文切换与英文配音](evidence/current/localization-2026-10-25/README.md)。1,248条文本提供英文，401条新增录音加79条噬渊无词录音覆盖480项；最近一次全量EditMode294/294、PlayMode230/230。逐句人工试听和完整试玩仍未完成。

2026-10-25 最新：[医生唯一改造入口、档案与独立存档管理](development/home-archive-save-current-standards.md)。开始菜单／家中菜单支持新建、切换和确认删除非活动存档；22条档案现有完整正文。具体实现、原始测试和存档保护见[实现证据](evidence/current/home-archive-save-refactor-2026-10-25/README.md)。

2026-10-25 清理：[完整旧版分类清单、逐文件列表与恢复说明](evidence/current/retired-content-cleanup-2026-10-25/README.md)。

2026-10-25 最新：[Boss所选新图、同画风配件与保留互动](evidence/current/boss-cathedral-rebuild-2026-10-25/README.md)。沿用图内铜管，取消旧管线叠加，独立钟座及封窗件与固定剧情调查接入；制作真源见[源稿与提示词](../gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/README.md)。

2026-10-25 最新：[全部22条档案正文与医师核对双人配音](evidence/current/archive-documents-doctor-2026-10-25/README.md)、[全文脚本](evidence/current/archive-documents-doctor-2026-10-25/full-script.md)。奈特A/骸B各7句新语音已接入；EditMode277/277，相关PlayMode75个不同测试最终通过，双人最终音频输出与静音对照完成，玩家5份文件哈希不变。包括首胜线索补漏机制说明及铜管常驻场景尚未完成的实际边界。

2026-10-24 最新：[图标、机关与主角对白全部接入](evidence/current/generated-content-integration-2026-10-24/README.md)。45张图标／机关素材、新主角立绘及现行配音已接入；Unity MCP验证EditMode267/267，相关PlayMode57个不同测试最终通过，含两比例界面与机关实拍边界。

2026-10-24：[主角 A 与缄夜全对白配音](evidence/current/dialogue-voice-expansion-2026-10-24/README.md)、[声线与播放当前标准](development/local-dialogue-voice-current-standards.md)。265 条独立配音覆盖 267 处发言；本地生成与转写，已接入项目，EditMode 4/4、PlayMode 15/15；未逐句人工试听。

2026-10-22 多局叙事实装：[完整剧情、435句神明／组合／Boss对白及22份档案](development/story-walkthrough-multirun-2026-10-22.md)、[验证记录](evidence/current/multirun-narrative-2026-10-22/README.md)。首胜归岸整理手记后再次出发才开放死讯、内闩与封窗；补齐重复会面、死讯后、封窗后对白，Boss立绘留空。

2026-10-22 最新：[第二／第三神领取交锋、十二条物证、Boss 与奈特二十句对白及本章谜底](development/blessing-mystery-boss-2026-10-22.md)。Boss 立绘先留空；人类层谜底以 GDD01 §7.5、GDD07 §4.4 为准，覆盖旧未定措辞。

2026-10-22 追加：[按 GDD 精修的完整对白与三神互提](development/dialogue-polish-2026-10-22.md)、[门控测试和排版采样](evidence/current/dialogue-polish-2026-10-22/README.md)。当前 78 段、209 句；互提须先获知对神名讳。

2026-10-22 追加：[主角与幻视辨识度／同站位全景对比](evidence/current/character-readability-2026-10-22/README.md)。主角暖色细边、幻视冷灰提亮，保留尺寸、纹理和遮挡。

2026-10-22 追加：[不透明、会追逐和攻击的无伤害幻视／Unity 骨骼动画](evidence/current/san-apparition-animation-2026-10-22/README.md)。此条覆盖此前静止、透明幻影的表现标准。

本轮新增：[哈迪斯录像流程／Canvas启动入口](evidence/current/hades-boon-flow-2026-10-21/README.md)、[家中靠近浮字／NPC 立绘对白／疑影追击](evidence/current/home-npc-proximity-2026-10-21/README.md)。


> 开发记录署名：Shen Hanyang

核对日期：2026-10-25。下表指向当前实现、制作标准和开发记录；已废弃方案从当前版本移除，历史通过 Git 追溯。

| 要查的内容 | 当前入口 |
| --- | --- |
| 材料分类与目录规则 | [目录与归档规范](目录与归档规范.md) |
| 如何运行与操作 | [仓库 README](../README.md) |
| 已实现功能和当前限制 | [当前项目基线](current-baseline.md) |
| 低San卡关、HUD、箭头／局部星光、交易、疑影与八向幻视 | [本轮实现与验证](evidence/current/game-improvements-implementation-2026-10-20/README.md)、[Sunburst素材与完整提示词](../gdd/design/art/source/san_visions_2026_10_20/README.md)、[续作检查点](development/game-improvements-checkpoint-2026-10-20.md) |
| 八向动作、过场、换房/刷怪/选取过渡与三神徽记 | [162条任务、提示词和参考图](../gdd/design/art/source/animation_production_2026_10_20/README.md)、[Boss独立与四份视频分装](../gdd/design/art/source/animation_production_2026_10_20/delivery/index.html) |
| 主角战斗操作与调参 | [潮钩杖战斗流程](../gdd/design/gdd/09_潮钩杖战斗流程.md) |
| 当前动作、像素特效、拖尾与遮挡 | [动作接入](evidence/current/ca01-video-trial-2026-10-18.md)、[特效接入](evidence/current/pixel-vfx-trial-2026-10-18.md)、[轨迹修复](evidence/current/weapon-trace-fix-2026-10-18.md)、[遮挡修复](evidence/current/foreground-occlusion-fix-2026-10-18.md) |
| 声景、四首音乐、三神当前认可语音来源 | [声景实现](evidence/current/harbor-audio-2026-10-18.md)、[音乐记录](evidence/current/game-music-2026-10-18/README.md)、[三神最终接入](evidence/current/deity-voice-integration-2026-10-21/README.md) |
| 试玩战斗时长、Boss 真身回血 | [当前节奏标准](development/encounter-pacing-2026-10-18.md)、[计时与回归](evidence/current/encounter-pacing-2026-10-18/README.md) |
| HUD、赐福、家中家具与中文字体 Canvas | [Canvas UI 验证](evidence/current/canvas-ui-2026-10-20/README.md)、[家具 Canvas 与运行验证](evidence/current/home-integration-2026-10-20/README.md)、[神明赐福制作标准](development/神明赐福界面方案.md) |
| 敌人美术到位后的战斗修改 | [后续建议与验收](development/enemy-combat-followup-2026-10-16.md) |
| 当前赐福战斗表现与18条事件接口 | [赐福表现接口](development/赐福战斗表现接口.md) |
| 从建库至今的完整过程、最新系统整合、反馈返工与验证边界 | [完整开发记录与交接](handoffs/DEVELOPMENT.md) |
| 正式提交、原始作者及已删除早期资料 | [提交与历史证据索引](handoffs/development-history-index.md) |
| 游戏企划总纲 | [主企划书](../gdd/design/gdd/00_游戏企划书_主文档.md) |
| 家图美术源稿、NPC、运行层与尺寸验收 | [家图源稿](../gdd/design/art/source/home_2026_10_20/README.md)、[实际运行验证](evidence/current/home-integration-2026-10-20/README.md) |
| 家具、义肢、祈愿、调查、航路与永久进度 | [家具实现说明](development/home-facilities-2026-10-20.md)、[义肢战斗接入](development/义肢战斗接入.md)、[据点设计与实现](development/局外据点构思.md) |
| 奈特·沃德剧情节点、档案与跨局接入 | [剧情接入方案](development/剧情接入方案.md)、[当前档案与存档标准](development/home-archive-save-current-standards.md) |
| 系统细节 | 主企划书索引中的 01–08 文档 |
| 美术质量与资产规格、生图提示 | [Art Bible](../gdd/design/art/像素美术与UI风格圣经.md)、[CA-01 动画规格](../gdd/design/art/HUSHED_CA01_ANIMATION_SPEC.md)、[高精度 AI 起稿提示词](../gdd/design/art/概念图与视觉锚点.md) §0.7 |
| 六周范围 | [Demo 必做清单](../gdd/production/Demo必做清单.md) |
| Must 实况、当前任务板与 San 接口 | [Must 任务板与接口收口](../gdd/production/Must任务板与接口收口.md) |
| 六人分工和周计划 | [六周开发计划](../gdd/production/六周开发计划.md) |
| 2026-10-05 至 2026-10-11 六人任务 | [六人下周分工](../gdd/production/六人+2026-10-05至2026-10-11+分工.md) |
| 本周核心交付与其他成员待办 | [协作交接清单](handoffs/2026-10-05至2026-10-11-协作交接清单.md) |
| 六人已完成、原交付与剩余任务 | [2026-10-20分工状态](handoffs/2026-10-20-分工交付状态.md) |
| 组员交付整合与宝箱软锁修复 | [208项测试、24seed与实时截图](evidence/current/member-delivery-2026-10-20/README.md) |
| 新增11套地图、独立碰撞与正式玩法接入 | [地图交付](handoffs/2026-10-20-新增地图生图交付.md)、[本轮玩法验证](evidence/current/room-expansion-gameplay-2026-10-20/README.md)、[美术源稿与重建](../gdd/design/art/source/room_expansion_2026_10_20/README.md) |
| 入口样片来源、复用范围与编辑资产 | [源稿说明](../gdd/design/art/source/entrance_ppu48_sample/README.md)、[样片验证](evidence/current/member-delivery-2026-10-20/README.md) |
| seed 房图、奖励与 UI 接口 | [房图与赐福接口](development/房图与赐福接口.md) |
| 数值与流程核算 | [Demo 数值与流程核算](../gdd/production/Demo数值与流程核算.md) |
| 开发契约、架构规划 | [开发规范](../gdd/开发文档_最终版.md)、[技术架构](../gdd/Unity技术架构与ADR.md) |
| 质量门和课程交付 | [测试计划](../gdd/质量门与测试计划.md)、[发布清单](../gdd/production/发布清单与课程交付.md) |
| 有效决策 | [ADR 索引](decisions/README.md) |
| 对外分享的 PDF / XLSX / PPT | [导出材料索引](exports/README.md) |
| 本轮同步、废案清理与完整测试 | [同步验证](evidence/current/repository-sync-2026-10-18/README.md) |
| 最近一次全量测试与运行证据 | [当前验证总览](evidence/current/README.md)：2026-10-25 EditMode 294/294、PlayMode 230/230；其他专项轮次分开记录，不累计 |
| 入口碰撞和窗口适配 | [专项验证](evidence/entrance-alignment-2026-09-29.md) |

实现现状以代码、场景和运行证据为准；企划中的目标不代表已完成。范围冲突按现行 Must 清单及有效 ADR 收口，美术冲突按 Art Bible 收口。

同主题文档直接更新原文件，不追加“最终版2”“最新交接”等副本。测试结果按固定路径覆盖；删除过期文件时修复引用。历史版本通过 Git 恢复，旧导出不再作为当前入口。
