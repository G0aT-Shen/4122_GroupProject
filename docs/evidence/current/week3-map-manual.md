# 第三周地图验证与组员交付复核

> 历史验证记录：以下回访、双向边和5–6房步骤只对应当时版本，不能作为当前操作指南。当前单向6–8房见[正式玩法验证](room-expansion-gameplay-2026-10-20/README.md)与[单向路线](forward-only-2026-10-20/README.md)。

> 开发记录署名：Shen Hanyang

更新：2026-10-20。统一场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

本页区分组员原报告、代码审查和本次实际运行结果。本次24个 seed 的自动图结构复验24/24通过，修复后的4个宝箱 seed 输入交互自动回归通过；EditMode133/133、PlayMode75/75通过，另完成 seed -1 的现场输入冒烟与截图。尚未执行的手工项目继续标为待验。本文不将历史表中的 `YES` 自动转换为当前版本通过，也不代表 M-05 整体验收完成。

验收依据：[第三周交接清单地图部分](../../handoffs/DEVELOPMENT.md)、[房图与赐福接口](../../development/房图与赐福接口.md)。

## 原始材料与记录口径

- [组员原始验证表](member-delivery-2026-10-20/week3-map-manual.original.txt)：以 `.txt` 归档逐字节保留桌面交付内容，SHA-256 为 `0E83081B879709477D390AD5F706839DDC5E117A73417C47BD4666684EF6A79A`。原表中的结果不作覆盖修改。
- 原报告列出 24 个 seed，包含 0–19、-1、20261005、`int.MinValue`、`int.MaxValue`。原报告未注明测试日期、代码 commit、构建版本或 Unity 版本，不能直接绑定到当前工作区。
- 当前验收的“主路径普通房数”指 `Graph.MainPath.Count`，包含战斗、赐福、商店、宝箱、精英和休整房；入口、Boss、额外分支不计入主路径长度。它与战斗房数、已访问房数、已清房数分别记录。
- `结构通过` 只表示房图数据满足相应断言；`实机通过` 需要实际房间交互及导航证据。局部回归通过不补齐未执行的战斗、39/40、分支回溯或整局体验验收。
- 原报存在阻塞缺陷或 `BLOCKED` 检查项时，不保留“整行 PASS”的结论。下表中的“原报失败”是对原报告内部状态的整理，不是对每个 seed 已完成本次独立运行复现的声明。

## 24-seed 记录

当前主路径类型和结构结果来自[24-seed图结构原始记录](member-delivery-2026-10-20/map-seed-validation.json)：Unity 6000.6.2f1，2026-10-20 08:53:33（UTC+8），基于 commit `193958acad7a0959d1a775c9b9e7b48442bf37fa` 的当前工作区，在运行中的 Unity Editor 执行实际生成器。每 seed 生成三次，中间插入另一 seed；路径、类型、奖励 seed 与邻接保持一致。全部 seed 均通过5–6主路径、首房战斗、第四房休整、普通边双向、相邻类型不重复、休整可达、单条汇合分支、Boss终端检查。

表中“通过”仅指上述自动图结构断言。实机列单独记录实际覆盖的 seed；没有运行证据的手工检查继续保留待验。

