# W2-04 Boss 推进入口核对

日期：2026-09-27。场景：`Assets/_Project/Scenes/Week2CombatRoom.unity`；Unity 6000.6.2f1，C# Console 服务连接正常。脚本刷新后的服务状态为 `generation=2`、`compileFailed=false`。

## 实现范围

- `BossEntryPolicy.Capture` 先检查已清普通房数；不足 3 房时直接返回隐藏决定，不读取 San。达到 3 房后只读取一次当前 San，按绝对值 `>=40` 形成不可变决定。
- `CombatRoomFlow` 在领取清房奖励、进入推进界面时取得该决定；HUD 只按此决定控制 Boss 按钮。界面打开后的 San HUD 可继续刷新，Boss 按钮保持本次快照结果；进入下一房后清除旧决定，下次推进重新取得快照。
- Boss 按钮的 `clicked` 事件连接到 `EnterBossRoom`。入口目前进入复用房间模板的 `BossRoom` 终点状态；完整 Boss 敌人、战斗和结算属于第四周。

## 验证结果

- 相关 EditMode 测试：`11 passed / 0 failed / 0 skipped`。覆盖 0/1/2 房不读取 San、3 房的 39/40/41 边界、快照稳定性，以及房间流程进入 Boss 状态。
- Play Mode 中通过敌人 `Health.ApplyDamage` 清空每房两波后打开真实推进 UI。第 1 房 San 100 和第 2 房 San 39 时，`SanAtOpen=null`、Boss 按钮隐藏；打开界面后分别改为 San 39、41，按钮仍隐藏。
- 第 3 房以 San 39 打开，记录 `SanAtOpen=39`，按钮隐藏。界面打开后把 San 改为 40，按钮仍隐藏。进入第 4 房并清场后再次打开，以 San 40 记录 `SanAtOpen=40`，按钮显示；界面内降回 39，按钮保持显示。
- 以上一次 San 40 的快照调用入口后，进度进入 `BossRoom`，场景中出现 `Boss Room` 房间实例，Boss 按钮从推进界面移除。
- 重新进入 Play Mode，以 San 41 完成前三房，第三次推进界面记录 `SanAtOpen=41`，Boss 按钮显示。通过按钮的 UI Toolkit `Clickable` 事件调用，进度进入 `BossRoom` 且房间实例存在，证实按钮事件与入口相连。

运行核对使用脚本注入 San 变化与敌人伤害，验证了推进界面的规则和状态转换；未验证鼠标物理点击、休整房恢复、固定教学路径 San 自动结算或完整 Boss 战。Unity Play Mode 核对后已退出，编辑器恢复编辑状态。
