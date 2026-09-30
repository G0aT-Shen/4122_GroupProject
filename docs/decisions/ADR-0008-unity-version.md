# ADR-0008：继续使用 Unity 6000.6.2f1

> 开发记录署名：Shen Hanyang

- 状态：已采纳
- 日期：2026-09-23
- 决策负责人：项目主理/制作人、主程序
- 来源：现有工程、第一周设计与实施计划、第一周开发确认

## 背景

六周规划总结沿用了 `Unity 2022.3 LTS`，但团队现有工程已建立在 `Unity 6000.6.2f1`，并使用 Input System 1.20.0、URP 17.6.0 和 Test Framework 1.8.0。第一周已在该版本完成开发和验证。

## 决策

六周 Demo 继续使用 `Unity 6000.6.2f1`，不迁移或降级到 Unity 2022.3 LTS。本 ADR 在仓库实现与工程验收中覆盖六周规划总结的旧版本字段。

## 后果与验收

- 全体成员通过 Unity Hub 安装精确版本 `6000.6.2f1`。
- `ProjectSettings/ProjectVersion.txt` 是工程版本真源。
- 升级 Unity、URP 或 Input System 必须单独提出 ADR，并先在隔离分支完成打开、编译、测试和构建验证。
