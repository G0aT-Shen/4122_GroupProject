# 雾港低语 · 4122 小组项目

> 开发记录署名：Shen Hanyang

Unity `6000.6.2f1` 的 2D 斜俯视房间战斗项目。当前 Playable 串联八种房间模板、三段潮钩杖战斗、三神赐福、UI Toolkit HUD、海港声景及探索／战斗／Boss 配乐。入口与普通战斗房使用 PPU48 分层环境，主角已采用当前视频整理动作和原生像素特效。完整六周 Demo 仍在开发。

更新：**2026-10-18**。阅读入口：[当前项目基线](docs/current-baseline.md) · [文档索引](docs/README.md) · [完整开发记录（09-13至10-18）](docs/handoffs/DEVELOPMENT.md) · [全部提交与历史证据索引](docs/handoffs/development-history-index.md) · [验证记录](docs/evidence/current/README.md)。

## 运行

1. 克隆仓库，在 Unity Hub 使用 `6000.6.2f1` 打开工程根目录。
2. 等待 Package Manager 下载依赖并完成编译。CSharp Console `2.4.1` 已包含在 `Vendor/`，由本地包路径引用。
3. 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，点击 Play。Game View 选择 Free Aspect。

Build Settings 仅启用 Playable。`Week2CombatRoom` 等技术场景仍是构建器和测试的依赖；团队试玩与打包使用 Playable。当前 Must 状态见[任务板](gdd/production/Must任务板与接口收口.md)。

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD / 方向键 |
| 普攻、三段连击（可按住连续攻击） | 鼠标左键 / J |
| 冲刺（两次储备，冲刺中可攻击） | Space |
| 潮钩杖技能（按住蓄力，松开或蓄满释放） | Q |
| 主动赐福：破雾 / 献祭 | Z / X |
| 调查、出口 | E |
| 选择赐福 / 下一房；关闭选择 | 1–3 / 1–9；Esc |
| 暂停与设置（没有选择面板时） | Esc |
| 胜负后同 seed 重开 | R |
| 联调面板（编辑器 / 开发构建） | F8 |

F9 / F10 新旧资源比较入口已移除。暂停设置可分别调节音乐、环境、低语与音效。

## 当前内容

