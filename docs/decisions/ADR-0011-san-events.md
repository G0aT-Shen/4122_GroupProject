# ADR-0011：San 使用独立变更事件

> 开发记录署名：Shen Hanyang

- 状态：已采纳
- 日期：2026-09-23
- 决策负责人：R3 / 系统程序
- 来源：第二周前置闸 C3-D3

## 背景

`Health.Changed(int current, int maximum)` 的领域语义是生命值。San 虽然也有当前值和范围，但变化来源、阈值、订阅者与生命系统不同。复用生命事件会让 HUD 和规则代码依赖错误的领域对象。

## 决策

San 系统提供专用的 `SanChanged` 事件或等价服务契约，不复用 `Health.Changed`，也不把 San 状态塞入 `Health`。

## 后果与验收

- San 数据对象拥有自己的范围校验、变化原因和事件发布。
- Boss 准入只读取 ADR-0001 定义的 `San >= 40` 规则，不订阅生命事件推断 San。
- HUD 通过 San 专用展示模型订阅变化，生命条继续只订阅 `Health.Changed`。
- San 单元测试必须覆盖上下限、事件载荷和 39/40/41 准入边界。
