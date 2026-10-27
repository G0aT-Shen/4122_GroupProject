# 雾港新增房间美术包 · 2026-10-20

> 开发记录署名：Shen Hanyang

用户授权用内置 `image_gen` 按现有地图规格补充地图；最新范围与反馈以 [CURRENT_STANDARD.md](CURRENT_STANDARD.md) 为准。**已有入口与沉水广场均保留。新增交付为5种战斗地图，另加赐福、精英、休整、商店、宝箱、Boss各1种，共11种；后续授权已将11套正式接入Playable。** 这些是本轮Codex使用生图工具补做的资产，不能混算为5号组员原交付或手绘贡献。玩法接入和视觉认可分别验收，完整结果见[本轮证据](../../../../../docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)。

| 新图 | 类型 | 空间与地标差异 | 目标画布 |
| --- | --- | --- | --- |
| 潮蚀干船坞 | 战斗 | 长水槽、双木桥、偏右开阔战斗区、船肋骨架 | 1920×1344 |
| 链炉铸造场 | 战斗 | 削角工业场地、齐地转盘、交叉直线与环形走位 | 1920×1344 |
| 隔离鱼市 | 战斗 | 错列低摊、缺口栈道、双战斗口袋、腐朽棚架 | 1920×1344 |
| 潮汐档案馆 | 战斗 | 低矮港务图柜、中央交叉通道、两侧绕行 | 1920×1344 |
| 断星观测台 | 战斗 | 外缘破损平台、偏置星仪、弧形绕行和直线战斗区 | 1920×1344 |
| 封祷赐福祭坛 | 赐福 | 雕刻祭坛、封蜡祷文、三种克制静态神性色 | 1920×1344 |
| 断链钟卫礼拜堂 | 精英 | 后置巨型锈钟、断链、开放决斗区 | 2112×1440 |
| 煤灯水盆休整间 | 休整 | 小石水盆、木凳、静态煤灯、安全环行 | 1920×1344 |
| 旧契货栈商店 | 商店 | 低柜台、吊秤、周边货物分区 | 1632×1200 |
| 封存遗物宝箱库 | 宝箱 | 单箱地标、封蜡圆环墙饰、单门前进至新房 | 1632×1200 |
| 潮蚀主教堂 | Boss | 破损后殿、静态硬边地面光块、宽阔战场 | 2496×1632 |

## 源稿、导出与生成记录

- `generated/`：内置生图工具的原始PNG，包含整图、去除直立物件的地面稿、透明结构/物件稿。原始文件保留，不把目标尺寸当成工具实际返回尺寸。
- `prompts/`：逐图逐次工具请求保留作溯源。档案馆v1退稿、v2高柜稿及被排除的新入口原图已于2026-10-25移出活动目录；档案馆仍采用现有v2整图与v3低柜结构稿。旧Boss的三张生成原图、ORA及provenance同步退役，新座堂唯一制作源为 [2026-10-25选定新图与配件](../boss_cathedral_rebuild_2026_10_25/README.md)。完整旧版清单及恢复方式见 [清理记录](../../../../../docs/evidence/current/retired-content-cleanup-2026-10-25/README.md)。
- `rooms/<id>/<id>.ora`：可编辑OpenRaster四层源稿，自下而上为ground、architecture、props、foreground；可用支持ORA的像素/图像编辑器打开。
- [Unity资源目录](../../../../../Assets/_Project/Art/Environment/RoomExpansion48/)：每房四层、合成图、原始整图的目标尺寸参考稿、manifest及独立玩法`room.json`；`Prefabs/`为纯美术预览，`GameplaySprites/`为派生遮挡切片，`PlayablePrefabs/`为正式玩法预制体。
- [预览场景目录](../../../../../Assets/_Project/Scenes/RoomExpansion48/)：独立预览，包含CA-01静态Sprite作尺度参考，不包含角色控制器或战斗逻辑。
- [五种新增战斗地图总览](previews/five-new-combat-rooms.png)、[全部新增地图](previews/all-new-rooms.png)。`previews/unity/` 是Unity实际Sprite渲染的检查图，包含CA-01尺度参考；与手工战斗试玩区分。

生成工具仅披露内置image_gen，未披露具体模型版本。生成和删除图像内容由生图工具完成；确定性脚本只负责最近邻尺寸归一、项目24色色板且无抖色、二值Alpha、透明结构稿的区域分组切片、预览与ORA打包。结构稿按记录在manifest里的区域掩膜分到建筑、道具、前景；掩膜不参与碰撞。分组对透明稿的像素是无损分区，四层合成应与地面稿加透明稿的结果逐像素一致。

