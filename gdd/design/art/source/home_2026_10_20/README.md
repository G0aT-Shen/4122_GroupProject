# 家｜环境与独立 NPC 美术源稿

> 开发记录署名：Shen Hanyang
>
> 日期：2026-10-20。原始美术由内置 image_gen 生成。后续已将同一源图拆为运行层，导入 Unity 的家地图、独立医生与摆渡人，并接入家具和渡船；运行验证见[家的接入记录](../../../../../docs/evidence/current/home-integration-2026-10-20/README.md)。用户最终审美验收仍待试玩判断。

## 当前有效标准

- 保持 **2:1 斜俯视**。地图为**一个更大的规整方形**，不采用零散外伸建筑组成的异形校园。
- 三间功能房保留明确分隔；改造室、封帘祷室、调查室须有足够纵深，门口和家具周围留出活动地面。整体变大后，房间也相应扩大。
- 家具按用户指定的早期版本恢复体量和造型，见 [家具参考](furniture-reference.png)：有软垫与腿托的手术椅、长工作台、黄铜抽屉柜、大调查桌、书架和完整帘龛。不能把家具缩成微型摆件来制造空旷。
- 地图不烘焙 NPC。鸟嘴医生与骷髅船夫分别生成独立透明 PNG，后续作为独立物件布置；不因素材称呼调整当前代码里的角色 ID 或剧情命名。
- 医生采用欧洲中世纪风格的鸟嘴面具医师设计；摆渡人采用持木桨的骷髅船夫设计。此为用户指定的幻想形象，不作为历史复原结论。

## 本轮文件

| 文件 | 用途 |
| --- | --- |
| [home-square-furnished.png](home-square-furnished.png) | 当前大方形、三间大房、放大家具、无 NPC 的场景原图，1536×1024 |
| [room-layout-reference.png](room-layout-reference.png) | 放大家具前的大房间布局输入 |
| [furniture-reference.png](furniture-reference.png) | 用户点名的早期家具造型与体量参考；其中 NPC 不作为地图交付 |
| [plague-doctor-source.png](plague-doctor-source.png) | 鸟嘴医生独立透明原图，1024×1536 |
| [skeleton-ferryman-source.png](skeleton-ferryman-source.png) | 骷髅船夫独立透明原图，1024×1536 |
| [NPC 尺度预览](exports/npc-scale-preview.png) | 两张 160×192 Sprite 的 2 倍最近邻预览，背景仅用于查看轮廓 |
| [医生 Sprite](exports/plague-doctor-idle-sw.png) / [船夫 Sprite](exports/skeleton-ferryman-idle-sw.png) | 单方向静态候选导出，PPU48，二值透明、项目基线调色板 |
| [prompts.json](prompts.json) | 本轮最终环境、两名角色及相关迭代的完整提示词 |
| [manifest.json](manifest.json) | 尺寸、来源、散列、颜色与 alpha 检查及未完成边界 |

使用内置 `image_gen`，没有使用 CLI/API 生图回退。原图保留生成结果和原有 alpha。小尺寸 NPC 仅作裁切、最近邻缩放、映射既有调色板和 alpha 二值化，未用程序画人物或去背。

在项目根目录运行 `tools/prepare_home_art.py` 可重建小尺寸导出与清单。检查结果：两张 160×192 导出均未触碰画布边缘，alpha 仅为 0/255，分别使用基线色表内 17 / 22 色。原始角色 PNG 的透明通道已检查；大图黑色显示区域不能据此推断为不透明背景。

## 原始美术交付阶段记录（历史）

当前环境是**整张美术参考图**，不是可替换进 Playable 的正式分层地图。提示词请求过更高分辨率，但工具实际输出为 1536×1024；本轮保留真实分辨率，没有放大冒充新增细节。角色是单张静态造型，不包含转向或动画。

本轮没有更改运行场景、碰撞、交互点、相机或 UI，没有做游戏内遮挡、行走、NPC 比例或按钮验证。现有家的可玩实现仍为白盒。接入时须将地板、墙与家具按遮挡关系拆分，按实际体量和 PPU48 校准，再检查三房通行、前墙遮挡、家具比例、交互范围和相机跟随；不能仅把整张参考图铺在旧白盒下就声称完成地图。
