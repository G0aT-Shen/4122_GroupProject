# 4122 小组项目

本项目是使用 Unity 开发的 2D 游戏原型，Unity 版本为 `6000.6.2f1`。

## 当前版本

仓库目前包含可直接试玩的「雾港低语 · 潮蚀教区」2.5D 房间切片，以及第一周单房间原型：

- 当前试玩主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`
- 游戏类型：基于 `Rigidbody2D` 的斜俯视房间战斗，使用 2:1 等距像素美术和二维碰撞
- 场景重建菜单：`Whisper > Levels > Build Drowned Port Previews`、`Whisper > Levels > Build Playable Drowned Port`
- 地图资源：`Assets/_Project/Art/Levels/DrownedPortL01_25D/`
- CA-01 与敌人资源：`Assets/_Project/Art/Sprites/chr_hushed_ca01/`、`Assets/_Project/Art/Sprites/drowned_port/`
- 详细交接文档：[docs/week1-prototype.md](docs/week1-prototype.md)
- 地图交付说明：[Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md](Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md)

## 新电脑首次运行与试玩

1. 从 GitHub 克隆本仓库，并通过 Unity Hub 安装 Unity `6000.6.2f1`。
2. 在 Unity Hub 中打开仓库根目录作为 Unity 工程。首次打开时保持联网，让 Unity Package Manager 下载注册表依赖，并等待脚本编译完成。
3. CSharp Console `2.4.1` 已随仓库包含在 `Vendor/com.zh1zh1.csharpconsole` 中，无需另行克隆相邻目录。
4. 打开场景 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，点击 Play 运行。

操作方式：

- 移动：`WASD` 或方向键
- 攻击：`J` 或鼠标左键
- 三段连击：连续按 `J` 或鼠标左键；攻击恢复阶段会缓存下一段输入
- 冲刺：`Space`，按移动方向位移并提供短暂无敌
- 技能：`Q`
- 调查/进入出口：`E`
- 出口选择：数字键 `1`-`9`；关闭选择：`Esc`
- 胜利或失败后重新开始：`R`

## 已实现的原型内容

### 当前可玩切片

- 入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八个独立房间，可按路线推进
- 每个房间使用分层地面、建筑、道具和前景贴图；地图导入设置为 PPU 16、Point、无压缩、无 Mip Maps
- 碰撞由房间逻辑 CSV 生成，障碍物按投影格中心和可见脚底放置，实体道具使用低矮菱形占地
- CA-01 使用高精度像素角色资源；溺亡者、钟卫和主教使用项目内同色板像素图，不再使用粉色原型方块
- 三段连击、技能、冲刺位移、冲刺无敌、命中停顿、击退、命中特效和屏幕冲击反馈
- 入口门、栈桥和平台前沿已按 2:1 斜俯视线校正；墙面、平台前沿和地面增加结构细节
- Boss 选项遵守清理普通房数量与 San 阈值条件

### 第一周基础能力

- 2D 玩家移动，对角输入归一化，并按角色脚底 Y 坐标排序
- 短距离攻击、攻击冷却和敌人图层筛选
- 生命值、伤害、死亡和失败处理
- 追击敌人和带间隔限制的接触伤害
- 斜角房间边界、前景与碰撞物分离、遮挡淡出和相机跟随
- 使用 UI Toolkit 制作的生命值与 San HUD、目标文字以及胜利/失败状态
- 可重复执行的编辑器场景构建器

San 数据和 `San >= 40` 的入场规则已经实现。通过玩法事件改变 San、Boss 房入口、Blessing 选择、随机地图、肢体系统和最终美术资源仍待后续开发。

## 验证记录

- Unity 脚本编译：无错误；最终控制台错误数为 `0`
- 战斗 PlayMode 测试：`10/10` 通过，覆盖连击缓存、冲刺位移/墙体停止、技能冷却、命中去重、受伤取消和正式 CA-01 动画
- EditMode 测试：`30/30` 通过
- MCP Play Mode 冒烟验证：已检查移动、房间边界、战斗、胜利、失败和接触伤害
- 编辑器 Play Mode：已检查 San/生命值 HUD 更新以及胜利和失败界面
- 可玩场景保持为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，验证后退出 Play Mode
- 截图证据：[入口房](docs/evidence/drowned-port-playable/playable-entry-refined.png)、[战斗房](docs/evidence/drowned-port-playable/playable-combat-refined.png)
- 原始场景 `Assets/Scenes/SampleScene.unity` 保持未修改

## 项目目录

```text
Assets/_Project/Runtime/     游戏运行时代码
Assets/_Project/Editor/      原型、战斗和雾港地图构建器
Assets/_Project/Tests/       EditMode 与 PlayMode 测试
Assets/_Project/Scenes/      第一周原型、战斗样板和雾港可玩场景
Assets/_Project/Art/         房间分层贴图、角色与敌人像素资源
Assets/_Project/UI/          共享主题、Panel Settings 和 HUD 的 UXML/USS 文件
Vendor/                      随仓库提供的第三方 Unity 包
docs/                        团队交接和开发规划文档
```

## 项目决策与协作文档

- [核心流程](docs/core-flow.md)
- [六周范围冻结](docs/scope-freeze.md)
- [架构决策记录](docs/decisions/README.md)
- [贡献与 Git 协作流程](CONTRIBUTING.md)
- [第一周验收证据](docs/evidence/week1/verification.md)
- [第一周进展报告](docs/reports/week1.md)
- [第二周 Input Actions 迁移验证](docs/evidence/week2/input-actions-verification.md)
- [第二周 San 与 UI Toolkit HUD 验证](docs/evidence/week2/san-ui-verification.md)
