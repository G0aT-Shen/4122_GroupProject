# Development Record

最后更新：`2026-09-23 20:25:13 +08:00`（Asia/Shanghai）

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
- 自动输入注入仍无法稳定驱动真实 `Keyboard.current`，但用户已在 Unity Game View 人工确认 `WASD` 移动正常、鼠标左键攻击有效、`R` 可重开；Play Mode 最终为 `7/7` 通过。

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

### C3 · 技术决策与伪 3D 样板

- 完成时间：`2026-09-23 18:45:07 +08:00`。
- 新增 ADR-0009~0012：正式输入采用 Input Actions；正式 UI 采用 UI Toolkit；San 使用独立 `SanChanged` 契约；地图采用二维物理的斜俯视伪 3D。
- 新增独立场景 `Assets/_Project/Scenes/Pseudo3DTechPrototype.unity`，先验证菱形地面、斜角墙面、高物件碰撞底座/前景美术拆分、脚底 Y 排序和前景淡出。
- 新增 `YSortRenderer`：运行证据为 `rear=840 < player=1119 < front=1280`。
- 新增 `ForegroundOccluder2D`：遮挡时前景透明度降至 `0.30`，离开后恢复。
- 技术样板验证通过后，共享 `Pseudo3DRoomBuilder` 已迁入 `Week1PrototypeBuilder`，正式场景继续使用 `Rigidbody2D`、`Collider2D` 和原有战斗逻辑。
- 正式场景 Play Mode 冒烟：`Playing` 初始化正常；玩家/敌人二维刚体与 HUD 存在；斜角边界为 5 点闭合轮廓；三次攻击后敌人 HP 为 0、状态进入 `Victory`；脚本模拟 100 个物理步后玩家被东侧边界阻挡在 `x=7.31`。
- EditMode 最终为 `21/21` 通过，0 失败，0 跳过；新增测试覆盖 Y 排序、遮挡透明度与房间结构。
- `Assets/Scenes/SampleScene.unity` 未修改。

### 第二周 · 输入迁移

- 完成时间：`2026-09-23 20:25:13 +08:00`。
- 新建 `WhisperActions.inputactions`：`Gameplay/Move` 保留 WASD、方向键和左摇杆；`Gameplay/Attack` 保留 J 与鼠标左键；`UI/Restart` 绑定 R。
- 新建 `PrototypeInput` 管理运行时动作实例。正式场景胜负确定后切换到 UI Action Map，使鼠标点击不再触发攻击；重开从 UI Action 读取。
- `PlayerController`、`PlayerAttack`、`PrototypeSession` 已移除键盘/鼠标设备直读；正式地图和独立技术样板已重建并绑定输入资产。
- Unity 编译通过，EditMode `23/23` 通过。Play Mode 注入验证：`W+D = (0.71, 0.71)`、左键攻击 Action 有效、终局 UI 关闭攻击且 R 动作有效。
- 用户在本轮确认 WASD 移动和 R 重开正常；鼠标左键已做自动注入验证。
- 证据：`docs/evidence/week2/input-actions-verification.md`。

## 下一步

1. 按 ADR-0010/0011 实现 San 数据、独立事件与 UI Toolkit HUD，不再扩展 `PrototypeHud.OnGUI()`。
