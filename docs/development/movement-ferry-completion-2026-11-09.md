# 八向移动与渡船过场：本批完成报告

> **已被最新返工更新：** 用户随后否决旧SE/SW人物变形并指定六动作返工、下跑步旧版、全部过场剪辑。现行结果见[返工报告](movement-ferry-revision-2026-11-09.md)，以下为原批历史，不再代表当前素材。

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1，feature/taskpack04-actions-integration。

本次续作已完成交接中明确的10条新增／重做视频、已认可NE正式接入、相关运行流程和针对性验证。没有扩大为全套动作重做。旧四正向冲刺、32段ActionPack04动作、原字体与既有战斗修改均保留；M2继续撤回，32–35不接入。改动留在当前工作区，未提交、推送或开PR。

## 明天先看什么

1. [八方向冲刺与三方向跑步实机录像](../evidence/current/movement-ferry-redo-2026-11-09/movement-runtime-review.mp4)：11.7秒，真实GameView与实际输入；含碰墙。
2. [调查、渡船、死亡归家和换房实机录像](../evidence/current/movement-ferry-redo-2026-11-09/sequence-runtime-review.mp4)：自然触发完整时序，包含真实对话和目的地UI。**这是无声画面记录**；配音输出另有信号验证，不能用它听混音。
3. [八向冲刺近景](../evidence/current/movement-ferry-redo-2026-11-09/movement-dash-game-contact.jpg)、[三向跑步近景](../evidence/current/movement-ferry-redo-2026-11-09/movement-run-game-contact.jpg)、[死亡起身接缝](../evidence/current/movement-ferry-redo-2026-11-09/death-home-runtime-join.jpg)、[出口提示实机图](../evidence/current/movement-ferry-redo-2026-11-09/exit-icon-runtime.jpg)。

## 本批交付

| 内容 | 接入结果 |
| --- | --- |
| 四斜向冲刺18／20／22／24 | NE沿用认可第二版；其余先定独立方向图再生成。各12帧，256×160、PPU48、脚点(128,28)，0.21秒；新四斜向不镜像。旧上下左右冲刺继续使用。 |
| 左下／下／右下跑步14–16 | 三条同向循环分别28／16／16帧，使用真实移动输入，不以动画根部移动控制碰撞。 |
| 抵达庭院30 | 真正庭院参考生成C06；离港后播放，完成恢复控制。 |
| 死亡归家31→25 | 死亡先结算一次；在完全不透明画面下归家；C10蹲姿承接原C01起身。整段固定scale/crop配准为1280×720，准备下一片时保留上一画面，未把尾部替换静帧。 |
| 调查26 | 交互后C02，完成或跳过只开一次真实档案／线索；取消与外部切场不会再弹旧档案。 |
| 渡船27→28→29 | 登船C03→落座C04→真实落座对话→离港C05→抵达C06。Unity叠加对白与现有鸦配音，按剧情阶段选离港台词；出发存档失败不创建新局。 |
| 出口36 | 12帧独立透明符号，使用真实门锚点；提高固定锚点以避开角色帽子。房间名称／目的地预览来自实际房图UI。 |
| 墨潮37 | C片重定时到0.7秒，Unity全屏实心遮罩保证提交切房时不透明；自然、跳过或解码失败都至多提交一次。 |

全部10条新视频均下载、核对SHA256、完整解码90帧／24fps／3.75秒；原视频、完整帧、方向参考、处理参数和失败记录保留。运行目录共7条角色动作、120张PNG（含12张出口帧）及8条本地影片。影片统一H264/yuv420p、显式BT709、无内嵌音轨，避免Windows Media Foundation颜色元数据警告。

## 验证与修复

最终一次相关PlayMode回归：**22通过，0失败，0跳过**，runId `34321082-2c97-44e8-b3d1-dbf91d4d2778`，117.51秒。[原始结果与运行请求](../evidence/current/movement-ferry-redo-2026-11-09/playmode-final-results.json)。这是有范围的集成回归，没有声称本轮重跑全项目。

覆盖四斜向映射和脚点／旧正向回退、八向拖尾排序与墙前清理、调查自然完成／跳过／取消、真实桌面档案延后打开、真实Esc跳过换房、死亡归家只结算一次、渡船取消与禁用清理、出航持久化一次、存档失败重试及重载、战后补查完整物证链、San回稳消费时机。新存档→调查→正式出航也在最终回归内。