| seed | 组员原记房数 | 组员原结果 | 整理后的历史结论 | 当前主路径长度 / 类型 | 当前结构结果 | 当前实机检查 |
| --- | --- | --- | --- | --- | --- | --- |
| 20261005 | 6 | PASS | 原报通过，缺原运行证据 | 6 / Combat→Elite→Combat→Rest→Shop→Combat | 通过 | 自动主路径 / Boss / 39–40通过；手工待验 |
| -1 | 5 | PASS | 原报失败：步骤明确写宝箱房卡死，撤销旧 PASS | 5 / Combat→Treasure→Combat→Rest→Combat | 通过 | 宝箱自动回归及现场输入冒烟通过；手工待验 |
| -2147483648 (`int.MinValue`) | 5 | PASS | 原报宝箱软锁，不能判通过；当前路径无宝箱，需核版本 / 路线 | 6 / Combat→Shop→Blessing→Rest→Elite→Combat | 通过 | 待验 |
| 2147483647 (`int.MaxValue`) | 6 | PASS | 原报通过，缺原运行证据 | 6 / Combat→Shop→Blessing→Rest→Elite→Combat | 通过 | 待验 |
| 0 | 5 | PASS | 原报通过；原记长度与当前不同 | 6 / Combat→Shop→Blessing→Rest→Elite→Combat | 通过 | 待验 |
| 1 | 5 | PASS | 原报宝箱软锁，不能判通过 | 5 / Combat→Treasure→Combat→Rest→Combat | 通过 | 待验 |
| 2 | 5 | PASS | 原报通过；原记长度与当前不同 | 6 / Combat→Elite→Combat→Rest→Combat→Treasure | 通过 | 待验 |
| 3 | 6 | PASS | 原报通过；原记长度与当前不同 | 5 / Combat→Blessing→Combat→Rest→Combat | 通过 | 待验 |
| 4 | 5 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Shop→Combat→Rest→Blessing→Combat | 通过 | 待验 |
| 5 | BLOCKED | BLOCKED | 原报阻塞：宝箱房卡死 | 5 / Combat→Treasure→Elite→Rest→Blessing | 通过 | 宝箱 E 交互 / 回访自动通过；手工待验 |
| 6 | 6 | PASS | 原报通过，缺原运行证据 | 6 / Combat→Elite→Shop→Rest→Shop→Blessing | 通过 | 待验 |
| 7 | 6 | PASS | 原报通过；原记长度与当前不同 | 5 / Combat→Blessing→Shop→Rest→Treasure | 通过 | 待验 |
| 8 | 6 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Blessing→Combat→Rest→Elite→Combat | 通过 | 待验 |
| 9 | 5 | PASS | 原报宝箱软锁，不能判通过 | 5 / Combat→Shop→Combat→Rest→Combat | 通过 | 待验 |
| 10 | 2 | PASS | 原报房数异常且 39/40 BLOCKED，撤销旧 PASS；当前生成6房 | 6 / Combat→Treasure→Combat→Rest→Combat→Treasure | 通过 | 宝箱 E 交互 / 回访自动通过；手工待验 |
| 11 | 5 | PASS | 原报通过，缺原运行证据 | 5 / Combat→Elite→Combat→Rest→Combat | 通过 | 待验 |
| 12 | 5 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Blessing→Combat→Rest→Combat→Blessing | 通过 | 待验 |
| 13 | 6 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Blessing→Elite→Rest→Blessing→Treasure | 通过 | 待验 |
| 14 | 5 | PASS | 原报宝箱软锁，不能判通过 | 5 / Combat→Shop→Treasure→Rest→Shop | 通过 | 待验 |
| 15 | 5 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Treasure→Blessing→Rest→Treasure→Combat | 通过 | 待验 |
| 16 | 5 | PASS | 原报宝箱软锁，不能判通过 | 5 / Combat→Elite→Blessing→Rest→Elite | 通过 | 待验 |
| 17 | 6 | PASS | 原报宝箱软锁，不能判通过 | 6 / Combat→Blessing→Combat→Rest→Combat→Treasure | 通过 | 待验 |
| 18 | 5 | PASS | 原报宝箱软锁，不能判通过 | 5 / Combat→Shop→Combat→Rest→Combat | 通过 | 待验 |
| 19 | BLOCKED | BLOCKED | 原报阻塞：宝箱房卡死 | 6 / Combat→Treasure→Combat→Rest→Combat→Blessing | 通过 | 宝箱 E 交互 / 回访自动通过；手工待验 |

## 缺陷与口径复核

### MAP-01：封存遗物库清房后无法正常打开导航

组员原报告：seed -1 的操作为重开、入口选第1个赐福、进入第1个房间、击败怪物、选第3个赐福、进入第1个候选房、完成宝箱交互，之后没有出口。seed 5、19 也被记为宝箱房阻塞，其他多行一面记录同类缺陷、一面标 PASS。原报告未提供这些 seed 各自的节点 ID、San、截图或日志。

本次修改前的静态审查确认：宝箱模板 `treasure_room.json` 的两扇门均只有 `from`，没有 `to`；`DrownedPortCampaign.IsNearExit()` 仅将 `to` 非空的门识别为出口。宝箱交互会完成清房，但常规 E 键开导航仍依赖有效出口。这是模板出口元数据与交互规则不匹配，不能归因于某个 seed 的房图没有连边。`Playable.unity` 实际引用该元数据，问题不限于原报告列出的 seed。

