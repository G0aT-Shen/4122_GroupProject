# 家地图、家具功能与渡船接入

> 开发记录署名：Shen Hanyang。2026-10-20，Unity 6000.6.2f1。

运行入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。新档从家开始，靠近家具按 E；到渡口交互后，主角登船并互动，在船上选择“请鸦启程”，摆渡人撑船离岸后进入潮蚀庭院。关闭船上对话会下船，可重新准备。

## 实际功能

- 医生、手术椅和工作台：手臂、腿、心脏模板解锁、Lv1–3 制作升级、装配和卸下；下一次出发绑定实际战斗能力及 San 上限代价。
- 黄铜柜：材料、模块和上次带回收入；潮灯：永久 San 上限成长；回潮台：归来记录。
- 祷室：未知神名隐藏；知晓后解锁并选择下一次首次赐福的神系，不增加领取次数。
- 调查桌：真实证据与钟楼草图，研究后阅读下一次航路；书架：人物、环境证据、低语残章和已读状态。
- 渡口：准备摘要、主角登船与互动、船上确认、船夫摆桨、船与乘员共同离岸、黑场进入实际关卡。

价格、收入凭据、失败回滚及 GDD 规定与本轮取值的区别见[家具实现](../../../development/home-facilities-2026-10-20.md)，战斗能力和输入见[义肢战斗接入](../../../development/义肢战斗接入.md)。不赠送正式档案材料。

家具页面使用 Unity Canvas / TextMeshPro；船上准备页使用同一 Canvas 的左侧窄面板和较淡遮罩，让登船后的角色与船体仍然可见，并保留真实启程按钮、滚动和键鼠 / 手柄导航。旧快捷档案、家的主菜单及剧情呈现仍由保留的 UI Toolkit 路径承接。

## 资源与地图

沿用用户认可的三独立房、大方形场地和家具体量；同一原图拆为 49 层，加两名 NPC、船夫身体与木桨，以及海面，共实际导入 54 张 Sprite，PPU48。墙体与家具按脚底排序，遮挡角色时淡化；17 个家具脚底障碍与海岸边界组成实际碰撞。船体只存在于可移动船根节点，离岸后不会在原处留下第二条船。

用户在运行截图中指出主角偏大，随后明确 NPC 大小合适：本轮仅把家中及渡船主角的可见尺寸缩至原来的 80%，保持脚底位置；医生和摆渡人尺寸不变。进入关卡恢复原战斗比例，反复归家不累计缩放。

源图没有隐藏地板和完整动画：拆层时使用同源纹理补齐遮挡后的地面；医生为单方向静态 Sprite，摆渡人为身体与木桨分件绕握点摆动。主角登船复用已有行走、互动和待机动作。本轮未制作 NPC 多方向逐帧动画，义肢回旋斩仍复用已有攻击画面；不能将这些接入方式描述为新绘完整动画。

## 最终运行画面

| 内容 | Game View 记录 |
| --- | --- |
| 家的整体与人物比例 | [最终家图总览](home-overview.png) |
| 医生改造与装配 Canvas | [1920×1080](clinic-canvas-1920.png)、[1024×768](clinic-canvas-1024.png) |
| 祷室祈愿 Canvas | [1920×1080](shrine-canvas-1920.png)、[1024×768](shrine-canvas-1024.png) |
| 调查桌与航路 | [调查桌 1920×1080](study-canvas-1920.png)、[调查桌 1024×768](study-canvas-1024.png)、[航路 1920×1080](route-canvas-1920.png) |
| 船上准备窄面板 | [1024×768](pier-canvas-1024.png) |
| 祷室门口与进入战斗关卡 | [门口最终画面](prayer-door-walk-final.png)、[潮蚀庭院抵达](courtyard-arrival-final.png) |
| 登船、船上交谈、撑船离岸与转场 | [最终渡海 GIF](ferry-departure.gif) |

`ferry-departure.gif` 来自 `ferry-final-frames/` 中 26 张真实 Game View，采样跨度约 10 秒，[逐帧时间](ferry-final-frames/timing.json)随文件保存；它是运行采样记录，不是新绘动画或完整人工试玩录像。旧 `ferry-frames/` 为已弃用的诊断帧，不代表最终渡海表现。

## 验证方法与边界

[EditMode 全量结果](editmode-full.json)：183/183，通过。首次 PlayMode 结果保留于 [initial](playmode-initial.json)；[较早全量 playmode-full.json](playmode-full.json) 的 114 通过、1 失败为修复前历史，不是最终结果，不把失败或零项运行计入通过数。

**最终 PlayMode 全量结果：116/116 通过，0 失败、0 跳过、0 未定。** 原始记录见 [JSON](playmode-final.json) 与 [XML](playmode-final.xml)，runId 为 `d946a292-cd57-47f0-8e02-5ecfc1ea5764`，耗时约 131.03 秒。专项结果属于全量中的子集，不另行累加。

修复包括：按实际 `.48` 玩家半径、`.25` 网格与连续 CircleCast 检查所有站点；栈桥边缘向外补偿约 4 像素抵消岸线碰撞厚度，登船点避开灯座；对话关闭和场景停用不再启动失效的下船协程。旧赐福测试改为当前“数字选中 → Enter 确认”输入，并检查选中本身不扣费和不领取。

运行画面使用单独的 `Temp/HomeIntegrationReview/profile.json`。若展示已解锁功能，测试材料通过该临时档案的收入和结算接口准备；正式玩家存档未改动。程序控制实际游戏对象、菜单按钮和输入状态，不能当作用户亲自试玩或审美认可。[live-walk.json](live-walk.json) 记录了 REPL 未有效驱动输入的诊断尝试（输入、速度与位移均为零），不作为移动或门口通行通过证据。

祷室通行的通过证据为最终全量中的 `HomeFacilityCanvasPlayModeTests.HoldingSouthFromShrineMovesTheRealPlayerThroughItsDoor`：场景加载前创建测试键盘，经真实 Input System、`PlayerController` 与 `Rigidbody2D` 驱动玩家，在祷室按住 S 一秒跨过南门，松键后确认移动输入归零。测试使用正常 Update / FixedUpdate 循环，替代上述 REPL 不确定检查；它仍属于合成按键自动测试，不是人工走路验收。

检查收尾时已退出 Play Mode，Playable 场景无未保存修改，档案路径覆盖恢复默认，临时 Game View 尺寸已清除。

本轮没有重新打包 Windows Player，没有人工正常战斗整局，也没有新增配音或进行声音试听。最终截图和渡海采样不替代用户对视觉、角色比例、操作节奏及完整体验的判断；NPC 分件动作与未制作全方向逐帧动画的边界如上。
