# Unity 技术架构与 ADR ——《雾港低语》垂直切片

> 开发记录署名：Shen Hanyang

> 文档编号：ENG-01 ｜ 阶段：六周 Demo 目标架构 ｜ 引擎：Unity 6000.6.2f1（URP 2D）｜ 美术目标：主角、敌人、地图视觉资源统一 PPU 48；环境 16×16 为逻辑网格
> 适用对象：学生团队 6 人（程序 2–3 人），先跑通垂直切片。
> 修订：2026-10-01 —— 按 ADR-0016 与 Art Bible v1.8 确立游戏内主角、敌人与地图视觉资源 PPU 48 的统一目标；现有敌人和环境贴图及 Unity 导入设置仍待高精度资源替换后迁移，环境 16×16 继续作为逻辑坐标网格。

## 当前实现与目标架构的边界

2026-10-20地图增量：入口后正常路线6–8房（含特殊房，不计入口与Boss），保留3房后San≥40提前Boss及单向推进。原入口与首战沉水广场保留，11套PPU48新增环境已接入独立JSON多边形碰撞、门位、交互、遮挡及`RoomNavigation2D`敌人绕障寻路；运行目录为原8项兼容引用加11项新增引用。以下描述保留较早架构边界，当前实现与验证见[项目基线](../docs/current-baseline.md)和[地图玩法证据](../docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)，深度难度缩放仍未实现。

当前代码位于 `Assets/_Project/Runtime/`，编辑器工具位于 `Assets/_Project/Editor/`；`DrownedPortCampaign`用八种模板呈现seed房图首片，节点ID独立保存清房和奖励。RoomGraph与BlessingService已提供种子复现、单向分支与汇合、入口/战后同神三选一、持有及成本接口；完整赐福效果和构筑仍待接入。入口用单张图及JSON多边形，其他房间用分层图及CSV；正交相机覆盖贴图边界，当前HUD与临时奖励界面为IMGUI，正式UI按ADR-0010接入。

以下ServiceLocator、EventBus、完整地图候选策略、加法场景加载、Tilemap和完整存档属于目标设计，尚未全部落地。正式决策以 `docs/decisions/` 为准；现行代码接口见 [房图与赐福接口](../docs/development/房图与赐福接口.md)，材料入口见 [文档索引](../docs/README.md)。

## 1. 架构总览：三层 + 管理器

采用**表现 / 逻辑 / 数据**三层，依赖单向向下（表现→逻辑→数据），禁止反向引用。

- **数据层**：`ScriptableObject` 配置 + 运行时状态（`IRunStateService`）。无 `MonoBehaviour`，可在编辑器内直接编辑，天然跨场景。
- **游戏逻辑层**：纯 C# 类 + 少量 `MonoBehaviour` 载体，承载数值结算与状态机，**不直接触碰渲染/输入**，保证可单元测试。
- **表现层**：`MonoBehaviour`、UI Toolkit/UGUI、2D 光照、动画、音频。

**核心管理器（`GameManager` 场景常驻，`DontDestroyOnLoad`）**
`ServiceLocator`（轻量，避免 6 人团队上 Zenject 的学习成本）注册单例服务：`SanService`、`BlessingService`、`LimbService`、`RoomGraphService`、`CombatService`、`RunStateService`、`MetaProgressionSaveService`、`EventBus`。跨系统通信统一走 **`EventBus`（`ScriptableObject` 事件通道）**，杜绝管理器互相硬引用。

**场景与生命周期**：`Boot`（初始化管理器、加载 SO）→ `MainMenu` → `Run`（局内，`Additive` 加载战斗房间）→ `Boss`。战斗房间用**加法加载**（`SceneManager.LoadSceneAsync(..., LoadSceneMode.Additive)`）实现 Hades 式房间切换；切换时 `SanService.PauseTick()`。

## 2. Assets 目录结构

