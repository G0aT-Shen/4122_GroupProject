# 家中提示、NPC 会面、神明立绘与疑影追击验收记录

> 开发记录署名：Shen Hanyang

核对日期：2026-10-21。Unity 6000.6.2f1，入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。本页记录本轮四项最新标准；早一轮的 [205/205 EditMode、138/138 PlayMode](../game-improvements-implementation-2026-10-20/README.md)属于此前实现，不能代替本轮结果。

## 当前标准

| 内容 | 本轮实现与验收依据 |
| --- | --- |
| 家中房间／设施名称 | 玩家距离站点不超过 **3.5 世界单位**时显示，已显示后离开到 **3.8** 以外才隐藏，避免边界闪烁。字号 **21**，无底板，从站点世界位置上方 **2.6 单位**投影到 Canvas，暗描边 **.26**；实际画面检查后抬高浮字，避开医生头肩与明亮桌面，并避让家中 HUD／字幕、限制在安全区内。模态、出发过场及开始菜单打开时隐藏。见 [NarrativePresenter](../../../../Assets/_Project/Runtime/Presentation/NarrativePresenter.cs)。 |
| 实际 NPC 的完整交互 | **骸 · 鸟嘴医师**：改造室世界交互 → 专属立绘与对白 → 义肢详情。**鸦 · 摆渡人**：渡口交互 → 原登船过程 → 船上立绘与对白 → 出发准备；只有详情中的“请鸦启程”及后续到岸才真正提交出发。家具、档案等直接显示自身信息。继续对白与进入详情均保留输入释放／短交接保护，避免长按或双击跳过对白并消费资源。见 [流程记录](../../../development/home-archive-save-current-standards.md)、[会面控制](../../../../Assets/_Project/Runtime/Presentation/HomeFacilityController.NpcConversation.cs)、[会面视图](../../../../Assets/_Project/Runtime/Presentation/NpcConversationCanvasView.cs)。 |
| 神明赐福的立绘与徽记 | 三神在赐福选择阶段继续显示各自已有的实际立绘，沿用本轮赐福交互流程。其他神明徽记继续使用纯色方块占位，不新增徽记成图。此项以最新要求为准，覆盖此前“选择时立绘退出”的旧方案。见 [DivineBlessingCanvasView](../../../../Assets/_Project/Runtime/Presentation/DivineBlessingCanvasView.cs)。 |
| 疑影潜伏与显形 | 普通战斗每房最多一只；**潜伏时追击，但无接触伤害**，保留 alpha **.72** 的可读轮廓。潜伏 **4 秒**／显形 **2.6 秒**循环；显形后的 **0.8 秒**安全窗暂停移动与威胁，再恢复正常追击和接触伤害。首次近身、被命中可触发显形；破雾永久结束本房循环。安全房与 Boss 不生成该内容。见 [MistRevealRoomContent](../../../../Assets/_Project/Runtime/Blessings/MistRevealRoomContent.cs)。 |

NPC 立绘使用既有 **1024×1536 透明原图**，分别为鸟嘴医师与骷髅摆渡人；没有放大 160×192 世界 Sprite 冒充立绘。来源与原始尺寸见[原图记录](../../../../gdd/design/art/source/home_2026_10_20/README.md)及 [manifest](../../../../gdd/design/art/source/home_2026_10_20/manifest.json)。运行资源为 [doctor-portrait.png](../../../../Assets/_Project/Resources/UI/Npcs/doctor-portrait.png)与 [ferryman-portrait.png](../../../../Assets/_Project/Resources/UI/Npcs/ferryman-portrait.png)。

## 已完成的自动验证

[编译／导入记录](compile-import-check.json)为 `failed=false`、`imported=true`，新 NPC 源码与测试已导入。NPC 文件初次导入时修复了五份 `.meta` 缺少末尾换行的问题，保持 GUID 不变；忽略新源码时的旧程序集结果未计作本轮通过。较早的 [208/208](editmode-final.json)与[布局阶段 208/208](editmode-final-regression.json)保留为过程记录，当前结果以下方最后一轮为准。

