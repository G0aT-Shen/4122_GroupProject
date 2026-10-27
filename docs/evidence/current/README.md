# 当前验证记录

## 现行房间导入核查与修复（2026-10-28）

PR #7的旧六房流程已被正式RoomExpansion48取代；现行两个入口仍能复现2112px源图被已启用的2048平台覆盖缩图。本轮修复覆盖优先级并增加全包源图／裁切物件预检；9项真实导入回归、5项正式资源副本和故障注入检查通过。详见[原始结果、独立复核和验证边界](room-art-import-2026-10-28/README.md)。

## 燧日音量与座堂宽窗口（2026-10-25，实玩修正）

依据用户音量与两侧空白反馈，燧日中英文播放增益提高3 dB，座堂采用等比铺满和边缘跟随。三比例12组镜头位置、实际画面与中英文代表句AudioListener输出已检查，未逐句主观试听或新打包。详见[改动、原始测量与验证边界](sun-mix-camera-framing-2026-10-25/README.md)。

## 中英文设置、文本与本地英文配音（2026-10-25，最新）

1,248个独立文本英译，401条本地英文录音加79条噬渊无词复用，完整480映射；主教采用用户确认的修订英文B。EditMode294/294；PlayMode首轮229/230，旧地点名称断言更新后1/1复验，230项最终通过。整包发布后资源与实际声音输出4/4复验通过，单独计数。两比例实际界面、974个对白状态、36个赐福选择及44个档案阅读状态检查通过。见[完整交付、证据与边界](localization-2026-10-25/README.md)、[英文配音制作](english-voices-2026-10-25/README.md)。

2026-10-25：[旧版清理完整清单与验证](retired-content-cleanup-2026-10-25/README.md)。

## Boss所选新图与同画风配件（2026-10-25，最新）

保留用户指定生成图及其原有铜管，独立生成钟座、三通和封窗分件，保留调查与封窗流程。验证结果、实际相机截图和边界见 [本轮记录](boss-cathedral-rebuild-2026-10-25/README.md)。

## 全部档案正文、医师核对与双人语音（2026-10-25，最新）

22条档案扩充为完整文献，医生新增按已获病案/压痕展开的8/14句可选话题，奈特A与骸B各7句新配音，321个映射中原307条保持不变。EditMode277/277；相关PlayMode75个不同测试最终通过，含7项重叠复验。两比例阅读与对白、真实医生站点触发、双方最终音频输出及静音对照已检查；5份玩家存档文件哈希不变。全文、试听、初次失败与测试配置修正、独立复核、铜管场景缺口及验证边界见[完整记录](archive-documents-doctor-2026-10-25/README.md)。

## 调查与改造统一分栏（2026-10-25）

依据用户两张调查界面与改造截图，调查桌／航路合并到唯一档案浏览器，义体改造复用左目录右详情及固定操作区。EditMode275/275，相关PlayMode73个不同测试最终通过、最终两组19/19；独立复核及两比例实际Canvas采样完成。用户两份进度与活动选择文件哈希均未变。见[完整记录与界面预览](home-directory-refactor-2026-10-25/README.md)。

## 医生唯一改造入口、统一档案与存档管理（2026-10-25）

手术椅／工作台不再触发改造，材料柜仅查看，全部改造经医生对话。档案统一为目录＋正文，收录门槛、未读与来源返回保留。开始菜单／家中菜单可新建、载入及确认删除非活动存档；已选中独立「从头测试 2026-10-25」，原有存档与备份哈希未变。全量EditMode275/275、相关PlayMode共71个不同测试最终通过；两比例画面、初次失败与修正、独立复核及测试档证据见[完整记录](home-archive-save-refactor-2026-10-25/README.md)。未人工整局或重新打包。

## Boss与NPC全部配音（2026-10-25）

按用户B／B／A选择完成并接入主教32、骸5、鸦5共42条，所有当前剧情阶段与分支覆盖，原265个映射及音频保留，总计307个。针对性EditMode5/5、PlayMode20/20通过；三位正式触发的AudioListener最终输出有信号，静音对照为0。验证前后对白与总音量保持100%，默认档案及编辑器状态恢复，场景干净。生成原音、参数、转写、哈希、独立复核、运行截图及未逐句试听／未人工整局／未新打包边界见[完整记录](boss-npc-voice-production-2026-10-25/README.md)。

## 编辑器主角与缄夜无声（2026-10-24 实玩修复）

现场保存的对白音量为0，已恢复并保存为80%。正式触发主角与缄夜对白后，直接采样AudioListener最终输出均有非零信号，音量0的对照为0；原始结果、此前漏检及验证边界见[修复记录](voice-audibility-fix-2026-10-24/README.md)。

