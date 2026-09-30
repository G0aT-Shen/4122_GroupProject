# 开发入口与当前交接

> 开发记录署名：Shen Hanyang

更新：2026-10-01。本文只保留当前接手方式，阶段流水记录由 Git 历史追溯。

## 接手项目

- Unity：`6000.6.2f1`，版本以 `ProjectSettings/ProjectVersion.txt` 为准。
- 主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前实现与限制：[当前项目基线](../current-baseline.md)。
- 企划、美术、排期和质量规范：[现行文档索引](../README.md)。
- Git 协作：[CONTRIBUTING.md](../../CONTRIBUTING.md)。

## 当前地图与美术接入

入口潮蚀庭院使用 1280×820 原图裁切，不再补黑边；环境 PPU 16、房间缩放 0.4292683。闭合墙沿、21 处实体底座、两个门位和出生点由 `entrance_room.json` 定义。相机按实际 Sprite Bounds 覆盖窗口，并在边界内跟随角色；HUD 避让操作栏。

修改入口贴图或元数据后，通过 `Whisper > Levels > Build Entrance Room` 重建入口 prefab 和预览场景，再打开 Playable 复核。只有需要重新生成可玩场景时才运行 `Build Playable Drowned Port`；它从 Week2CombatRoom 拷贝角色和敌人模板，不能删除依赖场景。

CA-01 使用 256×160 动作画布、PPU 48；当前三种敌人使用 40×56、PPU 24。入口仍缺独立前景遮挡层，其余七房仍为 ENV-PROTOTYPE；正式环境按 Art Bible ENV-01 至 ENV-06 制作。

## 验证

- 最新自动测试：[EditMode 80 项](../evidence/current/week3-editmode-results.json)、[PlayMode 14 项](../evidence/current/week3-playmode-results.json)。旧 XML 保留为历史基线。
- 最新验证说明：[当前验证记录](../evidence/current/README.md)。
- 入口物理与窗口检查：[碰撞适配记录](../evidence/entrance-alignment-2026-09-29.md)。
- [入口实机画面](../evidence/screenshots/entrance-fullscreen-gameview.png)及[碰撞对照图](../evidence/screenshots/entrance-collision-overlay.png)。

## 后续实现顺序

1. 继续细化入口遮挡层，并提升其余七房的环境美术。
2. 在 seed 房图首片上补齐正式推进界面和完整候选策略；其他成员按 [本周交接清单](2026-10-05至2026-10-11-协作交接清单.md) 并行推进。
3. 在 18 条赐福数据与选择服务上实现具体效果、叠加互斥；接入三类义肢、完整敌人阵容、正式三阶段 Boss、局外 JSON 存档。
4. 补齐主菜单、设置、音频、完整流程及 Windows 发布验证。

这些是待办，不能作为已完成功能对外交付。正式范围以 `gdd/production/Demo必做清单.md` 为准。

房图、奖励、San 边界与 UI 重绑定见 [接口说明](../development/房图与赐福接口.md)。入口自动打开第一次赐福；F8 可指定 seed 重开、准备 San=39/40 检查和击败测试遭遇。联调按钮检查流程，不替代人工战斗与教学脚本验收。
