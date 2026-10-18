# 开发记录与当前交接

> 开发记录署名：Shen Hanyang

更新：2026-10-18（Asia/Shanghai）。本文记录已完成的制作、当前交接和本轮仓库同步工作；细节以日期化证据及 Git 历史追溯。下方 2026-10-05 交接快照仅作历史参考。

## 接手项目

- Unity：`6000.6.2f1`，版本以 `ProjectSettings/ProjectVersion.txt` 为准。
- 主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前实现与限制：[当前项目基线](../current-baseline.md)。
- 企划、美术、排期和质量规范：[现行文档索引](../README.md)。
- Git 协作：[CONTRIBUTING.md](../../CONTRIBUTING.md)。

## 2026-10-18 制作增量整合（本轮同步前已完成）

本节将原先散落在工作区中的制作结果汇总为可交接记录，不代表本轮同步重新制作或重新验收了这些内容。

- **战斗操作（2026-10-16）**：缩短第一、二段起手，加入按住普攻循环三连、逐招式提前冲刺取消、两次冲刺储备与逐次回复、冲刺中攻击、按攻击阶段采样动画，以及每挥只触发一次命中反馈。按用户要求暂缓敌人行为与正式美术修改；当前参数与取舍已写入[潮钩杖流程](../../gdd/design/gdd/09_潮钩杖战斗流程.md)及 [ADR-0017](../decisions/ADR-0017-responsive-player-combat.md)。
- **当前角色动作与像素特效**：将用户提供的视频处理为 36 clips / 387 帧，独立蓄力与释放；接入 55 clips / 385 帧原生像素特效。角色画布固定 256×160、PPU48、脚底 Pivot `(0.5, 0.175)`，特效保持原始尺寸、零旋转和二值透明。先完成新旧对比，用户确认采用当前版本后，删除旧动作、旧特效、F9/F10 比较入口和持久回退脚本；当前只保留新播放路径。见[动作处理](../evidence/current/ca01-video-trial-2026-10-18.md)、[像素特效](../evidence/current/pixel-vfx-trial-2026-10-18.md)与[最终清理](../evidence/current/legacy-visual-cleanup-2026-10-18.md)。
- **武器轨迹**：按角色实际显示的 Sprite 逐帧选择拖尾，同步画布、锚点、翻转与视觉位移；新增拖尾只在第 6–8 帧显示，技能及重击爆点跟随当前武器端点。最终保留当前动作的 12 clips / 144 帧；背面第二段第 7 帧跳过新增拖尾。视频原片的武器伸缩、形变及部分背面出招读法仍是源素材限制，详见[轨迹修正](../evidence/current/weapon-trace-fix-2026-10-18.md)。
- **遮挡与 UI 修复**：恢复玩家根 SortingGroup 的脚底排序，解决沉水广场南柱前角色被盖住；前景检测改用实际动作轮廓，并在遮挡首帧降至 42% 透明度。Campaign HUD 的 UXML 直接引用 `.uss`，修复同名 Resources 路径误加载空样式；补充实际布局断言，并完成两个分辨率下的真实鼠标检查。详见[遮挡修复](../evidence/current/foreground-occlusion-fix-2026-10-18.md)及 [UI 样式修复](../evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md)。
- **环境、机械、低语与音乐**：接入海潮、木绳、远钟、武器机械声及三神低语共 12 个素材，增加字幕、独立音量与暂停/重开清理；随后接入探索《微光与齿轮》、战斗《逆潮破阵》、Boss 初相《沉没圣座》和用户选定的真身曲《Veil》。音乐随真实遭遇/阶段切换，固定双声源交叉淡入，普通/精英战斗曲同局跨房续播、新局归零。声音素材阶段报告中的“BGM 待接入”描述属于音乐接入前状态；现行曲目见[游戏音乐记录](../evidence/current/game-music-2026-10-18/README.md)。环境/机械/低语来源与验证见[声音接入记录](../evidence/current/harbor-audio-2026-10-18.md)。
- **战斗时长小样**：依据用户“战斗过短、Boss 音乐只能听到前奏”的试玩反馈，将普通/精英/Boss 生命调整为 24/96/720；首次到 240HP 暴露真身并回到 480HP，每场一次并锁定 P3，《Veil》持续播放。变身取消旧阶段预警，避免攻击范围错位。数值作为当前代表性战斗样本的起点，见[当前试玩基准](../development/encounter-pacing-2026-10-18.md)。

### 已有验证与适用范围

以下结果均来自原制作过程保存的证据，不能作为本轮 GitHub 同步重新执行测试或人工试玩的记录；各专项数量也不能相加当成一次完整项目测试。