## 图标、机关与主角对白整合（2026-10-24 最新）

45张图标／机关原图全部接入，复核265个独立主角／缄夜配音及新立绘、Boss暂停对白。通过Unity MCP完成全量EditMode267/267；相关PlayMode共57个不同测试最终通过（首跑1项HUD取样过早，修正测试等待后单项复验通过），并非全量PlayMode。两比例运行画面、18种卡片排版、机关近景、资源哈希及编辑器恢复见[完整整合记录](generated-content-integration-2026-10-24/README.md)。未人工整局、逐句试听或重新打包。

## 赐福交锋、谜底与 Boss 对白（2026-10-22 最新）

六种第二神、三种第三神真实领取交锋；十二条物证和战后听窗闭合；五组 Boss／奈特对白与空立绘。全量 **EditMode 255/255、PlayMode 181/181** 通过；最终模态等待守卫后相关 **PlayMode 39/39** 再通过（重复子集，不相加）。新增59条文本在1280×720、1024×768无溢出或缺字，并采样真实卡件、坠铁和铜片位移、固定人行门及音源停止。原始报告、截图、独立复核和验证边界见[本轮记录](blessing-mystery-boss-2026-10-22/README.md)。未人工整局、未新增配音试听、未重新打包。

## 对白精修与三神互提（2026-10-22 追加）

按 GDD07 精修原有对白，并新增六段带已知名讳门槛的互提，当前 78 段、209 句。本轮相关 **EditMode 34/34、PlayMode 23/23**，均0失败／跳过／未定。209 句在 1024×768 与 1280×720 的实际 TMP 排版均未溢出；另采样正式生产选择与主角接话。全文、原始结果、截图及采样限制见[本轮记录](dialogue-polish-2026-10-22/README.md)，未进行整局剧情试玩或新增配音试听。

## 主角与幻视的场景辨识度（2026-10-22 追加）

主角暖色细内轮廓、幻视冷灰提亮，保留原尺寸、暗部、alpha与排序。已检查同站位全景、两类八向三姿态、主角真实受击／隐身、柱前后和家图，并完成独立视觉／源码复核。图片、回归结果与采样边界见[本轮记录](character-readability-2026-10-22/README.md)。

## 实体幻视与无伤害攻击（2026-10-22 追加）

两类既有八向幻视接入 Unity 官方 2D Animation 骨骼蒙皮，保持不透明，导航追近并完成蓄力／前冲挥击／收招；不扣生命或 San，不参与真实敌人和奖励计数。最终全量 **EditMode 227/227、PlayMode 174/174**，均0失败／跳过／未定。最新实机动态原帧、16 视角检查、全部回归结果以及脚本定位边界见[本轮完整记录](san-apparition-animation-2026-10-22/README.md)。

## 前景、固定交互提示与San全阶段（2026-10-22）

最终全量 **EditMode 227/227、PlayMode 170/170**，均0失败／跳过／未定。渡口和商店柜台按实际角色轮廓淡出；提示固定在交互点上方64px，重叠时主角像素盖住提示。San接入敌人警戒、现有八向幻视、提示干扰、收窄视野、小概率攻击偏移和分档心跳；幻视修正墙外落点及过暗材质。San0按用户最新要求传至休整房、恢复20，保留原Boss／敌人实例和战斗进度，仅允许返回中断处。最终截图、原始结果、资源损失、独立复核及脚本定位／冻结采样边界见[本轮完整记录](occlusion-san-2026-10-22/README.md)。未人工整局、未试听、未新打包；历史数字不与本轮累计。

## 立绘、NPC会面、隐身追踪与家的靠近小字（2026-10-21）

本轮最终全量 **EditMode 208/208、PlayMode 154/154**，均0失败／跳过／未定。选择页保留三神立绘，徽记继续方块占位；骸与鸦按交互→专属立绘对白→详情；疑影潜伏期间继续追踪；四个房间名称靠近才以小字悬浮显示。两比例画面、真实生产领取链、局部疑影采样的限制、回归修复和原始结果见[本轮完整记录](home-npc-proximity-2026-10-21/README.md)。此前结果不与本轮累计。

## 哈迪斯流程、Canvas开始菜单与家（2026-10-21）

本轮按用户98.13秒实机录像接入世界占位方块拾取、每份奖励神明会面、直接点击三选一领取与短获得反馈，并补齐开始菜单→家→渡船→战斗入口。完整录像时间线、当前验收标准与本轮验证见[记录](hades-boon-flow-2026-10-21/README.md)。此前各轮的全量通过数字属于对应历史版本，不能替代本轮复验。


