# 当前验证记录

> 开发记录署名：Shen Hanyang

2026-10-25新增[第四包美术代审](taskpack04-art-screening/README.md)：4009张帧技术盘点、32条动作逐项样本审阅及重点加密复核；43项保留15/修整11/重做17。附版本、帧号及返工要求，不代替正式美术认可，未改变运行素材。

2026-10-25本机追加[C12专用装配演出](c12-assembly/README.md)：专用主角8姿势、双人时序与镜头、3.4秒无水印离线预览；37项独立逻辑检查及204项预览/C#时序对照通过。兼容编译通过，目标Unity运行与美术认可未完成。

2026-10-25本机已完成第四包16段攻击时序标定和32段主角动作候选资源接入，见[专项证据](taskpack04-integration/README.md)。31项独立纯逻辑和3项路径检查通过，已安装清单时序探针通过；仍未做目标Unity6000.6.2f1运行验收，不能沿用下文main旧版本的Unity结果。

核对日期：2026-10-20。Unity 6000.6.2f1；入口 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

2026-10-21第四包本机增量只有[独立纯逻辑与兼容编译检查](taskpack04-local/README.md)，未完成目标Unity运行验收；下文Unity测试数字仍属于原main基线。

## 最新家的正式接入

2026-10-20 的追加授权已将正式家图、独立医生与摆渡人、家具实际功能及“上船 → 船上互动 → 撑船 → 进入关卡”接入 Playable。家具界面使用 Unity Canvas / TextMeshPro，船上准备为左侧窄面板；NPC 尺寸保持不变，家中和船上主角可见尺寸调整为原来的 80%，进入战斗恢复。全量 EditMode183/183 通过，**最终 PlayMode116/116 通过，0 失败、0 跳过、0 未定**，原始结果见 [JSON](home-integration-2026-10-20/playmode-final.json) / [XML](home-integration-2026-10-20/playmode-final.xml)。完整方法和运行边界见[家的正式接入验证](home-integration-2026-10-20/README.md)，不与以下历史数字相加；本目录的 `home-integration-2026-10-20/playmode-full.json` 为修复前 114 通过、1 失败的历史结果。

最终画面：[家图总览](home-integration-2026-10-20/home-overview.png)、[改造 Canvas 1920×1080](home-integration-2026-10-20/clinic-canvas-1920.png)、[改造 Canvas 1024×768](home-integration-2026-10-20/clinic-canvas-1024.png)、[船上面板 1024×768](home-integration-2026-10-20/pier-canvas-1024.png)、[渡海 GIF](home-integration-2026-10-20/ferry-departure.gif)。GIF 来自 `ferry-final-frames/` 的 26 张真实 Game View、约 10 秒运行采样；旧 `ferry-frames/` 和未能有效驱动输入的 `live-walk.json` 仅保留为诊断，不作为最终通过证据。本轮未新打包、未人工整局、未声音试听；医生静态、船夫身体与木桨分件摆动，尚无全方向 NPC 逐帧动画，接入不等于用户审美认可。

祷室门口通行由最终全量中的 `HoldingSouthFromShrineMovesTheRealPlayerThroughItsDoor` 验证：测试键盘在场景加载前创建，按住 S 一秒，通过真实 Input System / PlayerController / Rigidbody2D 跨过南门，松键后移动输入归零。此正式测试替代 REPL 不确定检查作为通行证据，属于合成按键自动检查。

## 同日较早 Canvas UI 增量（历史）

2026-10-20 较早阶段已按用户要求将战斗 HUD、赐福、设置、持有、选房和结束页接入 Unity Canvas + TextMeshPro；“家与档案仍为 UI Toolkit”是该阶段状态，后续家具已迁入 Canvas，旧快捷档案、家的主菜单与剧情路径继续保留。该阶段全量 EditMode172/172，最终相关 PlayMode31/31 通过，三神会面与选择已在 Editor 检查，六种分辨率赐福文本边界均无溢出。输入检查使用鼠标与手柄模拟，未新打包或人工整局试玩。原始结果、最终截图及检查边界见 [Canvas UI 验证](canvas-ui-2026-10-20/README.md)。下方为较早完整历史基线，不与最新数量相加。

## 上一轮完整复验

