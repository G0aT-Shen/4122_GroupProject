# 验证索引与适用边界

2026-11-19 按用户选择清理原始逐帧截图和重复自动备份，保留测试报告、采样CSV、接触表、审阅页和视频。旧记录中的采样帧数是当时验证范围，原始 `frame_*` 图片不再随库分发；清理范围见[同步记录](../../development/repository-sync-2026-11-19.md)。

当前八向见[最新精度／色调／比例证据](movement-cohesion-fix-2026-11-09/README.md)：资源测试2/2、1631张真实移动与240张动作族采样；AP部分机械臂银灰仍待修。此前18项等为历史，不能累计。

> 开发记录署名：Shen Hanyang

更新：2026-11-19。每份记录只证明其日期、源码和测试方式覆盖的内容；较早测试数不代表最新版重跑全量，专项与重复子集不能相加。当前功能与未验收范围见[项目基线](../../current-baseline.md)，实现过程见[开发时间线](../../handoffs/DEVELOPMENT.md)。

## 最近的验证

| 内容 | 结果及原始记录 |
| --- | --- |
| 2026-11-19新存档开场与Schema5 | [接入报告](../../development/opening-game-integration-2026-11-19.md)、[验证汇总](opening-game-integration-2026-11-19/verification.json)、[PlayMode结果](opening-game-integration-2026-11-19/playmode-result.json)：EditMode51/51、PlayMode8/8；每档记录、旧档兼容、真实菜单渐显与控制恢复。未连续审片／试听 |
| 2026-11-19主教P1三招 | [P1接入](bishop-p1-attacks-2026-11-19/README.md)：47/47联合回归、529帧受控实录；后续P2联合回归覆盖重叠部分，数量不累计 |
| 2026-11-18主教移动／配色／暗场 | [三阶段移动](bishop-p2-p3-movement-2026-11-18/README.md)、[变身](bishop-phase-transitions-2026-11-18/README.md)、[统一配色及暗场](bishop-dark-transition-2026-11-18/README.md)；P3音乐从切阶段开始，正式攻击另看11月19日记录 |
| 2026-11-19主教P2四招与特效 | [二阶段接入与实录](bishop-p2-attacks-2026-11-19/README.md)：12段本体＋3套独立特效、W镜像，456PNG检查通过；55/55联合回归，正式尺寸潮线、双扫／触手／柱后钟声与P3清场受控检查。完整人工平衡与美术观感待试玩 |
| 2026-11-17当前游戏缺项核查 | [普通怪、精英、Boss受控采样及证据](game-gap-audit-2026-11-17/README.md)：合计500个物理步；旧怪／精英／Boss静图与PPU24、幼体专用动作、Boss前摇移动和圆形伤害隔墙扣血已核对。未改游戏源码、未运行新一轮TestRunner或完整人工通关；已退出并恢复隔离设置 |
| 2026-11-15蹼裔幼体三渲二候选 | [模型、完整八向移动／四向攻击、逐帧审阅](webbed-three-d-2026-11-15/README.md)：v19连续表面、19骨、固定UV；592张含灰模与转台，旧461资源SHA不变。未覆盖游戏，造型／画风待用户审阅；二维运行步频待接入校准 |
| 2026-11-15蹼裔幼体方向动作 | [八向移动／四向攻击、正式房双镜头与验证](webbed-directional-motion-2026-11-15/README.md)：已有像素分层，192新增PNG，原E／W攻击保留；修后14/14及每镜头672帧／16段运行断言，旧65资源SHA不变；视觉与战斗手感待试玩 |
| 2026-11-15 M2角色四斜向及体型／色调修正 | [对照、实机与验证](m2-character-diagonals-2026-11-15/README.md)：12段新增，正背侧保留；旧8192文件SHA不变。接入60/60，外观更新后专项5/5，重叠不累计；最终800帧正式房间记录与内部抽帧复核，最终观感待用户试玩 |
| 2026-11-13主角攻击软锁 | [当前参数、回归与正式房间实机](player-attack-autolock-2026-11-13/README.md)：PlayMode整组76/77，失败鼠标用例修正后单项1/1；EditMode14/14。普攻吸附、Q蓄力转向及释放重算有实机截图／伤害断言；后续0用例空运行不计通过，吸附手感待试玩 |
| 2026-11-13蹼裔幼体攻击小样 | [正常游戏大小／近景录像与验证](webbed-juvenile-pilot-2026-11-13/README.md)：28帧E／W，正式战斗房第一波一只试用；PlayMode9/9、EditMode1/1。真实闪避、反击打断与命中采样通过，用户最终美术观感待定 |
| 2026-11-09调查档案可读性 | [22条中英文修订、逐条对照和实机页面](archive-readability-2026-11-09/README.md)：正文修订时2项EditMode通过；18条描述旁述加括号后，实际场景44个中英文阅读状态再次核对通过，非44项Unity测试 |
| 2026-11-09医生交互点、出口贴地、调查桌 | [实机与8/8专项检查](interaction-ground-fix-2026-11-09/README.md)：截图脚点可叫出医生、庭院出口开关两态贴地、调查桌初访／已有草图重访均播C02；35帧无声实录。未复现桌子动画丢失，非全地图逐门可见性验收 |
| 2026-11-09摆渡、归家与医生 | [当前审片、遮挡修复与验证](local-map-sequences-2026-11-09/README.md)：摆渡相关26/26、314帧实机；医生121帧接入、相关27/27、140帧实机。分批记录，不重叠累计；旧版摆渡、窗口后开声、启程探索BGM及认可地图归家保留 |
| 2026-11-09用户指定动作返工与全部过场剪辑 | [最新独立预览、实机与验证](movement-ferry-revision-2026-11-09/README.md)：最终专项18/18，1123帧移动、423帧自然过场；独立复核后修正坐姿背景及起身末尾衔接；美术／试听待体验 |
| 2026-11-09原批移动与渡船过场（历史） | [正式接入、实机与输出验证](movement-ferry-redo-2026-11-09/README.md)：相关PlayMode22/22，最后出口锚点改动后另2/2；703帧移动、575帧自然过场及鸦配音最终输出探针。新批美术／混音待用户体验，非项目全量 |
| 2026-11-08八向移动与渡船素材筛选 | [35段筛选与审片预览](movement-ferry-screening-2026-11-08/README.md)：7段动作候选、3段仅镜头参考、10段修后复审、15段建议重做；缺下／右下跑步。仅素材筛查，未接入或通过游戏内美术验收 |
| 最近一次全量，2026-11-07；32段主角动作接入 | [动作运行验证](actionpack04-runtime-2026-11-07/README.md)：EditMode305/305；PlayMode首轮235/238，武器动作7项及原对白1项复验后，238个不同用例的最新结果通过；含真实场景近景动图，候选美术未批准 |
| 2026-10-28渡口分段深度 | [渡口修正](home-quay-depth-2026-10-28/README.md)：PlayMode16/16；重导入后2项重叠复验，实际相机像素对照与共享纹理检查 |
| 2026-10-28全部地图不透明前景 | [前景验证](opaque-spatial-occlusion-2026-10-28/README.md)：EditMode7/7、PlayMode14/14；该轮未发现的岸墙固定层级问题由上项补足 |
| 2026-10-28现行地图导入 | [导入核查](room-art-import-2026-10-28/README.md)：9项回归、5项正式资源副本与故障注入；不等于重建场景／完整玩法验收 |
| 2026-10-25全量 | [本地化与全量结果](localization-2026-10-25/README.md)：EditMode294/294；PlayMode首轮229/230，修正后单项通过，230个不同测试最终通过 |
| 本轮目录与文档清理 | [清理清单、保留材料与静态检查](workspace-cleanup-2026-10-28/README.md)：没有新跑Unity测试或试玩 |

10月28日改动在真实Unity6000.6.2f1隔离工程中编译／运行，主编辑器当时仍保留用户Play状态；不能声称主编辑器已经热重载或人工走遍所有地图。本轮清理后隔离工程已删除，小量独有材料保留于清理记录。

## 功能证据入口

| 范围 | 原始证据 |
| --- | --- |
| 新增32段八向死亡／交互／撕裂／回旋 | [运行接入、真实场景近景与验证](actionpack04-runtime-2026-11-07/README.md)，素材仍为待美术验收的技术候选 |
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
