# ADR-0009：输入收敛到 Input Actions 资产

> 开发记录署名：Shen Hanyang

- 状态：已采纳
- 日期：2026-09-23
- 决策负责人：R2 / 主程序
- 来源：第二周前置闸 C3-D1

## 背景

第一周原型由 `PlayerController`、`PlayerAttack` 和 `PrototypeSession` 直接读取 `Keyboard.current` / `Mouse.current`。这种写法能快速验证原型，但无法统一处理 Gameplay 与 UI 输入上下文，也不利于手柄、重绑定和自动化输入验证。

## 决策

第二周起采用 `.inputactions` 资产作为正式输入真源，至少拆分 `Gameplay` 与 `UI` Action Map。现有设备直读仅作为第一周原型兼容代码，不再扩展新功能，并在对应系统迁移完成后删除。

## 后果与验收

- 移动、攻击、重开等动作必须通过命名 Action 暴露，不由业务代码绑定具体按键。
- 打开 UI 时切换 Action Map，避免点击 UI 同时触发攻击。
- 迁移期间 `Active Input Handling` 保持兼容当前原型；删除最后一处设备直读后再收紧设置。
- 输入迁移必须保留现有 `WASD`、鼠标左键和 `R` 行为，并补对应验证。
