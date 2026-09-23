# Development Record

最后更新：`2026-09-23 18:01:46 +08:00`（Asia/Shanghai）

## 当前基线

- 工程：`E:/4122Game/4122_GroupProject`
- Unity：`6000.6.2f1`
- 分支：`main`
- C1 合并提交：`daf83f4`
- C1 清理提交：`9a8a3e1`

## 本次完成内容

### C1 · 第一周整改合并

- 保留并提交本地 Codex / KitWright 忽略规则。
- 忽略 Unity 生成的 `*.slnx` 与 `ProjectSettings/SceneTemplateSettings.json`。
- 将 `codex/week1-acceptance-follow-up` 的 4 个提交以 `--no-ff` 合入 `main`。
- 核对 ADR-0001~0008、核心流程、范围冻结、协作规范、第一周证据和测试源码。
- 确认 `San >= 40` 为唯一 Boss 准入阈值。
- 确认 `My project.slnx` 已删除，`SampleScene.unity` 未改动。

### C2 · L3 运行基线

- Unity 刷新编译完成，Console 最终为 0 error / 0 warning。
- EditMode 最终为 `15 passed / 0 failed / 0 skipped`。
- 生成新的本轮测试 XML、胜利截图与失败状态截图，未覆盖第一周历史证据。
- Play Mode 验证了刚体启用、初始 Playing 状态、墙体碰撞、对角速度归一化、攻击胜利、接触伤害间隔、失败锁定和场景重载。
- 输入注入无法稳定驱动真实 `Keyboard.current`；`WASD`、`J`/鼠标左键和 `R` 的真实按键路径仍需非作者手动复验，当前标记为 `flaky / L4`。

### P1-1 · 失败后敌人滑行

- 运行复现：组件禁用后仍保留 `2.250` 速度，5 个固定步移动 `0.225`。
- 修复：在 `EnemyChaser.OnDisable()` 中清零 `Rigidbody2D.linearVelocity`。
- 新增回归测试：`EnemyChaserTests.OnDisableStopsResidualVelocity`。
- 修复后复验：禁用后速度为 0，5 个固定步位移为 0。

## 证据

- `docs/evidence/week1/editmode-results-rerun.xml`
- `docs/evidence/week1/c2-victory.png`
- `docs/evidence/week1/c2-p1-1-fixed.png`
- `docs/evidence/week1/verification.md`

## 已确认的地图方向

后续地图采用《哈迪斯》式斜俯视伪 3D 表现，但不迁移为真正的 3D 玩法：

- 保留 `Rigidbody2D`、`Collider2D` 与二维战斗平面。
- 使用正交相机、斜俯视/等距素材、脚底 Y 排序和前景遮挡营造纵深。
- 墙体和高物件拆分碰撞底座与视觉前景。
- 不在当前阶段引入 3D Rigidbody、CharacterController、多层寻路或真实跳跃。

## 下一步

1. 由一名非作者成员在 Unity Game View 手动复验 `WASD`、`J`/鼠标左键和 `R`。
2. 完成 C3：输入架构、UI 技术栈和 San 事件接入点决策。
3. 在独立技术样板中验证伪 3D 房间、美术遮挡和 Y 排序，再迁移正式地图。
