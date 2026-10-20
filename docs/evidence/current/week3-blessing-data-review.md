# Week 3 赐福数据核对记录

> 开发记录署名：Shen Hanyang
>
> 来源：成员交付 `current.zip/current/week3-blessing-data-review.md`，原核对日期 2026-10-19；2026-10-20 对当前工程重新读取并整合。原包仅含核对与用例文档，不含测试执行日志。
>
> 状态：18 条配置的字段、ID、神明分组和成本已完成纯数据复核。本轮全量 EditMode 133/133、PlayMode 75/75，均 0 失败、0 跳过，包含新增 16 个赐福余额样本及清单中所有已映射测试；运行证据与尚未覆盖的专项见[用例清单](week3-blessing-san-test-cases.md#本轮运行证据)。接口测试通过不等于完整实战体验通过。

当前数据源：[Week3Blessings.json](../../../Assets/_Project/Resources/Week3Blessings.json)。本次复核时 SHA-256 为 `5EABA32DC1F1730433F235636BEB4AA3644531FD53922AE30E5C0B918D351AB5`；整合起点提交为 `193958acad7a0959d1a775c9b9e7b48442bf37fa`，本文件及新增测试属于该提交之后的工作区改动。

基线依次参照[赐福设计](../../../gdd/design/gdd/02_神明赐福系统.md)、[ADR-0015](../../decisions/ADR-0015-blessing-reward-selection.md)、[现行房图与赐福接口](../../development/房图与赐福接口.md)和[质量门](../../../gdd/质量门与测试计划.md)。[架构文档](../../../gdd/Unity技术架构与ADR.md)中的目标方案与已落地接口须区分；普通获取叠层当前关闭、每张卡每局获取一次，不据此宣称最终叠加设计已完成。

## 1. 核对范围

- 目标池：燧日、缄夜、噬渊三位神明，各 6 条，共 18 条。
- 字段：`id`、`name`、`god`、`description`、`rarity`、`effectType`、`isActive`、`selectionSanCost`、`activeSanCost`。
- 规则：普通选择成本 0；稀有/传说选择成本 10；主动成本独立记录。
- 结构要求：每神 6 条；ID 全局不重复。运行时从同神尚未持有的卡中生成最多 3 张不同 ID；短池返回真实剩余 1—2 张，该神耗尽后不参与抽取，三神耗尽返回空奖励。
- 范围边界：本报告不证明 18 条效果全部实现，不证明权重、叠加/互斥、赐福栏或完整实战已完成。

## 2. 设计基线逐条核对表

| # | 神明 | 赐福 | 期望稀有度 | 期望主动 | 期望选择成本 | 期望主动成本 | JSON 实际 ID | JSON 实际值/差异 | 结论 |
|---:|---|---|---|---|---:|---:|---|---|---|
| 1 | 燧日 | 灼印 | 普通 | 否 | 0 | 0 | `sun_brand` | `KindledSun` / `Common` / `isActive=false` / `selectionSanCost=0` / `activeSanCost=0` / `BurnOnAttack`；与设计语义一致 | PASS |
| 2 | 燧日 | 净火余烬 | 稀有 | 否 | 10 | 0 | `sun_embers` | `KindledSun` / `Rare` / `isActive=false` / `10` / `0` / `BurnKillSplash`；与设计语义一致 | PASS |
| 3 | 燧日 | 逆烛 | 传说 | 否 | 10 | 0 | `sun_reverse_candle` | `KindledSun` / `Legendary` / `isActive=false` / `10` / `0` / `LowHealthBurn`；与设计语义一致 | PASS |
| 4 | 燧日 | 破雾之光 | 普通 | 是 | 0 | 0 | `sun_break_mist` | `KindledSun` / `Common` / `isActive=true` / `0` / `0` / `RevealAndRecover`；功能型主动标记与配置一致 | PASS |
| 5 | 燧日 | 余烬护幕 | 稀有 | 否 | 10 | 0 | `sun_ember_shield` | `KindledSun` / `Rare` / `isActive=false` / `10` / `0` / `ShieldOnHurt`；与设计语义一致 | PASS |
| 6 | 燧日 | 焚心余温 | 普通 | 否 | 0 | 0 | `sun_warmth` | `KindledSun` / `Common` / `isActive=false` / `0` / `0` / `HighSanAttack`；与设计语义一致 | PASS |
| 7 | 缄夜 | 幕落 | 普通 | 否 | 0 | 0 | `night_curtain` | `MutedNight` / `Common` / `isActive=false` / `0` / `0` / `CriticalChance`；与设计语义一致 | PASS |
| 8 | 缄夜 | 无名之影 | 稀有 | 否 | 10 | 0 | `night_shadow` | `MutedNight` / `Rare` / `isActive=false` / `10` / `0` / `CriticalAfterDash`；与设计语义一致 | PASS |
| 9 | 缄夜 | 长眠将至 | 传说 | 否 | 10 | 0 | `night_slumber` | `MutedNight` / `Legendary` / `isActive=false` / `10` / `0` / `PreventRoomDeath`；与设计语义一致 | PASS |
| 10 | 缄夜 | 垂帘 | 普通 | 否 | 0 | 0 | `night_veil` | `MutedNight` / `Common` / `isActive=false` / `0` / `0` / `OutOfCombatStealth`；与设计语义一致 | PASS |
| 11 | 缄夜 | 静夜帷幕 | 稀有 | 否 | 10 | 0 | `night_shroud` | `MutedNight` / `Rare` / `isActive=false` / `10` / `0` / `DefenseAfterDash`；与设计语义一致 | PASS |
| 12 | 缄夜 | 无声猎手 | 普通 | 否 | 0 | 0 | `night_hunter` | `MutedNight` / `Common` / `isActive=false` / `0` / `0` / `BackCriticalDamage`；与设计语义一致 | PASS |
| 13 | 噬渊 | 贪食 | 普通 | 否 | 0 | 0 | `maw_feast` | `DevouringMaw` / `Common` / `isActive=false` / `0` / `0` / `LifeSteal`；与设计语义一致 | PASS |
| 14 | 噬渊 | 献祭 | 稀有 | 是 | 10 | 10 | `maw_sacrifice` | `DevouringMaw` / `Rare` / `isActive=true` / `selectionSanCost=10` / `activeSanCost=10` / `RoomAttackSacrifice`；选择成本与主动成本分开 | PASS |
| 15 | 噬渊 | 深渊回响 | 传说 | 否 | 10 | 0 | `maw_echo` | `DevouringMaw` / `Legendary` / `isActive=false` / `10` / `0` / `LowSanAttack`；与设计语义一致 | PASS |
| 16 | 噬渊 | 暗潮 | 普通 | 否 | 0 | 0 | `maw_tide` | `DevouringMaw` / `Common` / `isActive=false` / `0` / `0` / `RecoveryEveryFiveKills`；与设计语义一致 | PASS |
| 17 | 噬渊 | 吞潮甲壳 | 稀有 | 否 | 10 | 0 | `maw_shell` | `DevouringMaw` / `Rare` / `isActive=false` / `10` / `0` / `LowHealthShield`；与设计语义一致 | PASS |
| 18 | 噬渊 | 饥渴回声 | 普通 | 否 | 0 | 0 | `maw_hunger` | `DevouringMaw` / `Common` / `isActive=false` / `0` / `0` / `RepeatedTargetAttack`；与设计语义一致 | PASS |

## 3. 结构性验收

- [x] JSON 正好包含 18 条 Demo 赐福。
- [x] 燧日、缄夜、噬渊各 6 条。
- [x] 18 个 ID 全局唯一且非空。
- [x] 名称、神明、稀有度与 02 设计基线一致。
- [x] 每条 `description` 非空。
- [x] `selectionSanCost` 与 `activeSanCost` 是独立字段。
- [x] 普通卡选择成本为 0；稀有/传说为 10。
- [x] 只有 `破雾之光` 和 `献祭` 标记为主动；`献祭` 主动成本为 10。
- [x] 未包含铁律、门扉、殓者、Duo 或扩展神明卡。

## 4. 实际读取结论

| 检查项 | 结果 | 结论 |
|---|---|---|
| 配置总数 | 18 | PASS |
| 神明分组 | KindledSun / MutedNight / DevouringMaw 均为 6 条 | PASS |
| ID 重复 | 未发现重复 ID | PASS |
| 字段缺失 | 未发现缺失字段 | PASS |
| 选择成本配置 | Common=0；Rare/Legendary=10 | PASS，仅为字段值 |
| 主动成本 | 仅 `maw_sacrifice` 为 10，其余为 0 | PASS |
| 选择成本与主动成本 | 使用两个独立字段 | PASS |

`effectType` 已确认写入 JSON，但本次读取只证明配置存在，不能证明对应战斗效果已接入或实际生效。本轮另已执行[用例清单](week3-blessing-san-test-cases.md)映射的候选、部分权重统计、主动扣费、账目及战斗效果测试，全部通过；未映射的概率专项、连续 UI 账目及完整体验仍需另行验收。

源码确认的当前扣费契约：选择卡牌不以余额不足为拒绝条件，稀有/传说的 10 San 经 `SanState` 下限钳制；例如 9→0，0→0 仍可确认。`SanChanged` 只在数值实际变化时发布，所以 0→0 和普通零成本选择均没有扣费事件。主动献祭要求至少 10 San，效果成功后另扣 10；破雾主动成本为 0，实际效果独立回复 6 San。上述是现有行为及本轮回归预期，不新增“余额不足禁止选卡”限制，不代替 San 归零后的完整崩溃流程验收。

## 5. 运行验收与未关闭边界

下列规则已有测试的部分均已在本轮全量运行通过；具体方法和未覆盖分支以[用例映射](week3-blessing-san-test-cases.md#用例与自动测试映射)为准，不能把一项映射扩展成该领域全部通过。

- 候选生成：同神最多三张且 ID 不重复；短池与耗尽按现行接口；取消不扣 San，重复确认只结算一次。缓存重开保留仍未持有的原候选，期间已获得的卡会剔除。
- 神明权重：三神均未耗尽时，无持有为 1/3；持有一神后为 3/7、2/7、2/7；同神多卡不重复提高。耗尽神明权重为 0，其余重新归一化。
- 主动接口：效果失败不扣费，成功单独扣费，未持有不调用，重入拒绝。
- 运行时效果：当前工程已有 `BlessingCombatRuntime` 及对应 PlayMode 用例，不能把原交付缺少执行证据解释成所有效果都未接入。完整体验、正式清雾内容和叠加互斥按当前基线继续验收。

## 6. 生产任务映射与交接

- **交给成员 6：**按真实候选数量呈现；选择不重复扣费，主动成本依卡牌分别显示；零成本动作没有扣费事件，实际回复单独记账。只有本轮对应测试执行通过后可写“接口已测”；画面与玩法体验仍需单独证据。
- **交给成员 1：**本次没有发现 JSON 字段、ID 或成本差异；不自行修改抽取规则，不新增效果系统。
- **交付物：**本表作为 18 条配置的结构核对证据；San 账目和候选用例另见 `week3-blessing-san-test-cases.md`。

## 7. 与 Must 任务板和发布门的关系

- 对应 **M-03 San**：本报告只提供赐福相关 San 字段和成本边界证据；完整 San 结算仍需独立验收。
- 对应 **M-07 赐福**：本报告支持 18 条配置、ID、字段和成本接口核对；不证明 18 条战斗效果全部生效，也不证明叠加/互斥平衡、正式赐福栏或完整 UI 已完成。
- 对应 **M-11 发布质量门**：本报告不是 20 项冒烟、完整一局、Windows 包或课程交付的替代物。

## 8. 当前状态

| 项目 | 状态 | 说明 |
|---|---|---|
| 设计规则整理 | 已完成 | 已对照 02 文档、架构和质量门文件整理 |
| 18 条配置逐条核对 | 已完成 | 实际 JSON 的 ID、字段、成本和主动标记已读取 |
| 结构性验收 | 已完成 | 18 条、三神各 6 条、ID 唯一、字段完整 |
| San / 候选 / 主动接口用例 | 已映射测试及新增16个样本均执行通过 | 本轮全量 [EditMode 133/133](member-delivery-2026-10-20/editmode-results.json)、[PlayMode 75/75](member-delivery-2026-10-20/playmode-results.json)，均0失败0跳过；未覆盖专项见用例清单 |
| 实际战斗效果 | 实现与用例已存在，完整验收未关闭 | 不以 JSON 或本表替代实际场景体验 |
| 权重、叠加、互斥和赐福栏 | 未关闭 | 按当前 Must 范围继续跟踪 |
