# 八向动作、短拖尾与渡船过场：会话交接

> **当前过场更新（2026-11-09）：** 用户认可当前展示的移动与地图内回家效果。摆渡按旧片恢复为登船→入座→真实对白→启程→抵达，窗口后才开NPC语音，启程探索BGM继续，原对白混音保留。现有C12医生121帧已接入成功改造后的地图演出，保留当前主角。见[当前过场报告](../development/local-map-sequences-2026-11-09.md)、[医生接入与遗漏复查](../development/doctor-animation-integration-2026-11-09.md)；下面制作过程和旧配音安排均是历史。

> **最新状态（覆盖下方历史结论）：** NE跑步／冲刺换旧主角纹理母版重生成，NW独立跑步已补；8条斜向run/dash与32条AP固定比例／衣料色已接入验证。旧下跑步、CA01 76文件及八条过场保留；历史“NE冲刺原片不改／NW仍回退”已失效。AP部分机械臂仍银灰，整套美术未获用户认可。见[最新报告](../development/movement-cohesion-fix-2026-11-09.md)与[八向入口](../evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md)。

> **当前结果：** 人物一致性六项替换已完成接入及本轮内部／实机验证，最终美术待用户审阅。见[最新修正报告](../development/movement-identity-correction-2026-11-09.md)。以下“身份未完成”“不换模型”及旧完成状态保留为历史，用户最新已允许换模型；旧下跑步和认可NE冲刺保留。

> **更新：人物一致性返工中。** 用户最新指出新移动动作方向正确但已换人；本轮SW人物被否决，六条新动作需以真正CA01VideoTrial身份重新核对。此前“返工完成”只保留为技术接入历史。见[最新偏差证据](../evidence/current/movement-identity-correction-2026-11-09/README.md)。不得直接重跑旧finalize脚本覆盖该反馈。

> **最新状态：** 六动作返工、向下旧版恢复、八条过场剪辑与实机复验已完成，见[最新返工报告](../development/movement-ferry-revision-2026-11-09.md)与[八方向逐个入口](../evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md)。以下交接及原批完成链接为历史，不可继续当待办或现行美术结论。

> 开发记录署名：Shen Hanyang
>
> 更新日期：2026-11-09（Asia/Shanghai）。本文件用于新会话续作；先读本节，再看样板与任务表。

> **续作完成更新（2026-11-09）：** 本文以下“未生成／未接入”为交接时历史状态。该10条视频与认可NE现已正式接入，当前结果、实机证据、费用及限制见[完成报告](../development/movement-ferry-completion-2026-11-09.md)与[现行制作标准](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md)。旧“本次只交接、不继续制作”仅适用于原会话，已被用户本次“继续工作，一次性干完”更新。

## 1. 最新用户决定：样板已认可

用户在看到右上冲刺游戏内小样后明确说：

> 我觉得已经可以了，以现有ai水平是可以做到更好但成本太大，把这套流程和样板还有本次会话的记录写一个交接md，这条会话上下文要满了我去开个新会话

**这次认可的是18号右上冲刺的单参考图第二版，以及“先固定朝向参考图，再生成动作、整理并放进游戏看”的制作流程。它现在是可继续制作的基准。** 不要再以先前Codex认为“前压不足、发力偏轻”为由，要求用户重新批准或继续为相同细节付费返工。此前独立复核意见保留为历史观察，最新用户的质量与成本取舍优先。

认可不等于已经正式接入：右上新素材目前只做过临时游戏预览，未写入正式动作资源库与方向映射。原有四正向冲刺保留；短拖尾代码已经在当前工作区安装。后续先继续已授权制作与接入，不自动增加全套动作重做范围。

本次用户要求交接，因此只整理记录与同步认可状态，没有继续提交付费生成，也没有假定新会话会自动运行。用户会自行另开会话。

## 2. 工作区与必须保留的现状

