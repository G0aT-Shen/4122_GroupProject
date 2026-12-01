# 雾港低语 · 4122 小组项目

> 开发记录署名：Shen Hanyang

Unity `6000.6.2f1` 的 2D 斜俯视 Roguelike 战斗游戏。Playable 已串联据点“家”、三神赐福、单向种子房图、三段潮钩杖战斗、义肢构筑、海港声景与四种状态音乐。入口、沉水广场和新增 11 套 PPU48 分层房间进入正式玩法。HUD、赐福、家具操作界面使用 Unity Canvas / TextMeshPro。

更新：**2026-12-02**。主教三阶段攻击、战斗房敌群与迷雾、金冠执事两阶段动作、怪物图鉴和战斗内交互提示已接入。12 月改进包含战斗与特效、资源精简、显示与操作设置、航路和存档修复及人物语音增益。提交工程已清理废稿、备份、独立小样与自有测试代码，测试部分仅保留文字和数据记录。实现范围与仍待人工体验的内容见[当前项目基线](docs/current-baseline.md)和[完整开发记录](docs/handoffs/DEVELOPMENT.md)。

设计与开发资料见[完整游戏设计文档](gdd/design/gdd/00_游戏企划书_主文档.md)、[当前项目基线](docs/current-baseline.md)、[文档索引](docs/README.md)和[开发记录](docs/handoffs/DEVELOPMENT.md)。

## 使用与版权

本项目为**专有项目，保留所有权利，不采用开源许可证**。本项目代码、文档和原创素材仅向课程教师及评阅人员授予 COMP4122 学术评阅所需的有限访问、下载和运行权限；其他使用、修改、再分发或商业利用须事先取得相应版权所有者的书面许可。公开展示源码和提供下载不代表授予开源使用权，具体条款见 [LICENSE](LICENSE)。

第三方组件、字体、录音及其他素材仍遵循各自的许可证、署名要求和已获许可，本项目的专有许可不替代这些条款。此前已按 MIT 等许可证发布的历史版本，其已授予的权利不因本次变更而撤销。

## 运行

Windows 构建从 `Builds/Windows/Whisper.exe` 启动。分发时将可执行文件与 `Windows` 目录内其余运行文件一起交付。