```
Assets/
├─ _Project/
│  ├─ Scripts/
│  │  ├─ Core/        (ServiceLocator, EventBus, GameManager)
│  │  ├─ Data/        (SO 定义：BlessingSO, LimbSO, EnemySO, RoomSO)
│  │  ├─ Gameplay/    (San, Blessing, Limb, Combat, Room 逻辑)
│  │  ├─ UI/          (HUD, 三选一, San 条)
│  │  └─ Runtime/     (RunStateService, RunState)
│  ├─ Art/  (Sprite/, Tilemap/, Anim/, VFX/, Fonts/)
│  ├─ Audio/ (BGM/, SFX/)
│  ├─ Config/ (SO 实例：Blessings/, Limbs/, Enemies/, Rooms/, Gods/)
│  ├─ Prefabs/ (Player/, Enemies/, Rooms/, UI/)
│  ├─ Scenes/ (Boot, MainMenu, Run, Rooms/)
│  ├─ Settings/ (URP Asset, Input Actions, Physics2D)
│  └─ Tests/ (EditMode/, PlayMode/)
```

## 3. 数据驱动设计（ScriptableObject）

所有配置脱离代码，策划可改而不编译。示例字段：

| SO | 关键字段 |
|---|---|
| `GodSO` | id, 名称, 图标, 赐福池 `BlessingSO[]`, 主题色 |
| `BlessingSO` | id, 所属神明, 稀有度, 描述, `EffectType` 枚举, 数值数组, 最大叠加层数, 前置赐福, 选择时 San 成本, 主动效果 San 成本 |
| `LimbSO` | 部位(臂/腿/眼/心), 基础属性加成, 技能 `SkillSO`, 成长曲线(AnimationCurve), San 代价 |
| `EnemySO` | 血量, 攻击, 移速, AI 行为枚举, 掉落表, 弱点 |
| `RoomSO` | 房间类型(战斗/赐福/商店/宝箱/精英/休整/Boss；事件为 Should), 权重, 敌人波次, 场景引用, 约束(最小层数) |

`BlessingSO.EffectType` 用**策略枚举 + 结算器**（`IBlessingEffect.Apply(ctx)`）避免 switch 膨胀，新增赐福只需加 SO 实例 + 一个 Effect 类。

## 4. 核心系统模块与接口

- **SanSystem**：`int Current/Max`，以事件结算 San 增减；持续区域效果也必须按固定事件间隔结算，避免浮点累积。阈值事件 `OnSanThresholdCrossed(int value)` 通过 `EventBus` 广播。Boss 入口策略统一由 `BossEntryPolicy.ShouldShowBossOption(passedRooms, sanSnapshot)` 判定：本层已通过房间数 `< 3` 时硬屏蔽；否则仅当 `sanSnapshot >= 40` 时显示 Boss 选项。推进界面打开时生成一次快照，界面存续期内不重算、不动态刷新；不加载幻觉房、不使用物理挡门、不显示 San 不足提示。San 低时叠加视觉滤镜（ChromAberration + Vignette）。
- **BlessingSystem**：`RollThree(GodSO, int currentSan, int currentSanCap)` 根据 `currentSan/currentSanCap` 选取稀有度权重，再从池中抽 3 个（去重 + 排除已满层）；`Apply(BlessingSO)` 叠层并触发 `IBlessingEffect`。选择成本在确认卡牌后扣除，主动效果 San 成本在效果触发时扣除。结算顺序：**先乘区后加区**，集中式 `StatBlock` 重算避免多次伤害脏数据。
- **LimbSystem**：`Equip(LimbSO, slot)`、`LevelUp(slot)`，义肢提供 `StatBlock` 修正与技能解锁 `UnlockSkill()`；装配不同部位触发 San 代价与幻觉。接口 `ILimbProvider.GetModifiers()`。
- **RoomGeneration**：`RoomGraphService.Generate(seed, layerCount)` 基于**带随机种子的图生成**，产出拓扑（`RoomNode` 列表 + 边），保证 Boss 房必达、每层至少 2 分支、至少 1 个休整房与 Boss 干路连通。运行时允许沿已生成边回溯；若当前终端没有可达未使用休整房，触发每层一次的免费回稳事件。使用 `System.Random(seed)`，**不用 `UnityEngine.Random`**（全局状态不可控）。
- **CombatSystem**：`DamageContext{amount, source, type, crit}` → `CombatService.Resolve()`，统一处理无敌帧、击退、San 联动。
- **RunStateSystem**：局内状态（San、赐福、义肢、当前房间图）只保存在运行时内存中，死亡、重开或退出后清空；不支持局内断点续玩。
- **MetaProgressionSaveService**：局外元进度必须持久化到 `Application.persistentDataPath` 下的 JSON。Schema v1 至少包含 `schemaVersion`、`oracleScraps`、`unlockedLimbTemplates`、`startingBlessingPool`、`sanMaxBonus`、`whisperChapterIds` 与 `discoveredGodNames`。写入采用临时文件 + 原子替换；启动时校验版本与必需字段，损坏时读取 `.bak` 并回退到默认存档。死亡 / 回城 / 击败 Boss 后写入，重启时读取；不保存当前房间、San、赐福或战斗中的临时状态。

