# 第一周验收证据

- 验证日期：2026-09-23
- Unity：`6000.6.2f1`
- 场景：`Assets/_Project/Scenes/Week1Prototype.unity`
- 验证分支：`codex/week1-acceptance-follow-up`

## 自动化结果

- EditMode：`14/14` 通过，0 失败，0 跳过。
- NUnit XML：[editmode-results.xml](editmode-results.xml)
- XML SHA-256：`DA206C96A5FFB89079BAF9632E2A7F1FDABCD0EB1610768FE1002BE4A598C3CB`
- 新增保护：`Health.Changed` 发布当前/最大生命值；首个胜负结果不可被后续死亡事件覆盖。

## 视觉证据

- Game View：[week1-prototype.png](week1-prototype.png)
- 分辨率：`2560x1440`
- PNG SHA-256：`02A446D463EB3F1274D7AF218070D66CF36E7684E813BBDB1B3C0E62377827BF`
- 可见内容：四面房间边界、左上 HUD、玩家、金色朝向标记和敌人。

该截图由第一周 MCP Play Mode 验收产生，本次跟进已核对文件内容并原样归档。最终测试 XML 则由本次跟进在隔离 worktree 中重新运行 Unity Test Runner 生成。

## 已关闭的验收问题

- 七项范围冲突和 Unity 版本已写入 `docs/decisions/`。
- 核心流程、范围冻结和 Git/Unity 协作规范已入库。
- `Health.Changed` 契约已有回归测试。
- `PrototypeSession` 采用首个终局结果，避免同帧双死覆盖。
- 设计文档已与当前 `ContactDamage`、`OnGUI` 和序列化玩家引用实现对齐。
- 模板名解决方案 `My project.slnx` 已从版本库移除。

## 已知限制

KitWright MCP 的瞬时按键注入无法稳定驱动 Input System 的 `wasPressedThisFrame`。移动、攻击逻辑、胜负状态和场景重载已有自动化或 MCP 证据，但 `J`/鼠标左键攻击和 `R` 重启仍建议在 Unity Game View 由一名非作者成员手动复验。
