# 雾港低语 · 4122 小组项目

> 开发记录署名：Shen Hanyang

Unity `6000.6.2f1` 的 2D 斜俯视 Roguelike 战斗游戏。Playable 已串联据点“家”、三神赐福、单向种子房图、三段潮钩杖战斗、义肢构筑、海港声景与四种状态音乐。入口、沉水广场和新增11套 PPU48 分层房间进入正式玩法；HUD、赐福、家具操作界面使用 Unity Canvas / TextMeshPro。六周 Demo 仍在制作，当前可玩范围及未完成项以[项目基线](docs/current-baseline.md)为准。

更新：**2026-11-19**。近期接入主角八向移动与动作补充、攻击软锁、地图内过场、主教三阶段移动与前两阶段专用攻击，以及新存档开场影片。P3 正式攻击、完整敌人动作与人工整局验收仍待完成。

阅读入口：[本次开发汇总](docs/development/repository-sync-2026-11-19.md) · [当前项目基线](docs/current-baseline.md) · [文档索引](docs/README.md) · [完整开发记录](docs/handoffs/DEVELOPMENT.md) · [历史提交索引](docs/handoffs/development-history-index.md) · [验证总览](docs/evidence/current/README.md)。

## 运行

1. 安装 [Git LFS](https://git-lfs.com/)，克隆仓库后运行 `git lfs install` 与 `git lfs pull`，再用 Unity Hub 的 `6000.6.2f1` 打开工程根目录。开场成片通过 LFS 保存，需下载实际影片后才能播放。
2. 等待 Package Manager 下载依赖并完成编译。CSharp Console `2.4.1` 已包含在 `Vendor/`，由本地包路径引用。
3. 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，点击 Play。新存档先播放开场影片，黑场停留 1 秒后菜单渐显 3 秒，点击 Start 播完原片任务段后进入正式分层据点“家”；已观看的存档和旧版存档按各自记录进入常规菜单；在家中准备并前往渡口，登船、与摆渡人交谈并确认启程，渡船离岸后进入潮蚀庭院。

Build Settings 仅启用 Playable。`Week2CombatRoom` 等技术场景仍是构建器和测试的依赖；团队试玩与打包使用 Playable。当前 Must 状态见[任务板](gdd/production/Must任务板与接口收口.md)。

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD / 方向键 |
| 普攻、三段连击（可按住连续攻击） | 鼠标左键 / J |
| 冲刺（两次储备，冲刺中可攻击） | Space |
| 潮钩杖技能（按住蓄力，松开或蓄满释放） | Q / 手柄 LT |
| 义肢撕裂（手臂 Lv2） | C / 手柄 LB |
| 主动赐福：破雾 / 献祭 | Z / X |
| 调查、家的功能站位、出口 | E |
| 调查档案 | Tab |
| 选择赐福 / 下一房；关闭选择 | 1–3 / 1–9；Esc |
| 暂停与设置（没有选择面板时） | Esc |
| 胜负后回家 | R |
| 联调面板（编辑器 / 开发构建） | F8 |

F9 / F10 新旧资源比较入口已移除。暂停设置可分别调节音乐、环境、低语与音效。

## 当前内容

截至 2026-11-19，最新实现与限制以[当前项目基线](docs/current-baseline.md)为准。下面概述已接入的主要玩法；测试结果和待人工体验事项见文末。

- **开场与独立存档**：1080p 成片及原音已接入；每档分别记录看片与任务段进度，支持 Esc／手柄 B 跳过。Schema5 兼容旧档，旧档载入不重写。见[开场接入](docs/development/opening-game-integration-2026-11-19.md)。
- **主角追加与过场**：死亡／交互／义肢等 32 段动作、八向移动修正、四斜向蓄力／释放／受击 12 段及软锁接入；地图内调查、登船、返家与医生演出沿用当前标准。部分动作材质与新素材观感仍待验收，详见[开发汇总](docs/development/repository-sync-2026-11-19.md)。
- **主教与幼体**：主教三阶段移动、统一配色与两段变身影片接入；P1 横扫／突刺／祷弹，P2 双扫／触手／减速潮线／柱墙掩护钟声已接入，P3 正式攻击及心脏窗口仍为提案。幼体八向移动／四向攻击已试用，三渲二候选尚未覆盖运行资源。见[主教 P2](docs/evidence/current/bishop-p2-attacks-2026-11-19/README.md)与[幼体候选](docs/development/webbed-three-d-to-sprite-2026-11-15.md)。
- **家与局外成长**：正式分层家图与渡船出发流程已接入。义肢解锁、制作、升级和装卸统一从医生对话进入；档案、调查和航路共用目录与正文界面；开始菜单和家中菜单支持新建、切换及确认删除独立存档。永久进度、交易条件和恢复边界见[家中改造、档案与存档标准](docs/development/home-archive-save-current-standards.md)。
- **关卡与赐福**：入口、普通战斗、赐福、精英、休整、商店、宝箱和 Boss 八种类型；入口后正常路线有6–8个房间（含特殊房，不计入口与Boss），含单向分支与汇合，离房后不返回。清完至少3个非入口/Boss房且San≥40，仍可提前选Boss。入口及战后先抽神明、再抽同神最多三张未持有卡，取消保持候选，每节点只结算一次。18 条赐福已接入点燃、溅射、暴击、吸血、护盾、潜行、免死和连击等效果；三神可共存，持有神明权重 ×1.5。
- **战斗与动作**：按住三连、逐招式冲刺取消、两次冲刺储备、穿敌但不穿墙、冲刺攻击、命中停顿及每挥一次音画反馈。原 CA01 基础动作为 **36 段 / 387 帧**，另有上述追加动作，包含独立蓄力与释放；PPU48、256×160 画布与脚底锚点保留。详见[战斗流程](gdd/design/gdd/09_潮钩杖战斗流程.md)和[动作接入](docs/evidence/current/ca01-video-trial-2026-10-18.md)。
- **特效与遮挡**：原生像素特效 **55 组 / 385 帧**，覆盖三段八向攻击、冲刺、重击、命中与赐福。武器拖尾按当前实际 Sprite、翻转与逐帧端点匹配，仅在第 6–8 帧出现；当前保留 **12 段 / 144 帧**拖尾。修复角色 SortingGroup 脚底排序，前景按脚点和实际空间排序保持不透明遮挡。见[特效](docs/evidence/current/pixel-vfx-trial-2026-10-18.md)、[轨迹](docs/evidence/current/weapon-trace-fix-2026-10-18.md)、[遮挡修复](docs/evidence/current/foreground-occlusion-fix-2026-10-18.md)和[旧版资源清理](docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。
- **环境**：潮蚀庭院为 1648×1056 / PPU48、770 格地面；沉水广场为 1920×1344 / PPU48、1120 格地面，另有 18 处地表细节，两房原逻辑布局与碰撞保留。新增5种战斗环境及赐福/精英/休整/商店/宝箱/Boss各1套，使用独立多边形布局、门位、出生和交互标记、脚底排序及不透明前景遮挡，并为新房敌人接入按体型绕障寻路。首个战斗房仍为沉水广场，后续战斗环境按seed确定；单局不保证出现全部11套。见[玩法接入与验证](docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)、[地图源稿](gdd/design/art/source/room_expansion_2026_10_20/README.md)、[战斗房记录](docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)和[入口房记录](docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。
- **界面与字体**：战斗 HUD、赐福、选房、设置、结束页和家中主要操作界面使用 Unity Canvas / TextMeshPro；标题与正文字体分开管理。中英文显示、档案滚动、赐福说明和两种分辨率下的主要页面均有专项检查；构图及测试范围见[当前验证总览](docs/evidence/current/README.md)。
- **声音与音乐**：海潮、远钟、木绳、武器机械声及三神各自的中文低语已接入；探索、普通战斗、Boss 初相和真身音乐按状态切换。旧混音与新神声曾分别做了实际试听，三神游戏内混音仍待试听。详见[声景记录](docs/evidence/current/harbor-audio-2026-10-18.md)、[音乐记录](docs/evidence/current/game-music-2026-10-18/README.md)与[当前神明配音标准](docs/development/local-dialogue-voice-current-standards.md)。

- **剧情与语言**：22份档案提供完整正文，多局剧情按真实胜利、调查和机关进度推进；开始菜单和设置支持中文／英文。当前 1,248 条独立源文本有英文，三神、主角、Boss 与 NPC 的中文及英文语音映射按当前证据记录。详见[当前项目基线](docs/current-baseline.md)、[本地化标准](docs/development/localization-current-standards.md)和[多局剧情记录](docs/development/story-walkthrough-multirun-2026-10-22.md)。

- **Boss 座堂**：选定的新场景图、钟座、铜管分件与封窗调查已接入；新配件沿用图内已有铜管，详细边界见[座堂重制记录](docs/evidence/current/boss-cathedral-rebuild-2026-10-25/README.md)。

三神当前音源与参数：[噬渊非语言低吟、燧日认可声线及缄夜本地A](docs/evidence/current/deity-voice-integration-2026-10-21/README.md)。家中调试画面、设施 Canvas 和[渡船运行 GIF](docs/evidence/current/home-integration-2026-10-20/ferry-departure.gif)见本轮[完整接入记录](docs/evidence/current/home-integration-2026-10-20/README.md)。
- **音乐与战斗节奏**：探索《微光与齿轮》、普通／精英《逆潮破阵》、Boss 初相《潮蚀主教·圣裁逼近》女高音增强版、真身《C.U+ - Veil》已按实际状态切换。普通战斗曲同局跨房续播，新局归零。当前普通 / 精英 / Boss 生命为 **24 / 96 / 720**；Boss 首次到 **240 HP** 时锁定 P3、一次性回复至 **480 HP**，《Veil》持续播放。见[音乐接入与试听](docs/evidence/current/game-music-2026-10-18/README.md)与[战斗节奏标准](docs/development/encounter-pacing-2026-10-18.md)。

音乐来源和使用范围见[音乐资源说明](Assets/_Project/Resources/Audio/Music/README.md)：前三首为 XSXB-Band 原创循环，《Veil》为用户选定的非原创试玩参考曲。

## 验证与当前限制

最近一次全量记录在 **2026-11-07**：EditMode **305/305**；PlayMode 首轮 **235/238**，修正后定向复验，238 个不同用例的最新结果通过，并非一次全量无失败重跑。11 月 19 日主教 P2 最终联合回归 **55/55**，开场与存档专项 EditMode **51/51**、PlayMode **8/8**；这些结果覆盖不同范围，不能累加为新的全量。原始证据与受控实录条件见[验证总览](docs/evidence/current/README.md)。本次 GitHub 同步只新增仓库静态检查，未重新运行 Unity 全量。

当前仍未完成 P3 正式攻击、心脏窗口及其他正式敌人与精英的完整动作。完整正常战斗整局、手柄体验、逐句试听、独立 Windows Player 打包及应用强杀恢复仍待验收；新素材、动作轨迹、战斗节奏和构筑平衡需实际体验判断。测试通过和受控录像不代表这些项目已完成，详见[项目基线](docs/current-baseline.md)与[本次开发汇总](docs/development/repository-sync-2026-11-19.md)。

## 重建与维护

关卡重建入口：`Whisper > Levels > Build Entrance Room`、`Rebuild Combat Tilemap 48`、`Build New Room Art Previews 48`、`Integrate Expansion Rooms Into Playable`、`Build Playable Drowned Port`。新增地图先生成布局及遮挡切片再注册到现有Playable；`Build Playable Drowned Port`会重建整个场景。家的美术可用 `Whisper > Art > Import Home Layers` 重建；字体与立绘资源可用 `Whisper > UI > Build Canvas Typography and Portraits` 构建。手工编辑场景或源稿前先保存，生成器会重写对应输出。

当前动作、拖尾与像素特效分别通过 `CA01VideoTrialBuilder.Build()`、`CA01WeaponTrailBuilder.Build()`、`PixelVfxTrialBuilder.Build()` 导入；`CA01LibreSpriteBuilder.Build()` 重建共享 Animator、Clips 和 Prefab。生成脚本、依赖及地图源稿流程见[工具说明](tools/README.md)。

| 目录 | 用途 |
| --- | --- |
| `Assets/_Project/Runtime/` | 游戏代码 |
| `Assets/_Project/Editor/` | 场景、资源构建器 |
| `Assets/_Project/Tests/` | EditMode / PlayMode 测试 |
| `Assets/_Project/Scenes/` | 当前试玩及构建、测试依赖场景 |
| `Assets/_Project/Art/`、`Resources/` | 美术、动画、特效、UI 和声音 |
| `gdd/` | 当前企划、美术源稿、开发规范、排期与质量计划 |
| `docs/` | 开发接口、交接记录、决策、验证与导出 |
| `tools/`、`Vendor/` | 制作工具与第三方 Unity 包 |

家图逐层资源和布局说明见 `Assets/_Project/Resources/Home/README.md`；完整源稿保存在 `gdd/design/art/source/`。地图、家图或字体资源生成脚本会覆盖其对应输出目录，编辑前请先阅读源稿 README 与[工具说明](tools/README.md)。

维护现行文档时保留署名 **Shen Hanyang**。提交前暂存后执行 `python tools/check_project_layout.py --tracked-only`，检查目录、链接、署名、Unity `.meta` 和废案未被重新引入；GitHub 同名工作流会复查。`Library/`、`Temp/`、`Logs/`、`tmp/`、自动恢复场景、Python 缓存和根目录派生 `gdd.zip` 保留本地，不进入版本库。详细规则见[目录与归档规范](docs/目录与归档规范.md)和[协作规范](CONTRIBUTING.md)。