**存档迁移与用户提示（Demo 冻结）**：只接受 Schema v1；未知版本、缺少必需字段或主文件校验失败时，先验证 `.bak`。`.bak` 有效则恢复并显示「存档已恢复」；主文件与 `.bak` 均无效则创建 v1 默认存档并显示「存档损坏，已创建新存档」。提示只在主菜单显示一次，不阻塞进入新游戏；原损坏文件保留为 `.corrupt` 供 QA 取证。永久元进度不因局内崩溃损失而改变。

## 5. 目标架构取舍（正式 ADR 见 docs/decisions/）

**设计取舍 1：URP 2D 渲染器 vs 内置管线**
- 背景：需 2D 光照、像素完美、后处理（San 幻觉滤镜）。
- 决策：采用 **URP + 2D Renderer**，配合 PPU 48 的 `Pixel Perfect Camera`；主角、敌人与地图视觉 Sprite 统一 PPU 48。环境 16×16 只定义房间逻辑坐标，逻辑坐标换算仍按 16px 单元执行。
- 后果：可用 2D Light、`Universal Render Pipeline Volume`；代价是需处理 URP 下 Sprite 排序与自定义 Shader 的 SRP Batcher 兼容。内置管线无法满足光照需求，弃用。

**设计取舍 2：ScriptableObject 配置 + 局外 JSON 存档**
- 背景：赐福 / 敌人 / 房间数值需要频繁调整，同时局外永久成长必须跨进程保留。
- 决策：**SO 是配置唯一真源**；局内运行时状态保存在内存；局外元进度由 `MetaProgressionSaveService` 写入版本化 JSON。
- 后果：编辑器可视编辑、编译期类型安全、引用资源方便；存档具备版本迁移与损坏回退能力。多人 Git 合并 SO 易冲突，继续采用**一 SO 一文件、按人分目录**。

**设计取舍 3：随机种子与可复现关卡生成**
- 背景：Roguelike 需复现 bug、每日种子、回放/测试。
- 决策：所有随机走 `System.Random(seed)`，seed 由 `RunSeedService` 持有；房间图、掉落、赐福抽取全部派生自同一 seed 的**子种子**。
- 后果：任意一局可完整复现，便于测试与分享；代价是禁止在玩法逻辑中调用 `UnityEngine.Random`（用 CI 静态检查拦截）。

**设计取舍 4：状态机 vs 行为树做敌人 AI**
- 背景：敌人行为需可调试、易扩展。
- 决策：垂直切片用**轻量分层状态机（HFSM，纯 C# + 枚举驱动）**，暴露 `CurrentState` 到 Inspector。
- 后果：实现快、状态可视化、易调试，契合 2–3 人规模；行为树通用但初期过度设计，留待后续以接口替换。

## 6. Unity 具体技术选型

