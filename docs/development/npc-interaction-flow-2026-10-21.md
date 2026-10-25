# 现有 NPC 交互流程（2026-10-21）

> 开发记录署名：Shen Hanyang

用户要求现有 NPC 采用「交互 → 立绘与对白 → 查看具体信息」。当前家中实际 NPC 为骸（鸟嘴医师）和鸦（摆渡人）；家具、档案与祷室等入口继续直接打开自身功能，不因共享设施页而附加 NPC 会面。

| 实际入口 | 会面后打开 |
| --- | --- |
| 靠近改造室的骸，交互 | 骸的高清立绘与当前阶段对白；确认后进入既有义肢模板、制作、升级、装卸及材料详情 |
| 渡口交互并完成原登船过程 | 鸦的高清立绘与船上对白；确认后进入既有出发摘要、航路与「请鸦启程」功能 |

沿用原有首次／死亡后／Boss 后文字，不生成新台词或配音。对白页取消回到现场；船上取消依原渡船流程回到码头。查看详情本身不执行制作、消费或启程，需在详情页再次操作。

## 立绘来源

使用已存在的 1024×1536 透明人物原图，逐字节复制为专用 UI Sprite，没有放大 160×192 游戏角色 Sprite，也未借用神明立绘。

| NPC | 现有原图 | 运行资源 |
| --- | --- | --- |
| 骸 | [plague-doctor-source.png](../../gdd/design/art/source/home_2026_10_20/plague-doctor-source.png) | [doctor-portrait.png](../../Assets/_Project/Resources/UI/Npcs/doctor-portrait.png) |
| 鸦 | [skeleton-ferryman-source.png](../../gdd/design/art/source/home_2026_10_20/skeleton-ferryman-source.png) | [ferryman-portrait.png](../../Assets/_Project/Resources/UI/Npcs/ferryman-portrait.png) |

## 实现与验证边界

`HomeFacilityController.OpenNpc` 只承接实际 NPC 入口，`ConversationOpen` 与原详情页合并为 `MenuOpen`；`NpcConversationCanvasView` 复用设施 Canvas、共享 TMP 字体及按钮。控制与暂停继续经 `MenuChanged` 由 `CampaignNarrativeBridge` 管理，视图不直接修改时间缩放或玩家控制。确认需经过释放门槛与 0.18 秒非缩放交接；详情再次设打开帧和短防连击窗口，旧对白回调关闭后失效。

代码、资源及输入保护已静态核对；两张运行立绘与原图散列一致。最终全量 **EditMode 208/208、PlayMode 154/154**，均0失败／跳过／未定，其中包括5项NPC会面与6项渡船回归。验证中修复了场景卸载时玩家先销毁、渡船清理访问失效Transform的问题，新增真实销毁顺序回归；没有放宽日志断言。

已保存1280×720、1024×768生产会面／详情／取消返回画面，以及一次实际渡船到赐福领取恢复链。原始测试、素材来源、截图、输入方法、独立存档与体验边界见[追加验收记录](../evidence/current/home-npc-proximity-2026-10-21/README.md)。三神独立预览与局部疑影采样按各自方法单独记录，不充当NPC完整流程证据；未作人工正常整局或实体手柄手感验收。