首轮全量 PlayMode 为 **152 通过、1 失败**，见[原始诊断](playmode-initial.json)：失败发生于手柄摆渡人测试卸载清理，访问了已销毁的 `Transform`，不能将该轮记为全量通过。修复后，NPC／渡船针对回归 **11/11 通过，0 失败、0 跳过、0 未定**，见[针对结果](playmode-npc-departure.json)，runId 为 `bc730ce4-3281-41ab-8f3a-993c46f39143`。

**最终全量验证：EditMode 208/208、PlayMode 154/154 通过，均为 0 失败／跳过／未定**。原始结果：[EditMode](editmode-after-outline.json)，runId `efd9f98b-6e55-4daa-8b88-be23300d2ea1`；[PlayMode](playmode-final.json)，runId `5b6ebfd8-5638-4613-8f0c-f063f5858bec`。此前一次[0 项返回](playmode-zero-diagnostic.json)未计通过，重载测试环境后重新执行了全部 154 项；不将重载后的恢复现象当作零测试根因已获证明。较早结果、针对结果和旧目录结果不累加。以下列出本轮相关测试范围：

| 范围 | 对应测试 |
| --- | --- |
| 医师立绘／对白到义肢详情、家具直接打开、键盘／手柄长按保护、取消与重复确认不留下锁定或出发 | [HomeNpcConversationPlayModeTests](../../../../Assets/_Project/Tests/PlayMode/HomeNpcConversationPlayModeTests.cs)，5 项 |
| 开始菜单到家中、保留既有进度、实际渡口登船／摆渡人对白／出发／入口世界赐福、启动时键盘及手柄释放门槛 | [CampaignStartMenuPlayModeTests](../../../../Assets/_Project/Tests/PlayMode/CampaignStartMenuPlayModeTests.cs)，5 项 |
| 既有登船、设施、叙事与赐福回归 | [HomeDeparturePlayModeTests](../../../../Assets/_Project/Tests/PlayMode/HomeDeparturePlayModeTests.cs)、[HomeFacilityCanvasPlayModeTests](../../../../Assets/_Project/Tests/PlayMode/HomeFacilityCanvasPlayModeTests.cs)、[CampaignNarrativePlayModeTests](../../../../Assets/_Project/Tests/PlayMode/CampaignNarrativePlayModeTests.cs)、[CampaignUiPlayModeTests](../../../../Assets/_Project/Tests/PlayMode/CampaignUiPlayModeTests.cs) |
| 潜伏追击且无接触伤害、显形安全窗暂停移动、可读轮廓与循环、破雾永久显形、安全房与交互点隔离 | [BlessingCombatRuntimePlayModeTests](../../../../Assets/_Project/Tests/PlayMode/BlessingCombatRuntimePlayModeTests.cs)中的疑影测试 |

## 两种尺寸的实际 NPC 流程

下列为真实 `Playable` 运行中的生产入口与界面，分别在 **1280×720** 和 **1024×768** 捕获，包含调试定位与生产流程推进，不是人工正常行走的一次完整游玩。状态记录为 [1280](home-visual-1280.json)与 [1024](home-visual-1024.json)。两种尺寸最终均通过合成 E／Enter／Esc 完成医师与摆渡人的完整会面和取消，完成标志均到达 `07-back-at-dock`；此前未触发 E 而中止的重拍尝试不计通过，重新加载运行环境后完成了最终捕获，未据此断言中止根因已查明。记录中世界可操作时 `controls=true`、`timeScale=1`；对白／详情时为 `controls=false`、`timeScale=0`，悬浮名称隐藏；取消回码头后恢复操作与正常时间。

