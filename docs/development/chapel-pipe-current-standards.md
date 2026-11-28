# 座堂铜管与听窗当前标准

2026-10-25 后续反馈取代同日早期画面与坐标：用户指定保留已生成的新座堂图，图中已有铜管，只重新生成同画风配件加入。不再叠加旧长管网；钟座与三通采用新配件图，人行门和墙灯保留图内绘制，封窗分件保持独立运动。新图可见地板、铜管与材质不能被隐藏地面稿或固定旧色板替换。当前源稿、坐标和来源见 [新图记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/README.md)。

当前脚底调查锚点为钟座(474,228)、人行门/内闩(517,211)、听窗/封窗(584,218)；钟座实体脚底(474,204)。墙面机关画面根点(580,188)，与可行走的脚底锚点分开。仍要求.38 world净空和入口连通。2026-10-25后续截图反馈明确为“地图显示偏窄，两侧空白太多”：Boss镜头改为等比铺满窗口，并沿用其他房间的角色边缘跟随与美术边界约束；不再以整张图同时入镜作为验收要求。三比例与交互点取景检查见[实玩修正](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/sun-mix-camera-framing-2026-10-25/README.md)。旧九宫格源图及其旧坐标已移入恢复备份，不能重建回运行地图。

开发记录署名：Shen Hanyang

以下为当前实现继续遵循的约束，旧九宫格和旧长管网制作步骤已移出活动目录：

- 「钟座下的铜管」在正式主教座堂实物处调查；钟座与三通独立，墙灯取原图的 `listening_lamp` 图层。只动态加载 `Investigation/Pipes/bell` 与 `manifold`，不加载旧长管零件。
- 石砌钟座使用物理碰撞与 A* 共用的脚底多边形，按脚底排序保持实体遮挡，不再淡化；遵循[全地图现行遮挡标准](foreground-occlusion-current-standards.md)。调查箭头和图标与实物分离，收录物证不能销毁常驻设施。
- 管声使用无词共鸣，战后靠近调查点可听，菜单遮挡或离开房间时安静。最终收录保存成功后才演示卡件、坠铁与铜片；动画完成停声，人门不动。保存失败允许重试，重入已封窗场景不创建新的管声。
- 新版制作入口为 `tools/prepare_boss_cathedral_rebuild.py`；旧 `normalize_chapel_pipes.py` 已退役，防止覆盖新钟座和三通。

当前源稿及画面见 [Boss新图与配件](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/README.md)，本轮旧版范围与恢复方式见 [清理记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/retired-content-cleanup-2026-10-25/README.md)。