- **渲染管线**：URP 2D Renderer + Pixel Perfect Camera（PPU=48，开启 Upscale Render Texture）。
- **输入**：新 **Input System**，`InputActions` 资产区分 Gameplay/UI Action Map，玩家用 `PlayerInput` 组件回调模式。Gameplay Action 固定为 `Move`（WASD / 左摇杆）、`Aim`（鼠标 / 右摇杆）、`Attack`（鼠标左键 / RB）、`Dash`（Space / A）、`ActiveSkill`（Q / LB）、`Interact`（E / X）、`UseItem`（F / Y）、`OpenBlessings`（Tab / View）、`Pause`（Esc / Menu）；UI 使用 `Navigate`、`Submit`、`Cancel` 和 `RewardSelect`。所有 Action 支持设置页重绑定。
- **2D 光照**：`Light2D`（Global + Point，Boss 房用 Shadow Caster 2D 营造压迫感）。
- **动画**：`Animator` + Sprite `AnimatorController`；UI/数值补间用 DOTween。
- **Tilemap**：`Tilemap` + `Tilemap Collider 2D` + `Composite Collider 2D`，`RuleTile` 自动拼接墙地。
- **物理层**：设 Player / Enemy / EnemyHitbox / PlayerHitbox / Wall / Interactable 层；伤害用 `LayerMask` 过滤，命中检测优先 `Collider2D.OverlapBox`（`OverlapBoxNonAlloc` 防 GC）。

## 7. 美术资产规格与实现约束（美术 → 工程输入）

> **来源**：`gdd/design/art/像素美术与UI风格圣经.md` v1.8 §4 / §7.1 / §9、`gdd/design/art/概念图与视觉锚点.md` v1.7 §0.7、ADR-0016（裁定日期 2026-10-01）。
> **用途**：本节是美术侧对工程线的**前置约束清单**。**工程启动时须逐条满足**，避免"美术完工后因导入 / 渲染设置不符而全批返工"。
> **落地时机**：E1-S4「URP / 像素配置」时一次性核对完毕。

### 7.1 像素与导入规格（硬性）

| 项 | 规格 |
|---|---|
| Pixels Per Unit | **玩法视觉资源统一 48**：环境、敌人、CA-01、正式 Boss；环境 16×16 仅作逻辑坐标 |
| 资产画布 | 环境每个逻辑单位按 48×48 原图像素出图；敌种画布依 Art Bible §4 区分、所有敌人 PPU 48；CA-01 为 96×128 造型基准 / 256×160 动作画布 |
| 脚底锚点 | 当前敌人 Pivot `(0.5,0.07)`；CA-01 Pivot `(0.5,0.175)`；碰撞体按脚底与可见占地设置 |
| Filter Mode | **Point (no filter)** |
| Compression | **None**（像素保真；仅大背景图可用 HQ） |
| Mip Maps | **关闭** |
| Wrap Mode | **Clamp** |
| Max Size | **≥ 4096** |
| Sprite Atlas padding | **2px**（防渗色） |
| 导出格式 | **PNG-8**（索引色，省体积） |
| Pixel Perfect Camera | Gameplay assets PPU = 48，开启 `Upscale Render Texture`；逻辑碰撞仍按 16px 单位换算 |

### 7.2 渲染与后处理约束（emissive 裁定 · 2026-09-25）

| # | 约束 | 验收方法 |
|---|---|---|
| **E-1** | URP `Volume Profile` **不启用 Bloom** | 检查 `Settings/` 下 Volume Profile 资产，Override 列表中无 Bloom |
| **E-2** | 属性特效 additive 材质**输出亮度不超最亮色** `#D9D2C0` / `#F2C879` | 最亮环境截图核对无溢出光晕；Shader / 材质内做 `clamp` |
| **E-3** | San 全屏 Pass（Full Screen Blit）**内部无 HDR 叠加 / 泛光** | 检查 Shader Graph / HLSL，不得含 Bloom、泛光、HDR 叠加节点 |