| 制作/修复 | 当时的验证 | 证据 |
| --- | --- | --- |
| 主角战斗重做（2026-10-16） | 完整 EditMode 83/83、PlayMode 30/30 | [战斗记录](../evidence/current/player-combat-rework-2026-10-16.md) |
| 当前视觉清理（2026-10-18） | 隔离工程完整 EditMode 106/106、PlayMode 61/61；159 个运行脚本及当前视觉文件哈希一致，原 GUID 保持 | [最终清理](../evidence/current/legacy-visual-cleanup-2026-10-18.md) |
| 前景遮挡（2026-10-18） | 专项 EditMode 8/8、PlayMode 33/33；同位置柱前/柱后实机对比 | [遮挡记录](../evidence/current/foreground-occlusion-fix-2026-10-18.md) |
| HUD 样式（2026-10-18） | 专项 EditMode 1/1、PlayMode 6/6；1470×684、640×480 实际 Game View 与鼠标交互 | [UI 记录](../evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md) |
| 环境/机械/低语（2026-10-18） | 资源 EditMode 1/1；音频及 UI PlayMode 13/13；实际场景主输出非零 | [声音记录](../evidence/current/harbor-audio-2026-10-18.md) |
| 音乐首次接入（2026-10-18） | EditMode 5/5、PlayMode 11/11；状态切曲、音量、淡入淡出与声源上限 | [音乐记录](../evidence/current/game-music-2026-10-18/README.md) |
| 真身回血与续播（2026-10-18） | 后续专项 PlayMode 10/10；固定靶、无赐福的真实三连测量总时长 125.29 秒、P3 62.82 秒、累计实际伤害 960、回血一次 | [时长与方法](../evidence/current/encounter-pacing-2026-10-18/README.md) |

固定靶计时不等于人工走位实战；声音输出与曲目游标检查不等于人工混音试听。普通/精英实际清房时间、Boss 时长与重复感仍需用户试玩判断；其余六房环境、正式敌人阵容、完整 Boss 视觉变身及三阶段玩法、义肢、构筑平衡、独立迷雾/隐藏敌人和局外存档仍待制作。HUD 样式专项通过也不替代完整 UI、手柄及所有分辨率验收。

### 本轮 GitHub 同步整理

按用户要求，使用SSH fetch与现有Git凭据调用GitHub API，确认私有仓库 `G0aT-Shen/4122_GroupProject`、默认分支main、无未合并PR，同步前main为 `9034265` 且GitHub检查通过。

本轮实际完成：

- 更新README、项目基线、文档索引、动画及武器现行规格、工具说明，修正音乐“待接入”和旧动作源稿等过期内容；补齐7份新文档署名。把课程PDF、Word及演示材料放入规范的导出目录并补入口。
- 在当前Unity编辑器刷新后完整运行EditMode **111/111**、PlayMode **74/74**，共185项通过，零失败、零跳过；保存原始JSON与编辑器最终状态。本轮未重新打包、未人工混音试听或实战试玩。
- 按用户追加“清理废案，GitHub里的也清理”，移出旧企划原件、287个旧角色源稿／帧／GIF、旧角色生成器、两份免费素材压缩包、旧运行资源与比较回退入口；另清理51个淘汰音频、MiniMax试作资料、重复GIF、测点中间图及真身回血前证据，合计47,832,619字节。未提交废案可恢复移到忽略的 `Temp/retired-2026-10-18/`，GitHub当前分支通过删除提交清理，历史保留在Git。
- 保留当前武器参考、地图注册输入与认可的噬渊B声线，批准文件和原干声哈希不变；同步移除失效Restore操作和文档链接，保留最终MP4、QA、UI／遮挡／trueform证据。
- 把战斗房仍借用的ASE写入逻辑提取为独立 `ase_writer.py`，移除旧角色导入副作用。真实重建结果与原16层／2帧／30 cels源文件逐字节、逐像素一致。
- 目录检查器从冻结旧企划原件改为拒绝废案回流，保留资产meta、有效规则、文档署名和链接检查；独立负面用例验证8条退休路径、2个旧企划名、meta和权威文档守卫均生效。
- 已核对并删除GitHub四个已合并且独有提交为0的旧分支：`codex/week1-acceptance-follow-up`、`feat/combat-room-artwork-and-character-polish`、`feat/unify-playable-san-flow`、`feature/role6-ui-qa`；同时删除本地三个对应旧分支。

提交前仓库检查通过：2340个文件、493个本地链接、69份开发署名、8条废案禁入规则；UI资源与源码／文档差异检查也通过。

本轮原始证据与验证边界见[同步与废案清理验证](../evidence/current/repository-sync-2026-10-18/README.md)。提交记录按Git历史追溯。

## 2026-10-05 交接快照（历史）

以下保留当时的交接上下文，其中旧角色规格、HUD、验证数量和待办不得替代上方 2026-10-18 记录或[当前项目基线](../current-baseline.md)。

### 当时地图与美术接入

