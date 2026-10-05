# 开发入口与当前交接

> 开发记录署名：Shen Hanyang

更新：2026-10-05。本文只保留当前接手方式，阶段流水记录由 Git 历史与日期化验收记录追溯。

## 接手项目

- Unity：`6000.6.2f1`，版本以 `ProjectSettings/ProjectVersion.txt` 为准。
- 主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前实现与限制：[当前项目基线](../current-baseline.md)。
- 企划、美术、排期和质量规范：[现行文档索引](../README.md)。
- Git 协作：[CONTRIBUTING.md](../../CONTRIBUTING.md)。

## 当前地图与美术接入

入口潮蚀庭院采用1648×1056 / PPU48分层图，房间JSON与碰撞仍按原1280×820逻辑坐标换算。普通战斗房沉水广场使用1920×1344 / PPU48、40×28格Tilemap与16层2帧ASE；低纹理石板上添加独立8类18处地表Tile，占14.56%地表面积，Tilemap无碰撞。两房原逻辑尺寸、出生点、门位和CSV碰撞不变。其余六房仍待完成环境重绘。最新接入、MCP记录和实机截图见[战斗房验收记录](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

修改入口贴图或元数据后，通过 `Whisper > Levels > Build Entrance Room` 重建入口 prefab。修改战斗房后通过 `Whisper > Levels > Rebuild Combat Tilemap 48` 重建战斗房prefab与预览场景。两者均不重写角色或敌人模板。只有需要重新生成可玩场景时才运行 `Build Playable Drowned Port`；它从Week2CombatRoom拷贝角色和敌人模板，不能删除依赖场景。

庭院增强素材由 `tools/polish_courtyard_art.py` 从保留的原图重建，然后运行 `Whisper > Levels > Import Courtyard Polish` 导入 Point / 无压缩 Sprite 并更新入口 prefab。运行时 `CourtyardPresentation` 添加 7 个遮挡层、9 处水波、9 处灯焰和 5 个可调查地点。21 个障碍的原坐标不变。试玩 HUD 的中文字体在 `Resources/UI`，OFL 随资源交付；`CrispHud` 只缩放布局坐标，字体按最终像素字号绘制。Game View 关闭 Low Resolution Aspect Ratios。

CA-01 使用256×160动作画布、PPU48，现装配黄铜机械潮钩杖。三方向 / 左侧镜像30 clips、339帧保持原锚点。五种Demo小怪和精英按Art Bible §4使用差异画布，所有敌人目标PPU48；当前三种敌人仍是40×56 / PPU24旧图，战斗房地面敌人也仍为占位素材。资源迁移详见[潮钩杖与重抠透明验收](../evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房重绘](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)与[Art Bible](../../gdd/design/art/像素美术与UI风格圣经.md)。

角色使用原CA-01八部件。潮钩杖三个攻击动作分别横扫、回钩牵引、展钩重砸；Q蓄力至松键或0.65秒满蓄释放。首次三视图透明修复以LibreSprite MCP对照原画完成，PPU、画布及脚底锚点不变。18条赐福描述触发、独立选择 / 主动San成本仍由原服务维护；主动Z破雾 / X献祭，持续状态由`FreeBlessingEffects`读取。完整攻击、实机帧和PlayMode结果见[潮钩杖交付](../evidence/current/ca01-tidehook-2026-10-05.md)；地表层与MCP验收见[战斗房交付](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。清雾需要场景独立雾层 / 隐藏敌人对象，当前组合底图中的雾仍保留。

## 验证

- 2026-10-05最新完整项目运行：[EditMode 83/83](../evidence/current/combat-tilemap-2026-10-05/surface-editmode-results.json)、[PlayMode 23/23](../evidence/current/combat-tilemap-2026-10-05/surface-playmode-results.json)，新增测试覆盖新战斗房Tilemap和领奖后开门。武器、透明修复、MCP与实机结果：[交付记录](../evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房记录](../evidence/current/combat-tilemap-rebuild-2026-10-05.md)。
- 最新验证说明：[当前验证记录](../evidence/current/README.md)。
- 入口物理与窗口检查：[碰撞适配记录](../evidence/entrance-alignment-2026-09-29.md)。
- [完善后的庭院](../evidence/screenshots/courtyard-polished-gameview.png)、[攻击画面](../evidence/screenshots/courtyard-attack-polished.png)及[碰撞对照图](../evidence/screenshots/entrance-collision-overlay.png)。

## 后续实现顺序

1. 入口与普通战斗房已接入PPU48分层环境；按Art Bible ENV-01–06继续完成其余六房和材质 / 视差验收。
2. 在 seed 房图首片上补齐正式推进界面和完整候选策略；其他成员按 [本周交接清单](2026-10-05至2026-10-11-协作交接清单.md) 并行推进。
3. 赐福描述触发已接入，继续制作独立迷雾 / 隐藏敌人内容、完善叠加互斥与构筑平衡；接入三类义肢、完整敌人阵容、正式三阶段 Boss、局外 JSON 存档。
4. 补齐主菜单、设置、音频、完整流程及 Windows 发布验证。

这些是待办，不能作为已完成功能对外交付。正式范围以 `gdd/production/Demo必做清单.md` 为准。

房图、奖励、San 边界与 UI 重绑定见 [接口说明](../development/房图与赐福接口.md)。入口自动打开第一次赐福；F8 可指定 seed 重开、准备 San=39/40 检查和击败测试遭遇。联调按钮检查流程，不替代人工战斗与教学脚本验收。
