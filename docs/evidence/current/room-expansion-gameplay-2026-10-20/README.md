# 新地图玩法接入与6–8房路线验证

> 开发记录署名：Shen Hanyang

2026-10-20接续会话“总结协作偏好”。用户要求将11张新图完整接入玩法，不提前去Boss的路线延长为入口后6–8间房，保留原入口、沉水广场及只向前的导航规则。

Unity版本为`6000.6.2f1`，运行入口为`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。原8项兼容引用保留并追加11项新图，共19项引用；入口及首战仍选原资源，后续战斗按seed选择五种新环境，六种特殊房型选择各自新图。单局不保证出现全部新图。本轮全量EditMode157/157、PlayMode81/81，合计 **238项通过，0失败、0跳过、0未定**。

| 检查 | 当前结果 | 原始记录 |
| --- | --- | --- |
| 全量EditMode | **157/157通过，0失败、0跳过** | [结果](editmode-results.json)、[启动记录](editmode-start.json) |
| 全量PlayMode（含本轮新增物理检查） | **81/81通过，0失败、0跳过、0未定** | [最终结果](playmode-results.json) |
| 物理/渲染时序修复专项 | **2/2通过**；这两项已包含在最终81项内，不另加到238项 | [专项结果](playmode-timing-regression.json) |
| 独立布局复核 | 11图离线检查PASS；玩家安全半径8逻辑像素，属于静态几何检查 | [命令输出](layout-verification.txt)、[连通报告](../../../../gdd/design/art/source/room_expansion_2026_10_20/layouts/connectivity-report.json) |
| 美术资产检查 | 11图及记录的646项保留文件检查PASS；不等于玩法通过 | [命令输出](art-verification.txt)、[完整美术报告](../../../../gdd/design/art/source/room_expansion_2026_10_20/validation.json) |

最终PlayMode运行ID为`b2d1e54e-0c9f-4ab9-8281-71a6dc8d632c`，测试持续约86.17秒。测试器此前两次返回0项，不计入通过数；重载domain后已完成并确认完整81项。

## 实现与静态检查

新房使用各自`room.json`的可行走边界、障碍底座、门位、玩家/敌人/奖励标记；坐标为视觉像素÷3的逻辑图像坐标，按16像素/世界单位换算。碰撞与`RoomNavigation2D`共用边界和障碍几何；新房敌人按自身碰撞半径寻路，障碍物独立脚底排序并绑定真实角色轮廓遮挡。派生遮挡切片重组上层图像逐像素一致，见[切片报告](../../../../gdd/design/art/source/room_expansion_2026_10_20/gameplay-slices.json)；制作来源与重建见[美术包](../../../../gdd/design/art/source/room_expansion_2026_10_20/README.md)。

EditMode房图用例覆盖24个固定seed和1024个确定性随机seed：每条拒绝提前Boss的完整路线均为入口后6–8房，包含第四层休整，主线和替代分支长度相同，边严格增加深度，Boss终端无出边，重复seed复现节点/房型/奖励seed/邻接；三房后潜在Boss出口仍保留。导航用例检查障碍绕行、按体型通行、窄桥、大体型的安全接近点和受击后浅接触恢复，并按普通/精英/Boss实际体型检查战斗类新房的敌人出生及到玩家的路径。源码见[房图用例](../../../../Assets/_Project/Tests/EditMode/RoomGraphTests.cs)与[导航用例](../../../../Assets/_Project/Tests/EditMode/RoomNavigation2DTests.cs)。

离线布局工具按真实玩家`CircleCollider2D.radius=0.48`评估：对应7.68逻辑像素，向上取8像素做圆盘侵蚀，再逐像素洪泛检查出生、出口、交互和路径探针；敌人另按相应体型复核。干船坞上下桥各限定局部走廊独立检查，避免绕另一桥抵达探针而误判该桥可走；鱼市左侧窄道、干船坞水池和观测台缺口也有专门探针/阻挡检查。该工具报告明确`runtimePlaytest:false`，不把静态连通性写成实机走图。

## PlayMode方法与覆盖范围

新增用例源码为[RoomExpansionGameplayPlayModeTests.cs](../../../../Assets/_Project/Tests/PlayMode/RoomExpansionGameplayPlayModeTests.cs)。以下方法已在本轮最终全量复跑中执行并通过，验证范围以用例设置和下述限制为准。

- **11图逐房覆盖**：从生成器产生的真实节点中寻找每种美术实例，调用实际`EnterRoom`载入正式Playable中的玩法Prefab，检查边界/障碍碰撞数量、真实出生、敌人波次、出口、交互和节点结算。该覆盖使用调试进入节点以隔离美术覆盖与提前Boss条件，不代表同一局自然经过11图。
- **真实刚体走动**：使用场景原玩家、半径0.48的圆形碰撞器及`Rigidbody2D.MovePosition`逐个固定物理步移动；临时禁用`PlayerController`，防止正式移动器覆盖测试位移。每步最多约0.075世界单位，检查实际刚体到位、边界可行走性及与实体碰撞器的距离，允许约0.025单位接触误差，结束后恢复控制器和时间比例。这是自动物理探针，不是WASD手工试玩。
- **窄路与双桥**：鱼市左侧窄道使用人工指定的安全中心线往返，避免把为敌人增加余量的粗网格A*当作窄道玩家移动器。干船坞逐桥先把刚体定位到该桥本岸，再沿强制经过该桥桥面的中心线双向实走；不将“到某个桥头可达”冒充“该桥自身可通行”。从各房真实出生点到交互/奖励/出口的通路由11图用例另行检查。
- **交互与奖励**：服务房从实际出生位置刚体走到交互点，再向InputSystem新增键盘设备注入E事件；离房同样走到门位，以E打开导航、数字1选择下一节点。输入经过实际InputSystem与Campaign路径，属于自动事件注入。检查休整/商店/宝箱效果、奖励确认后才能结算、不能重复领奖、不能回旧节点或入口；重复交互前断言实际刚体距标记小于0.06，不再把已走到的玩家用`transform.position`无谓写回。战斗房用直接调试伤害清首波、再用`DebugDefeatEncounter`清剩余遭遇；检查第二波四个出生及寻路，未用正常攻击打完每场战斗。
- **完整路线状态机**：seed `0`、`-123`、`20261005`分别走主线和替代分支，拒绝中途Boss后完成6–8房，再选Boss并结算；使用正式Campaign旅行/奖励接口、调试清敌和必要的交互定位。领奖前将San恢复至100以隔离费用与路线测试，不能由此证明自然San预算、教学路径或完整实战平衡。
- **敌人绕障与遮挡**：独立物理场景用真实`EnemyChaser`、刚体、圆形碰撞器和实体墙检查绕端点追击及受击接触后的恢复。干船坞货物测试在可站立的西北后沿定位原玩家，使用实际导入Sprite、透明轮廓及`CoversPlayer()`检查脚底排序和0.42淡化；前后定位后均同步物理、等待两次`FixedUpdate`及实际渲染帧的`LateUpdate`，再检查排序与遮挡，前方还检查Alpha恢复为1。该遮挡用例是选点状态检查，不代表连续行走过程已录屏或全场景所有遮挡均人工验收。

## 失败记录与修复

初次及中间失败JSON保留供追溯，不计作最终通过证据。

| 记录 | 当时结果 | 原因与修正 |
| --- | --- | --- |
| [EditMode标记修复前](editmode-before-marker-fix.json) | 150通过、7失败 | JsonUtility会为缺省嵌套标记创建空对象；测试原先只判对象非空，误读缺省精英/Boss标记。改为检查`screenFootPx`完整性后才验证该出生标记。 |
| [PlayMode首次结果](playmode-initial-results.json) | 56通过、23失败 | 原入口JSON类型为`entry`，运行分支使用`entrance`，导致开局赐福不打开并连带UI/音频/流程用例失败；运行接口归一入口类型且保留原JSON。另发现铸造出口未给实际体型足够空间，已调整独立布局。 |
| [物理用例修正前](playmode-before-physical-test-fix.json) | 78通过、3失败 | 鱼市窄道使用敌人粗网格路线、桥测试从不适合的外部位置规划接近、货物后侧测试点过近外墙，均未正确隔离目标。改为窄道安全中心线、逐桥本岸初始化后双向刚体实走、真实货物可站立西北沿轮廓取样；保持玩家真实半径与实体碰撞检查。 |
| [物理/渲染时序修正前](playmode-before-timing-fix.json) | 79通过、2失败 | 服务房实走到交互标记后，测试又写`transform.position`且未同步，可能覆盖下一次`MovePosition`，赐福房出口首步落后约0.074；已删多余写回，改为断言刚体距标记小于0.06后直接重复交互。货物前方排序仍为575，恰对应旧后沿y=156；将刚体定位到前方y=213后只等待两次`yield null`，未必已过物理tick与插值更新，现明确等待两次`FixedUpdate`及后续真实`LateUpdate`。此轮仅修测试时序，未改产品代码、未放宽碰撞或排序断言；修复后专项2/2及最终全量81/81均通过。 |

独立几何复核另将铸造出口、档案入口各向内移3逻辑像素，鱼市篮筐底座下移2像素并缩小竖半径1像素，干船坞上桥口水池边下移3像素，并将旧5像素探针半径纠正为8像素。这些改动发生在新图独立布局，未重绘原始四层，也未修改原入口或沉水广场碰撞。相关注释图和连通报告保留在[layouts目录](../../../../gdd/design/art/source/room_expansion_2026_10_20/layouts/)。

## 运行画面

![11套新增环境在正式Playable中的相机画面总览](runtime-rooms-overview.jpg)

总览来自本目录11张`*-camera.png`。它们是在正式Playable中以调试方式进入生成节点、`Time.timeScale=0`时从运行相机取得的PNG，包含实际房间及角色/敌人，**不包含HUD**，也不是完整战斗或移动过程的录像。它们与前一阶段纯美术预览场景的图片分开记录。

| 环境 | 运行相机原图 |
| --- | --- |
| 潮蚀干船坞 | [camera PNG](combat_01_drydock-camera.png) |
| 链炉铸造场 | [camera PNG](combat_02_chain_foundry-camera.png) |
| 隔离鱼市 | [camera PNG](combat_03_quarantine_market-camera.png) |
| 潮汐档案馆 | [camera PNG](combat_04_tide_archive-camera.png) |
| 断星观测台 | [camera PNG](combat_05_broken_observatory-camera.png) |
| 封祷赐福祭坛 | [camera PNG](blessing_01_sealed_sanctuary-camera.png) |
| 断链钟卫礼拜堂 | [camera PNG](elite_01_bell_chapel-camera.png) |
| 煤灯水盆休整间 | [camera PNG](rest_01_lamplit_basin-camera.png) |
| 旧契货栈商店 | [camera PNG](shop_01_manifest_exchange-camera.png) |
| 封存遗物宝箱库 | [camera PNG](treasure_01_sealed_reliquary-camera.png) |
| 潮蚀主教堂 | [camera PNG](boss_01_drowned_cathedral-camera.png) |

[入口首赐福画面](entrance-offer.png)单独记录入口类型修复后初始候选可见；不将它作为新房HUD全分辨率验证。

## 当前边界

本轮未进行手工整局或Windows新构建，未用普通攻击和WASD在11图逐场打完；自动刚体移动时停用正式控制器，调试清敌、San重置和节点定位均如上披露。运行相机静态PNG只作画面证据，碰撞、交互及路线的自动验证由最终PlayMode结果和上述方法支持，仍不代表完整实战品质。深度难度缩放尚未实现，新6–8房长度的San预算、实战时长、重复感、材质/色板及地图美术仍需实际体验与用户判断。原5–6房核算只保留为历史模型，新增接入不代表完整M-05/M-10或正式ENV全项验收。

旧美术阶段的646项资源保留检查只涵盖其记录的文件；正式接入已更新Playable房间引用，不能据该报告宣称整个旧场景字节不变。资产报告仍保留`runtimePlaythroughVerified:false`和`userVisualApproval:false`，本轮不将代码/图片检查写成用户已认可。
