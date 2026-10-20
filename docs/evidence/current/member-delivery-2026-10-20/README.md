# 组员交付整合与验证 · 2026-10-20

> 开发记录署名：Shen Hanyang

本轮整合 `Member5_delivery.zip`、`current.zip` 和 `week3-map-manual.md`，修复实际阻塞并补运行证据。Unity6000.6.2f1，基准提交 `193958acad7a0959d1a775c9b9e7b48442bf37fa` 加本轮工作区修改；场景仍为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

**实际结果：EditMode133/133、PlayMode75/75，共208项通过，0失败、0跳过；24个seed的房图数据检查全部通过。**

| 变化 | 结果 |
| --- | --- |
| 宝箱房出口 | 保留原门位；模板有to时优先用出口，完全没有to时允许从已有from门离开。目的节点仍由seed图决定，通用提示改“出口” |
| 赐福用例 | 数据复核、当前规则及测试映射入库；补16个余额边界样本，保留低余额选择钳零行为，未修改服务/配置 |
| 5号样片 | 保留已有五张PNG，补ORA、色板、来源与预览；六张复核贴图按PPU48实际导入检查通过，重建器跳过此独立样片目录以保留设置 |
| 地图表 | 原件逐字节保留，历史报告、当前结构和实际交互分开记录；seed10当前是6个主路径房间 |

**原始验证证据。**

- [修复前失败](before-fix-test.json)：新增宝箱E键出口回归0过/1败，失败位置seed -1、room-02。
- [EditMode结果](editmode-results.json)：2026-10-20 08:54:10–08:54:12（Asia/Shanghai），133过/0败/0跳过，包含已有111项、16个赐福边界和6个实际样片导入检查。
- [PlayMode结果](playmode-results.json)：08:54:43–08:55:45，75过/0败/0跳过，包含已有74项和新增宝箱回归；新用例覆盖seed -1、5、10、19的领奖、E键开导航、回访不重奖/不重计数及继续到第三房。
- [24-seed结构](map-seed-validation.json)：实际Unity编辑器调用生成器，每seed生成三次并穿插另一seed；记录长度、房型、RewardSeed、邻接、休整可达、分支汇合与双向普通边，24行全部通过。
- [实时导航冒烟](runtime-navigation.json)：08:57:04，seed -1、room-02，宝箱HP60→66，San90；回访仍HP66、清房计数2、持有未重复，E导航显示room-03/room-01。
- [实际Game View](treasure-runtime.png)：733×678，封存遗物库导航面板含下一房与已完成可回溯房；本次已目视检查标题、状态和中文按钮。

PlayMode回归和额外冒烟通过InputSystem注入E/数字键，角色传送到作者标定坐标，前置战斗用DebugDefeatEncounter清场。它们经过实际Update/IsNearExit，未绕过出口判定；不等于手工走位战斗或整局体验。测试中的控制生命值不属于玩法数值修改。

样片离线检查 `python tools/validate_entrance_sample.py`（Pillow）已通过PNG/ORA/合成、22色、二值Alpha、来源散列和预览副本检查；实际Unity导入另由6个EditMode资产用例验证。来源和编辑入口见[样片说明](../../../../gdd/design/art/source/entrance_ppu48_sample/README.md)。

本轮没有重新打Windows包，没有手工走完24seed、至少5条分支路线、完整一局或全分辨率/手柄验收。没有补造4号交付，没有新增样片绘制，也没有把其余六房、正式敌人/Boss、清雾内容、义肢、存档或赐福完整平衡标为完成。

按成员区分原交付、本轮补齐和未完成项，见[六人状态](../../../handoffs/2026-10-20-分工交付状态.md)。详细记录：[地图](../week3-map-manual.md)、[赐福数据](../week3-blessing-data-review.md)、[赐福用例](../week3-blessing-san-test-cases.md)。