扩大回归首轮18通过／3失败；原因是既有测试仍假定调查与死亡归家同步完成。已让它们等待或跳过真实过场，保留持久化、结算、读档及San原断言，再在最终22项中全部复跑通过。先前14／16／8项的重叠运行不与22相加。

实施和独立只读复核中修复了：Esc同时取消底层菜单、取消影片后控制未恢复、跳过被误报播放成功、下一片准备时黑闪、连续影片的RenderTexture清理，以及关闭落座菜单会把刚开始的C05配音停止。后者补了实际离港配音播放断言，最终证据重新录制。31尾部及25首帧做了固定配准，未重新付费生成。

实机移动录制703张GameView帧：八方向实际冲刺位移约2.8，峰值4层短拖尾；三向跑步由Gamepad真实输入触发。生产墙碰撞样例从起点行进约0.215单位后被挡住、峰值0拖尾；不是“零位移”的场景，专用贴墙零位移由测试覆盖。60fps为固定模拟录制步长，不是性能FPS测量。

最终过场实机录制575张GameView帧、约38.83秒；C03／C04／C05均记录到真实配音与非零源输出，修复后的C05峰值RMS约0.0882。正常出航、死亡归家与换房的世界变化采样均在不透明覆盖下；中间有一次DebugPrepareBossBoundary布置出口样例的跳转，已在JSON标记debugSetup，不能当成正常过场。控制／timeScale在抵达、起身和换房后恢复。最终出口图另外使用真实可通行的宝箱房门口拍摄，确认固定144像素锚点上的符号可见；仍按原规则在HUD保留区隐藏，不声称逐门验收全部地图。

配音另做隔离输出探针：[原始记录](../evidence/current/movement-ferry-redo-2026-11-09/ferry-voice-output-probe.json)。临时静音其他声源，同一鸦原音的最终AudioListener峰值RMS约0.0727，语音静音对照为0，采样位置推进；恢复所有mute状态，未改音量偏好。最终锚点调整后另跑[固定位置与排序2项回归](../evidence/current/movement-ferry-redo-2026-11-09/marker-final-results.json)，2通过／0失败，与前22项分开记录。

## 费用

ZenMux本次开始实查余额 **$7.8337**，完成后 **$5.44526149**（UI约$5.4453），差额 **$2.38843851**。包含本次方向图片与10条视频；未核实逐项收费，不能平均分摊成账单事实。没有充值或新增订阅。[10条源结果和余额记录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/generation-log-continued.json)。制作总记录14次视频包括此前4次历史尝试，不代表本次生成14条。

## 体验判断与边界

- 用户认可的NE及制作成本基准持续有效。本批其余素材完成技术接入，未替用户批准全部美术。
- SW衣摆与杖头仍与NE有轻微形状差异；正下／前斜向帽檐遮脸较多。没有继续付费追求细小审美提升。
- 31→25已固定配准并避免黑闪，局部像素纹理／姿态仍有源片生成差异，不能称逐像素无缝。参见[配准前后](../evidence/current/movement-ferry-redo-2026-11-09/death-home-registration.jpg)和实际接缝。
- 验证了影片时序、真实声源与输出信号；未实际人工逐句试听或验收混音。未完成完整人工战斗整局、全部地图走位、多比例／手柄整局、最新版Windows构建与独立重启恢复。这些仍按项目基线保留。

## 后续维护位置

[当前制作标准](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md)、[任务manifest](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/manifest.json)和[证据索引](../evidence/current/movement-ferry-redo-2026-11-09/README.md)已同步；原交接保留历史并指向本报告。核心实现为MovementAnimationLibrary／CA01VideoMotionTrial、MovementMoviePlayer、CampaignNarrativeBridge.Movies、HomeDepartureSequence及CampaignInteractionMarkers。正式场景仍为Playable.unity；录制和测试使用隔离进度路径，未改用户正式存档。

交付时已退出PlayMode，编辑器ready、未编译／导入中，保留正式Playable场景。[交付状态](../evidence/current/movement-ferry-redo-2026-11-09/delivery-state.json)记录最后核对。