已实现的修复：保留宝箱原有 `from` 门位，由运行时优先使用模板的 `to` 出口；只有模板完全没有 `to` 出口时，才将已有 `from` 门用作导航交互点。实际可选目的节点仍由 seed 房图决定，从尽头模板的入口位置离开也能按图回溯。通用提示改为“出口”，避免引导玩家寻找并不存在的后门。

修复前新增回归已复现失败：Unity 6000.6.2f1，2026-10-20 08:51:33–08:51:36（UTC+8），运行 ID `7330da3a-9044-4dfd-b9b9-c85768b91fff`，seed -1、节点 `room-02`，0通过 / 1失败。宝箱完成后在入口门位注入 E 键，预期 `RoomChoiceOpen == true`，实际为 `false`。见[修复前失败记录](member-delivery-2026-10-20/before-fix-test.json)；修复前失败不计为修复后通过。

修复后自动回归已通过：`TreasureEntranceAllowsLeavingAndRevisitingWithoutRepeatingReward` 在一次测试中依次覆盖 seed -1、5、10、19。全部从 `room-02` 宝箱清房后通过 E 打开导航，确认存在 `room-03` 候选；回访 `room-01` 不重刷怪、再访 `room-02` 不重复回血、不改变奖励数 / San / 已清计数，最后进入 `room-03`。新增回归包含在本次[PlayMode75/75原始结果](member-delivery-2026-10-20/playmode-results.json)中。

运行方式为 PlayMode 测试传送角色到交互点、通过 Unity InputSystem 注入 E 键，战斗推进使用 `DebugDefeatEncounter`，选房使用 `TryTravelTo`。它覆盖实际输入处理与出口判定，不等于人工移动、手工战斗、鼠标选择导航或完整试玩。

额外现场输入冒烟已完成：Unity 6000.6.2f1，2026-10-20 08:57:04（UTC+8），seed -1、`room-02`，见[现场导航状态记录](member-delivery-2026-10-20/runtime-navigation.json)。宝箱交互时 HP 60→66、已清普通房数1→2；San保持90，持有赐福保持 `maw_shell` / `maw_feast`。门位 E 打开导航后可选 `room-03`、已清 `room-01`；回访宝箱后 HP仍66、已清数仍2、San和持有不变，再次 E 导航正常。本次现场冒烟同样使用坐标传送、调试清怪和 InputSystem 注入，导航改为数字键输入，没有以手工步行或手工战斗充数。

[宝箱房 Game View截图](member-delivery-2026-10-20/treasure-runtime.png)记录 seed -1 回访后的 `room-02`、San90与导航打开状态。截图为733×678，实际显示“封存遗物库”、下一房与已完成可回溯选项；该截图只证明本次画面与局部导航，不代表所有分辨率和整局视觉验收。

### MAP-02：seed 10“总共只有2房”缺少生成长度依据

原报告将“2”与要求的5–6比较，却未说明这是生成节点数、实际访问数、清房数还是战斗房数，也未列房间类型和节点 ID。

当前代码 `RoomGraphGenerator.Generate(seed)` 用 `Random.Next(5, 7)` 决定主路径长度，再生成相应数量节点。本次 Unity 实际生成记录已确认 seed 10 有6个主路径节点：`Combat→Treasure→Combat→Rest→Combat→Treasure`，另有 `branch-3` 商店分支；第二房为宝箱。当前生成长度符合要求，“只生成2房”的结论不成立。原表“2”究竟是什么计数仍无原始证据；被宝箱出口卡住后的已访问或已清数量不能作为总生成数量。宝箱之后的实际可达性由导航回归另行确认。

### MAP-03：原表缺少足以复验各项 YES 的材料

原表覆盖 seed 数量符合交接要求，但没有提供每个 seed 两次重开的房图对照、至少5个明确分支回溯路线、同型不同节点领奖记录，以及完整的39/40快照与回稳操作记录。即使当前自动结构检查全部通过，这些手工项目仍需单独验收。

## 宝箱软锁的手工补验路线

