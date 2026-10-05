# 雾港低语 · 4122 小组项目

> 开发记录署名：Shen Hanyang

Unity `6000.6.2f1` 的 2D 斜俯视房间战斗项目。Playable 已接入八种房间模板；入口潮蚀庭院与普通战斗房沉水广场已完成 PPU48 分层美术和实机接入，原CA-01改用黄铜机械潮钩杖并修复角色透明抠图。完整六周 Demo 仍在开发。阅读入口：[当前项目基线](docs/current-baseline.md) · [现行文档索引](docs/README.md) · [开发交接](docs/handoffs/DEVELOPMENT.md)。

更新：2026-10-05。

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
| 潮钩杖技能（按住蓄力，松开或蓄满释放） | Q |
| 主动赐福：破雾 / 献祭 | Z / X |
| 调查、出口 | E |
| 选择赐福 / 下一房；关闭选择 | 1–3 / 1–9；Esc |
| 胜负后同 seed 重开 | R |
| 联调面板（编辑器/开发构建） | F8 |

## 当前内容

- 八种房间模板；从潮蚀庭院开始，主路径包含 5–6 个普通房、休整房和可汇合分支，已清普通房可回溯。入口房与战斗房已使用新环境图，其余六房仍待正式重绘。
- 入口第一次、每次普通/精英/Boss 战斗结束各领取一次赐福；先抽神明，再从该神明抽三个不同候选。18 条配置已录入，三神可共存，已持有神明权重乘 1.5（每神一次）。取消重开保持候选，回溯不重复领奖。
- 入口“潮蚀庭院”与普通战斗房“沉水广场”分别使用1648×1056和1920×1344 / PPU48分层环境。二者共用石、水、木47条规则材质；战斗房以1120格地面Tilemap、独立门状态及18处地表细节丰富场景，原逻辑网格、门位、出生点和碰撞不变。详细图层、Palette与重建方式见[战斗房记录](docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)和[入口房记录](docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。
- 原 CA-01 外观保留，动作包改为黄铜机械潮钩杖：三段为横扫、回钩牵引、展钩重砸；Q按住蓄力、松开或0.65秒满蓄释放，普攻6–9伤害。30 clips / 339帧、PPU48、原256×160动作画布与脚底锚点不变；三方向角色重新抠图并修复帽檐和衣料漏透明。详见[潮钩杖与抠图记录](docs/evidence/current/ca01-tidehook-2026-10-05.md)。
- 庭院包含门口状态提示、21 处碰撞细节、可调查道具，以及 HP / San 状态栏、较清晰的中文字体和近处交互提示。
- 18 条赐福按描述接入点燃、溅射、暴击、吸血、护盾、闪避减伤、潜行、免死、连击强化与击杀回稳等触发。Z 破雾、X 献祭。
- 生命、San、实际受击、精英击杀、休整和末路回稳，Boss 选项按已清普通房数和绝对 `San >= 40` 判断。
- 新入口及战斗环境和 CA-01 已使用PPU48；六个旧房间、三种敌人仍为原型资源，需按Art Bible验收后迁移。三种敌人仍为40×56 / PPU24占位图。

破雾已接入 San 回复和显形对象接口；当前底图画入的雾与隐藏敌人内容仍需拆层制作。完整赐福平衡、地图候选策略、义肢、五种小怪、正式三阶段 Boss、局外存档与菜单结算仍待完成。实现规则见 [赐福与素材接入](docs/development/免费角色与赐福特效.md) 和 [房图与赐福接口](docs/development/房图与赐福接口.md)，其他成员工作见 [本周交接清单](docs/handoffs/2026-10-05至2026-10-11-协作交接清单.md)。正式环境质量以 [Art Bible](gdd/design/art/像素美术与UI风格圣经.md) ENV-01 至 ENV-06 为准。

![战斗房当前画面](docs/evidence/current/combat-tilemap-2026-10-05/runtime-gameview.png)

## 验证与重建

最近完整项目测试为 EditMode **83/83**、PlayMode **23/23**，覆盖战斗房Tilemap、领奖开门和当前角色战斗流程；逐次结果见[当前验证记录](docs/evidence/current/README.md)。技术接口与修改边界见[房图与赐福接口](docs/development/房图与赐福接口.md)及[潮钩杖开发记录](docs/evidence/current/ca01-tidehook-2026-10-05.md)。

重建菜单：`Whisper > Levels > Build Entrance Room`、`Whisper > Levels > Rebuild Combat Tilemap 48`、`Build Drowned Port Previews`、`Build Playable Drowned Port`。战斗房美术图层、提示词、Tile切片和导出顺序见[源稿目录](gdd/design/art/source/combat_tilemap48/README.md)；原逻辑房图坐标及资源格式见[地图交付说明](Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md)。

## 目录与文档维护

现行开发说明、接口、交接、ADR与验收记录统一署名 **Shen Hanyang**。README与文档索引指向现行版本，历史原件仅供追溯；仓库目录与文档检查命令：`python tools/check_project_layout.py`。

| 目录 | 用途 |
| --- | --- |
| `Assets/_Project/Runtime/` | 游戏代码 |
| `Assets/_Project/Editor/` | 场景、资源构建器 |
| `Assets/_Project/Tests/` | EditMode / PlayMode 测试 |
| `Assets/_Project/Scenes/` | 当前试玩及构建、测试依赖场景 |
| `Assets/_Project/Art/` | 地图、角色、敌人和效果资源 |
| `gdd/` | 当前企划、美术、开发规范、排期与质量计划 |
| `docs/` | 文档总索引、开发接口、交接、验证、导出与历史原件 |
| `tools/` | 本地工具参考与维护说明 |
| `Vendor/` | 第三方 Unity 包 |

所有项目文件集中在 `E:\4122Game\4122_GroupProject`，外层仅保留该项目目录。材料分类和迁移记录见 [目录与归档规范](docs/目录与归档规范.md)。现行内容以 `gdd` 和 `docs` 索引为准；外部旧企划原件保存在 `docs/archive/original-planning/`，仅供追溯。仍被构建器或测试引用的技术场景和源资源保留。

协作流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。
