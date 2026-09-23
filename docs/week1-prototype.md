# 第一周 Unity 原型交接

## 工程与入口

- Unity 版本：`6000.6.2f1`
- 原型场景：`Assets/_Project/Scenes/Week1Prototype.unity`
- 伪 3D 技术样板：`Assets/_Project/Scenes/Pseudo3DTechPrototype.unity`
- 菜单重建入口：`Whisper > Build Week 1 Prototype`
- 技术样板重建入口：`Whisper > Build Pseudo 3D Tech Prototype`
- 输入资产：`Assets/_Project/Input/WhisperActions.inputactions`
- 当前 HUD：`Assets/_Project/UI/Hud/PrototypeHud.uxml`，共用 `Assets/_Project/UI/PanelSettings.asset`
- 场景已加入 Build Settings；原有 `Assets/Scenes/SampleScene.unity` 未修改。

打开原型场景后进入 Play Mode 即可试玩。

## 操作

- 移动：`WASD` 或方向键
- 近战攻击：`J` 或鼠标左键
- 胜利或失败后重启：`R`

## 第一周完成范围

- 斜俯视伪 3D 画面中的二维八方向移动，对角输入归一化，最大速度保持一致。
- 面向指示器与玩家跟随相机。
- 短距离圆形范围攻击、攻击冷却与敌人层筛选。
- 通用生命值、伤害、治疗和死亡事件。
- 单个追击敌人、带间隔限制的接触伤害。
- 一间带斜角边界、脚底 Y 排序、前景淡出和高物件底座碰撞的固定测试房间。
- 左上角生命值、操作与目标 HUD。
- 胜利、失败、控制锁定及 `R` 键重启流程。
- 幂等场景构建器，可重复覆盖生成原型场景。

## 验收结果

- Unity 脚本编译通过，无编译错误。
- 当前 EditMode 测试共 `30` 项；新增输入、San 边界与事件、UI 资源导入验证。
- MCP Play Mode 已验证：移动速度、房间边界、三次近战攻击击败敌人、胜利状态、接触伤害和失败状态。
- 最终截图与测试结果已归档到 `docs/evidence/week1/`。
- KitWright 的 `capture_game_view` 在 Unity 6.6 下会产生 RenderTexture 捕获异常；验收截图改为通过 MCP 调用 Unity 原生 `ScreenCapture`，不影响游戏运行。

## 第二周进展与交接

已完成 San 数据、独立事件与 UI Toolkit HUD；玩法中尚无自动触发的 San 变化来源。后续仍需：

- 为关卡事件和赐福接入 San 变化来源；将现有 `San >= 40` 规则接到 Boss 房入口。
- Blessing 数据结构、候选生成与选择界面。
- 随机地图、肢体系统及正式美术资源。

按 ADR-0009~0011，输入已迁移到 Input Actions，正式 HUD 使用 UI Toolkit，San 通过独立 `SanChanged` 事件更新。第一周临时 `OnGUI` HUD 已删除。

第一周后的实现以 `docs/core-flow.md`、`docs/scope-freeze.md` 和 `docs/decisions/` 为范围与技术决策依据。