本节为可复验步骤，不代表已执行。分别以 seed -1、5、10、19 重开：领取入口赐福，进入 `room-01`，完成战斗并确认奖励，进入 `room-02` 宝箱房，领取宝箱。记录当前节点、HP、San、已清普通房数和奖励数。

移动到该宝箱模板原有入口门位按 E，预期打开导航，并能看到 `room-03` 和已清 `room-01`。先回到 `room-01`，确认不重刷怪，再回到 `room-02`，再次尝试宝箱交互，确认 HP、San、奖励数和已清计数没有重复增加；随后在门位按 E 并前往 `room-03`。应分别保存清宝箱、门位开导航、回访及到达下一房的截图或状态记录。若使用调试清怪、脚本定位或直接 API 选房，必须如实标注。

## 本次复验清单与证据范围

| 检查项 | 当前结果 | 必需证据 / 边界 |
| --- | --- | --- |
| 原交付归档及 PASS / BLOCKED 矛盾整理 | 已完成 | 原表保留，本页明确历史状态 |
| 24个 seed 生成一致性、主路径长度 / 类型、相邻类型、汇合分支、普通边双向、休整可达 | 自动结构24/24通过 | [图结构记录](member-delivery-2026-10-20/map-seed-validation.json)；不含手工走图 |
| 宝箱清房后通过 E 打开导航并进入下一房 | -1 / 5 / 10 / 19 自动回归通过；-1现场输入冒烟通过 | [PlayMode结果](member-delivery-2026-10-20/playmode-results.json)、[现场记录](member-delivery-2026-10-20/runtime-navigation.json)；测试定位交互点，自动回归API选房，额外现场冒烟数字键选房 |
| 宝箱房实际 Game View 表现 | seed -1 / room-02局部画面已检查 | [733×678截图](member-delivery-2026-10-20/treasure-runtime.png)；回访后、San90、导航已打开，不代表全分辨率验收 |
| 每 seed 重开两次、比对房图 | 待验 | 自动确定性检查可另记；不得冒充24个 seed 的手工重开 |
| 至少5个 seed 的实际分支与回溯；同型不同节点分别领奖 | 待验 | 路线、节点 ID、领奖及回访状态 |
| 手工战斗、末波后领奖、取消保持候选、领奖前禁行、回访不刷怪 / 不重复领奖 | 待验 | 明确输入步骤与前后状态；调试击败遭遇不算手工战斗 |
| 第三房 San 39隐藏 / 40显示、界面快照、关闭重开更新 | 现有自动回归通过；手工教学路线待验 | `Boss39And40SnapshotsRestRecoveryAndOneTimeFallbackUseRealCampaign`；使用调试准备第三房与San状态，未补24个seed手工路线 |
| 休整 +30、无可用休整时免费回稳仅一次 | 现有自动回归通过；手工路径待验 | 同上；自动断言39→69休整、39→40回稳及仅触发一次 |
| 完整一局体验 | 手工待验；自动主路径 / Boss流程通过 | 自动流程使用API选房和调试清怪；完整体验仍需入口→战斗→领奖→分支→回溯→休整→Boss→领奖→重开 |

后续人工补验仍需记录测试时间、Unity版本、代码 commit 或工作区修改范围、场景、seed、节点 ID、执行方式及实际观察。本次新增实机检查围绕出口与回访，未覆盖的手工项目继续保留待验。

本次 EditMode 全量运行133通过 / 0失败 / 0跳过，运行 ID `d122a743-acd9-453a-b010-9c62b86a2d6c`，2026-10-20 08:54:10–08:54:12（UTC+8）；见[EditMode原始结果](member-delivery-2026-10-20/editmode-results.json)。它与上述24-seed图记录共同支持代码 / 数据结构回归，不替代尚未执行的手工项目。

本次 PlayMode 全量运行75通过 / 0失败 / 0跳过，运行 ID `0877a87c-262a-41bc-9600-62ead776b9e0`，2026-10-20 08:54:43–08:55:45（UTC+8）；见[PlayMode原始结果](member-delivery-2026-10-20/playmode-results.json)。其中包含新增4-seed宝箱输入回归，以及既有领奖防重、主路径 / Boss、39/40快照、休整和一次回稳、死亡重开回归；它不等于24个 seed 的完整人工验收。
