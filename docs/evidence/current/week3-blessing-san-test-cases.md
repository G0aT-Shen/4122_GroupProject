# Week 3 赐福与 San 账目用例清单

> 开发记录署名：Shen Hanyang
>
> 来源：成员交付 `current.zip/current/week3-blessing-san-test-cases.md`；2026-10-20 按当前工程整合。原件全部 21 条证据栏均为“待补”，属于待执行测试计划。本轮已将现有与新增测试映射并实际执行，所有已映射测试通过；未覆盖专项继续保留为待补。

数据核对见[18 条结构复核](week3-blessing-data-review.md)；行为以[现行接口](../../development/房图与赐福接口.md)、[ADR-0015](../../decisions/ADR-0015-blessing-reward-selection.md)及当前源码为准。此文档未改变选择支付规则。

## 当前验收规则

- 新奖励先选神，再从该神尚未持有的卡中抽最多 3 张不同 ID。剩余不足 3 张时返回 1—2 张；耗尽神明不再抽取，全部 18 条已持有后返回 null，流程应完成奖励并开门。
- 候选复现必须有相同 seed、首次打开的 San 比例、完整已持有卡 ID、配置及相同缓存上下文。取消仅关闭界面；重开保留仍未持有的原候选。取消期间通过其他奖励获得的旧候选会被剔除，全部旧候选均已获得时重新生成。
- 选择普通卡成本 0；稀有/传说成本 10。当前选择不预检余额：San=9 时确认后钳至 0，San=0 时仍可确认，但无数值变化事件。主动献祭单独要求 San≥10，效果成功才扣 10；破雾主动成本 0，实际效果另回 6 San。
- `SanState.SanChanged` 记录实际数值变化，`Source` 分为 `BlessingSelection`、`BlessingActivation`、`BlessingEffect`；`SanTransactions` 是结算封装，不是另一个可订阅事件。零成本/已钳至零的操作以 `SelectionConfirmed` 或 `ActivationConfirmed` 证明成功，不能强求出现扣费事件。
- 重开创建新局服务与候选缓存、清除旧持有，San 恢复 100；入口会立即生成本局第一份奖励。局外进度保留须另用存档证据验收。
- 神明基础权重为 2，已持有该神至少一卡为 3，每神只提升一次；下述 1/3 或 3/7 概率只适用于三神均有未获得卡的情况。

## 用例与自动测试映射