> 开发记录署名：Shen Hanyang

核对日期：2026-10-21。Unity 6000.6.2f1；入口 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 最新玩法、图形标识与 San 幻视修复

2026-10-21 用户明确继续后，新图形互动标识已在 Unity 加载，全量 **EditMode205/205、PlayMode138/138 通过，0 失败、0 跳过、0 未定**。原始结果：[EditMode](game-improvements-implementation-2026-10-20/editmode-graphics-final.json)、[PlayMode](game-improvements-implementation-2026-10-20/playmode-graphics-final.json)。已检查商店近／远、休整、入口锁定／解锁及小屏交易模态隐藏的真实 Game View；[近处商店1280×720](game-improvements-implementation-2026-10-20/graphics-shop-near-1280.png)、[小屏交易640×480](game-improvements-implementation-2026-10-20/graphics-shop-modal-640.png)，完整截图、运行方法和旧布局读数限制见[本轮证据](game-improvements-implementation-2026-10-20/README.md)。

本轮覆盖低 San 末路回稳、冲刺／Q／C 与 Boss 血条阶段、换 seed／波次和供应选择、无文字箭头／局部星光、中央物件不虚化、疑影显隐循环与破雾、Sunburst 两族各八向幻视及主要手柄流程。真实三连攻击事件触发的[义肢完整环周](game-improvements-implementation-2026-10-20/graphics-whirl-640.png)也已补得展示帧。七张标识画面独立复核未发现明显遮挡／误导，灯芯完成勾与背景混合的辨识问题单独记录。Editor 运行检查使用隔离存档、调试定位／清敌和局部冻结；未进行人工正常整局、实体手柄、声音试听或新独立构建。八向幻视不代表主角八向动作完成，正式小怪／Boss 美术仍按用户要求搁置。旧文字标牌图、失败环周捕帧和编译失败后旧程序集测试均在本轮证据中明确列为历史诊断，不作为最终视觉通过依据；各轮次数量不累计。

## 上一轮家的正式接入（2026-10-20，历史）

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
| 玩法修复、图形互动标识与八向幻视 | [本轮证据](game-improvements-implementation-2026-10-20/README.md)：2026-10-21 全量205/205 EditMode、138/138 PlayMode，0 失败／跳过／未定；含隔离运行、旧文字版与失败诊断区分，以及尚未完成的人工体验边界 |
| 正式家图、家具 Canvas、义肢与渡海 | [当轮验证](home-integration-2026-10-20/README.md)：183/183 EditMode、116/116 PlayMode，0 失败 / 跳过 / 未定；[最终 JSON](home-integration-2026-10-20/playmode-final.json) / [XML](home-integration-2026-10-20/playmode-final.xml)；含真实玩家祷室通行、最终人物比例、1920 / 1024 设施画面、船上窄面板和 Game View 渡海 GIF，诊断帧与无有效输入的记录单独标明 |
| 三神角色语音最新选择与接入 | [最终接入与清理](deity-voice-integration-2026-10-21/README.md)：噬渊 ElevenLabs 低吟 #1、燧日 ElevenLabs 声线 #1、夜幕保留本地 A；EditMode 1/1、PlayMode 7/7，游戏混音待用户试听。旧试音已归档。 |
| 家的白盒、剧情与永久进度 | [本轮验证](narrative-home-2026-10-20/README.md)：172/172 EditMode、92/92 PlayMode，共264；新增11条PlayMode及小屏遮挡修复复验19/19均为子集，不另加；专项0失败、0跳过，修复后640×480赐福、字幕与档案画面已检查 |
| 11图玩法与6–8房正常路线 | [本轮完整验证](room-expansion-gameplay-2026-10-20/README.md)：157/157 EditMode、81/81 PlayMode；真实刚体/双桥/E与数字键/结算/绕障/遮挡，含全部方法与体验边界 |
| 战斗节奏与真身回血 | [最终规则与计时](encounter-pacing-2026-10-18/README.md)：生命24/96/720，首次240→480并锁P3，真实三连固定靶125.29秒、P3持续62.82秒；专项10/10 |
| 四首状态音乐 | [接入与试听方法](game-music-2026-10-18/README.md)：实际状态切曲、双音源、同局续播、新局归零、独立音量 |
| 海港环境、武器音与三神低语 | [声景接入](harbor-audio-2026-10-18.md)；当前神明声音见[最终接入](deity-voice-integration-2026-10-21/README.md) |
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
| 视觉清理隔离工程（2026-10-18） | [EditMode106/106、PlayMode61/61](legacy-visual-cleanup-2026-10-18.md)；隔离版本历史结果，不替代当前最新全量结果 |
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
