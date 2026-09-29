# 当前项目基线

最后核对：`2026-09-29`

本文只记录仓库当前实际可运行内容和当前规划之间的边界，用来避免把历史原型或未实现的 Demo 目标误写成现状。

## 权威顺序

1. `Assets/_Project/Scenes/`、`Assets/_Project/Runtime/`、`Assets/_Project/Art/` 中已经保存的 Unity 场景、代码和资源，决定当前实现。
2. `gdd/design/art/像素美术与UI风格圣经.md` 是美术规格唯一真源；`HUSHED_CA01_ANIMATION_SPEC.md` 补充 CA-01 的动作交付细节。
3. `gdd/design/gdd/` 与 `gdd/production/` 描述六周 Demo 的目标范围，不能替代运行证据。
4. `docs/evidence/` 只保存历史或当前验收证据，不是功能规划入口。

## 当前可玩内容

- Unity 版本：`6000.6.2f1`。
- 试玩入口：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前切片由八个固定房间组成：入口、战斗、赐福、精英、休整、商店、宝箱和 Boss；通过房间出口选择继续推进。
- 当前切片使用二维刚体和碰撞，表现为 2:1 斜俯视伪 3D。入口房碰撞由房间 JSON 的多边形和门位生成；其余七房使用 `_collision.csv`，前景与脚底排序用于表现纵深。
- 入口“潮蚀庭院”使用 1280×820 单张组合图，已移除旧 16:9 合成图的人工暗边。相机按实际贴图边界铺满窗口，窗口改变比例时动态裁切并限制跟随范围。HUD 在窄窗口将出口提示移到操作栏上方。
- 入口碰撞采用原图像素坐标：闭合墙沿、21 处底座多边形和两处门触发范围；角色使用脚底圆形碰撞，后门可以打开通往战斗房的出口选择。验证记录见 `docs/evidence/entrance-alignment-2026-09-29.md`。
- 已接入 CA-01 三段连击、冲刺、技能、受击、击退、命中停顿、敌人波次和 `San >= 40` 的 Boss 选项规则。
- San 的当前切片接入实际敌人命中、精英击杀、休整和末路免费回稳；赐福选择与义肢装配仅有调用契约，尚无完整玩法。详细状态见 [Must 任务板](../gdd/production/Must任务板与接口收口.md)。

## 当前美术规格

| 类别 | 当前规格 | Unity 导入 |
|---|---|---|
| 房间与环境 | 入口房为高细节单层组合图试玩稿；其余七房为 `ENV-PROTOTYPE`。入口仍缺独立前景遮挡层；正式目标为高密度材质、组合建筑、房间地标、前中后景分层 | PPU 16、Point、无压缩、关闭 Mip Maps、Clamp |
| CA-01 缄默者 | 96×128 造型基准；256×160 动作画布；3 个实画方向、左侧镜像；30 clips / 192 帧 | PPU 48、Pivot `(0.5, 0.175)`、Point、无压缩、关闭 Mip Maps、Clamp |
| 当前雾港敌人 | `drowned`、`keeper`、`bishop` 均为 40×56；脚底统一 | PPU 24、Pivot `(0.5, 0.07)`、Point、无压缩、关闭 Mip Maps、Clamp |
| UI 与特效 | 24×24 图标；状态优先用色块和形状表达 | URP 不启用 Bloom；默认无周期性闪烁和循环发光 |

当前敌人素材清单见 `Assets/_Project/Art/Sprites/drowned_port/manifest.json`；房间资源清单见 `Assets/_Project/Art/Levels/DrownedPortL01_25D/level_manifest.json`。入口组合图用于验证当前视觉方向，但单层构图和其余七房的原型质量均不代表正式环境美术完成。规划中的 5 种小怪、完整三阶段 Boss、18 条赐福、义肢系统、随机种子地图和局外存档仍属于六周 Demo 目标，不应写成当前已完成内容。

## 文档与工程维护

现行文档统一从 `docs/README.md` 进入。当前目录只保留最新验证和仍有效的决策；过时交接、重复排期、旧企划导出及旧截图已清理，历史可通过 Git 追溯。`Week1Prototype`、`Week2CombatRoom` 与 `Pseudo3DTechPrototype` 场景仍被测试或当前构建器引用，因此保留其源码和资源。
