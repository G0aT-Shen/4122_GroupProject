# W2-02 战斗房流程核对

日期：2026-09-26。场景：`Assets/_Project/Scenes/Week2CombatRoom.unity`，Unity 6000 编辑器，C# Console 服务连接正常（端口 14501）。

## 已观察到的运行结果

- Play Mode 进入首房后，`CombatRoomFlow` 为 `Fighting`，第 1 波生成 3 只溺者，玩家 HP 为 20/20。
- 通过运行时对敌人 `Health.ApplyDamage` 清空第 1 波后，自动进入第 2 波并生成 4 只溺者；清空第 2 波后进入 `Reward`，已清房数为 1，存活敌人数为 0。
- 清场 UI 显示 `CLAIM REWARD`。调用同一 `PrimaryAction` 后，进入 `AdvanceChoice`，领取记录为 1；再次调用 `ClaimReward` 返回 `false`，领取记录仍为 1。
- 推进 UI 显示 `ENTER NEXT ROOM`。继续后生成 `Combat Room 2` 和第 1 波 3 只敌人，已清房数与领取记录保持为 1。
- 玩家死亡时进入 `Defeat`，重开会重新加载本场景并恢复战斗房进度。通过 CLI 在编辑器失焦时检查重开，Unity 暂停了后台帧；设置运行时 `Application.runInBackground` 后，下一帧正常调用场景 `Start` 并生成首波。这是核对环境的焦点行为，不是场景数据丢失。
- `CombatRoomProgressTests` 的 2 项 EditMode 测试在本轮开发中通过（清波、单次领取、推进和死亡锁定）。

## 本周边界

当前“奖励”是一次性领取记录和进入推进界面的状态转换，用于验证 W2-02 的流程闭环；正式三选一赐福、候选池与效果属于 M-07。当前下一房复用同一战斗房模板；随机分支地图与 Boss 入口分别属于后续房间图工作和 W2-04。60–90 秒清房目标尚无人工计时记录，需要在键鼠实玩中继续校准。