2026-10-20家的白盒与剧情接入后，已取得全量 **EditMode172/172、PlayMode92/92，共264项通过，0失败、0跳过**。新增11条PlayMode（8条叙事、3条白盒）包含在92项内，不另加；原始结果见[EditMode全量](narrative-home-2026-10-20/editmode-full.json)、[PlayMode全量](narrative-home-2026-10-20/playmode-full.json)、[新增叙事 / 白盒](narrative-home-2026-10-20/playmode-narrative-home.json)，方法与边界见[家的白盒与剧情验证](narrative-home-2026-10-20/README.md)。

运行检查采用正式移动控制器与合成输入，D键约6.05秒从`(-15,-3.5)`走到`(15.22,-3.5)`，E打开渡口并通过UI Toolkit Submit事件出发；保留1280×720、640×480画面。死亡 / 清场使用生产Health死亡回调加速，没有人工整局；场景重载不代表独立应用重启。本轮未新打包、试听、手柄或真实鼠标点击验收；家的正式美术、完整NPC和新剧情配音未制作。小屏档案快捷遮挡赐福的修复已复验19/19，0失败、0跳过；19项属于回归子集，不另加到264项，修复后640×480赐福、字幕与档案画面已检查。

### 同日较早地图基线

2026-10-20新增11套地图正式接入后，全量 **EditMode157/157、PlayMode81/81，共238项通过，0失败、0跳过、0未定**。原入口和沉水广场保留，正常路线为入口后6–8房，保留3房且San≥40提前Boss与禁止回访；覆盖24个固定及1024个随机seed结构、11图真实0.48半径刚体移动、窄道与双桥、E/数字1输入、节点结算、敌人绕障及真实轮廓遮挡。方法、失败修复、最终JSON和11图运行相机画面见[地图玩法接入验证](room-expansion-gameplay-2026-10-20/README.md)。时序修复专项2/2已包含在81项内，不另加；测试器两次0项返回未计入，重载domain后确认完整81项。

本轮使用自动刚体探针、调试清敌、San重置及节点定位，未作手工整局或Windows新构建；11张运行相机PNG不含HUD，不能代替完整视觉和实战验收。分层/ORA/色板、66张实际Sprite导入与纯美术预览见[美术验证](../../../gdd/design/art/source/room_expansion_2026_10_20/validation.json)，其646项保留文件报告不等于整个Playable场景字节不变。

较早删除回溯后的全量结果为 **EditMode133/133、PlayMode76/76，共209项通过**，属于新图正式接入前的历史基线，见[单向推进验证](forward-only-2026-10-20/README.md)。不与本轮238项累计。

较早的2026-10-20组员交付整合完成全量测试：**EditMode133/133、PlayMode75/75，共208项通过，0失败、0跳过**；另24seed结构检查通过。包含宝箱出口修复、16个赐福边界样本、6个样片实际导入检查及宝箱E键回归；其中回访行为已由单向推进替代。原始结果、修复前失败和实时截图见[本轮整合验证](member-delivery-2026-10-20/README.md)。未重新打包，未人工混音试听或手工完整一局。

2026-10-18的111/74项及ASE重建一致性、废案清理仍见[当轮同步验证](repository-sync-2026-10-18/README.md)，不与本轮重复计数。

## 当前增量证据