| 实际检查 | 1280×720 | 1024×768 | 目检结果及边界 |
| --- | --- | --- | --- |
| 远处不显示房间名称 | [远处](01-home-far-1280.png) | [远处](01-home-far-1024.png) | 站点名称均隐藏；顶部“家”为场景标题。静态远／近画面不能测出 3.5／3.8 迟滞边界。 |
| 改造室／祷室／调查桌／渡口名称 | [改造室](02-near-clinic-1280.png)、[祷室](02-near-shrine-1280.png)、[调查桌](02-near-study-1280.png)、[渡口](02-near-pier-1280.png) | [改造室](02-near-clinic-1024.png)、[祷室](02-near-shrine-1024.png)、[调查桌](02-near-study-1024.png)、[渡口](02-near-pier-1024.png) | 读数均为字号 21、无底板。上移至 2.6 并加强描边后，改造室文字避开医师头肩、调查桌文字移离亮桌面；两尺寸未见名称碰 HUD、字幕或屏边。最终四站近处各有 1 个互动箭头，箭头避让角色并保持在目标附近；对白与详情中隐藏，见下文。 |
| 医师会面 → 义肢详情 | [立绘与对白](03-doctor-dialogue-1280.png)、[详情](04-doctor-details-1280.png) | [立绘与对白](03-doctor-dialogue-1024.png)、[详情](04-doctor-details-1024.png) | 使用正确医师立绘，帽子、鸟嘴与靴子完整；姓名、对白、“查看改造详情”及返回按钮清楚。详情替换对白，固定返回／操作提示不盖住内容区。详情存在滚动内容，本组静态图不代表已人工滚动审完全部信息。两尺寸对白可能处于不同既有进度分支，不作相同台词对比。 |
| 实际登船后摆渡人会面 → 出发准备 | [立绘与对白](05-ferryman-dialogue-1280.png)、[详情](06-ferryman-details-1280.png) | [立绘与对白](05-ferryman-dialogue-1024.png)、[详情](06-ferryman-details-1024.png) | 骷髅摆渡人、船桨及衣摆完整；姓名、船上对白、“查看出发准备”与返回按钮可读。详情为侧栏，保留船上玩家可见，“请鸦启程”与“阅读航路”各自独立。 |
| 取消后返回码头 | [回码头](07-back-at-dock-1280.png) | [回码头](07-back-at-dock-1024.png) | 立绘与详情关闭、玩家回到现场，状态记录确认控制恢复；这组取消不提交出发。 |

独立目检曾发现，抬高文字后互动箭头会被避让逻辑推到渡口以外，随后的[全量诊断](playmode-layout-diagnostic.json)也检出商店箭头距目标 176 像素。根因是玩家避让框使用了含大量透明留白的完整动画帧：旧[运行几何](shop-marker-geometry-diagnostic.json)中 15 个供给点候选都只撞玩家占位，未撞 HUD。现改用[缓存的完整导入轮廓](../../../../Assets/_Project/Runtime/Presentation/SpriteOcclusionProfile.cs)保护人物及脚部，并将[箭头布局](../../../../Assets/_Project/Runtime/Presentation/CampaignInteractionMarkers.cs)限制在目标 136 像素内，家中只用原排／下排，受阻则隐藏。修复后[针对回归 1/1](playmode-marker-target.json)，[实际商店画面](15-shop-marker-1470.png)与[几何记录](shop-marker-geometry.json)确认供给箭头距目标约 115.38 像素；另一个约 404 像素的箭头属于远处出口，不是供给点。尝试仅限制距离时的[0/1 诊断](playmode-marker-target-diagnostic.json)保留，不计通过。`overflow=[]` 只说明探针未报告文字溢出，不能替代位置目检。

## 生产赐福领取链

本组通过真实出发、入口世界拾取和生产赐福流程推进，捕获中由 1024×768 切换到 1280×720，不能称为两种尺寸各自走完一次整链：

1. [实际离岸](08-departure-1024.png)后进入入口房，[世界中的纯色赐福占位](09-world-placeholder-1024.png)等待交互。
2. 交互后显示[神明立绘与开场对白](10-divine-dialogue-1024.png)，再进入[1024 三选一](11-divine-choices-1024.png)；同一生产选择页另有 [1280 画面](11-divine-choices-1280.png)。两比例都保留炽日实际立绘，卡片的徽记仍为纯色方块。真实模态中底层 HUD 隐藏；卡片、详情、San 变化及“暂不接受”按钮均未见裁切或相互覆盖。
3. 接受“焚心余温”后显示[已获得赐福反馈](13-acquired-1280.png)，随后[回到世界](14-resumed-world-1280.png)，HUD 显示已有 1 项赐福。

