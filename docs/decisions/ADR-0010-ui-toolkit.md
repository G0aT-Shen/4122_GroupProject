# ADR-0010：正式运行时 UI 采用 UI Toolkit

> 开发记录署名：Shen Hanyang

- 状态：已采纳
- 日期：2026-09-23
- 决策负责人：R1 / 项目主理、R5 / UI
- 来源：第二周前置闸 C3-D2

## 背景

第一周 HUD 使用 `PrototypeHud.OnGUI()`，适合快速技术验证，但不适合作为可维护的运行时界面。第二周将加入 San 展示，必须在扩展 HUD 前冻结正式 UI 技术栈。

## 决策

正式运行时 HUD、菜单和状态界面采用 UI Toolkit（UXML + USS + `UIDocument`）。现有 `PrototypeHud` 明确为临时验收界面，不再增加 San、赐福或正式菜单功能。

## 后果与验收

- 新 UI 必须复用项目级 `PanelSettings` 与共享样式变量。
- 业务状态通过显式绑定层更新 UI，不由 UXML/USS 读取玩法组件。
- 第一周 `OnGUI` HUD 可保留到替代界面完成，但不得成为新功能依赖。
- UI Toolkit HUD 覆盖第一周生命、目标、胜负和重开提示后，删除 `PrototypeHud`。