> **原则**：**"亮"靠调色板内最亮纯色块，不靠辉光 / 泛光**。若确需 emissive，须满足 E-1（禁 Bloom）+ E-2（亮度封顶）两条硬约束。

### 7.3 动效约束（影响实现）

- **画面默认无周期性闪烁**（含 `Light2D` 点光）；氛围明暗变化仅限**一次性事件**的 **≤120ms 色 / 亮度阶跃**。
- UI 过渡 **80–120ms**、转场 **≤200ms**；禁止弹性缩放 / 循环发光 / 无限呼吸动画。
- 三项可访问性开关须在 Volume / Shader 层可接管：**「降低闪烁」**（预留）、**San 扭曲（低 / 中 / 关）**、**屏幕震动（可关）**。

### 7.4 已知一致性债（开工前须清）

- `BossEntryPolicy` 判定阈值 **San ≥ 40**（本文件 §4 已对齐）；早期草稿的 30 已作废。
- PPU 混用旧口径已由 ADR-0016 替代；目标统一为 PPU 48。现有环境和敌人资源仍是旧导入设置，须完成高精度源图替换后再迁移 Unity Importer 与房间构建器。
- 美术圣经 §5 旧稿"点光闪烁振幅 ≤ ±5%"**已作废**，以 7.3 为准。

## 8. Epic / Story 拆分（垂直切片）

**E1 基础设施**：S1 项目管理与目录规范；S2 ServiceLocator + EventBus；S3 输入系统与玩家移动；S4 URP/像素配置。
**E2 San 系统**：S1 San 数值与衰减；S2 阈值事件与滤镜；S3 推进界面 Boss 选项显示/隐藏判定；S4 HUD San 条。
**E3 赐福系统**：S1 数据定义（God/Blessing SO）；S2 三选一 UI；S3 抽卡加权与去重；S4 叠加结算与 StatBlock。
**E4 肢体改造**：S1 义肢装配槽；S2 成长与技能解锁；S3 San 代价联动。
**E5 房间生成**：S1 种子服务；S2 图层拓扑生成；S3 房间加载与切换；S4 小地图。
**E6 战斗**：S1 伤害结算；S2 敌人 HFSM AI；S3 命中/无敌帧；S4 波次。
**E7 结算、局外存档与 Boss**：S1 局内状态清理与结算；S2 元进度 JSON 写入 / 读取 / 损坏回退；S3 Boss 房、通关、死亡与重开。

每条 Story 验收标准示例（E3-S3）：给定 seed，`RollThree` 三次产出完全一致；已满层赐福不再出现；单元测试在 `Tests/EditMode` 通过。

## 9. 技术风险与缓解

| 风险 | 缓解 |
|---|---|
| San→Boss 判定与房间图耦合导致死锁 | 生成器保证休整房与常规路径连通；推进界面保留 San 快照判定，不在物理门或房间加载阶段拦截 |
| SO Git 合并冲突 | 一文件一 SO、二进制资源走 LFS、分目录 |
| 随机不可复现 | 禁用 `UnityEngine.Random`，CI 静态扫描 |
| 6 人协作单人改坏核心管理器 | 核心模块单元测试 + 分支保护 + Code Review |
| 2D 光照性能 | 限制实时光数、控制 Shadow Caster 数量、Profiler 卡预算 |
| 进度风险（课程周期短） | 先跑通 E1→E2→E6 最小可玩，余项增量 |
| 美术完工后导入 / 渲染设置不符导致全批返工 | **§7 美术资产规格与实现约束前置**；E1-S4 配置 URP / 像素时逐条核对 E-1 ~ E-3 |
| Bloom / 泛光误用破坏像素锐利度 | **E-1 禁用 Bloom** 纳入 URP 配置验收；属性特效亮度 `clamp` |

---
*备注：Unity 6000.6.2f1 及 URP 17.6.0 的 2D Renderer API 具体 API 以 Unity 6000.6.2f1 工程和所装包版本为准；本文件为技术选型与决策基线，具体实现以对应 Story 为准。*
