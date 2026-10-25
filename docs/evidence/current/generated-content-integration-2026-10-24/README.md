# 图标、机关与主角对白整合

> 开发记录署名：Shen Hanyang

后续实玩修复：用户反馈主角与缄夜无声，现场发现本机保存的对白音量为0，已恢复为80%并补做两位角色的最终混音输出检查，见[修复记录](../voice-audibility-fix-2026-10-24/README.md)。本目录最初的clip/isPlaying检查未覆盖该静音状态。

日期：2026-10-24。按用户“继续两会话，将生成的全部接入”的最新授权，完成图标／机关接入，并复核主角声线会话已发布的清晰版对白、配音、立绘与 Boss 暂停流程。编辑器导入、测试及运行预览均通过本地 Unity MCP，项目版本为 6000.6.2f1。

## 接入内容

| 内容 | 数量及运行入口 | 使用位置 |
| --- | --- | --- |
| 剧情线索图标 | 18 张，`Resources/UI/ContentIcons/clues` | 世界调查物、已收录档案列表及阅读页、归岸调查桌 |
| 神徽 | 3 张，`Resources/UI/ContentIcons/deities` | 世界赐福拾取物、HUD、祈愿、无立绘时的徽记 |
| 独立赐福图标 | 18 张，`Resources/UI/ContentIcons/blessings` | 三选一、领取反馈、已获赐福列表 |
| 听窗机关 | 6 件，`Resources/Investigation/Mechanism` | 窗框、人行门、铜片、坠铁、卡件与链条 |
| 主角与缄夜配音 | 265 个独立角色／文本组合，覆盖 267 处发言 | 主角 185、缄夜 80；264 个 Dialogue WAV 及原 Harbor 缄夜录音 |
| 主角对白立绘 | 1024×1536 透明原图，完整 UV、2:3 比例 | 神明／Boss 对白同一左侧位置按发言者切换 |

45 个运行 PNG 与源图逐字节一致，meta 齐全，见 [资源审计](asset-publication-audit.json)。统一由 `ContentIconCatalog` 按现有档案／赐福 ID 取图；档案界面只显示已收录线索，未知神名的祈愿不提前显示神徽，世界调查物按原有可调查门槛出现。图标不拦截点击，资源缓存不随临时视图销毁。源图、提示词和原始生成记录保存在 [美术源目录](../../../../gdd/design/art/source/investigation_blessing_icons_2026_10_24/README.md)。

机关沿用原交互与存档规则：保存成功才开始闭合，卡件先退出，铜片与坠铁分别下落，人行门固定，管腔声在落定时停止，读档重建闭合状态。链条采用等比尺寸与 Tiled 重复，避免拉长链节。

语音与立绘沿用主角声线会话的正式发布结果，无须再次生成。现行文本、配音发布和源图记录见 [主角与 Boss 整合记录](../protagonist-clarity-boss-dialogue-2026-10-24/README.md)；本次[独立发布审计](voice-publication-audit.json)核对265项音频哈希、meta、文本映射及立绘源图，缺失、重复、过期映射均为0。三神原声、缄夜既有录音及声纹参考保持原文件。Boss 复用神明式逐句界面并暂停战斗，Boss 一方立绘按用户要求留空；主角接话显示新立绘。

## 自动验证

| 报告 | 结果与范围 |
| --- | --- |
| [EditMode](editmode.json) | 全量 267/267 通过 |
| [语音与 Boss PlayMode](voice-boss-playmode.json) | 20/20 通过：DialogueVoice、HarborAudio、BossModalDialogue |
| [UI 与战后调查 PlayMode](ui-investigation-playmode.json) | 首跑 37 项，36 通过；新增 HUD 断言在 LateUpdate 恢复可见前取样，1 项失败 |
| [HUD 最终复验](acquisition-hud-final-playmode.json) | 修正测试等待一帧后，同一项 1/1 通过；生产代码无须修改 |

本轮共 **57 个不同的相关 PlayMode 测试最终通过**，不是全量 PlayMode，也不是一次 57/57 的运行。测试包括真实三选一／领取／HUD 图像、档案已收录门槛、机关闭合与读档，以及语音播放和 Boss 暂停／继续／清理。

保留的失败尝试不计入通过数：`dialogue-catalog-editmode.json` 因仍在 Play mode 被拒；`investigation-playmode.json` 为 Unknown／0 项，脚本重载后重新运行才得到上述有效报告。旧主角证据目录的 `unity-final-playmode.json` 为超时记录，也不能当作通过。

## 运行画面与边界

在一次性隔离档案中检查了 1280×720 和 1024×768 的实际 Game View：

- 档案列表：[1280](archives-1280.png)、[1024](archives-1024.png)；[阅读页](reading-1024.png)。
- 正式赐福流程：[世界神徽](world-1280.png)、[神明发言](divine-dialogue-1280.png)、[主角接话](player-dialogue-1024.png)、[三选一卡片](cards-night-1024.png)、[领取反馈](acquired-night-1024.png)、[三神 HUD](three-god-hud-1024.png)、[已获赐福](owned-1024.png)。
- 18 项赐福全部标题／详情的排版探针：[1280](card-layout-1280.json)、[1024](card-layout-1024.json)，各覆盖 18 个唯一 ID，溢出均为空。`cards-KindledSun-*`、`cards-MutedNight-*`、`cards-DevouringMaw-*` 是临时 Canvas 调用生产视图的排版采样，底层原有菜单仍可透出，不代表完整交互流程。
- 机关：[开启](mechanism-open.png)、[下落中](mechanism-mid.png)、[闭合](mechanism-closed.png)。这是脚本放置生产组件并逐姿态采样的隔离近景；[探针记录](mechanism-visual-probe.json)确认六件源图、固定人门与链条等比。真实交互和存档结算由上面的 PlayMode 测试覆盖。

领取反馈采用正式 offer 与卡片点击，临时延长显示时长以便截图，见 [采样记录](acquired-runtime.json)。[运行音源记录](player-voice-runtime.json)确认主角正式 clip 播放、对白期间 timeScale=0；这不等于人工试听。

独立复核检查了全部 39 个图标映射、45 张源图／运行图哈希、收录门槛、共享资源生命周期、两比例界面和机关开闭图，未留下接入阻断问题。最终 [编辑器恢复记录](editor-restored.json)确认已退出 Play mode，恢复启动菜单、默认档案路径、后台运行设置及原 Game View，原场景无未保存修改，也无预览探针残留。

本轮没有人工完整通关、逐句试听或重新打包。审美、声线与实际手感仍待用户最终体验判断；自动测试通过不表示这些体验已获认可。