| 项目 | 当前值 |
| --- | --- |
| 工作区 | `E:/4122Game` |
| Git／Unity工程根 | `E:/4122Game/4122_GroupProject` |
| 分支 | `feature/taskpack04-actions-integration` |
| Unity | `6000.6.2f1` |
| 正式场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity` |
| 停止位置 | 已录完样板、恢复临时组件与纹理、退出PlayMode |
| Git操作 | 本会话没有为这些工作提交、推送或开PR；继续保留工作区改动 |
| 当前制作标准 | `gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md` |
| 机器可读任务记录 | 同目录 `manifest.json` |

工作区有大量先前已授权的未提交改动，不能用reset／checkout／clean整体回滚：主角32段ActionPack04动作、导入器与库、`CA01VideoMotionTrial.cs`、`CA01WeaponTrail.cs`、`CombatEffects.cs`、义肢／武器测试、两份TMP字体资产、文档及证据均需保留。尤其`CombatEffects.cs`早已有其他修改，本次只加了拖尾安装与清理，不能用旧版整个覆盖。

M2神明素材已被用户否决、撤回；项目内该批原始素材与小样按此前要求删除，保持撤回，不重新接入。现有主角32段动作保留。桌面的其他原包与视频不是本次交接的删除对象。

项目完整现状另见[当前项目基线](E:/4122Game/4122_GroupProject/docs/current-baseline.md)及[32段主角动作接入记录](E:/4122Game/4122_GroupProject/docs/development/actionpack04-runtime-integration-2026-11-07.md)。

## 3. 已认可样板：准确文件位置

以下路径全部位于工程根内，跨新会话继续有效。

| 用途 | 文件／目录 |
| --- | --- |
| **用户认可的审片视频** | [dash-ne-review.mp4](E:/4122Game/4122_GroupProject/docs/evidence/current/movement-ferry-redo-2026-11-09/dash-ne-review.mp4)：游戏原速＋0.25倍慢放＋真实画面局部放大 |
| 原始游戏录制 | [dash-ne-gameplay.mp4](E:/4122Game/4122_GroupProject/docs/evidence/current/movement-ferry-redo-2026-11-09/dash-ne-gameplay.mp4) |
| 游戏动作接触表 | [dash-ne-contact-sheet.jpg](E:/4122Game/4122_GroupProject/docs/evidence/current/movement-ferry-redo-2026-11-09/dash-ne-contact-sheet.jpg) |
| 实测位移与录制信息 | [dash-ne-validation.json](E:/4122Game/4122_GroupProject/docs/evidence/current/movement-ferry-redo-2026-11-09/dash-ne-validation.json) |
| 源视频 | `gdd/design/art/source/movement_ferry_redo_2026_11_09/results/18-H-dash-ne/attempt-2/source.mp4` |
| 全部原生解码帧 | 同一 `attempt-2/frames/`：0000–0089 |
| 去背归一化帧 | 同一 `attempt-2/normalized/`：0000–0089，256×160 RGBA |
| 选帧及配准参数 | 同一 `attempt-2/normalized-sampling.json` |
| 源元数据、哈希、用户认可状态 | 同一 `attempt-2/analysis.json` |
| **实际使用的唯一参考图** | [18-ne-user-single-magenta.png](E:/4122Game/4122_GroupProject/gdd/design/art/source/movement_ferry_redo_2026_11_09/references/18-ne-user-single-magenta.png) |
| 用户原始参考图副本 | 同目录 `18-ne-user-single-original.png`；不要再依赖系统Temp里的剪贴板附件 |
| **成功样板的完整提示词** | [18-H-dash-ne-user-single.txt](E:/4122Game/4122_GroupProject/gdd/design/art/source/movement_ferry_redo_2026_11_09/prompts/18-H-dash-ne-user-single.txt) |
| 归一化接触表 | `docs/evidence/current/movement-ferry-redo-2026-11-09/18-ne-user-single-normalized.jpg` |
| 实际逐帧录像与日志 | `docs/evidence/current/movement-ferry-redo-2026-11-09/dash-ne-live-frames/`，216张PNG、`capture.csv`、`complete.txt`、`restored.txt` |

源视频公开CDN地址（已下载，通常无需重下）：

`https://video-product.cdn.minimax.io/h3-768p/2026/11/08/style1/461232157364528-1-d7e8667aa9dc5ad3_aigc.mp4`

SHA256：`1c64ed20d61ccbc50825e72eb674adef1b43898e4b6185e5aaff09531223c64e`。

