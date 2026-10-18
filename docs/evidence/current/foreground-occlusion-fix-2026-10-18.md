# 前景遮挡修正（2026-10-18）

> 开发记录署名：Shen Hanyang

用户截图位于沉水广场 `pillar_south`。角色脚底约 `(-0.82111, -5.05976)`，已经站在柱前，但外层 SortingGroup 仍固定为 1000，被排序为 1451 的柱子覆盖。子角色排序虽然为 1506，无法改变外层组的前后关系。

## 修改

- 在 Playable、Week2CombatRoom 和 CA01 构建器中重新启用玩家根节点 YSort，以玩家脚底更新外层 SortingGroup；保留子角色排序。
- 前景淡出按当前实际渲染层级判定前后，避免淡出判定与画面顺序相反。
- 头部/躯干两个固定探测点改为当前 Sprite 导入轮廓的上身采样，跟随动作、视觉位移及左右翻转；再检测前景对应的不透明像素。透明镂空不触发淡出。
- 在角色动作和武器拖尾更新后检测遮挡。进入遮挡的首帧立即降至 42% 透明度，离开后平滑恢复。

角色图集保持不可读，使用 Unity 已导入的 PhysicsShape 轮廓缓存采样，不修改角色图集导入或相机规格。角色轮廓为导入多边形的近似，前景透明判断使用其真实 alpha。本轮没有修改攻击时序、伤害、移动、碰撞、角色动作或武器特效。

## 验证

Unity 6000.6.2f1，连接当前 Editor 顺序执行：

| 范围 | 结果 | 原始记录 |
|---|---|---|
| EntranceArtwork、ForegroundOccluder2D、YSortRenderer EditMode | 8 通过 / 0 失败 / 0 跳过 | [JSON](foreground-occlusion-fix-2026-10-18/editmode-results.json) |
| ForegroundOcclusion、CA01WeaponTrail、PixelVfxTrial、Combat PlayMode | 33 通过 / 0 失败 / 0 跳过 | [JSON](foreground-occlusion-fix-2026-10-18/playmode-results.json) |

新增四项遮挡回归覆盖实际南柱前后排序、入口柱边冲刺时旧探测点同时漏判、镜像和视觉位移、透明洞及离开后的恢复。测试期间现行角色/特效清理的独立工作也在进行；这里只记录本轮实际返回的 33 项结果，不沿用此前预计数量。

实机同位置检查：柱前玩家组 1506 > 柱子 1451，柱子 alpha 1，角色完整显示；柱后 `(0,-3.5)` 玩家组 1350 < 柱子 1451，柱子 alpha 0.42，角色可见。临时相机为 480×360、48 像素/单位、同一构图，已全部销毁。

![同位置前后对比](foreground-occlusion-fix-2026-10-18/comparison.png)

![柱前与柱后](foreground-occlusion-fix-2026-10-18/occlusion-cases.png)

## 试玩状态与回退

操作前保存 [原试玩快照](foreground-occlusion-fix-2026-10-18/user-state.json)。验证完成已恢复同一已清场 `room-01`、第 2 波、HP16 / San82、`sun_brand` 与 `sun_ember_shield`、原朝向和位置。候选、已领取奖励、清场节点和房间赐福状态核对一致；输入正常、timeScale 1、未留临时相机，Playable 保持播放。最终状态见 [JSON](foreground-occlusion-fix-2026-10-18/final-state.json)。

修复前文件保存于工程 `tmp/foreground-occlusion-baseline-2026-10-18/`。如需回退，只撤销本次两个运行文件、构建器的根节点排序块和两场景对应的启用位；构建器与场景中已有其他工作，不能用整份旧文件覆盖或执行仓库 reset。既有动作/特效资源清理属于独立工作，不属于本次遮挡回退范围。