[最终生产状态](production-boon-state.json)记录：`room=entrance`、`departures=1`、`owned=1`、`pending=false`、`worldLock=false`、`controls=true`、`timeScale=1`。这证明本次调试推进的生产链完成了一次出发和一次领取，并解除世界输入锁定；不是人工正常完整通关，也不单独证明鼠标／键盘／实体手柄各走完一遍流程。该状态还记录 `voice=false`，本组画面与读数不能作为神明语音试听证据。

## 三神选择页的独立立绘预览

以下六张由独立生产视图创建，用于检查各神资源绑定与内部排版。它们没有通过真实拾取打开完整模态，**底层 HUD 保持可见**；这属于预览方法的边界，不与上节真实模态混淆，亦不据此宣称缄夜／噬渊已在本组走完生产领取链。

| 神明 | 1280×720 | 1024×768 |
| --- | --- | --- |
| 炽日 | [预览](12-portrait-KindledSun-1280.png) | [预览](12-portrait-KindledSun-1024.png) |
| 缄夜 | [预览](12-portrait-MutedNight-1280.png) | [预览](12-portrait-MutedNight-1024.png) |
| 噬渊 | [预览](12-portrait-DevouringMaw-1280.png) | [预览](12-portrait-DevouringMaw-1024.png) |

两组[1280 绑定记录](portrait-previews-1280.json)／[1024 绑定记录](portrait-previews-1024.json)分别确认 `sun`、`night`、`maw` 纹理，均为 `sourcePlaceholder=false`。独立目检确认神名、主题色、候选及立绘对应；头冠、衣摆、手杖、伸手轮廓均保留，内部立绘不盖住选择卡片和详情文字。1024 的辅助字更小，但本组画面中仍可辨识；以上不等于全部神明流程、动态转场或用户审美已验收。

## 疑影追击的局部自然采样

[原始采样](mist-live.json)为真实生产 `Playable`、seed 7804 的首个普通战斗房，通过生产 API 完成入口赐福并进入实战，使用玩家调试定位和 Physics2D 净空检查；没有改动敌人阶段、速度、生命、导航或物理约束，也未冻结时间。探针的最终状态为 **`refused`**，汇总的[分析记录](mist-observation-analysis.json)明确标为 **`partial-observation`**，不计作完整实测通过。

| 局部区间 | 画面 | 观察到的事实 |
| --- | --- | --- |
| 潜伏追击 | [开始](mist-concealed-start-1024x768.png)、[结束](mist-concealed-end-1024x768.png) | 约 **0.303 秒**内敌人向静止玩家移动 **0.45 世界单位**，全段保持潜伏；记录为追击开启、接触伤害关闭、轮廓可见且 alpha .72。 |
| 自然显形警告 | [开始](mist-reveal-warning-start-1024x768.png)、[结束](mist-reveal-warning-end-1024x768.png) | 采到约 **0.302 秒**的警告区间，敌人位移和最大速度为 **0**，仍显形且威胁关闭；玩家在该区间受输入或接触干扰漂移约 **0.24 单位**，触发探针保护，因此整项拒绝记为通过。 |

上述局部记录支持“潜伏会追击”和“采到的显形警告内会暂停移动”，但**没有完整测完 0.8 秒安全窗、整个循环、全程接触无伤或破雾后的实战效果**；这些仍需结合相应自动测试与后续受控观察。截图中仍有其他实际战斗对象，不能仅凭血量变化把伤害归因于疑影，也不能由该片段宣称整场无伤。

## 交付边界

本页完成源码／素材来源核对、最终全量 **208/208 EditMode、154/154 PlayMode**、箭头修复后的两尺寸 NPC 流程捕获与位置目检、赐福选择静态目检、一次生产赐福领取链读数，以及上述疑影局部自然采样。结束后已退出自己的 PlayMode，恢复原 `Playable` 场景与 GameView index 0，仅移除本轮新增的两个尺寸，原有 0–9 项保留；[最终编辑器状态](editor-restored.json)确认场景未修改、非编译中且编译未失败、临时存档路径已清空、开始菜单与叙事均开启、正常时间恢复。未完成一次人工正常通关、实体手柄试玩、声音试听、新打包或用户对整体游玩节奏／美术的最终验收；自动测试与静态截图不能替代这些判断。