| 内容 | 实际验证与记录 |
| --- | --- |
| 正式家图、家具 Canvas、义肢与渡海 | [最新验证](home-integration-2026-10-20/README.md)：183/183 EditMode、116/116 PlayMode，0 失败 / 跳过 / 未定；[最终 JSON](home-integration-2026-10-20/playmode-final.json) / [XML](home-integration-2026-10-20/playmode-final.xml)；含真实玩家祷室通行、最终人物比例、1920 / 1024 设施画面、船上窄面板和 Game View 渡海 GIF，诊断帧与无有效输入的记录单独标明 |
| 三神角色语音最新选择与接入 | [配音方向及认可标准](../../development/雾港低语_AI神明语音提示词.md)：噬渊采用 B+C+D 叠加，燧日 A“圣光神谕”，缄夜 A“月下低语”；对应的实际试听/来源、接入资产及人工游戏内混音待验见[噬渊](harbor-voice-trial-2026-10-20/README.md)、[燧日](sun-voice-trial-2026-10-20/README.md)、[缄夜](night-voice-trial-2026-10-20/README.md) |
| 家的白盒、剧情与永久进度 | [本轮验证](narrative-home-2026-10-20/README.md)：172/172 EditMode、92/92 PlayMode，共264；新增11条PlayMode及小屏遮挡修复复验19/19均为子集，不另加；专项0失败、0跳过，修复后640×480赐福、字幕与档案画面已检查 |
| 11图玩法与6–8房正常路线 | [本轮完整验证](room-expansion-gameplay-2026-10-20/README.md)：157/157 EditMode、81/81 PlayMode；真实刚体/双桥/E与数字键/结算/绕障/遮挡，含全部方法与体验边界 |
| 战斗节奏与真身回血 | [最终规则与计时](encounter-pacing-2026-10-18/README.md)：生命24/96/720，首次240→480并锁P3，真实三连固定靶125.29秒、P3持续62.82秒；专项10/10 |
| 四首状态音乐 | [接入与试听方法](game-music-2026-10-18/README.md)：实际状态切曲、双音源、同局续播、新局归零、独立音量 |
| 海港环境、武器音与三神低语 | [声景接入](harbor-audio-2026-10-18.md)及[认可的噬渊B](harbor-voice-trial-2026-10-18/README.md) |
| HUD样式修复 | [专项](campaign-ui-stylesheet-fix-2026-10-18.md)：EditMode1/1、PlayMode6/6，1470×684与640×480实际Game View和真实鼠标交互 |
| 前景遮挡修复 | [专项](foreground-occlusion-fix-2026-10-18.md)：SortingGroup脚底排序、实际轮廓采样，EditMode8/8、PlayMode33/33，柱前／柱后同位置对比 |
| 当前视频动作 | [动作接入](ca01-video-trial-2026-10-18.md)：36段／387帧，独立蓄力和释放 |
| 当前像素特效 | [特效接入](pixel-vfx-trial-2026-10-18.md)：55组／385帧、PPU48、二值透明 |
| 武器拖尾 | [轨迹修正](weapon-trace-fix-2026-10-18.md)：逐帧贴合Sprite与端点，当前12段／144帧 |
| 旧视觉资源与分支删除 | [制作阶段清理验证](legacy-visual-cleanup-2026-10-18.md)，后续废案清理见本轮同步验证 |

专项测试的数量不能相加当作一次全量运行。试装报告中保留的技术过程以其日期为准，当前不再提供F9/F10及旧版还原入口。

## 较早基线与适用范围

| 阶段 | 当时结果与证据 |
| --- | --- |
| UI / QA原交付（2026-10-18） | [EditMode103/103、PlayMode43/43、Windows x64/Mono构建与无图形启动](role6-review-validation.md)；构建早于后续音乐、动作和Boss增量 |
| 视觉清理隔离工程（2026-10-18） | [EditMode106/106、PlayMode61/61](legacy-visual-cleanup-2026-10-18.md)；隔离版本历史结果，不替代本轮238项 |
| 主角战斗重做（2026-10-16） | [EditMode83/83、PlayMode30/30](player-combat-rework-2026-10-16.md) |
| 沉水广场地表细节（2026-10-05） | [EditMode83/83、PlayMode23/23与实机](combat-tilemap-rebuild-2026-10-05.md) |
| 当时潮钩杖与透明修复（2026-10-05） | [EditMode83/83、PlayMode22/22](ca01-tidehook-2026-10-05.md)，旧源包已移出当前版本 |
| 入口Tilemap（2026-10-04） | [EditMode83/83、PlayMode15/16](entrance-tilemap-rebuild-2026-10-04.md)；当时旧攻击帧断言失败，后续修正 |
| 项目审核（2026-10-04） | [EditMode80/80、PlayMode15/16](project-audit-2026-10-04.md)，保留当时的失败和覆盖边界 |
| 入口物理与窗口（2026-09-29） | [36组走路冲撞、36组冲刺、后门与6种视口比例](../entrance-alignment-2026-09-29.md) |

未完成范围以[当前基线](../../current-baseline.md)为准。自动测试和声源游标不能替代实际混音、走位战斗、完整赐福叠加、多分辨率／手柄、正式敌人与Boss及完整Demo体验验收。

没有编辑器打开时可用Unity Test Framework批处理；不要同时打开同一工程的两个编辑器，不附加提前退出测试的`-quit`：

```powershell
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform EditMode -testResults <结果绝对路径>/editmode-results.xml -logFile <日志绝对路径>
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform PlayMode -testResults <结果绝对路径>/playmode-results.xml -logFile <日志绝对路径>
```