缩写：`S` = EditMode `BlessingServiceTests`，`P` = EditMode `BlessingPoolExhaustionTests`，`R` = PlayMode `BlessingCombatRuntimePlayModeTests`，`C` = PlayMode `Week3CampaignPlayModeTests`。下表所有写明具体测试名的映射均已在[本轮全量测试](#本轮运行证据)执行通过；“尚待专项”“未单独覆盖”等说明仍是未关闭缺口，不能因关联测试通过而一并关闭。

| 用例 ID | 场景与前置条件 | 操作和当前预期 | 自动测试映射 / 待补证据 |
|---|---|---|---|
| BLESS-GEN-01 | 初始三神六卡、无持有 | 先选一神，再生成同神 3 张不同 ID；不扣 San | 已有 `S.SameContextAndSeedReproduceOneGodWithThreeDifferentCards` |
| BLESS-GEN-02 | 相同 seed、首次 San 比例、持有卡 ID、配置和缓存上下文 | 复现神明及候选；不能仅以相同持有神明推断相同卡池 | 已有上述 `S` 测试覆盖无持有复现；非空持有快照复现尚待专项 |
| BLESS-CANCEL-01 | 候选已打开，期间不取得其他卡 | 取消不扣费，再开同 rewardId/seed 返回原候选 | 已有 `S.CancelReopensTheSameOfferAndWrongStaleOrRepeatedConfirmDoesNotCharge` |
| BLESS-CONFIRM-01 | 普通卡；San=0、1 | 各确认成功一次；无选择扣费；进入持有 | 本轮新增 `S.TryConfirm_AtSanCostBoundary_ConfirmsOnceAndClampsSelectionCharge` |
| BLESS-CONFIRM-02 | 稀有/传说；San=0、9、10、11 | 确认成功，依次为 0、0、0、1；只结算一次，实际变化才记选择账目 | 本轮新增同上；这是当前选择行为，不是主动付费规则 |
| BLESS-CONFIRM-03 | 候选已取消、奖励已领取、rewardId 不符或 ID 非候选 | 直接确认拒绝；不扣费、不重复领奖 | 已有 `S.CancelReopensTheSameOfferAndWrongStaleOrRepeatedConfirmDoesNotCharge`；“已清房但奖励未领取”不等于非法 |
| BLESS-CONFIRM-04 | 同一奖励重复确认 | 只成功、持有和结算一次 | 已有上述 `S` 测试；新增余额边界测试也检查重复确认 |
| BLESS-HOLD-01 | 已持有一神，三神池均未耗尽 | 后续可抽三神，持有神权重×1.5 | 已有 `S.HeldGodGetsOneAndAHalfWeightWhileOtherGodsRemainAvailable`，6000 seed 统计 |
| BLESS-HOLD-02 | 同神持有多卡 | 该神只加权一次；同 ID 每局只获取一次；不生成已持有卡 | 排除持有卡：已有 `P.ShortPoolsReturnOnlyUnownedCardsAndExhaustedGodIsNotDrawn`；多卡统计见 WEIGHT-03 |
| BLESS-HOLD-03 | 分别持有三神 | 新获得卡不删旧神赐福，三神同时保留 | 已有 `S.AllThreeGodsCoexistAndAClaimedRoomCannotOverwritePreviousBlessings` |
| BLESS-RESTART-01 | 局内已有持有、旧服务/候选 | 新局使用新服务、San=100，入口重新有奖励，旧按钮不能提交新奖励 | 已有 `C.DeathAndRestartRestoreSameSeedFreshRewardsAndLivePlayer`、`CampaignUiPlayModeTests.ReenableAndTwoRestartsBindCurrentServiceAndIgnoreOldButtons`；局外进度不在这两项覆盖内 |
| SAN-CANCEL-01 | 稀有/传说候选 | 取消前后 San 相同，无选择扣费事件 | 已有 `S.CancelReopensTheSameOfferAndWrongStaleOrRepeatedConfirmDoesNotCharge` 核对数值；事件须结合账目专项核对 |
| SAN-CONFIRM-01 | 稀有/传说，记录实际 San 变化 | 初值≥10 扣10；初值9实际扣9至0；初值0无变化事件，仍发确认 | 已有 `S.SelectionAndOnlySuccessfulActivationProduceSeparateLedgerSources`；本轮新增选择余额边界测试 |
| SAN-ACTIVE-01 | 已持有献祭，San=0、9、10、11 | 低于10先拒绝且不调用效果；10/11成功后为0/1，只有主动扣费来源 | 本轮新增 `S.TryActivate_SacrificeAtSanCostBoundary_RequiresFullCostBeforeEffect`；实际献祭每房3层另见 `R.SacrificeChargesOnlySuccessfulUsesAndRevisitsKeepRoomStacks` |
| SAN-ACTIVE-02 | 效果回调失败/抛异常；或献祭满3层 | 无扣费、无成功确认，后续仍可调用；满层不能再扣 | 已有 `S.SelectionAndOnlySuccessfulActivationProduceSeparateLedgerSources`、`S.ReentrantOrThrowingEffectsCannotDoubleChargeOrLeaveServiceLocked` 和上述 `R` 献祭测试；成功画面反馈仍需 UI/实机证据 |
| SAN-ACTIVE-03 | 未持有主动卡 | 不调用效果、不扣费 | 已有 `S.SelectionAndOnlySuccessfulActivationProduceSeparateLedgerSources` 检查拒绝及余额；回调次数尚待专项 |
| SAN-ACTIVE-04 | 主动回调内再次请求主动 | 拒绝重入，不重复效果/扣费 | 已有 `S.ReentrantOrThrowingEffectsCannotDoubleChargeOrLeaveServiceLocked` |
| SAN-ACCOUNT-01 | 记录取消、选择、主动的事件 | 根据实际变化分别核对来源；无变化操作使用确认事件，不伪造0成本扣费账目；回溯不再领奖 | 账目分离：已有 `S.SelectionAndOnlySuccessfulActivationProduceSeparateLedgerSources` 及本轮边界测试；完整连续 UI 操作日志尚待补 |
| WEIGHT-01 | 无持有、三神池未耗尽；每次新 rewardId | 大量 seed，三神各约1/3 | 统计执行证据待补；少量手抽不作概率证明 |
| WEIGHT-02 | 持有一神、三神池未耗尽；每次新 rewardId | 持有神约3/7，其他各2/7 | 已有 `S.HeldGodGetsOneAndAHalfWeightWhileOtherGodsRemainAvailable` |
| WEIGHT-03 | 同神持有多卡、三神池未耗尽；每次新 rewardId | 持有神仍只权重3，不按持有卡数继续乘 | 多卡概率统计执行证据待补；源码使用神明集合，但静态阅读不等于统计已通过 |
| BLESS-POOL-01 | 某神剩2张、1张、0张，最后三神耗尽 | 候选如实缩减；耗尽神不抽取；全耗尽返回 null，不扣 San | 已有 `P.ShortPoolsReturnOnlyUnownedCardsAndExhaustedGodIsNotDrawn`、`P.AllEighteenCanBeAcquiredExactlyOnceAndPoolEndsWithoutModalOrCharge` |
| BLESS-CACHE-01 | 取消后经其他奖励获得旧候选之一 | 再开剔除已获卡，保留其他原卡不重抽 | 已有 `P.CachedOfferDropsCardsAcquiredElsewhereWithoutRerollingSurvivors`；全部旧候选不可用后重生分支未单独覆盖 |
| SAN-REVEAL-01 | 已持有破雾，San=0或9 | 接口允许0成本主动，不扣选择/主动费用；真实清雾单独回复6，按上限钳制，每节点只成功一次 | 本轮新增 `S.TryActivate_ZeroCostRevealBelowPaidSkillCost_ConfirmsWithoutSanCharge` 只验证服务；已有 `R.RevealTouchesOnlyMarkedObjectsAndRecoversOncePerNode` 验证实际80→86和每房一次，实际0/9及回复上限边界仍待专项 |

## 测试源与执行范围

- [BlessingServiceTests.cs](../../../Assets/_Project/Tests/EditMode/BlessingServiceTests.cs)：本轮新增 3 个参数化方法、16 个余额与零成本样本；其余为已有覆盖。
- [BlessingPoolExhaustionTests.cs](../../../Assets/_Project/Tests/EditMode/BlessingPoolExhaustionTests.cs)：已有短池、全耗尽及缓存剔除测试，本轮未重写。
- [BlessingCombatRuntimePlayModeTests.cs](../../../Assets/_Project/Tests/PlayMode/BlessingCombatRuntimePlayModeTests.cs)：已有实际效果/每房次数测试；接口用布尔回调成功不能代替这些测试。
- [Week3CampaignPlayModeTests.cs](../../../Assets/_Project/Tests/PlayMode/Week3CampaignPlayModeTests.cs)与[CampaignUiPlayModeTests.cs](../../../Assets/_Project/Tests/PlayMode/CampaignUiPlayModeTests.cs)：已有重开和 UI 绑定测试。

EditMode 类筛选：`Whisper.Tests.EditMode.BlessingServiceTests`、`Whisper.Tests.EditMode.BlessingPoolExhaustionTests`。PlayMode 类筛选：`Whisper.Tests.PlayMode.BlessingCombatRuntimePlayModeTests`、`Whisper.Tests.PlayMode.Week3CampaignPlayModeTests`、`Whisper.Tests.PlayMode.CampaignUiPlayModeTests`。统一验证可以运行现有完整套件，结果应保留真实模式、时间和通过/失败/跳过数量，不把不同日期结果相加。

## 本轮运行证据

| 内容 | 当前状态 | 结果引用 |
|---|---|---|
| 18 条 JSON 结构核对 | 已于2026-10-20纯数据读取复核 | [数据表、输入哈希及边界](week3-blessing-data-review.md) |
| 本轮新增16个 EditMode 样本 | 已实际执行通过，包含于本轮133项中 | [EditMode结果](member-delivery-2026-10-20/editmode-results.json)：2026-10-20 08:54:10—08:54:12（北京时间），133通过、0失败、0跳过 |
| 上表已有 EditMode / PlayMode 映射 | 所有已映射测试均实际执行通过 | [EditMode 133/133](member-delivery-2026-10-20/editmode-results.json)；[PlayMode 75/75](member-delivery-2026-10-20/playmode-results.json)：2026-10-20 08:54:43—08:55:45（北京时间），75通过、0失败、0跳过；各模式为本轮完整套件数量，并非仅赐福测试数量 |
| UI 连续账目、无持有/同神多卡概率、局外进度与完整实战 | 尚未完成对应专项证据 | 按上表缺口继续验收 |

只有对应测试实际通过才写“接口已测”。场景内容、画面反馈与完整体验需要各自的实测记录；本清单不能作为 M-07、M-03 或发布质量门全部完成的证明。