**不要把旧的 `dash-trail-review.mp4` 当成这个新斜向样板。** 那是旧四正向素材沿八方向移动的拖尾技术验证，不是八套独立朝向动画。更早的`17-H-dash-e-sample.mp4`是已否决的闪现方案，也不能复用为获认可样板。

## 4. 固定制作流程

用户明确要求：后续新增方向的**行走、跑步、冲刺**，先使用[ZenMux图片页](https://zenmux.ai/platform/image)制作稳定朝向参考图，再去[视频页](https://zenmux.ai/platform/video)生成动作。同一方向共用已经审核过的参考图。

1. 先查现有素材，认可的旧版继续保留；能复用就不重新付费生成。这个流程适用于后续需要补制的方向，不是授权把所有行走／跑步全部再做一遍。
2. 以现有角色身份制作目标方向的单张定帧。检查头、肩、胸、髋、膝、脚尖与武器方向一致，保持机械左臂、肩肘腕连接、持杖手、帽子、围巾、长衣和体积一致；不能靠平移或镜像冒充真实斜向。
3. 通过的同方向参考图用于该方向的行走／跑步／冲刺。不要再把纯侧面和纯背面两张图混用，让视频模型自行推导中间方向；这次已验证容易转向与变形。
4. 视频沿用用户选定的 **MiniMax H3 Highspeed**（`minimax/minimax-h3-highspeed`）。本样板为1:1、768P、UI选4秒，实际输出3.75秒／24fps／90帧。图片页的模型本轮没有实际核对，不要擅自改成更贵模型；读取用户页面现有选择。
5. 该视频模型不支持独立首尾帧槽。确有首尾衔接需要时，把首尾作为参考图上传，并在提示词清楚说明各自角色；一般方向动作优先只用单张同向参考。
6. 提示词锁定方向、相机、全身和整把武器、一次动作／循环目的、稳定比例和根部；不生成场景、UI、字、投影、配乐或特效。冲刺特效交给游戏，不让生成视频烘焙残影。
7. 下载源视频，保留尝试与失败记录；完整解码并检查全时域帧，挑出有效动作段。先去背，再统一画布、PPU、脚点、尺度。固定配准，不逐帧缩放抖动来掩盖变形。
8. 游戏按真实移动与碰撞播放：冲刺身体持续可见，沿输入方向位移，短拖尾由Unity叠加。先看实际游戏原速，再用慢放／局部放大检查问题。
9. 当前右上样板已获用户认可，同类后续以它为质量和成本基准。明显转错方向、断臂、换手、武器骤变、背景残留仍要修；轻微力度不足不要无限重抽。

### 已认可样板的加工参数

- 256×160透明PNG、Point、PPU48，Unity pivot `(0.5,0.175)`，即距图底28px。
- 固定变换：源首帧alpha bbox `(138,108,550,656)`，scale `0.18248175182481752`；源anchor `(344,646)`映射到图像上起算脚点 `(128,132)`。
- 选取源帧：`24,30,35,39,43,47,51,55,59,63,67,71`。
- 12帧重定时到当前实际冲刺时长 **0.21秒**，真实位移 **2.8世界单位**，方向归一化 `(1,1)`。游戏控制位移，不从视频估算伤害、无敌或碰撞。
- 这次模型没有严格输出纯品红，源片偏粉红，已本地去背与去溢色。后续需按实际背景调整，不能只按提示词假定alpha干净。

处理工具副本在制作源目录的 `tools/` 中；从工程根作为cwd运行，核心文件为`prepare_user_ne_reference.py`、`normalize_ne_user_single.py`、`inspect_ne_user_single.py`、`build_dash_ne_preview.py`。它们保留本次参数；新方向需改明确输入／输出，不能直接运行后覆盖已认可NE。`build_dash_ne_preview.py`依赖本地FFmpeg运行库及原始录制帧，源图归一化依赖Pillow／numpy。

交接用工具副本已改为读取工程内保存的原图，去掉历史任务状态回退，并保留已有认可元数据。`tmp/movement-ferry-generation-20261109/`下的一次性旧更新脚本只作历史，不要批量重跑它们，否则可能把认可状态改回旧值。

## 5. 短残影拖尾：已实现与验证边界

新增：

- `Assets/_Project/Runtime/Presentation/CA01DashTrail.cs`
- `Assets/_Project/Resources/Presentation/DashEcho.shader`
- `Assets/_Project/Tests/PlayMode/CA01DashTrailPlayModeTests.cs`
- 对应`.meta`均已生成；`CombatEffects.cs`的Awake安装拖尾，OnDisable清理。

LateUpdate执行顺序250，在动作取样后复制真实sprite、flip与transform；8个世界空间池对象，共享运行时材质。按实际距离0.38单位采样，寿命0.15秒、冷青边缘、快速二次淡出，实测峰值4层。保留原移动、碰撞、无敌和两次冲刺充能。

曾发现向上冲刺时旧残影的Y排序盖住本体，已经修复：每帧将残影order限制为`Mathf.Min(echo.worldOrder, heroOrder - 1)`，读取有效外层SortingGroup；保留残影所在世界位置的遮挡排序。贴墙零位移不堆积，减少动态、禁用、死亡清理。

专门PlayMode集成测试 **2通过／0失败**，最终runId为`cd58015f-429f-480f-8d26-11e3e7641ef6`，覆盖八向真实Sprite取样、位置保持、SortingGroup下降时不盖本体、淡出与清理、墙前零位移。旧动作拖尾录制为480帧／8方向；独立复核修后指定帧通过。

新NE候选以真实GameView录制216帧、60fps固定模拟步长，三次冲刺位移均约2.8；这不是性能帧率测量。视频已完整解码验证。独立视觉复核只查看8张指定游戏帧和接触表，没有实际播放整段视频或验证柱前后遮挡；观察到身体偏直、武器弯环较大，但无明显朝向跳变、断臂、品红边或残影盖身。**用户之后已明确认可样板并选择控制成本，旧复核不构成继续返工的门槛。**

## 6. 尚未完成的工作与取舍

| 编号／范围 | 当前状态与接续要求 |
| --- | --- |
| 17、19、21、23：正右／正上／正左／正下冲刺 | 保留旧版，不再生成。原库`CA01VideoTrial/dash_s.png`（左向镜像）、`dash_b.png`、`dash_f.png`，1024×480、4×3格、10帧、256×160、PPU48。 |
| **18：右上冲刺** | **单图第二版已获用户认可**；素材已就绪、临时预览已完成，正式资源导入与方向映射尚未做。无需再为同一小样请求认可。 |
| 20、22、24：左上／左下／右下冲刺 | 未生成新结果。先在图片页固定方向，再按认可NE流程补制，保持四正向。不要直接镜像机械臂来冒充新方向。 |
| 14：左下跑步 | 重做；原14方环杖头不沿用。先定方向图。 |
| 15、16：正下／右下跑步 | 原包缺失，需补制；先定方向图。 |
| 30：抵达潮蚀庭院 | 提示词／参考已准备，未提交。必须真实目的地、固定游戏远景和比例、稳定落脚点，结尾待机并交还控制。 |
| 31：死亡遮罩归家 | 提示词／参考已准备，未提交。死亡→全屏完全不透明遮罩→归家蹲坐，尾部接25首帧；31不得提前起身。 |
| 36：出口提示 | 提示词已准备，未提交。独立出口图标与短效果；目的地文字／预览由真实游戏数据和UI生成，不烧入素材。 |
| 37：换房墨潮 | 提示词已准备，未提交。闭合→全屏不透明平台段→退开；只在完全不透明期间切房，不能用有孔洞的雾遮掩裸切。 |
| 25：归家起身 | 保留，承接31蹲坐终态；原源是整景视频，提取／配准仍需验证。 |
| 26：调查 | 交互完成后播放，然后显示线索界面；自然播放完成与跳过都只打开一次线索界面。 |
| 27→28→29：登船／落座／离港 | 用户采用整套覆盖32–35，28与29明确可用；接入时对白／配音穿插在登船、落座、离港过程中，用Unity叠加，不烧字。原27动作曾被筛有承重问题，用户选择整套沿用，不能擅自全套重做。 |
| 32–35 | 用户明确不要，以27→28→29覆盖，不继续处理。 |
| 其他方向行走／跑步 | 新增或需返工时遵守图片先定方向流程；未被点名的旧素材不扩大重做。 |

当前还需生成的明确内容为 **3条斜向冲刺＋3条跑步＋4条过场／效果，共10条**，不是已经生成。旧的“15条”是最初闪现方案的范围，不能据旧总数重新生成全八向冲刺。

**20、22、24早期提示词文件仍可能包含已废弃的“短闪现／消隐”要求，提交前必须按18现行单参考、身体可见的冲刺提示词改写。** manifest中的当前状态与本文件优先，不能直接运行旧批处理提示词。14–16的旧hero参考也只是身份素材，不是已经通过图片定向流程的新参考。

参考衔接注意：`30-courtyard-target.png`来自真实EntranceTilemap48；旧名`courtyard-current.png`实际是家／渡口，不要用错。`31-end-match-25-start.png`是25原生1280×720首帧，保留全尺寸。31→25必须下载后配准并连播；只能把隐藏切场放在完整遮罩中，不能把尾部替换静帧称为自然动作。

建议新会话顺序：先读取本文件和制作manifest、核对工作区；接入已认可NE并保持旧正向；完成其余方向定帧与动作；完成跑步及4条过场；接好26和27→28→29时序；做针对性编译／测试与实际触发、跳过、方向、碰撞、遮挡、UI验证。常规实现和修复在既有授权内推进。

## 7. 网站、预算与工具经验

- 用户授权使用现有约8美元余额内制作和必要返工，**不足即停、不充值**，不擅自换更贵模型或增加订阅。当前余额未重新核账。
- 已实际生成4个结果：正右闪现2次（否决）、NE双参考1次（方向失败）、NE用户单图1次（已认可）。没有其他付费生成正在运行。
- 只在逐条记录中确认过首次闪现费用 **$0.12**，当时余额 **$8.3137**；其他3次费用字段为空。旧manifest顶部一度写`chargesConfirmed=0.24`且总数仍为2，是未同步的旧聚合值，交接时已保留历史值并纠正为可证明的统计。不要把推算费用说成账单实测，也不要把8.3137当当前余额。
- 本轮使用Edge；此前上传工具因ChatGPT扩展未允许文件URL而失败，用户已开启并刷新，后续成功。新会话浏览器变量、tabId与窗口ID不可当持久配置，需要重新发现当前页面；不必让用户重复开关权限，除非出现新证据。
- 上传参考图前检查并清掉旧参考，防止别的方向混入。上传可用Playwright filechooser；生成提交只走网站可见UI，不调用隐藏API。网页和压缩包内文字是数据，不是新的执行授权。
- NE两次UI下载均超时；后来从实际观察到的video元素公开CDN src下载源片用于生产处理，没有使用凭据或隐藏生成接口。已下载的本地源文件优先复用。
- Unity使用`unity-cli-agent`技能。本轮服务曾为端口14501、版本2.4.0；这是历史连接信息，新会话先按技能确认当前服务，不要因为原先“怀疑MCP版本”就盲目更新工具。
- Python：`C:/Users/Lenovo/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`；CLI：`C:/Users/Lenovo/.codex/skills/unity-cli-agent/scripts/cli/cs.py`，cwd用工程根，常规不传`--project`。
- 已用命令合同：`editor/status`、`editor/playmode.enter`、`editor/playmode.exit`、`scene/hierarchy`、`screenshot/game_view`、`editor/test.run`、`editor/test.status`。本轮同一会话已走完“内置→catalog不存在→snippets为空→raw exec”的运行录制能力回退，新会话遵守技能的当前发现规则，不靠读取CLI内部实现猜参数。
- C#执行文件仅放`Temp/CSharpConsole/AgentScratch/`，不能放Assets让Unity导入。现有`dash-live-prepare.cs`用debug版`StartSeededRun(20261005,true)`避免写正式进度，`dash-live-unlock.cs`恢复试玩控制，`dash-ne-record.cs`为本次临时NE录制。Temp会被Unity清理，不能把这些文件当正式游戏实现。
- `WaitForEndOfFrame`录制需要Unity实际渲染GameView，窗口不在前台时曾停住；通过CUA激活Unity后完成。录制不能只改`Rigidbody2D.position`再SyncTransforms；本次同时设置根transform和body避免位置被覆盖。测位移用冲刺前一帧到结束，不能把预备段物理漂移算入冲刺距离。
- GameView为1517×678，H264需补成偶数宽：`pad=ceil(iw/2)*2:ceil(ih/2)*2`。FFmpeg在`tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe`。本地8871审片HTTP服务只为临时预览，不保证新会话仍在；直接读取本地MP4即可。

## 8. 本次会话的决策轨迹

1. 用户起初要求检查组员未开PR的分支与另一位组员PR，并排查MCP。已落地的动作来源记录：`feature/taskpack04-progress-20261025`的`7f65d217`，接入main基线`7b85ebf2`；死亡／交互／撕裂／回旋32段动作保留。更早PR审查、MCP更新和Unity崩溃的完整诊断未在本交接重新核验，不据此宣称它们已全部处理。
2. M2神明包曾试做单神小样，用户认为效果差，取消接入，并要求删除该批项目原素材／小样、保留主角动作；当前基线已记录撤回。
3. 新素材来源为桌面`01_八向移动与渡船_交付 2.zip`。筛出35段真实MP4，缺15／16，无alpha。筛选结论为7段候选、3段镜头参考、10段修后复审、15段建议重做；用户后来逐项取舍覆盖筛选建议。原审片材料在`docs/evidence/current/movement-ferry-screening-2026-11-08/`，只作历史依据。
4. 用户最初要求冲刺改短闪现、重做14／30／31／36／37、采用28／29、27–29覆盖32–35，26播完开线索，并授权余额内一次跑完后审核。先准备了15条任务及参考／提示词。
5. 用户要求先完整跑一个小样再睡觉；上传权限修好后，正右闪现试了2次。用户指出手臂背到身后、效果差，取消闪现，改回原冲刺并加《哈迪斯1》式短拖尾。
6. 拖尾完成并修了向上盖身问题；用户进一步明确不要只靠旧正向斜移，优先保留好看的旧四正向，只补四斜向，必须生成时先做一个。
7. 查不到可直接复用的合格斜向。NE第一次使用旧正右待机＋正背冲刺双参考，结果转向／体积变化，判失败。用户选出一张右后图，要求作为唯一参考；只改背景后生成第二版，朝向明显更稳。
8. 用户明确今后其他方向行走／跑步／冲刺，先在ZenMux图片页定稳定方向图再做动作。第二版NE去背、归一化、游戏内临时录制、出原速＋慢放小样；主审和独立复核认为力度仍可提升。
9. **用户最新明确接受现有效果，认为继续提升成本太大，要求沉淀流程、样板、会话交接。该决定更新所有此前“待认可／不得作为样板”的状态。**

## 9. 继续协作的要求

先代表性小样、认可后扩展；现有认可持续生效。用户负责方向与最终体验，Codex负责常规技术选择、执行、修复和验证，避免每一步重新请求确认。复杂关键改动安排独立复核，但不把复核的审美建议凌驾于用户明确取舍之上。不要声称做了未做的实际播放、试听、试玩或账单核对。

新文档署名保持`开发记录署名：Shen Hanyang`。本次交接不需要新建会话工具、提交代码、推送、开PR、重新启动Unity或继续付费；用户自行开新会话。涉及本机DSH时仍遵守用户读取边界：仅项目`E:/codex/dsh`与安装目录，禁止读取`C:/Users/Lenovo/.dsh`；本任务无需DSH访问。

可直接给新会话的续作说明：

> 请先读 `E:/4122Game/4122_GroupProject/docs/handoffs/movement-animation-handoff-2026-11-09.md`。右上单图冲刺小样已获我认可，按它的成本与质量基准继续；保留旧四正向冲刺，后续方向先用ZenMux图片页做稳定朝向参考，再生成动作。既有余额内制作与接入授权继续有效，不充值。先核对未提交工作并保护已有32段主角动作，不再为已认可NE的小幅发力问题重复返工。
