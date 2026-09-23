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

KitWright MCP 的瞬时按键注入无法稳定驱动 Input System 的 `wasPressedThisFrame`，因此自动输入证据仍标记为工具链限制。该限制不再阻塞验收：用户已于 `2026-09-23 18:11:51 +08:00` 在 Unity Game View 人工确认 `WASD` 移动正常、鼠标左键攻击有效、`R` 可以重开。

## C2 · main 运行基线复验

- 验证时间：`2026-09-23 18:01:46 +08:00`
- 验证分支：`main`（开始时 HEAD `daf83f4`）
- Unity：`6000.6.2f1`
- 场景：`Assets/_Project/Scenes/Week1Prototype.unity`
- 编译：通过；编辑器完成刷新并进入 `ready`，本轮代次最终为 5；Console 为 0 error / 0 warning。
- EditMode：修复前 `14/14`；补 `P1-1` 回归用例后最终 `15/15`，0 失败，0 跳过。
- 最终测试运行 ID：`48deebd2-9d46-4677-9c00-feab04acde01`（原生 XML 归档运行）。
- 最终 XML：[editmode-results-rerun.xml](editmode-results-rerun.xml)
- XML SHA-256：`30741BE0AE77A8E48C81E7417622C748840823D52B42840C4EDB3127DF2F9FE8`

### Play Mode 结果

- 初始状态：Player / Drowned 的 `Rigidbody2D` 均启用，`PrototypeSession.State == Playing`。
- 移动与墙体：刚体从 `x=7.25` 向右运动后停在 `x=8.399`，未穿过东墙；对角归一化速度为 `5.000`，等于配置速度。
- 胜利：三次 `PlayerAttack.TryAttack` 将 Drowned 从 6 HP 降为 0，状态进入 `Victory`；敌人失活，追击与接触伤害关闭，后续攻击被锁定。
- 接触伤害：在上千个物理帧跨度内按 `0.75s` 门控扣血，未出现逐帧伤害。
- 失败：公开 `Health.ApplyDamage(Max)` 触发 `Defeat`，玩家与敌人控制锁定。
- 场景重载：直接调用项目相同的 `SceneManager.LoadScene` 路径后恢复 `Playing` 与满血。
- 人工输入复验：用户在 Unity Game View 确认 `WASD` 移动正常、鼠标左键攻击有效、`R` 可重开。
- Play Mode 最终结论：`7/7` 通过；自动输入工具仍不稳定，但已由真实人工输入证据补齐。

### P1-1 复现与关闭

- 修复前：追击速度 `2.250`；进入 `Defeat` 后 `EnemyChaser.enabled == false`，但速度仍为 `2.250`；5 个固定步后继续移动 `0.225`。结论：运行缺陷 L3，已复现。
- 修复：`EnemyChaser.OnDisable()` 保证 `Rigidbody2D.linearVelocity = Vector2.zero`，并兼容 `_body` 尚未缓存的生命周期边界。
- 回归测试：`EnemyChaserTests.OnDisableStopsResidualVelocity`。
- 修复后：失败前速度 `2.250`；禁用后立即为 `0.000`；5 个固定步后速度与位移均为 `0.000`。

### 本轮视觉证据

- 胜利画面：[c2-victory.png](c2-victory.png)，`2560x1440`，SHA-256 `3184AC77B64A70544C8CF0208AD7E467F53BD94CF18AA4323F1802F2704F1C83`。
- P1-1 修复后失败画面：[c2-p1-1-fixed.png](c2-p1-1-fixed.png)，`2560x1440`，SHA-256 `ADC23317701C5A999A093F5D8654DD06A7BFA614BF1A6C594F157FAD4B8AE814`。
- 两张图片均已人工检查，可见对应终局 HUD，非空白截图。

## C3 · 伪 3D 技术样板与正式地图迁移

- 验证时间：`2026-09-23 18:45:07 +08:00`
- Unity：`6000.6.2f1`
- 独立样板：`Assets/_Project/Scenes/Pseudo3DTechPrototype.unity`
- 正式场景：`Assets/_Project/Scenes/Week1Prototype.unity`
- EditMode：`21/21` 通过，0 失败，0 跳过；最终运行 ID `1416a1fb-241e-412c-8d88-9b5482bba3f7`。
- 结果记录：[c3-editmode-results.json](c3-editmode-results.json)，SHA-256 `494227AB7DE8F004F7990EC7DFA3BA21E2DE5DCD6157410C0195469AAD000367`。

### 独立样板验证

- 房间层级共 29 个对象，包含菱形地面、斜角后墙、4 个拆分为碰撞底座/前景美术的高柱和 5 点 `EdgeCollider2D` 房间边界。
- Y 排序运行值：后方角色 `840`、玩家 `1119`、前方角色 `1280`，满足后方 < 玩家 < 前方。
- 遮挡验证：玩家移入左前柱遮挡区后，前景美术透明度为 `0.30`；碰撞底座仍为独立 `CircleCollider2D`。
- 全景：[c3-pseudo3d-tech-prototype.png](c3-pseudo3d-tech-prototype.png)，`2560x1440`，SHA-256 `3B8E7B9455635CD6670A54192E3155435A7ADFEBDD933CEB9666E9EF6B668893`。
- 遮挡：[c3-pseudo3d-occlusion.png](c3-pseudo3d-occlusion.png)，`1920x1080`，SHA-256 `732A15AB35667CC5006095FE3253147EC012A1D446874CD85FA2280FAE9DD1BA`。

### 正式地图回归

- 共享房间构建逻辑迁移到 `Week1PrototypeBuilder`，玩家与敌人继续使用二维刚体并增加脚底排序。
- 初始化：`PrototypeSession.State == Playing`；玩家/敌人 `Rigidbody2D`、5 点边界、HUD 和排序组均存在。
- 战斗：三次 `PlayerAttack.TryAttack` 后敌人 HP 为 0，状态为 `Victory`，敌人失活。
- 边界：脚本模式模拟 100 个 0.02 秒物理步，玩家向东移动后停在 `x=7.31`、速度归零，未穿出斜角边界。
- 正式场景：[c3-week1-pseudo3d.png](c3-week1-pseudo3d.png)，`1920x1080`，SHA-256 `31A03C2064C9723A8C9CA3A8FE266C0328280D853C8D9661EB8D80855E1E225A`。
- `Assets/Scenes/SampleScene.unity` 未修改。
