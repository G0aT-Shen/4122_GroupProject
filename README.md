# 雾港低语 · 4122 小组项目

Unity `6000.6.2f1` 的 2D 斜俯视房间战斗项目。当前实现是可试玩的八房固定切片；完整六周 Demo 仍在开发。阅读入口：[当前项目基线](docs/current-baseline.md) · [现行文档索引](docs/README.md) · [开发交接](DEVELOPMENT.md)。

## 运行

1. 克隆仓库，在 Unity Hub 使用 `6000.6.2f1` 打开工程根目录。
2. 等待 Package Manager 下载依赖并完成编译。CSharp Console `2.4.1` 已包含在 `Vendor/`。
3. 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，点击 Play。Game View 选择 Free Aspect，让画面适配窗口。

Build Settings 现在仅启用该 Playable 场景。第二周战斗房保留为角色、敌人模板的构建依赖，团队试玩与打包都使用 Playable。当前 Must 状态和后续系统接口见 [任务板](gdd/production/Must任务板与接口收口.md)。

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD / 方向键 |
| 普攻、三段连击 | 鼠标左键 / J |
| 冲刺 | Space |
| 技能 | Q |
| 调查、出口 | E |
| 选择下一房 / 关闭选择 | 1–9 / Esc |
| 胜负后重开 | R |

## 当前内容

- 入口、战斗、赐福、精英、休整、商店、宝箱、Boss 八房路线；从潮蚀庭院开始。
- 入口使用 1280×820 无人工暗边的组合图；相机按实际贴图覆盖窗口，随宽高比裁切并限制跟随范围。
- 入口墙沿、21 处实体底座、两处门位和出生点统一记录在 `entrance_room.json`；其余七房使用分层贴图与碰撞 CSV。
- CA-01 三段连击、技能、冲刺与无敌、击退、命中停顿、特效，以及敌人波次。
- 生命、San、实际受击、精英击杀、休整和末路回稳，Boss 选项按已清普通房数和绝对 `San >= 40` 判断。
- 环境 PPU 16、CA-01 PPU 48、当前三种敌人 PPU 24；Point、无压缩、无 Mip Maps、Clamp。

入口仍是单层试玩图，缺独立前景遮挡；其余七房仍是 ENV-PROTOTYPE。随机种子图、18 条赐福、义肢、完整五种小怪阵容、正式三阶段 Boss、局外存档和完整菜单结算流程尚未全部实现。正式环境质量以 [Art Bible](gdd/design/art/像素美术与UI风格圣经.md) ENV-01 至 ENV-06 为准。

![入口当前画面](outputs/entrance-fullscreen-gameview.png)

## 验证与重建

最新结果和限制见 [当前验证记录](docs/evidence/current/README.md)；入口专项见 [碰撞与窗口适配记录](docs/evidence/entrance-alignment-2026-09-29.md)。

重建菜单：`Whisper > Levels > Build Entrance Room`、`Build Drowned Port Previews`、`Build Playable Drowned Port`。资源格式见 [地图交付说明](Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md)。

## 目录与文档维护

| 目录 | 用途 |
| --- | --- |
| `Assets/_Project/Runtime/` | 游戏代码 |
| `Assets/_Project/Editor/` | 场景、资源构建器 |
| `Assets/_Project/Tests/` | EditMode / PlayMode 测试 |
| `Assets/_Project/Scenes/` | 当前试玩及构建、测试依赖场景 |
| `Assets/_Project/Art/` | 地图、角色、敌人和效果资源 |
| `gdd/` | 当前企划、美术、开发规范、排期与质量计划 |
| `docs/` | 当前基线、有效 ADR、最新验证 |
| `outputs/` | 当前入口截图与碰撞对照 |
| `Vendor/` | 第三方 Unity 包 |

只维护仓库内这一套现行文档。旧版企划 PDF、重复排期表、阶段交接、被替代 ADR 和过时截图不再放在当前目录；需要追溯时使用 Git 历史。仍被构建器或测试引用的技术场景和源资源保留。

协作流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。