独立生成层可能与最初整图存在模型重绘差异，因此交付合成以四层重组结果为准，`plate_reference.png` 仅保留原始构图参考；不能宣称所有图层是对整图逐像素无损抠出。原图实际尺寸、输入散列、目标尺寸和处理方式逐图登记在manifest/provenance里。**本包不是目标尺寸的原生手工像素绘制稿，也不以改PPU或放大旧地图冒充新画。**

## 导入与逻辑坐标

统一PPU48、Single Sprite、Full Rect、Point、无压缩、无Mip、Clamp、Max Size4096、无NPOT缩放；全画布四层共用中心Pivot。常规房间视觉画布是逻辑画布宽高的3倍，48px视觉单元对应16px逻辑单元，世界画布宽高为视觉像素÷48。入口例外不用于本包，因为既有入口保持原样。

[干船坞4×4样区](samples/drydock_4x4/alignment.json) 在视觉坐标(720,432)裁切192×192，对应逻辑坐标(240,144)裁切64×64；原点均对齐48/16网格。它证明坐标变换和裁片尺寸；本轮新图使用独立玩法布局，未套用旧房碰撞。画布网格不等于每个生成地标天然对齐碰撞。

## 正式玩法接入

11图各自的`room.json`记录可行走多边形、障碍底座、门触发器和玩家/敌人/奖励标记；坐标为视觉像素÷3、Y向下的逻辑图像像素，运行按16像素/世界单位换算。布局作者为Shen Hanyang，工具和注释图见`tools/author_room_expansion_layouts.py`与本目录`layouts/`。注释图只作QA标示，不是重新生成的美术稿。

派生`GameplaySprites/`将高物件切为独立脚底排序块并保留剩余原图层，逐像素重组检查见[切片报告](gameplay-slices.json)。`RoomExpansionGameplayBuilder`导入这些切片并生成11个`PlayablePrefabs/`，更新现有Playable的房间目录。原8项兼容引用保留，追加11项后共19项引用；当前实际美术选择是原入口、首战沉水广场及11套新增环境，单局不保证全部出现。

`CampaignRoomCatalog`不消耗房图/奖励随机数：入口与首战继续选原资源，后续战斗按seed排列五张新图，各特殊房型选对应新图。新增环境接入相机取景、脚底排序和角色轮廓覆盖查询；按2026-10-28用户要求，全部地图保持不透明实体遮挡，详见[现行标准](../../../../../docs/development/foreground-occlusion-current-standards.md)。碰撞与`RoomNavigation2D`共用边界及障碍多边形，敌人按碰撞半径绕行。正常路线在入口后包含6–8房（含特殊房，不计入口与Boss），清完至少3个非入口/Boss房且San≥40仍可提前进入Boss；离房后不返回旧节点。

此处描述实现范围。静态连通报告、切片一致及纯美术预览均不能替代运行中的移动、战斗、交互和完整体验验收；实际验证结果与未验证内容统一见[玩法接入证据](../../../../../docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)。

## 复核与重建

在项目根运行 `tools/prepare_room_expansion48.py`（Pillow和NumPy）整理已有生成稿；`--verify`核对尺寸、24色、二值透明、四层重组、ORA合成、48px画布网格并更新资产检查报告。其646个旧资源散列基线记录独立美术阶段的保留范围；后续正式接入会修改Playable引用，该历史报告不是要求运行场景永远不变。不得使用整理命令覆盖后续在ORA中手修的源稿；有手修时先把源稿另存并按图层同步PNG。

Unity执行 `Whisper > Levels > Build New Room Art Previews 48`，仅导入本包并建立独立预览；读取实际Importer与Sprite的尺寸和PPU，输出 `unity-import-report.json`。该入口不注册房图，也不修改原入口或沉水广场；需要玩法接入时使用下面的独立流程。

1. `python tools/author_room_expansion_layouts.py`生成11房布局和QA注释图；`--verify`核对当前JSON及连通结果，不重建布局。
2. `python tools/prepare_room_expansion_gameplay.py`按布局派生遮挡切片并验证上层图像逐像素重组。该工具重写派生目录，不重绘原始四层。
3. Unity执行`Whisper > Levels > Integrate Expansion Rooms Into Playable`，生成玩法Prefab并更新现有Playable房间引用，保留该场景中的玩家及原房配置。完整`Build Playable Drowned Port`也会注册新图，但会重建整个Playable，使用前先准备派生资源并保存手工修改。

整图与生成层仍需用户判断视觉效果；接入、自动测试或技术预览不代表手工整局、正式ENV全部通过或M-03整体完成。本轮没有把新图写成原生手绘，也没有将档案馆重做稿写成用户已认可。

用户后续已删除回溯功能；宝箱单门只作为前进出口，不能返回旧节点。历史提示词内的返程描述由 [ADR-0018](../../../../../docs/decisions/ADR-0018-forward-only-rooms.md) 替代。
