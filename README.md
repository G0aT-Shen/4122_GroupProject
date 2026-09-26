# 4122 小组项目

本项目是使用 Unity 开发的 2D 游戏原型，Unity 版本为 `6000.6.2f1`。

## 当前版本

仓库目前包含第一周可玩的原型：

- 主场景：`Assets/_Project/Scenes/Week1Prototype.unity`
- 游戏类型：基于 2D 物理的单房间战斗，采用伪 3D 斜俯视画面
- 场景重建菜单：`Whisper > Build Week 1 Prototype`
- 详细交接文档：[docs/week1-prototype.md](docs/week1-prototype.md)

## 新电脑首次运行与试玩

1. 从 GitHub 克隆本仓库，并通过 Unity Hub 安装 Unity `6000.6.2f1`。
2. 在 Unity Hub 中打开仓库根目录作为 Unity 工程。首次打开时保持联网，让 Unity Package Manager 下载注册表依赖，并等待脚本编译完成。
3. CSharp Console `2.4.1` 已随仓库包含在 `Vendor/com.zh1zh1.csharpconsole` 中，无需另行克隆相邻目录。
4. 打开场景 `Assets/_Project/Scenes/Week1Prototype.unity`，点击 Play 运行。

操作方式：

- 移动：`WASD` 或方向键
- 攻击：`J` 或鼠标左键
- 胜利或失败后重新开始：`R`

## 已实现的原型内容

- 2D 玩家移动，对角输入归一化，并按角色脚底 Y 坐标排序
- 短距离攻击、攻击冷却和敌人图层筛选
- 生命值、伤害、死亡和失败处理
- 追击敌人和带间隔限制的接触伤害
- 斜角房间边界、前景与碰撞物分离、遮挡淡出和相机跟随
- 使用 UI Toolkit 制作的生命值与 San HUD、目标文字以及胜利/失败状态
- 可重复执行的编辑器场景构建器

San 数据和 `San >= 40` 的入场规则已经实现。通过玩法事件改变 San、Boss 房入口、Blessing 选择、随机地图、肢体系统和最终美术资源仍待后续开发。

## 验证记录

- Unity 脚本编译：无错误和警告
- EditMode 测试：`30/30` 通过
- MCP Play Mode 冒烟验证：已检查移动、房间边界、战斗、胜利、失败和接触伤害
- 编辑器 Play Mode：已检查 San/生命值 HUD 更新以及胜利和失败界面
- 原始场景 `Assets/Scenes/SampleScene.unity` 保持未修改

## 项目目录

```text
Assets/_Project/Runtime/     游戏运行时代码
Assets/_Project/Editor/      第一周原型和伪 3D 技术样板的场景构建器
Assets/_Project/Tests/       EditMode 测试
Assets/_Project/Scenes/      可玩的原型场景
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
