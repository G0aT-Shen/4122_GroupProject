# 雾港低语 · 4122 小组项目

> 开发记录署名：Shen Hanyang

Unity `6000.6.2f1` 的 2D 斜俯视房间战斗项目。当前以八种房间模板呈现种子房图首片；原 CA-01 已使用撬棍动作与免费战斗特效，18 条赐福触发已连接；潮蚀庭院已补充清晰底图、前景遮挡、碰撞、互动、动态水面与灯火反馈。完整六周 Demo 仍在开发。阅读入口：[当前项目基线](docs/current-baseline.md) · [现行文档索引](docs/README.md) · [开发交接](docs/handoffs/DEVELOPMENT.md)。

核对日期：2026-10-03。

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
| 主动赐福：破雾 / 献祭 | Z / X |
| 调查、出口 | E |
| 选择赐福 / 下一房；关闭选择 | 1–3 / 1–9；Esc |
| 胜负后同 seed 重开 | R |
| 联调面板（编辑器/开发构建） | F8 |

## 当前内容

- 八种房间模板；从潮蚀庭院开始，主路径包含 5–6 个普通房、休整房和可汇合分支，已清普通房可回溯。
- 入口第一次、每次普通/精英/Boss 战斗结束各领取一次赐福；先抽神明，再从该神明抽三个不同候选。18 条配置已录入，三神可共存，已持有神明权重乘 1.5（每神一次）。取消重开保持候选，回溯不重复领奖。
- 入口使用 1280×820 组合图和独立锐化底图；增加前景遮挡切片、低速水波、灯焰与稳定暖光，相机按地图范围适配窗口。
- 入口墙沿、21 处实体底座、两处门位和出生点统一记录在 `entrance_room.json`；其余七房使用分层贴图与碰撞 CSV。
- CA-01 保持原角色外观，以 CC0 动作测量适配三段撬棍攻击；前 / 后 / 侧及左侧镜像共 30 clips / 339 帧。普攻、冲刺、技能、受击和命中有特效反馈。
- 庭院包含门口状态提示、21 处碰撞细节、可调查道具，以及 HP / San 状态栏、较清晰的中文字体和近处交互提示。
- 18 条赐福按描述接入点燃、溅射、暴击、吸血、护盾、闪避减伤、潜行、免死、连击强化与击杀回稳等触发。Z 破雾、X 献祭。
- 生命、San、实际受击、精英击杀、休整和末路回稳，Boss 选项按已清普通房数和绝对 `San >= 40` 判断。
- 当前 Unity 资源为环境 PPU 16、CA-01 PPU 48、三种敌人 PPU 24；统一 PPU 48 的目标规范与高精度 AI 起稿提示已更新，地图和敌人旧 PNG 尚待美术重制接入。

破雾已接入 San 回复和显形对象接口；当前底图画入的雾与隐藏敌人内容仍需拆层制作。其余七房仍为 ENV-PROTOTYPE；完整赐福平衡、地图候选策略、义肢、五种小怪、正式三阶段 Boss、局外存档与菜单结算仍待完成。实现规则见 [赐福与素材接入](docs/development/免费角色与赐福特效.md) 和 [房图与赐福接口](docs/development/房图与赐福接口.md)，其他成员工作见 [本周交接清单](docs/handoffs/2026-10-05至2026-10-11-协作交接清单.md)。正式环境质量以 [Art Bible](gdd/design/art/像素美术与UI风格圣经.md) ENV-01 至 ENV-06 为准。

![入口当前画面](docs/evidence/screenshots/entrance-fullscreen-gameview.png)

## 验证与重建

自动测试历史结果与本轮验证范围见 [当前验证记录](docs/evidence/current/README.md)；庭院画面记录见 [庭院完善记录](docs/evidence/current/courtyard-polish-review.md)，赐福与动作记录见 [免费素材接入](docs/development/免费角色与赐福特效.md)。本轮赐福改动没有重跑自动测试。

重建菜单：`Whisper > Levels > Build Entrance Room`、`Build Drowned Port Previews`、`Build Playable Drowned Port`。资源格式见 [地图交付说明](Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md)。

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
