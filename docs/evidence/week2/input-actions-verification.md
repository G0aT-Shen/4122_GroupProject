# 第二周输入迁移验证

- 日期：2026-09-23（Asia/Shanghai）
- Unity：`6000.6.2f1`
- 分支：`main`
- 输入资产：`Assets/_Project/Input/WhisperActions.inputactions`

## 自动验证

- Unity 脚本编译通过。第一次编译发现 `Whisper.Editor.asmdef` 缺少 `Unity.InputSystem` 引用；补齐后完成程序集重载。
- EditMode 最终 `23 passed / 0 failed / 0 skipped`；运行 ID `021072fb-d43b-425d-8a7b-950dd7758802`。本轮结果见 [input-actions-results.json](input-actions-results.json)。
- 正式场景的 `PrototypeInput.actions` 指向 `WhisperActions`，`PrototypeSession.playerInput` 指向玩家。独立伪 3D 样板也使用同一输入资产。
- Play Mode 输入注入：`W+D` 输出 `(0.71, 0.71)`；左键令 `Gameplay/Attack` 触发；胜利后 `Gameplay` 关闭、`UI` 启用；终局 UI 中左键不触发攻击，`R` 触发 `UI/Restart`。
- 输入注入前先禁用敌人追击与接触伤害，以免样板自动进入失败状态。这只修改 Play Mode 实例，不保存到场景。

## 人工复验

- 用户在本轮迁移后确认 `WASD` 移动正常、`R` 重开正常。
- 鼠标左键的 Action 触发已有 Play Mode 注入证据；本轮未收到鼠标左键的人工复验结果。

## 范围

- 仍使用二维物理与原有战斗规则。
- `Assets/Scenes/SampleScene.unity` 未修改。