1. 安装 [Git LFS](https://git-lfs.com/)，克隆仓库后运行 `git lfs install` 与 `git lfs pull`，再用 Unity Hub 的 `6000.6.2f1` 打开工程根目录。开场成片通过 LFS 保存，需下载实际影片后才能播放。
2. 等待 Package Manager 下载依赖并完成编译。CSharp Console `2.4.1` 与固定版本的 Unity MCP 工具包均包含在 `Vendor/`，使用工程内相对路径；固定的 NuGet DLL 及编辑器导入设置也随工程提供，许可证和 SHA256 来源记录位于 `Vendor/`。首次打开仍需联网解析 Unity registry。工具程序集只用于开发，不进入正式游戏。可先运行 `python tools/check_portable_dependencies.py` 检查路径、DLL 完整性及平台限制。
3. 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，点击 Play。新存档先播放开场影片，黑场停留 1 秒后菜单渐显 3 秒，点击 Start 播完原片任务段后进入正式分层据点“家”；已观看的存档和旧版存档按各自记录进入常规菜单；在家中准备并前往渡口，登船、与摆渡人交谈并确认启程，渡船离岸后进入潮蚀庭院。

Build Settings 仅启用 Playable。`Week2CombatRoom` 是正式场景重建器的输入，随工程保留；运行与打包使用 Playable。当前 Must 状态见[任务板](gdd/production/Must任务板与接口收口.md)。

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

最新实现、专项测试结果及仍待人工体验的部分见[当前项目基线](docs/current-baseline.md)。

- **开场与独立存档**：1080p 成片及原音已接入；每档分别记录看片与任务段进度，支持 Esc／手柄 B 跳过。Schema 6 兼容版本 1–5，旧档载入不重写。见[开场接入](docs/development/opening-game-integration-2026-11-19.md)。
- **主角追加与过场**：死亡／交互／义肢等 32 段动作、八向移动修正、四斜向蓄力／释放／受击 12 段及软锁接入。调查、登船、返家与医生演出在地图内进行。
- **主教与幼体**：主教有三阶段移动、两段变身影片和各阶段专用攻击。真身包含重扫、爪撕、扑跃和激光凝视，落地后短暂露出心脏。新版蹼裔幼体待机、移动与攻击用于正式遭遇。详见[关卡与 Boss 设计](gdd/design/gdd/05_关卡与Boss设计.md)。
- **敌人与图鉴**：普通战斗房按种子生成分波敌群，迷雾可由破雾赐福驱散；新版金冠执事两阶段动作已用于精英遭遇。档案界面提供中英文怪物图鉴。
- **家与局外成长**：正式分层家图与渡船出发流程已接入。义肢解锁、制作、升级和装卸统一从医生对话进入；档案、调查和航路共用目录与正文界面；开始菜单和家中菜单支持新建、切换及确认删除独立存档。永久进度、交易条件和恢复边界见[家中改造、档案与存档标准](docs/development/home-archive-save-current-standards.md)。
- **关卡与赐福**：入口、普通战斗、赐福、精英、休整、商店、宝箱和 Boss 八种类型；入口后正常路线有6–8个房间（含特殊房，不计入口与Boss），含单向分支与汇合，离房后不返回。清完至少3个非入口/Boss房且San≥40，仍可提前选Boss。入口及战后先抽神明、再抽同神最多三张未持有卡，取消保持候选，每节点只结算一次。18 条赐福已接入点燃、溅射、暴击、吸血、护盾、潜行、免死和连击等效果；三神可共存，持有神明权重 ×1.5。
- **战斗与动作**：按住三连、逐招式冲刺取消、两次冲刺储备、穿敌但不穿墙、冲刺攻击、命中停顿及每挥一次音画反馈。原 CA01 基础动作为 **36 段 / 387 帧**，另有上述追加动作，包含独立蓄力与释放。详见[战斗流程](gdd/design/gdd/09_潮钩杖战斗流程.md)。
- **特效与遮挡**：原生像素特效 **55 组 / 385 帧**，覆盖三段八向攻击、冲刺、重击、命中与赐福。武器拖尾按实际 Sprite、翻转与逐帧端点匹配，在第 6–8 帧出现。前景按脚点和实际空间排序保持不透明遮挡。
- **环境**：潮蚀庭院为 1648×1056 / PPU48，沉水广场为 1920×1344 / PPU48。新增 5 种战斗环境及赐福、精英、休整、商店、宝箱、Boss 各 1 套，使用独立布局、门位、出生和交互标记。首个战斗房为沉水广场，后续战斗环境按种子确定。
- **界面与字体**：战斗 HUD、赐福、选房、设置、结束页和家中主要操作界面使用 Unity Canvas / TextMeshPro。标题和正文字体分开管理，支持中英文切换。
- **声音与音乐**：海潮、远钟、木绳、武器机械声及三神各自的低语已接入。探索、普通战斗、Boss 初相和真身音乐按状态切换。素材来源及使用范围见[音乐资源说明](Assets/_Project/Resources/Audio/Music/README.md)和[神明配音标准](docs/development/local-dialogue-voice-current-standards.md)。

- **剧情与语言**：22 份档案提供完整正文，多局剧情按真实胜利、调查和机关进度推进。三神、主角、Boss 与 NPC 配音见[本地化标准](docs/development/localization-current-standards.md)。

## 重建与维护

关卡重建入口：`Whisper > Levels > Build Entrance Room`、`Rebuild Combat Tilemap 48`、`Build New Room Art Previews 48`、`Integrate Expansion Rooms Into Playable`、`Build Playable Drowned Port`。新增地图先生成布局及遮挡切片再注册到现有Playable；`Build Playable Drowned Port`会重建整个场景。家的美术可用 `Whisper > Art > Import Home Layers` 重建；字体与立绘资源可用 `Whisper > UI > Build Canvas Typography and Portraits` 构建。手工编辑场景或源稿前先保存，生成器会重写对应输出。

| 目录 | 用途 |
| --- | --- |
| `Assets/_Project/Runtime/` | 游戏代码 |
| `Assets/_Project/Editor/` | 场景、资源构建器 |
| `docs/evidence/` | 保留的测试结果与文字记录；测试代码及截图、录像已移除 |
| `Assets/_Project/Scenes/` | 正式可玩场景、房间及重建器依赖 |
| `Assets/_Project/Art/`、`Resources/` | 美术、动画、特效、UI 和声音 |
| `gdd/` | 完整企划、美术规范、开发规范与质量计划 |
| `docs/` | 当前玩法基线、实现说明与技术决策 |
| `Vendor/` | 随工程提供的 Unity 包和许可 |

家图逐层资源和布局见[家图资源说明](Assets/_Project/Resources/Home/README.md)。

维护现行文档时保留署名 **Shen Hanyang**。提交前暂存后执行 `python tools/check_project_layout.py --tracked-only`，检查目录、链接、署名、Unity `.meta` 和废案未被重新引入；GitHub 同名工作流会复查。`Library/`、`Temp/`、`Logs/`、`tmp/`、自动恢复场景、Python 缓存和根目录派生 `gdd.zip` 保留本地，不进入版本库。详细规则见[目录与归档规范](docs/目录与归档规范.md)和[协作规范](CONTRIBUTING.md)。
