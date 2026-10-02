# 开发入口与当前交接

> 开发记录署名：Shen Hanyang

更新：2026-10-03。本文只保留当前接手方式，阶段流水记录由 Git 历史追溯。

## 接手项目

- Unity：`6000.6.2f1`，版本以 `ProjectSettings/ProjectVersion.txt` 为准。
- 主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前实现与限制：[当前项目基线](../current-baseline.md)。
- 企划、美术、排期和质量规范：[现行文档索引](../README.md)。
- Git 协作：[CONTRIBUTING.md](../../CONTRIBUTING.md)。

## 当前地图与美术接入

当前入口潮蚀庭院使用 1280×820 原图裁切，PPU 16、房间缩放 0.4292683。闭合墙沿、21 处实体底座、两个门位和出生点由 `entrance_room.json` 定义。统一精度目标为地图 PPU 48：入口图交付 1648×1056，入口 JSON 逻辑坐标继续维持 1280×820 和原换算；其他七房视觉层按各自逻辑画布 3× 出图。场景碰撞、门位和世界尺寸不得随源图放大。相机按实际 Sprite Bounds 覆盖窗口，并在边界内跟随角色；HUD 避让操作栏。

修改入口贴图或元数据后，通过 `Whisper > Levels > Build Entrance Room` 重建入口 prefab 和预览场景，再打开 Playable 复核。只有需要重新生成可玩场景时才运行 `Build Playable Drowned Port`；它从 Week2CombatRoom 拷贝角色和敌人模板，不能删除依赖场景。

庭院增强素材由 `tools/polish_courtyard_art.py` 从保留的原图重建，然后运行 `Whisper > Levels > Import Courtyard Polish` 导入 Point / 无压缩 Sprite 并更新入口 prefab。运行时 `CourtyardPresentation` 添加 7 个遮挡层、9 处水波、9 处灯焰和 5 个可调查地点。21 个障碍的原坐标不变。试玩 HUD 的中文字体在 `Resources/UI`，OFL 随资源交付；`CrispHud` 只缩放布局坐标，字体按最终像素字号绘制。Game View 关闭 Low Resolution Aspect Ratios。

CA-01 使用 256×160 动作画布、PPU 48；五种 Demo 小怪和精英按 Art Bible §4 使用差异画布，所有敌人目标 PPU 48。仓库敌人仍是 40×56 / PPU 24 旧图；当前入口及其余七房仍是 PPU 16 旧环境资源，统一迁移未接入。详细生成提示、尺寸和验收见 [Art Bible](../../gdd/design/art/像素美术与UI风格圣经.md)、[生图提示词](../../gdd/design/art/概念图与视觉锚点.md) §0.7 和 [ADR-0016](../decisions/ADR-0016-unified-gameplay-pixel-density.md)。

原主角现使用撬棍动作覆盖 30 clips / 339 帧；外观仍由原 CA-01 八部件构成，Hormelz 免费动作只提供运动测量参考。`python tools/prepare_free_visuals.py`（Pillow、numpy）后运行 `Whisper > Art > Import CC0 Visual Library` 重建覆盖 Controller 与 Kenney 特效。原分层源图不覆盖。三神 / 18 条赐福已经通过原 Player 的 `BlessingCombatRuntime` 连接描述中的触发、数值与表现；主动 Z 破雾 / X 献祭，持续状态由 `FreeBlessingEffects` 读取。见[素材与触发接入](../development/免费角色与赐福特效.md)。清雾需要场景独立雾层 / 隐藏敌人对象，当前组合底图中的雾仍保留。赐福同一轮每张仅获取一次，取消重开过滤已持有旧候选，池耗尽直接完成奖励房。

## 验证

- 2026-10-01 原始自动测试：[EditMode 80 项](../evidence/current/week3-editmode-results.json)、[PlayMode 14 项](../evidence/current/week3-playmode-results.json)。2026-10-03 原 14 项及新增 2 项分别通过，见[庭院专项记录](../evidence/current/courtyard-polish-review.md)；未记录一次完整 16 项运行。旧 XML 保留为历史基线。
- 最新验证说明：[当前验证记录](../evidence/current/README.md)。
- 入口物理与窗口检查：[碰撞适配记录](../evidence/entrance-alignment-2026-09-29.md)。
- [完善后的庭院](../evidence/screenshots/courtyard-polished-gameview.png)、[攻击画面](../evidence/screenshots/courtyard-attack-polished.png)及[碰撞对照图](../evidence/screenshots/entrance-collision-overlay.png)。

## 后续实现顺序

1. 入口已有从现有画面提取的遮挡层，继续制作原生分层高精度环境，并提升其余七房的环境美术。
2. 在 seed 房图首片上补齐正式推进界面和完整候选策略；其他成员按 [本周交接清单](2026-10-05至2026-10-11-协作交接清单.md) 并行推进。
3. 赐福描述触发已接入，继续制作独立迷雾 / 隐藏敌人内容、完善叠加互斥与构筑平衡；接入三类义肢、完整敌人阵容、正式三阶段 Boss、局外 JSON 存档。
4. 补齐主菜单、设置、音频、完整流程及 Windows 发布验证。

这些是待办，不能作为已完成功能对外交付。正式范围以 `gdd/production/Demo必做清单.md` 为准。

房图、奖励、San 边界与 UI 重绑定见 [接口说明](../development/房图与赐福接口.md)。入口自动打开第一次赐福；F8 可指定 seed 重开、准备 San=39/40 检查和击败测试遭遇。联调按钮检查流程，不替代人工战斗与教学脚本验收。