- **关卡与赐福**：入口、普通战斗、赐福、精英、休整、商店、宝箱和 Boss 八种模板；主路径 5–6 个普通房，含汇合分支与回溯。入口及战后先抽神明、再抽同神最多三张未持有卡，取消保持候选，回溯不重复领奖。18 条赐福已接入点燃、溅射、暴击、吸血、护盾、潜行、免死和连击等效果；三神可共存，持有神明权重 ×1.5。
- **战斗与动作**：按住三连、逐招式冲刺取消、两次冲刺储备、穿敌但不穿墙、冲刺攻击、命中停顿及每挥一次音画反馈。当前主角为 **36 段 / 387 帧**，包含独立蓄力与释放；PPU48、256×160 画布与脚底锚点保留。详见[战斗流程](gdd/design/gdd/09_潮钩杖战斗流程.md)和[动作接入](docs/evidence/current/ca01-video-trial-2026-10-18.md)。
- **特效与遮挡**：原生像素特效 **55 组 / 385 帧**，覆盖三段八向攻击、冲刺、重击、命中与赐福。武器拖尾按当前实际 Sprite、翻转与逐帧端点匹配，仅在第 6–8 帧出现；当前保留 **12 段 / 144 帧**拖尾。修复角色 SortingGroup 脚底排序，前景按当前动作轮廓判断遮挡。见[特效](docs/evidence/current/pixel-vfx-trial-2026-10-18.md)、[轨迹](docs/evidence/current/weapon-trace-fix-2026-10-18.md)、[遮挡修复](docs/evidence/current/foreground-occlusion-fix-2026-10-18.md)和[旧版资源清理](docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。
- **环境**：潮蚀庭院为 1648×1056 / PPU48、770 格地面；沉水广场为 1920×1344 / PPU48、1120 格地面，另有 18 处地表细节。两房共用石、水、木 47 条规则材质，分层前景、脚底排序及透明像素遮挡已接入；保留原逻辑布局与碰撞。见[战斗房记录](docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)和[入口房记录](docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。
- **界面与声音**：UI Toolkit 提供中文 HP / San、冲刺储备、Q 冷却、波数与剩余敌人数、赐福、导航、暂停和设置，保留 OnGUI 回退。海潮、远钟、木绳、武器机械声与神明低语共 12 个声音素材已接入；音乐、低语及菜单会平滑压低相应声部。见[UI / QA 实现](docs/development/role6-local-implementation.md)与[声景记录](docs/evidence/current/harbor-audio-2026-10-18.md)。
- **音乐与战斗节奏**：探索《微光与齿轮》、普通／精英《逆潮破阵》、Boss 初相《沉没圣座》、真身《C.U+ - Veil》已按实际状态切换。普通战斗曲同局跨房续播，新局归零。当前普通 / 精英 / Boss 生命为 **24 / 96 / 720**；Boss 首次到 **240 HP** 时锁定 P3、一次性回复至 **480 HP**，《Veil》持续播放。见[音乐接入与试听](docs/evidence/current/game-music-2026-10-18/README.md)与[战斗节奏标准](docs/development/encounter-pacing-2026-10-18.md)。

音乐来源和使用范围见[音乐资源说明](Assets/_Project/Resources/Audio/Music/README.md)：前三首为 XSXB-Band 原创循环，《Veil》为用户选定的非原创试玩参考曲。

## 验证与当前限制

2026-10-18 本轮在现有 Unity 6000.6.2f1 编辑器刷新后完整复验：**EditMode 111/111、PlayMode 74/74，共 185 项通过，0 失败、0 跳过**。原始结果和范围见[本轮同步验证](docs/evidence/current/repository-sync-2026-10-18/README.md)；历史专项见[验证索引](docs/evidence/current/README.md)。

先前 UI / QA 已通过 Windows x64 / Mono 构建及无图形启动检查，见[审核验证](docs/evidence/current/role6-review-validation.md)。该构建早于本次动作、音乐和 Boss 增量；本轮未重新打包。固定靶下 Boss 真身回血版本实测总击杀 125.29 秒、P3 持续 62.82 秒，属于受控连续输出测量，见[计时方法与结果](docs/evidence/current/encounter-pacing-2026-10-18/README.md)。

仍待完成或体验验收：其余六房正式环境、五种小怪与正式三阶段 Boss 美术及行为、义肢、完整地图候选策略、局外存档、赐福逐项叠加和平衡、清雾与隐藏敌人内容。敌人当前仍使用原型资源；两房材质与色板、UI 全分辨率和手柄、音乐混音及实战时长仍需人工判断。UI 样式修复已另行验证 1470×684、640×480 和真实鼠标交互，详见[专项记录](docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md)。自动测试不替代完整体验验收，具体边界以[当前基线](docs/current-baseline.md)为准。

## 重建与维护

关卡重建入口：`Whisper > Levels > Build Entrance Room`、`Rebuild Combat Tilemap 48`、`Build Drowned Port Previews`、`Build Playable Drowned Port`。手工编辑场景或 Tilemap 前先保存；构建器会重写对应资源。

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

维护现行文档时保留署名 **Shen Hanyang**。提交前暂存后执行 `python tools/check_project_layout.py --tracked-only`，检查目录、链接、署名、Unity `.meta` 和废案未被重新引入；GitHub 同名工作流会复查。`Library/`、`Temp/`、`Logs/`、`tmp/`、自动恢复场景、Python 缓存和根目录派生 `gdd.zip` 保留本地，不进入版本库。详细规则见[目录与归档规范](docs/目录与归档规范.md)和[协作规范](CONTRIBUTING.md)。