入口潮蚀庭院采用1648×1056 / PPU48分层图，房间JSON与碰撞仍按原1280×820逻辑坐标换算。普通战斗房沉水广场使用1920×1344 / PPU48、40×28格Tilemap与16层2帧ASE；低纹理石板上添加独立8类18处地表Tile，占14.56%地表面积，Tilemap无碰撞。两房原逻辑尺寸、出生点、门位和CSV碰撞不变。其余六房仍待完成环境重绘。最新接入、MCP记录和实机截图见[战斗房验收记录](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

修改入口贴图或元数据后，通过 `Whisper > Levels > Build Entrance Room` 重建入口 prefab。修改战斗房后通过 `Whisper > Levels > Rebuild Combat Tilemap 48` 重建战斗房prefab与预览场景。两者均不重写角色或敌人模板。只有需要重新生成可玩场景时才运行 `Build Playable Drowned Port`；它从Week2CombatRoom拷贝角色和敌人模板，不能删除依赖场景。

庭院增强素材由 `tools/polish_courtyard_art.py` 从保留的原图重建，然后运行 `Whisper > Levels > Import Courtyard Polish` 导入 Point / 无压缩 Sprite 并更新入口 prefab。运行时 `CourtyardPresentation` 添加 7 个遮挡层、9 处水波、9 处灯焰和 5 个可调查地点。21 个障碍的原坐标不变。试玩 HUD 的中文字体在 `Resources/UI`，OFL 随资源交付；`CrispHud` 只缩放布局坐标，字体按最终像素字号绘制。Game View 关闭 Low Resolution Aspect Ratios。

CA-01 使用256×160动作画布、PPU48，现装配黄铜机械潮钩杖。三方向 / 左侧镜像30 clips、339帧保持原锚点。五种Demo小怪和精英按Art Bible §4使用差异画布，所有敌人目标PPU48；当前三种敌人仍是40×56 / PPU24旧图，战斗房地面敌人也仍为占位素材。资源迁移详见[潮钩杖与重抠透明验收](../evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房重绘](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)与[Art Bible](../../gdd/design/art/像素美术与UI风格圣经.md)。

角色使用原CA-01八部件。潮钩杖三个攻击动作分别横扫、回钩牵引、展钩重砸；Q蓄力至松键或0.65秒满蓄释放。首次三视图透明修复以LibreSprite MCP对照原画完成，PPU、画布及脚底锚点不变。18条赐福描述触发、独立选择 / 主动San成本仍由原服务维护；主动Z破雾 / X献祭，持续状态由`FreeBlessingEffects`读取。完整攻击、实机帧和PlayMode结果见[潮钩杖交付](../evidence/current/ca01-tidehook-2026-10-05.md)；地表层与MCP验收见[战斗房交付](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。清雾需要场景独立雾层 / 隐藏敌人对象，当前组合底图中的雾仍保留。

### 当时验证

- 2026-10-05最新完整项目运行：[EditMode 83/83](../evidence/current/combat-tilemap-2026-10-05/surface-editmode-results.json)、[PlayMode 23/23](../evidence/current/combat-tilemap-2026-10-05/surface-playmode-results.json)，新增测试覆盖新战斗房Tilemap和领奖后开门。武器、透明修复、MCP与实机结果：[交付记录](../evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房记录](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。
- 最新验证说明：[当前验证记录](../evidence/current/README.md)。
- 入口物理与窗口检查：[碰撞适配记录](../evidence/entrance-alignment-2026-09-29.md)。
- [完善后的庭院](../evidence/screenshots/courtyard-polished-gameview.png)、[攻击画面](../evidence/screenshots/courtyard-attack-polished.png)及[碰撞对照图](../evidence/screenshots/entrance-collision-overlay.png)。

### 当时后续实现顺序

1. 入口与普通战斗房已接入PPU48分层环境；按Art Bible ENV-01–06继续完成其余六房和材质 / 视差验收。
2. 在 seed 房图首片上补齐正式推进界面和完整候选策略；其他成员按 [本周交接清单](2026-10-05至2026-10-11-协作交接清单.md) 并行推进。
3. 赐福描述触发已接入，继续制作独立迷雾 / 隐藏敌人内容、完善叠加互斥与构筑平衡；接入三类义肢、完整敌人阵容、正式三阶段 Boss、局外 JSON 存档。
4. 补齐主菜单、设置、音频、完整流程及 Windows 发布验证。

这些是待办，不能作为已完成功能对外交付。正式范围以 `gdd/production/Demo必做清单.md` 为准。

房图、奖励、San 边界与 UI 重绑定见 [接口说明](../development/房图与赐福接口.md)。入口自动打开第一次赐福；F8 可指定 seed 重开、准备 San=39/40 检查和击败测试遭遇。联调按钮检查流程，不替代人工战斗与教学脚本验收。
