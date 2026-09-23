# 第二周 San 与 UI Toolkit HUD 验证

- 时间：2026-09-23 21:18:11 +08:00（Asia/Shanghai）
- Unity：`6000.6.2f1`
- 场景：`Assets/_Project/Scenes/Week1Prototype.unity`

## 结果

- Unity 导入与编译后，EditMode `30 passed / 0 failed / 0 skipped`，最终运行 ID `7cdcbd16-2424-4609-a506-519e4050c82e`。测试覆盖 San 上下限、极值、事件载荷、展示模型、39/40/41 Boss 准入边界与 UXML 命名元素。
- Editor Play Mode：初始 San `100/100`；测试注入 `Environment -61` 后 HUD 显示 `SAN 39/100`，准入判定为 false；对玩家造成 2 点伤害后 HUD 显示 `HP 8/10`。
- 胜利与失败均显示居中状态卡片和 `PRESS R TO RESTART`。San 低于 40、生命偏低时数字使用警示色；HP/San 条按实际比例填充。
- 用于复验的敌人追击和接触伤害仅在 Play Mode 实例中关闭，场景资产仍保留原有行为。
- `Assets/Scenes/SampleScene.unity` 未修改。

## 画面证据

- [战斗中：HP 8/10，San 39/100](san-hud-playing.png)
- [胜利提示](san-hud-victory.png)
- [失败提示](san-hud-defeat.png)

## 当前边界

- `SanState.ChangeBy(amount, reason)` 已可由后续关卡事件或赐福调用；本轮未新增自动改变 San 的玩法来源，也未建设 Boss 房入口。
- Unity Test Runner 的 PlayMode 自动运行在 `SaveModifiedSceneTask` 初始化阶段报错并挂起；本轮没有 PlayMode 自动测试通过的结论，运行行为由 Editor Play Mode 直接检查和截图证明。
