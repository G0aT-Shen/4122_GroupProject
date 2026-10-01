# 当前项目基线

> 开发记录署名：Shen Hanyang

最后核对：`2026-10-01`

本文只记录仓库当前实际可运行内容和当前规划之间的边界，用来避免把历史原型或未实现的 Demo 目标误写成现状。

## 权威顺序

1. `Assets/_Project/Scenes/`、`Assets/_Project/Runtime/`、`Assets/_Project/Art/` 中已经保存的 Unity 场景、代码和资源，决定当前实现。
2. `gdd/design/art/像素美术与UI风格圣经.md` 是美术规格唯一真源；`HUSHED_CA01_ANIMATION_SPEC.md` 补充 CA-01 的动作交付细节。
3. `gdd/design/gdd/` 与 `gdd/production/` 描述六周 Demo 的目标范围，不能替代运行证据。
4. `docs/evidence/` 只保存历史或当前验收证据，不是功能规划入口。

## 当前可玩内容

- Unity 版本：`6000.6.2f1`。
- 试玩入口：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前用入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八种模板呈现种子房图首片；主路径 5–6 个普通房，含可汇合分支和双向回溯，节点 ID 与模板类型独立。房间出口提供后续选择。
- 当前切片使用二维刚体和碰撞，表现为 2:1 斜俯视伪 3D。入口房碰撞由房间 JSON 的多边形和门位生成；其余七房使用 `_collision.csv`，前景与脚底排序用于表现纵深。
- 入口“潮蚀庭院”使用 1280×820 单张组合图，已移除旧 16:9 合成图的人工暗边。相机按实际贴图边界铺满窗口，窗口改变比例时动态裁切并限制跟随范围。HUD 在窄窗口将出口提示移到操作栏上方。
- 入口碰撞采用原图像素坐标：闭合墙沿、21 处底座多边形和两处门触发范围；角色使用脚底圆形碰撞，后门可以打开通往战斗房的出口选择。验证记录见 `docs/evidence/entrance-alignment-2026-09-29.md`。
- 已接入 CA-01 三段连击、冲刺、技能、受击、击退、命中停顿、敌人波次和 `San >= 40` 的 Boss 选项规则。
- San 接入实际命中、精英击杀、休整、一次末路回稳和确认赐福后的选择成本。入口与战后奖励先抽神明再抽同神三张，取消不扣费也不重抽，三神共存，已持有神明权重 ×1.5（每神一次）。18 条卡牌配置及独立主动成本接口已实现；具体战斗效果、叠加互斥和义肢玩法尚未接入。详细状态见 [Must 任务板](../gdd/production/Must任务板与接口收口.md)。

## 当前美术规格

| 类别 | 当前资源与导入 | 统一目标 |
|---|---|---|
| 房间与环境 | 入口房为 1280×820 高细节单层试玩图；其余七房为 `ENV-PROTOTYPE`；当前 PPU 16。入口仍缺独立前景遮挡层 | 地图视觉资源 PPU 48；其他七房各视觉层按原逻辑画布 3× 出图，入口目标图 1648×1056；16×16 逻辑碰撞坐标不变 |
| CA-01 缄默者 | 96×128 造型基准；256×160 动作画布；3 个实画方向、左侧镜像；30 clips / 192 帧；PPU 48、Pivot `(0.5, 0.175)` | 已符合 PPU 48 |
| 当前雾港敌人 | `drowned`、`keeper`、`bishop` 占位图均为 40×56；PPU 24、Pivot `(0.5, 0.07)` | 全部玩法 Sprite 统一 PPU 48；溺者临时保尺寸重绘为 80×112，最终敲钟者为 128×160，正式 Boss 替换占位图并按 CA-05 分层规格制作 |
| UI 与特效 | 24×24 图标；状态优先用色块和形状表达 | URP 不启用 Bloom；默认无周期性闪烁和循环发光 |

当前敌人素材清单见 `Assets/_Project/Art/Sprites/drowned_port/manifest.json`；房间资源清单见 `Assets/_Project/Art/Levels/DrownedPortL01_25D/level_manifest.json`。入口单层构图和其余七房原型不代表正式美术完成。5 种小怪、完整三阶段 Boss、18 条赐福效果、义肢、完整地图候选策略和局外存档仍是六周 Demo 目标。已通过 EditMode 80 项和 PlayMode 14 项；房图与赐福仅为首片，不将整个 M-05/M-07 标完成。

统一精度决策见 [ADR-0016](decisions/ADR-0016-unified-gameplay-pixel-density.md)。Art Bible 与 AI 起稿提示已更新到 PPU 48；仓库现有地图和敌人 PNG / `.meta` 尚未替换，Unity 当前构建仍使用旧精度。待美术交付高精度图并重建场景后，才能将资源迁移标记为完成。

## 文档与工程维护

现行文档统一从 `docs/README.md` 进入。接口、交接、验证和分享导出分别放 `docs/development/`、`docs/handoffs/`、`docs/evidence/`、`docs/exports/`；现行企划和分工仍在gdd。外层收进来的旧企划原件保存在 `docs/archive/original-planning/`，仅为历史参考，其他历史可通过Git追溯。分类见 [目录与归档规范](目录与归档规范.md)。`Week1Prototype`、`Week2CombatRoom` 与 `Pseudo3DTechPrototype` 场景仍被测试或当前构建器引用，因此保留其源码和资源。
