# Development Record

最后更新：`2026-09-29`（Asia/Shanghai）

## 当前基线

- 工程：`E:/4122Game/4122_GroupProject`
- Unity：`6000.6.2f1`
- 分支：`main`
- C1 合并提交：`daf83f4`
- C1 清理提交：`9a8a3e1`

## 当前基线（2026-09-29）

- 当前试玩入口是 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，不是早期周原型场景。
- 当前可玩内容是八个固定雾港房间的 2.5D 切片；完整随机种子地图、18 条赐福、义肢成长、五种小怪阵容、正式三阶段 Boss 和局外存档仍是规划目标。
- 美术规格已经按实际资源收口：环境 PPU 16；CA-01 为 96×128 造型基准 / 256×160 动作画布 / PPU 48；当前 `drowned`、`keeper`、`bishop` 为 40×56 / PPU 24；全部使用 Point、无压缩、关闭 Mip Maps、Clamp。
- 当前美术基线唯一真源为 `gdd/design/art/像素美术与UI风格圣经.md`，实现与规划边界见 `docs/current-baseline.md`。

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

### 第二周 · San 与 UI Toolkit HUD

- 完成时间：`2026-09-23 21:18:11 +08:00`。
- 新增 `SanState`：独立于生命值，默认 `100/100`，变化按 `0..Maximum` 截断，并以 `SanChanged` 发布变化前后值、上限与原因。`SanDisplayModel` 专门订阅这一事件。
- 新增 `BossSanGate`，以 `San >= 40` 判定准入；测试覆盖 39/40/41。当前雾港切片已接入固定房间出口的 Boss 选项规则。
- 用 UXML、USS、项目级 `PanelSettings` 和 `UIDocument` 替换正式场景中的 `PrototypeHud.OnGUI()`；生命、San、目标、胜负与重开提示由显式控制器更新。
- 根据实机画面加大状态面板与终局卡片，提高 HP/San 条对比度；San 低于 40 和低生命值突出显示。移除旧 `PrototypeHud` 脚本。
- 正式场景已重建；EditMode `30/30` 通过。Play Mode 验证 `HP 8/10`、`SAN 39/100`、胜负遮罩与居中提示，并保存三张截图。
- 运行时 San 变化通过 `ChangeBy(amount, reason)` 接入当前雾港房间事件；完整赐福、受击、崩溃恢复和随机地图来源仍未实现。Unity Test Runner 的 PlayMode 自动运行卡在测试初始化，改以 Editor Play Mode 逐项核验，未将其计为自动通过。
- 证据：`docs/evidence/week2/san-ui-verification.md`。

### 今日 · 雾港可玩切片、地图精修与战斗手感

- 完成时间：`2026-09-28`。
- 将八个 2.5D 房间接入 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`，支持入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 路线推进。
- 修正地图碰撞：障碍物从贴图格角点改为投影格中心，使用贴合可见占地的低矮菱形碰撞；补齐入口木箱、石台及其他实体道具的阻挡格，验证所有出口仍可达。
- 精修雾港视觉：校正门框、栈桥和平台前沿的 2:1 斜俯视线，增加地面磨损、墙面砌缝、平台结构和栏杆细节；房间贴图统一使用 Point、PPU 16、无压缩、无 Mip Maps。
- 制作并接入 `drowned`、`keeper`、`bishop` 三种敌人像素图，使用同一项目色板与脚底枢轴，替换战斗房中的粉色原型占位图。
- 升级 CA-01 战斗：三段连击、前段输入缓存、技能独立冷却、冲刺实际位移与墙体停止、冲刺无敌、攻击移动加速/减速、击退和命中停顿反馈。
- 新增战斗回归用例 `PressDuringWindupCarriesIntoNextComboStep`，最终 Combat PlayMode 为 `10/10` 通过；Unity 最终控制台 `0 error / 0 warning`，场景保持在 Playable 且已退出 Play Mode。
- 验证证据：`docs/evidence/drowned-port-playable/`、`docs/evidence/week2/combat-upgrade-verification.md`、`docs/evidence/week2/boss-entry-verification.md`。

### 2026-09-29 · 入口房全屏适配

- 将入口房替换为裁切适配后的 `1600×900` 组合图 `rooms/entrance_harbor.png`，由 `Build Entrance Room` 重建入口 prefab；Playable 场景仍以八房路线作为试玩入口。
- 入口房使用全屏正交相机显示组合图，并按画面比例和安全区定位 HUD；状态区、出口提示和操作说明在 `2560×1440` Game View 下完整可见。
- 入口房不再读取旧分层 CSV：`entrance_room.json` 记录可走边界、两处货箱占地、前后门位置和玩家落点，运行时生成边界、障碍多边形及门触发框。
- 后门触发可打开通往战斗房的出口选择；验证了玩家出生点和前门触发框不会误判为后门，角色位置在验证后恢复。
- 清理已弃用的入口分层 PNG、碰撞参考图、门位引导图与入口碰撞 CSV。其余七房的分层贴图和 CSV 保留。
- 当前入口图仍是单层画面，角色与墙体之间没有独立前景遮挡；其余七房仍为 `ENV-PROTOTYPE`，正式环境目标继续以 Art Bible 为准。
- 实机截图：`outputs/entrance-fullscreen-gameview.png`；地图交付说明：`Assets/_Project/Art/Levels/DrownedPortL01_25D/README.md`。

## 当前未完成

1. 将固定八房切片继续扩展为规划中的可复现随机房间图，并补齐完整推进界面。
2. 接入 18 条赐福、三类义肢分支、完整敌人阵容、三阶段 Boss 和局外 JSON 存档。
3. 在完整流程接入后补齐正式 San 反馈、音频、设置和发布前回归证据。
