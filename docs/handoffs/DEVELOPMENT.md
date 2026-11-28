# 《雾港低语》完整开发记录与当前交接

## 2026-11-28 最新同步与阶段成果

11 月 23 日主教三阶段攻击已接入正式战斗：重扫、爪撕、扑跃和激光凝视取代旧圆圈攻击与无预警接触伤害；方向覆盖 N／S／E，W 方向镜像。P3 落地后开放 2 秒心脏窗口，只有攻击实际覆盖正面才造成 1.5 倍伤害；S 向激光从肩眼向下发射，凝视 SAN 伤害要求激光触及玩家且路径畅通。联合回归 77/77、落点校准后专项 22/22，另完成 1693 帧正式房受控检查。完整人工战斗平衡和最终美术认可仍待体验，详见[主教三阶段攻击设计](../development/bishop-attack-design-2026-11-19.md)。

11 月 28 日普通及精英遭遇加入按种子出现的战斗迷雾、分波敌群和母体产卵上限；破雾赐福可驱散迷雾。金冠执事改用用户提供的行走视频制作两阶段动作循环，蹼裔幼体新版待机、移动与攻击用于正式遭遇。档案页新增可本地化的怪物图鉴。敌人数量、动作帧、PPU 与步频基准见[当前项目基线](../current-baseline.md)。

普通战斗房和主教战 HUD 已按当前舷窗样式调整：房名和首波提示短暂显示，交战、领奖及候选路阶段收起常驻说明；赐福、线索和开放出口改为靠近后显示单个交互键，并随键盘／手柄切换。主教血条加入受击残条与真身名称更新，冲刺回充刻度及主动赐福提示移至 HUD。普通战斗房 PlayMode 专项 4/4、隔离座堂 PlayMode 专项 4/4；另检查了中文宽屏受击与英文 4:3 真身双能力画面。完整整局、手柄和战斗平衡仍待体验。

本次仓库整理移除已归档的历史验证材料与早期美术稿，历史文件按固定 GitHub 版本追溯；正式 GDD、运行代码和现用资源保留。此次同步未重跑 Unity 全量测试或完整试玩，测试范围以各条目原始记录为准。

## 2026-11-19 同步与阶段成果（历史快照）

11 月 7–19 日的日期、反馈、实现、原始验证和未完成项已汇总至[本次开发记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/repository-sync-2026-11-19.md)。本轮包括主角动作／移动与身份返工、地图过场与医生／档案修订、攻击软锁、幼体动作与未接入的三渲二候选、四斜向角色追加、主教三阶段移动／配色／变身、P1三招与P2四招，以及每存档独立的新游戏开场。

主教P2最终联合回归55/55；开场与存档专项EditMode51/51、PlayMode8/8。最新项目全量仍是11月7日EditMode305/305、PlayMode首轮235/238后定向复验，238个不同用例最新通过；不同轮次不累计。本次上传只新增仓库静态检查，Unity Pipeline服务不可达，未重跑实时编译或全量。P3正式攻击／心脏窗口、其余正式敌人、完整平衡、人工整局／试听与Windows构建仍未验收。

用户本次授权删除原始逐帧截图与重复中间产物，保留正式资源、制作源稿、测试报告、审阅页与视频；开场大文件由Git LFS管理。下文早期“最近一次”描述属于当时历史快照，现行状态以本条及当前基线为准。

2026-11-09最新一致性修正：右上细节与色调否决后从旧CA01母版重制NE run/dash，补NW独立run，SW等逐片固定校色；AP32条整片×116/128并匹配衣料色。资源2/2、1631帧真实移动及240张动作族渲染采样，旧76文件／过场SHA和现存meta保留。AP部分银灰机械臂仍待修，三种无可靠收益实验未接入，不能判全动作美术一致完成。余额$1.88843549，未充值／订阅。见[最新报告](../development/movement-cohesion-fix-2026-11-09.md)。

2026-11-09人物一致性二次返工：用户指出动作正确但已换人后，改用真正旧CA01VideoTrial母版，图片模型切GPT-Image-2，五条视频重做及NE跑步原片尺度修复；六项正式替换、旧S跑步与认可NE冲刺保留，八条过场字节未变。新专项实际18/18、实机1631＋457帧、独立复核完成；0项测试空套未计通过，测试缓存经正常编译恢复。余额$2.97094649、未充值／订阅，最终美术待用户体验。见[当前修正报告](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/movement-identity-correction-2026-11-09.md)。

> 开发记录署名：Shen Hanyang

2026-11-09后续反馈返工：新增NE跑步，重做SE/SW跑步与冲刺、NW冲刺；下跑步回退旧版，旧SW换人问题不再称轻微差异。八条过场剪辑、保留配音时长、死亡归家合成一次；独立复核补修坐姿回站姿与起身末尾硬切。最终专项18/18，实机1123帧移动及423帧过场；本轮差额$1.17985400、余额$4.26540749，未充值。新八向入口、证据、失败尝试及体验边界见[最新返工报告](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/movement-ferry-revision-2026-11-09.md)。

2026-11-09 八向移动与渡船过场：按已认可NE样板补完剩余10条视频并正式接入。四斜向冲刺、三向跑步、调查后线索、登船落座离港对白配音、抵达、死亡归家起身、出口符号与墨潮换房均完成本批技术验证；修正跳过穿透底层取消、离港配音被关闭对话停止及过场纹理清理问题。预算差额$2.38843851，余$5.44526149，未充值；保留既有32段主角动作与M2撤回决定。实机审片、测试边界、固定配准与剩余美术差异见[本批完成报告](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/movement-ferry-completion-2026-11-09.md)。

2026-10-28 渡口后续修正：用户截图指出角色在外侧栈桥仍被固定岸墙盖腿。六段岸墙按原PNG切86个运行时竖条，沿地面接触线分段排序，缆绳按脚点排序；补齐美术重导入时可读性。原图、物理／站位数据保留。Unity6000.6.2f1相关PlayMode16/16，6张墙不可读故障注入全部修复，重导入后2/2重叠复验；真实相机像素对照确认人物腿部正常显示。当前主运行进度保留，独立复核和实际边界见[本轮记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-quay-depth-2026-10-28/README.md)。此条补足同日上轮仅验证不透明度、遗漏固定岸墙深度关系的问题。

2026-10-28 前景标准更新：用户明确要求「不要做前景虚化，根据空间关系挡住角色」，并追加全部地图适用。统一取消前景淡出，保留角色实际脚底排序和原图空洞，旧房配置／房型例外不能恢复淡出。Unity6000.6.2f1隔离项目EditMode7/7、相关PlayMode14/14通过，涵盖家园、19模板、真实角色柱前后和货物遮挡、冲刺／翻转／空洞、商店／休整及幻视出生净空；独立只读复核通过。主编辑器当前Play进度保留，运行场景即时应用相同不透明规则，永久源代码在正常重载后接管。当前依据见[遮挡标准](../development/foreground-occlusion-current-standards.md)、[证据与边界](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/opaque-spatial-occlusion-2026-10-28/README.md)。

2026-10-25 中英文与英文配音增量：开始菜单和游戏设置加入持久语言选择，1,248个独立源文本提供英文；按实际文本重排姓名牌和赐福详情，保留字号并检查两比例菜单、HUD、改造、档案和存档。新增401条本地英文录音、复用79条噬渊无词表演，480映射完整覆盖；主教全部采用用户确认的修订英文B。EditMode294/294；全量PlayMode首轮229/230，既存地点名断言同步后单项通过，230个不同测试最终通过；完整配音发布后4/4追加资源及最终音频输出复验通过，不累计成新总数。原中文录音与存档身份保留，未逐句人工试听、人工整局或新打包。接手时以[本轮交付](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/localization-2026-10-25/README.md)、[配音证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/english-voices-2026-10-25/README.md)和[当前标准](../development/localization-current-standards.md)为准。

更新：2026-10-28（Asia/Shanghai）。详细重建的早期历史覆盖 **2026-09-13 至 2026-10-20**；其后记录10月21、22、24、25及28日的实现、反馈、验证和限制。此前52个正式提交的作者与来源仍以 `95d60de` 为历史基准。本文供课程进度报告、技术报告、答辩和接手使用。

本文按时间记录开发、反馈、返工和验证，并保留必要的历史技术快照；过期排期和重复交付摘要已并入对应日期，不再作为现行任务入口。[提交与历史证据索引](development-history-index.md)列出截至旧制作基准的正式提交、原始作者、标题和早期已删除文档的固定版本链接；[当前基线](../current-baseline.md)说明现行实现，企划中的目标不等于完成成果。

## 2026-10-28 文档清理与GitHub同步准备

删除过期周计划、重复方案及被覆盖ADR，有效要求收敛到现行标准；主基线与核心流程按Schema4、确认Boss才回稳、San崩溃避难及当前Canvas／音乐规则更新。清理三份临时工程和旧日志后工作区约9.8GiB，原始测试材料小量保存。推送核对时旧导出目录也已删除，历史交付改由固定Git提交追溯，当前入口断链同步修正。详见[清理清单与验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/workspace-cleanup-2026-10-28/README.md)。本次同步复用当天遮挡／渡口的原始Unity证据，不声称重新执行全量测试或人工整局。

## 记录依据与使用方式

2026-10-25 家中流程与存档增量：按用户要求将全部义体改造收拢至医生对话，取消椅子／工作台交互和材料柜改造跳转。档案两套重复实现统一为紧凑目录与同页正文，保留剧情与已读规则。开始菜单／家的菜单加入独立存档新建、切换重载和确认删除，已选中「从头测试 2026-10-25」，原档与备份哈希保留。全量EditMode275/275、相关PlayMode共71个不同测试最终通过（含复验，非单次全量），独立复核和两比例画面已完成；编辑器退出运行、场景干净，未人工整局或新打包。见[当前标准](../development/home-archive-save-current-standards.md)及[验证记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-archive-save-refactor-2026-10-25/README.md)。

2026-10-25 Boss／NPC配音增量：按用户B／B／A选择与全部接入授权，已完成主教32、骸5、鸦5共42条，原265映射保留，总计307。NPC立绘会面接入同一语音通路并补齐打断恢复／清理。针对性EditMode5/5、PlayMode20/20通过；三位正式触发的最终混音输出与静音对照已采样，验证前后对白与总音量均100%。默认档案、编辑器状态恢复，场景干净；未逐句人工试听、未人工整局、未新打包。本轮不与历史测试数相加，见[制作与接入证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/boss-npc-voice-production-2026-10-25/README.md)和[声线标准](../development/boss-npc-voice-current-directions.md)。

2026-10-24 配音增量：用户选定主角本地试音 A，授权主角与缄夜全部对白扩充。已用本地 Base 参考克隆生成 264 条新录音，加原缄夜第一句组成 265 条精确映射，覆盖 267 处发言。单声源播放支持字幕延长、暂停、神明抢占后续播和清音；本次针对性 EditMode 4/4、PlayMode 15/15，不改写下文历史全量数量。三神原音哈希未变；未逐句人工试听。见 [制作与验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/dialogue-voice-expansion-2026-10-24/README.md) 和 [当前标准](../development/local-dialogue-voice-current-standards.md)。

- 时间统一为北京时间。制作日期采用当时记录；提交/合并时间分别标明。例如9月26–27日制作集中进入9月28日提交，10月16日及部分后续增量集中在10月18日同步，不能把合并日当作全部制作发生日。
- 原型、数据接口、实际接入、自动验证和完整体验验收分别记录。八房模板不等于八套正式环境，18条卡配置不等于全部效果已平衡，三档Boss原型不等于正式三阶段Boss。
- 下文测试数量属于各次独立运行，不能跨轮相加。Editor直接运行检查、直接调用一个NUnit方法、0项筛选均不冒充全量PlayMode通过。最近一次完整全量为2026-10-25的294/294 EditMode与230/230 PlayMode；当天其他功能使用各自的专项结果，不能把不同轮次合并成一组全量。
- 当前文件用相对链接；已退休资料只提供Git固定版本入口，不重新复制废案。固定姿势、暂停敌人、脚本清怪、合成输入和固定靶等验证条件如实注明。
- 本文按项目规范署名Shen Hanyang；提交索引保留Git原始作者，包括Tyler Chan的UI提交。六人分工是职责安排，不自动等于成员实际贡献，不能据此计算个人工时或贡献比例。
- 没有可靠记录的日期不补造。9月13日前的构思起点、9月14–21日及部分10月上旬逐日过程没有可核对的仓库记录；不能据空白断言无工作，也不能编造每日成果。

## 2026-10-20 系统整合基线（历史阶段）

### 范围和路线

这一轮先将11套 PPU48 地图从美术预览推进到正式玩法：保留原入口与沉水广场，将5张新战斗环境和赐福、精英、休整、商店、宝箱、Boss六张特殊环境注册到现有 Playable。新增房间使用独立布局、碰撞、门位、出生/交互标记与前景遮挡；敌人在这些新房间按自身碰撞半径绕开桥梁、水槽、摊位等障碍。正常单局路线为入口后6–8房，已访问节点不可返回，清完至少3个非入口/Boss房并且 San≥40 时仍可提前挑战Boss。单局不会必定出现全部11套新增环境。生产玩法与美术源稿分开保存，详见[地图玩法验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)、[11房源稿](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/room_expansion_2026_10_20/README.md)和[单向路线ADR](../decisions/ADR-0018-forward-only-rooms.md)。

### 赐福 Canvas、字库与场景 UI

战斗 HUD、赐福选择、设置、已持有赐福、选房和结束界面现由 Unity Canvas / uGUI 与 TextMeshPro 承载。赐福沿用户给定的构图展示左侧神明大立绘、中间候选卡、右侧说明与底部 San 预览；选择卡片不会提前扣费，确认成功后才结算。标题使用宋体，正文和数值使用黑体；构建资源覆盖929个指定字符，BuildReport记录0缺字。家中家具也使用 Canvas；快捷档案、家的主菜单与剧情字幕仍保留 UI Toolkit 路径。构图、输入、布局边界和原始画面见[Canvas验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/canvas-ui-2026-10-20/README.md)与[字库构建报告](../../Assets/_Project/Resources/UI/Fonts/BuildReport.txt)。

### 正式家图、家具与渡船出发

认可的2:1斜俯视大方形场地与三间独立功能房被拆为49个运行层，加入海面、船体前后舷和独立 NPC；运行资源记录54张 Sprite、PPU48、17个家具脚底碰撞及10个站位。医生、手术椅和工作台支持手臂、腿、心脏模板研究、Lv1–3制作、装卸与构筑摘要。材料柜读取残渣、模块及归来收入；潮灯保留永久 San 上限成长；祷室隐藏未知神名并允许解锁/选择已知神系；调查桌检查真实环境证据和草图后研究航路；书架提供按类档案阅读。所有交易写入同一版本化进度档案，不赠送新档材料，保存失败不会扣费。

出发流程从家中走到渡口开始：主角沿路径登船，在船上与摆渡人互动，确认“请鸦启程”后船夫摆桨，船体与乘员共同离岸，黑场后进入潮蚀庭院。取消船上准备会返回码头。根据用户最终尺寸反馈，仅家中和渡船主角的可见部分缩小至原来的80%，保留脚底锚点与碰撞，进入战斗恢复原比例；医生和摆渡人维持原大小。医生目前为单方向静态 Sprite；船夫身体和木桨分件摆动，主角沿用已有行走/互动/待机动作，未制作全方向 NPC 逐帧动画。源图没有家具背后的隐藏地板，因此拆层以同源纹理补画，布局不是可自由拼装的完整手绘图层。见[家具与永久进度](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/home-facilities-2026-10-20.md)、[家图运行验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-integration-2026-10-20/README.md)、[美术源稿](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/home_2026_10_20/README.md)。

### 义肢的实际战斗绑定

只将本局已装配等级绑定到战斗运行时：手臂 Lv1 普攻伤害+15%，Lv2增加 C / 手柄LB撕裂（独立6秒冷却），Lv3使普攻第三段具备360度命中检测；腿 Lv1冲刺回充间隔×0.85、Lv2多0.2秒无敌、Lv3第二格冲刺回充再减半；心 Lv1生命上限×1.2、Lv2环境San损失×0.8、Lv3在绝对San<25时普通攻击进程×1.15。装配 San 上限代价为手臂5、腿5、心10；卸下不会额外扣San。Q蓄力和既有两格冲刺保持不变，手柄Q对应LT以为LB撕裂留位。旋转攻击、撕裂表现复用既有动作和命中特效，手感、技能数字及专属美术仍需人工迭代。接口和边界见[义肢战斗接入](../development/义肢战斗接入.md)。

### 声音与入口样片整合

三神语音已按 2026-10-21 最终决定更新：噬渊采用 ElevenLabs #1 怪物低吟配中文字幕，燧日采用 ElevenLabs #1 声线，夜幕／缄夜保留本地 A「月下低语」。原音和参数集中保存、旧试音归档；音频 EditMode 1/1、PlayMode 7/7 通过，未主观试听游戏混音。见[当前标准](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/development/雾港低语_AI神明语音提示词.md)与[接入报告](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/README.md)。用户最新决定噬渊今后始终按卡戎模式用非语言低吟交流、由中文字幕表达含义，取消后续说话计划。入口 PPU48 样片整合保留既有主PNG，补齐ORA、色板、来源、交付备注和Unity导入验证；资源整理不按新增绘制计算，详见[样片整合验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/member-delivery-2026-10-20/README.md)。

### 当前验证与体验边界

该历史轮次全量为 **EditMode 183/183、PlayMode 116/116，0失败、0跳过、0未定**。原始结果：[EditMode](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-integration-2026-10-20/editmode-full.json)、[PlayMode JSON](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-integration-2026-10-20/playmode-final.json)和[PlayMode XML](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-integration-2026-10-20/playmode-final.xml)。祷室通行回归用合成键盘经生产 Input System、PlayerController 和 Rigidbody2D 穿门；这不是人工试玩。之后的用户反馈和功能变化见下方按日期追加记录，现行实现以[当前项目基线](../current-baseline.md)为准。

本轮未重新打包Windows Player、未人工完成一局正常战斗、未做独立应用重启验证、未试听游戏内三神混音。当前 NPC 资源和义肢招式表现边界如上；新增地图的审美、战斗可读性、实战节奏、完整手柄体验与构筑平衡仍需用户体验确认。最新验证总览为[当前证据索引](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/README.md)，历史轮次数字按各自版本保存，不能相加作为同一次测试结果。

## 阶段总览

| 日期 | 阶段 | 可核对成果 | 当时限制 |
| --- | --- | --- | --- |
| 09-13 | 建库 | Git忽略、许可证、初始README | 尚无Unity玩法 |
| 09-22–23 | 单房间原型与整改 | 移动、攻击、生命、敌人、终局、重开、伪3D样板 | 占位美术；最初无San/赐福 |
| 09-23 | 输入、San、UI技术方向 | Input Actions、San事件、39/40/41边界、UI Toolkit | 正式San来源/Boss入口未接 |
| 09-25–28 | 六周设计与雾港切片 | GDD、两波战斗、Boss入口、CA-01、八房Playable | 固定路线及原型敌人 |
| 09-29–10-01 | 入口修复、seed与赐福 | 碰撞/窗口、节点图、三神18卡选择、接口及分工 | 完整候选策略、效果和平衡待补 |
| 10-03 | 交互与表现 | 庭院、撬棍、握持修复、赐福战斗触发 | 非全量构筑验收 |
| 10-04–05 | PPU48环境与武器 | 两房分层Tilemap、地面降噪、潮钩杖/透明修复 | 其余六房及正式敌人未齐 |
| 10-09–16 | 汇报、研究、战斗重做 | 汇报包、Hades勘误、连击/取消/双冲刺 | 敌人暂缓，手感需试玩 |
| 10-17–18 | UI审核与当前制作增量 | UI、视频动作、原生特效、遮挡、声景与音乐 | 正式Boss/完整UI体验待验 |
| 10-18 | 节奏调整与整合 | Boss回血锁P3、跨房续播、185项测试、废案清理 | 最新版未重打包或完整人工验收 |
| 10-20 | 地图与系统整合 | 11套地图注册、单向6–8房、赐福/家具 Canvas、中文字体、家与渡船、三类义肢、神明语音来源 | Windows新包、手工整局、游戏内混音与美术体验待验 |
| 10-21 | 入口、交互与神明叙事 | 开始菜单/赐福流程、NPC靠近反馈、神明会面与语音收口 | 视觉与完整流程体验仍按各专项记录 |
| 10-22 | 多局剧情、物证与 San 表现 | 435句多局对白、22份档案、实体幻视及遮挡/可读性修订 | 未完成完整人工通关、试听或新版打包 |
| 10-24 | 生成内容接入与对白修复 | 45张图标/机关素材、267处主角与缄夜对白、静音问题定位修复 | 未逐句试听或完成整局验收 |
| 10-25 | 存档、双语配音、Boss场景与仓库清理 | 存档管理、档案正文、1,248条文本英译、480条英文语音映射、Boss铜管调查；全量294/230 | 未人工整局、逐句试听或重新打包 |

## 从建库到当前版本的详细开发过程

### 2026-09-13：建立仓库

`a0a01e3` 创建 `.gitignore`、MIT许可证和初始README，是能追溯的最早仓库节点。当时尚无Unity玩法工程；建库日期不等于项目构思或正式编码开始日期。

### 2026-09-22：Unity工程与白盒原型

**范围与方法。** `5ac829b` 引入Unity工程，`ab42fd0` 合并远端初始化历史。保留实际Unity6000.6.2f1、URP 2D及Input System；`6979080`、`23aebdc` 先写设计和实现计划，目标是“进入一房→移动攻击→胜负→重开”。San、赐福、随机地图、义肢、Boss、正式美术/声音和永久存档均明确后置。

**实现顺序。** `c20c26e` 建生命/伤害基础；`611b83b` 加俯视移动和对角归一化；`e1fb0fc` 加可测试攻击时序；`4ed1e99` 加追击、间隔接触伤害和会话；`26cb79e` 建Week1Prototype场景与可重复Editor构建器；`fcbbf6d` 修有效墙体碰撞。玩法规则和占位表现分离，场景可重建，保留SampleScene。

**阶段产物与验证。** WASD/方向键移动，左键/J攻击，敌人追击与接触扣血，生命/状态HUD，胜负后R重开。初期HUD实际为OnGUI，后续才迁UI Toolkit，不能把早期设计设想当实现。9月23日归档的首轮EditMode14/14及非空Game View证明白盒成立，不代表正式视觉或完整关卡。历史设计/计划/指南见[早期资料索引](development-history-index.md#早期已删除资料的固定版本入口)。

### 2026-09-23凌晨：终局保护、验收与范围冻结

`9af3664` 隔离场景验证，`a511d68`、`0fb12f7` 补指南和README。`87a2c91` 修正同帧双死可能改写胜负：首个终局结果确定后不能覆盖；`Health.Changed` 提供当前/最大生命，明确HUD契约。

`ba19fd1` 固定第一周与六周决策，`802e9f0`、`e42257b` 归档测试XML、截图和复验。决策涉及Boss门槛、六周核心范围、扩展后置、单层规模、敌人缩减、数值验证与保留Unity版本；当时全PPU16方案后来被替代。`9a8a3e1` 忽略Unity/MCP本地生成物，`daf83f4` 把四个整改提交合入main。后来的PR #1/#2继续收口文档，不表示这一天的原型未进入本地主线。

当时EditMode14/14。工具不能稳定驱动 `wasPressedThisFrame`，没有把直接调用攻击当真实输入验收；当天傍晚才由人工操作补齐。

### 2026-09-23傍晚：运行基线与敌人滑行缺陷

**发现与修复。** main重验时敌人组件禁用后刚体仍有2.250速度，5固定步继续移动0.225。`4acee68` 在 `EnemyChaser.OnDisable()` 清零速度，兼容引用尚未缓存的生命周期，并加 `OnDisableStopsResidualVelocity` 回归；修复后速度、5步位移均为0。

**实际验证。** EditMode15/15。Editor Play Mode核对墙体、对角速度5.000、三击胜利、0.75秒接触伤害间隔、失败锁定、重载等7项通过；这里的7项是运行检查，不是自动PlayMode套件。用户于18:11:51确认WASD、左键、R可用，`7ad505a` 单独记录人工输入。原始XML及前后图从历史索引查阅。

### 2026-09-23：伪3D先做独立样板，再迁入原型

保留二维物理和战斗平面，通过正交相机、斜俯视画面、脚底Y排序、底座与前景分离营造纵深。`abf4ce1` 先建Pseudo3DTechPrototype：菱形地面、斜角墙、四柱、五点闭合边界，再把共享构建逻辑迁入Week1Prototype。

EditMode21/21；后/玩家/前排序840<1119<1280，遮挡降至0.30；正式场景三击胜利，100个0.02秒物理步后被东边界挡在x=7.31。0.30仅为早期参数，正式前景后来采用0.42。见[ADR-0012](../decisions/ADR-0012-pseudo-3d-map.md)和历史验收文件。

### 2026-09-23晚：输入资产、San与UI Toolkit

**输入。** `b848310` 增WhisperActions和PrototypeInput，Gameplay/UI动作隔离，终局菜单点击不挥刀；移动/攻击/重开不再各自直读设备。首次编译缺Editor程序集InputSystem引用，补齐后EditMode23/23。注入W+D=(0.71,0.71)、左键Action、终局禁攻击/R重开通过；本轮用户确认WASD/R，左键只有注入证据，不能冒充迁移后的人工复验。

**San/UI。** `23821d2` 建独立SanState、SanChanged和显示模型，默认100、上下限截断、事件含前后值与原因；BossSanGate用绝对San≥40，测39/40/41。UXML/USS、PanelSettings、UIDocument替代原型OnGUI，增HP/San条、警示色、放大的状态/终局卡。

EditMode30/30；直接运行核对HP8/10、San39/100、胜败提示。自动PlayMode Runner卡在SaveModifiedSceneTask，不能记自动通过；当时San只是变更接口，正式来源与Boss房入口尚无。见[输入ADR](../decisions/ADR-0009-input-actions.md)、[UI ADR](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/decisions/ADR-0010-ui-toolkit.md)、[San ADR](../decisions/ADR-0011-san-events.md)。

### 2026-09-25–26：六周设计、协作和首次运行可复现

`a69d4f0` 入开发规范，PR #1在9月25日合并；`0a2119a` 上传世界观、San、三神赐福、义肢、关卡/Boss、叙事、美术、架构、Must、数值、六周/六人计划和质量交付文件。它们是目标与接口依据，不能计作已实现系统。

`916274a` 对齐范围、核心流程、ADR与验收，PR #2于9月26日合并，`159a346` 将远端文档同步main。`ed9d1bc` 将CSharp Console2.4.1随仓库放Vendor并改本地包引用，`6f1adc8` 排除第三方包自带工作流，`d7f99c0`、`607533d` 补中文首次运行与README。

当前入口见[主企划](../../gdd/design/gdd/00_游戏企划书_主文档.md)、[六周计划](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/gdd/production/%E5%85%AD%E5%91%A8%E5%BC%80%E5%8F%91%E8%AE%A1%E5%88%92.md)、[协作规范](../../CONTRIBUTING.md)；这些文件已修订，原始内容通过固定提交查阅。

### 2026-09-26：两波战斗房和一次性领奖

Week2CombatRoom建立CombatRoomFlow：首波3敌、第二波4敌、清完转Reward、领取转AdvanceChoice、继续下一房；重复领奖拒绝，死亡锁定并可重载。2项CombatRoomProgressTests通过，运行用Health.ApplyDamage清波，核对波数、清房数与领取记录。

失焦时Unity后台帧暂停导致重载尚未Start，运行时开启后台后恢复，这是验证焦点行为。当时奖励只是一次领取标记，下一房复用模板，尚无三选一、seed图、完整Boss；60–90秒清房尚无人工计时。这批过程随9月28日 `5b8fa10` 入库。

### 2026-09-27：Boss快照、首版CA-01与战斗模块

**门禁。** BossEntryPolicy先判断已清普通房≥3，再只读一次San形成不可变资格；界面内San改变不改本次按钮，下次推进重判。11项相关EditMode通过；第三房39隐藏、下次40显示、41显示及Clickable入口检查通过。但只到复用模板BossRoom终点，没有完整Boss战、休整恢复或真实鼠标点击证据。

**角色。** 首版3方向×10动作、192帧/30GIF，每方向ASE8层64帧10标签，256×160、PPU48、脚底Pivot(0.5,0.175)。LibreSprite回导192帧一致，核对恢复、死亡末帧、镜像及受击/死亡事件；这套源包后来退休。

**战斗。** 三段缓存连击、Space位移/无敌、Q独立冷却、墙体遮挡、伤害去重、击退/停顿，脚本生成4套特效和4段短音效。修退出时特效池先销毁的MissingReferenceException。EditMode41/41、PlayMode9/9，覆盖前摇、去重、碰墙、真实击中帧和清理。定格技能图不是连续实玩，没有通用Buff编辑器、完整武器库或义肢。

### 2026-09-28：统一Playable和八房雾港切片

`5b8fa10` 把入口、普通战斗、赐福、精英、休整、商店、宝箱、Boss八模板接入Playable，当时仍是固定路线。修碰撞格角点为投影格中心、低矮菱形占地，补实体阻挡并查出口；校正门框/平台/栈桥2:1投影，增磨损与砌缝。环境PPU16，drowned/keeper/bishop为40×56、PPU24原型敌图，不能按今天正式目标评价为已完成。

三连、冲刺碰墙、无敌、技能与反馈接入，新增前摇缓存回归，Combat PlayMode10/10；当时最终Console0错误/警告。项目由单房变连续可玩切片，完整随机图、18卡、五敌、正式Boss与存档仍待做。现存[当时战斗图](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/drowned-port-playable/playable-combat-refined.png)。

### 2026-09-29：入口裁切、碰撞和窗口返工

入口先用1600×900组合图全屏，随后移除暗边改原始1280×820裁切并保留GUID。统一原图坐标重描闭合墙沿、21实体底座、双门与出生点；相机按Sprite Bounds、窗口比例覆盖并死区跟随限界，窄窗口HUD避让。此时仍单层，无独立前景。

实机脚本调用真实控制器/Physics2D步进，36走路+36TryDash检查未见显著穿透；出生→中央→左侧→后门扫掠可达，实际切combat生成3敌。六种比例×四位置共24视口检查未越界。三处受相邻轮廓遮挡的表面没独立样本，不计通过。

`837c111` 按实际资产定分类规格，`2410940` 整合基线清过期文件；[ADR-0013](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/decisions/ADR-0013-art-asset-profiles.md)替代全PPU16，环境16/敌24/主角48，[ADR-0014](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/decisions/ADR-0014-environment-art-fidelity.md)提高环境细节要求。详见[碰撞与窗口原始复核](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/entrance-alignment-2026-09-29.md)。

### 2026-09-29–10-01：seed房图、San交易与18卡首片

`96d3bca` 统一流程与日期化分工，`53a6391` 交seed赐福/材料归档，PR #3于10月1日合并。局部System.Random生成主路径5–6普通房、首房战斗、第四房休整、汇合分支与回溯；节点ID和美术模板分离，每节点RewardSeed，清房/奖励按节点去重，Boss无出边。

San开始接实际命中、精英、休整、交易；三普通房后导航按San≥40取快照，无可达未用休整时一次免费回稳。18唯一卡ID、三神各6，入口/战后先神后同神最多三选一；三神共存，持有神权重2→3即×1.5一次；取消缓存不重抽/不扣费，确认去重。选择成本与主动成本独立，重入/失败扣费受保护；重开新服务需UI换绑并读取PendingOffer。

EditMode80/80覆盖24seed、卡配置、权重、共存和成本；归档后Playable相关PlayMode14/14复跑。此时是数据/选择/交易首片，具体效果后接。候选还依赖开奖San、持有与配置，不能说只要地图seed相同任何路线都抽同卡。见[ADR-0015](../decisions/ADR-0015-blessing-reward-selection.md)、[接口](../development/房图与赐福接口.md)、[提交前复核](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/repository-review.md)。完整候选策略、人工20seed、义肢与存档仍缺。

### 2026-10-01：统一PPU48目标与六人交接

用户要求主角、敌人、地图精度一致。`234535e` 更新规格与周任务，[ADR-0016](../decisions/ADR-0016-unified-gameplay-pixel-density.md)统一玩法视觉PPU48，16×16逻辑网格、世界尺寸、门位和碰撞不变。只改Importer会缩小资产，只插值放大不会增加细节，因此需源图重制；当时只是目标通过，尚未完成地图/敌人迁移。

形成10月5–11日六人分工与接口：房图人工验证、赐福核账、角色/敌人样片、环境样片、UI/QA衔接已有核心。见[同期交接](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/handoffs/2026-10-05%E8%87%B32026-10-11-%E5%8D%8F%E4%BD%9C%E4%BA%A4%E6%8E%A5%E6%B8%85%E5%8D%95.md)。分工不自动等于完成证据；长期任务与本周验收分开。

### 2026-10-03：庭院表现、交互与实际画面完善

`2acb8ed` 汇入庭院和赐福，PR #4同日合并。拆7前景遮挡块，不透明像素遮头/躯干才淡至42%；9水波、9灯焰、稳定暖光、5处E调查。取消首赐福后只能靠近祭印重开，远处E不重开，未领不出门。修跑步映射，增影、前探、受击色、残影、伤害字和震动；中文HUD按原生字号绘制并附OFL。保留21碰撞，补零摩擦、墙沿接触半径和门接近容差。

原14项PlayMode与新庭院2项分开通过，但未保存这两次原始JSON，不能记一次完整16项全绿；80项EditMode是10月1日历史结果。实看1920×1080渲染、640×480布局和遮挡；关闭低分辨率预览，同窗989×498恢复1237×622。

临时分辨率清理脚本误用Unity内部索引致编辑器卡住；已保存内容未丢失，重启保留备份，未覆盖Playable，恢复Free Aspect、无脏场景。异常日志保留，不能写从未出错。见[制作与恢复记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/courtyard-polish-review.md)。

### 2026-10-03：撬棍、赐福效果及握持返工

免费参考适配原CA-01外观，30段/339帧、18组/206帧特效；保留原玩家逻辑和碰撞。赐福事件接点燃、溅射、护盾、潜行、吸血、暴击、回复，Z破雾/X献祭及持续状态；候选排除已持有，神明耗尽不抽，全部耗尽奖励完成。首次因GetInstanceID弃用编译失败，改GetEntityId后通过。

临时持有18卡并暂停追击、拉近相机联调：25护盾、一次伤害8.4、目标60→51.6、吸血0.42；破雾San20→26；潜行可见度0.42/移速1.1。证明触发链路，不是18卡全部边界或构筑平衡；底图雾仍不能清，隐藏敌人内容未交。

用户指出侧面反挥/重砸脱手，发现武器与臂旋转中心/方向不一致；改共用掌心变换和手指遮盖，重建30段339帧、检查侧面三击全36帧，实机反挥/重砸掌杆相连。上述动作/效果专项做编译和画面数值检查，未新跑自动测试，不能借旧80/14/2证明。见[最初接入](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/free-visuals-review.md)、[触发](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/blessing-trigger-review.md)、[握持修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-grip-repair.md)。这套运行资源后来被当前视频版替换。

### 2026-10-04：项目审计与真实失败保留

实际核对代码、配置、场景、Must/六人任务及MCP/CLI连通，EditMode80/80，完整PlayMode15/16。失败RealCA01RigShowsStrikePoseAtDamageWindow期望旧Sprite、实际为新版attack3_s_006；当时只推断断言过期，尚未确认正确击中帧，不直接忽略。后两次筛选返回0项，不计复验通过。

审计判M-01～07/M-10部分完成，义肢M-08、存档M-09未实现，发布M-11未过；效果已不止数据，但逐卡平衡、正式敌人/Boss和人工走图不足。10月5–11日分工当时未开始，缺材料不等于成员逾期。见[完整审计及失败证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/project-audit-2026-10-04.md)。

### 2026-10-04：入口PPU48分层Tilemap

先验证192×192四层样片，再重绘石、木、黄铜灯和水面，保留生成提示与配准。视觉1648×1056/PPU48/缩放1，地面35×22=770切片；建筑、道具、7前景分离，底层移除重复遮挡。原1280×820逻辑、21障碍、门位不变，Tilemap无碰撞。

石/水/木各47规则、4表面变体、6湿/破损状态，Palette72示例格、material_edits可改。房间由非均匀图集复现，不夸大为3种RuleTile自动生成全图；MCP实际创建/绘制/读回/擦除/保存。修切片名映射、补漏833像素；178PNG的24色、二值alpha、导入和重组通过，实机遮挡0.42→1。

EditMode83/83，PlayMode仍15/16，保留前述动画失败；生成图有最近邻归一化，不能称全原生手工逐像素稿或ENV全部验收。见[源稿、工具与原始验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。

### 2026-10-05：潮钩杖、透明修复与动画回归

撬棍升级黄铜机械潮钩杖，横扫→回钩牵引→展钩重砸；Q按住蓄力、松键或0.65秒释放、6–9伤害/3秒冷却。当时仍30段339帧、原八部件和脚底锚点。用户发现帽檐、衣料和持杖臂漏抠，根因是旧洪泛脚本误删与背景相近的深色角色像素；提高SpriteRenderer透明度无法补回丢失像素。用LibreSprite把三视原RGB与对应黑色剪影配准，重建二值alpha并写RGBA画布，核对握持/回导/Unity引用后重建。没有通过放大角色或碰撞掩盖问题。

完整EditMode83/83、PlayMode22/22，之前击中帧问题在真实角色/伤害窗口回归收口；地图新增后PlayMode到23。见[当时武器、透明与全量结果](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-tidehook-2026-10-05.md)。旧动作源包10月18日退休，339帧不是今日现行动作数。

### 2026-10-05：沉水广场重构与两次地面反馈

原640×448逻辑画布重制1920×1344/PPU48、40×28=1120切片，CSV/JSON哈希、四柱/货物底座、路线门位不变。11前景遮挡块、编辑层与共享材质Palette；清敌后门仍关，确认奖励才开。

用户指噪点重后重画低纹理地面，LibreSprite清167石板色岛、重着色51431像素；又反馈过素后补裂损、盐蚀、积水、潮位盘、账纸、木、格栅、海草8类18处成组细节，占地表14.56%，独立surface_details无碰撞、移动线安静。此比例是本房结果，不泛化为全部场景标准。

MCP绘制读回、24色/二值alpha、切片/底座重组通过；16层2帧ASE与运行合成回导逐像素一致。实机柱后0.42、离开1，奖励前gate_closed、后gate_open；最终完整EditMode83/83、PlayMode23/23，含门和离房清理。`2a1ec57` 及PR #5同日汇入main。墙比例、材质/色板、视差待正式评审，其余六房仍原型；见[前后图与全部验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

### 2026-10-09–15：汇报、视频输入和UI准备的证据范围

保留标10月9日的修订PPT、六人英文讲稿和整包，后10月18日归档，见[导出入口](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/exports/README.md)。它证明材料存在，不由文件名推断当天完成玩法或成员实际发言。

准备三方向十动作视频参考、武器与提示；找回用户ca01_output.zip，10月16日分析动作、18日整理进游戏。[生成资料](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/ca01_video_generation/README.md)记录输入和用途，不补造外部生成模型/耗时。6号标10月15日的本机验证主要为替身逻辑/兼容性，不代替目标Unity实跑；正式提交17日、测试18日。没有提交的日期不直接等于停工。

### 2026-10-16：研究勘误与主角响应重做

**研究。** 复核Hades材料，区分配置、继承覆盖、调用链、推断、实际测量；指出延迟慢放误计保持时间、未证实获取的Trait当常规能力、形态字段混淆、动画时长误当伤害有效窗等问题，不照搬不可靠参数。研究审阅本身未改游戏，见[审阅与当前代码对照](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/hades-feel-report-review-2026-10-16.md)。

**实现。** 用户要求先改主角、敌人暂缓。三段前摇120/130/190→85/100/160ms，前两段衔接约354/374→225/245ms；按住循环、点击最多缓存一段、停顿不使已接收输入过期。各段45/55/110ms后可冲刺取消，前摇取消不留伤害。双冲刺逐次0.74秒回充，0.21秒先快后慢、2.8单位、穿敌不穿墙；55ms冲刺攻击，独立保护来源；每挥一次停顿/镜头/命中音，目标火花数字独立。按阶段采样动画，HUD补储备/Q。

**验证。** 编译、EditMode83/83、PlayMode30/30，新增7项覆盖循环、取消、缓存、群体预算、双冲刺与保护；真实Playable合成输入留三连/冲刺攻击/Q事件和图，清临时设备、不存运行态。未完成人工手感判断，未声称复刻Hades引擎。这批制作在18日总同步。见[ADR-0017](../decisions/ADR-0017-responsive-player-combat.md)、[完整证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/player-combat-rework-2026-10-16.md)、[敌人依赖和后续](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/development/enemy-combat-followup-2026-10-16.md)。

### 2026-10-17–18：6号UI交付、审核与Windows构建

Tyler Chan于17日00:29提交 `a7bdfce`，`6b1b308` 补UI资源/验证工具；保留原始作者。UI Toolkit包括HP/San、波次敌数、赐福/持有、导航、暂停设置、胜负重开、San五档静态反馈与资产审计，OnGUI回退。RunStarted换绑、解绑旧事件、拒旧候选延迟确认；复用扣费服务、叠加暂停、HUD鼠标与同帧输入阻挡，持久化设置并补UI声/心跳。

首次目标Unity146项144过2失败；`51cbbce` 显式初始化EditMode San fixture、long交叉乘修24/80严格30%浮点边界并补30/100和29/100、HUD补波次敌数。复验103/103+43/43，新40项全过；干净51cbbce成功构建Windows x64/Mono，203文件337223652字节，无图形启动无未捕获异常。它早于当前动作/音乐/Boss增量，不能说最新版本已打包。ICU回退/中文换行及人工全设备待验。

`2b80b08` 记录验证，PR #6于18日05:35合并。见[实现](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/development/role6-local-implementation.md)、[失败/修复、XML与构建来源](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/role6-review-validation.md)。GitHub目录绿灯与真实Unity XML分别引用。

### 2026-10-18：视频动作、原生特效与当前播放路径

用户视频提帧、去底、对齐并按战斗阶段重定时，保留256×160/PPU48/脚底Pivot，形成36段387帧，独立蓄力/释放；长停姿不直接变玩法时长。原生特效55组385帧、12色二值alpha/PPU48，覆盖三段八向、冲刺、重击、命中/赐福，原尺寸零旋转。

先做新旧对照，用户认可后删旧图集/播放/F9/F10与恢复入口；隔离工程全量106/106+61/61，159运行脚本/当前视觉哈希一致、GUID保持。源片仍有伸缩、握点和部分背面读法限制，不能说全部美术问题已修。见[动作](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-video-trial-2026-10-18.md)、[特效](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/pixel-vfx-trial-2026-10-18.md)、[最终清理](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。

### 2026-10-18：轨迹、柱前遮挡和HUD样式修复

用户要求特效贴武器，拖尾改按实际Sprite逐帧匹配画布/锚点/翻转/位移，仅6–8帧显示，技能爆点跟实际端点；保留12段144帧，背面二段第7帧跳过新增拖尾，不继续叠错。见[轨迹证据及源片限制](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/weapon-trace-fix-2026-10-18.md)。

南柱前错误盖住角色，修根SortingGroup脚底排序；前景采当前动作轮廓及翻转位移，遮挡首帧0.42、离开平滑恢复。专项EditMode8/8、PlayMode33/33及同位置柱前前后/柱后图通过，见[遮挡修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/foreground-occlusion-fix-2026-10-18.md)。

HUD存在文件却没加载样式，修同名Resources空资源误取，UXML直接引USS并加实际布局断言。专项1/1+6/6，1470×684和640×480实际Game View、真实鼠标交互通过；不能代表全分辨率/中文换行/手柄/整局。见[样式修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md)。

### 2026-10-18：海港声景与噬渊声线小样

12声音包含海潮、稀疏木绳/远钟、回钩重击机械和三神低语；字幕、独立环境/低语音量、场景状态压低和暂停/重开清理接入。首次素材48kHz PCM16、峰值≤−3dBFS无削波，35秒示范峰值−7.51；资源1/1、音频+UI13/13，实际主输出非零。这证明链路，不等于实际混音试听，见[声景来源/验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/harbor-audio-2026-10-18.md)。

用户淘汰公开语音预览“没有神明感，像主持人念稿子”；本地官方Qwen3-TTS VoiceDesign原创声线小样B“沉静的古老存在”获认可，空间版原字节接入，保留干声/提示/seed/哈希。后续B为24kHz PCM24，不沿用初版全部48kHz PCM16描述；认可范围是噬渊声线及试听版，不推广为三神同声或游戏混音已验。单句约12.9秒/4070MiB只是本机样例，见[认可范围及复现配方（旧版已备份）](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/retired-content-cleanup-2026-10-25/README.md)。接入时单方法检查不算全量，完整验证在后续同步。

### 2026-10-18：状态配乐、跨房续播与Boss时长

探索《微光与齿轮》、普通/精英《逆潮破阵》、Boss初相《沉没圣座》为XSXB-Band原创循环；P3《C.U+ - Veil》是用户选的非原创试玩参考。双声源1.2秒交叉淡入、快速换曲保较响声部、菜单/低语降约5dB、独立音量；按实际战斗/阶段切曲，死亡/胜利淡出。普通/精英同局跨房续播，新局归零。首次5/5+11/11，验证状态/游标/音源上限，不冒充人工听感；Veil整首175.238秒播完重播，不是无缝循环。

用户反馈战斗短、Boss曲只听前奏，普通/精英/Boss改24/96/720HP；按追加要求首次到240进入P3、回480一次并锁阶段，Veil不停，取消旧阶段预警避免范围错位。专项10/10；固定靶无赐福真实三连测125.29秒、P3 62.82秒、累计伤害960/回血一次，不是人工走位或所有构筑时长。无正式视觉变身过场。见[曲目与切换](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/game-music-2026-10-18/README.md)、[来源](../../Assets/_Project/Resources/Audio/Music/README.md)、[节奏标准](../development/encounter-pacing-2026-10-18.md)、[计时方法](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/encounter-pacing-2026-10-18/README.md)。

### 2026-10-18上午：总同步、废案清理和185项全量基线

PR #6后将此前战斗、动作/特效、轨迹、遮挡、UI、音频、音乐和Boss增量汇入 `95d60de`（10:28），同时修README/基线/规格/工具/导出入口。现有编辑器刷新后EditMode111/111、PlayMode74/74、零失败/跳过；PlayMode便利命令60秒超时后读取同一runId确认完成，不拼计数。最终ready/EditMode，未重新打包、人工混音或完整实战。

按用户要求清旧企划、287份旧角色源稿/帧/GIF、旧生成器、两免费压缩包、旧图集/回退，另51淘汰音频、未采用试作、重复GIF和旧时长中间证据共47,832,619字节。未提交材料可恢复移忽略Temp，已提交保Git历史，不重写远端。保当前武器参考、地图注册、噬渊B、仍被引用技术场景；118删除GUID无残留、4556贴图fileID匹配、当前动作/拖尾/特效清单及认可声音哈希不变。

战斗房ASE借旧角色生成器的函数提取ase_writer.py，消除导入副作用，新旧与正式16层/2帧/30cels源稿逐字节/像素相同。目录检查加入8废案路径及负面用例，清4个已合并无独有提交远端分支和3本地分支；2340文件/493链接/69署名等提交前检查过。下文保留同步细项；原始证据见[总同步验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/repository-sync-2026-10-18/README.md)。

### 2026-10-18：本次开发史补编

根据用户“记录不够详细、后续报告有用”的要求，当时回溯52个正式提交，补足建库以来的过程、取舍、反馈、失败、验证条件、成果边界；生成固定版本索引并更新README/文档入口。另修核心流程页仍把18卡具体效果写作未实现的过期描述。2026-10-20后续系统接入已在本文最新章节追加，数字以各自当次验证文件为准。

只改文档，以Git范围、历史SHA/路径可解析、链接/署名/目录检查验证；185项是上一轮游戏制作基线，不冒充本次新测。本次提交和GitHub结果以实际提交记录、远端检查为准。

### 2026-10-20：据点、玩法和地图进入完整切片

将11套PPU48房间注册到Playable，并收口入口后单向6–8房路线；补齐正式家图、家具交易、渡船离岸、三类义肢和赐福Canvas。随后按用户实玩与截图反馈继续调整低San末路、提示、敌人和场景表现。此阶段的详细系统边界、当次183/183 EditMode与116/116 PlayMode结果见上方[10月20日历史基线](#2026-10-20-系统整合基线历史阶段)及[验证索引](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/README.md)。


#### 同日早先：组员交付审查、补做与贡献归属

用户依次要求“过目组员交付物”“整合成能用的”、按六人分工说明完成／未完成，再把对话压缩为MD。本次清理把该摘要、分工状态与地图交付重复文稿并入本日记录，原始输入、失败和结果仍保留在[组员整合证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/member-delivery-2026-10-20/README.md)。原基准为`193958acad7a0959d1a775c9b9e7b48442bf37fa`；输入为`Member5_delivery.zip`、`current.zip`和`week3-map-manual.md`，当时工作区修改尚未提交，不把之后的同步日期写作制作日。

- 地图原表24个seed，多行同时写宝箱卡死／BLOCKED与PASS，缺版本、节点San和截图日志。保留[原表](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/member-delivery-2026-10-20/week3-map-manual.original.txt)，纠正完成口径。seed10实际生成6个主路径房，原报“2”口径不明，未据此判生成器只生成2房。
- 新回归先复现seed−1、room-02宝箱无出口；运行时原只识别to门。修复为优先to，模板完全无to才从已有from门打开导航；保留门位、碰撞及房图，提示统一“出口”。当时的回访不重奖测试只证明该轮旧回溯行为，同日后续用户要求已改为单向推进。
- 18条配置核对正确，原21条用例却没有执行证据。本轮补数据／测试映射和16个余额边界：低余额选卡钳0，献祭须足10且效果成功才扣，破雾主动费0另回6；未改赐福服务或JSON。候选排除持有，短池返回剩余，全耗尽返回null，取消缓存不重抽。
- 5号四层与合成PNG逐字节复用已有入口样片，不能记作新增绘制。ORA、22色色板、透明度、合成和来源通过检查；补六张PPU48复核图并防止重建覆盖导入设置。192×192只是4×4个48px视觉单元，不能证明原16px逻辑格对齐；本轮未替换运行房间层。

| 当时职责 | 原交付与本轮补做的区别 | 当时缺口（历史，非现行任务板） |
| --- | --- | --- |
| 1号核心程序 | 已有房图、18卡、费用／39-40门禁与重开；宝箱出口由本轮Codex修复 | 候选策略、精确教学、清雾／隐藏敌人与构筑平衡 |
| 2号地图验证 | 原交24seed表及宝箱线索；Codex纠表、补24seed结构与4seed出口证据 | 原交付复现材料、手工走图／分支／整局 |
| 3号赐福／San | 原交18卡核对与21项待执行用例；Codex补账目映射和16边界样本 | 连续UI账目、部分概率、实战和平衡 |
| 4号敌人美术 | 本次未收到新交付，工程仍用旧占位敌人，未代做新敌人 | 溺者80×112、掘地蠕虫96×64的源图、切片、meta和背景验收 |
| 5号入口样片 | 源稿、色板和预览齐；主PNG复用；Codex补来源、整理和真实导入检查 | 新增绘制、材质／通道认可及原逻辑格对齐；卡片／神徽原已延期 |
| 6号UI／集成 | 工程已有HUD、选卡、导航、重开／暂停；Codex补133／75测试、技术导入与宝箱截图 | 4号样片、5号视觉、完整分辨率／手柄、人工一局与最新Windows包 |

该早先阶段真实Unity6000.6.2f1全量EditMode133/133、PlayMode75/75，零失败／跳过；另24seed结构检查每seed三次并穿插其他seed。seed−1、5、10、19出口回归通过；seed−1现场HP60→66、San90，回访不重奖，E可进入后房。实际733×678画面已查看，但使用传送、InputSystem注入与Debug清敌，不是人工走位战斗，未重新打包。此轮208项不得与同日随后183／116系统整合轮次相加。

#### 同日地图追加授权与退稿反馈

用户授权五张有空间差异的新战斗图，另每种特殊房各一张；随后明确“已有入口与沉水广场不替换”，故最终是5战斗+赐福／精英／休整／商店／宝箱／Boss各1，共11张。新入口草稿未接入且不计数。档案馆第一稿被用户明确退回，重做稿也不自动等于已认可。五战斗分别为潮蚀干船坞、链炉铸造场、隔离鱼市、潮汐档案馆和断星观测台，须靠通道、材质和空间差异区分，不能只换色。

11图是用户另行授权后Codex生图补做，不计入5号原入口样片贡献。生成尺寸与目标画布分开记录，最近邻归一化不冒称目标尺寸原生手绘。四层ORA、原图、提示词、独立布局／GameplaySprites／PlayablePrefabs及重建入口由[源稿说明](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/room_expansion_2026_10_20/README.md)维护，后续Boss替图和不透明遮挡遵循其最新标准。当时646个原资源哈希不变仅属于美术预览阶段，不能推断后续授权修改的Playable始终不变。导入报告不能代替碰撞、实战节奏和用户视觉认可。

### 2026-10-21：从开始菜单到出发流程、NPC与神明会面

依用户实机录像整理「开始菜单→家→渡船→战斗」路径，补齐开始入口、交互领奖、神明对白、同神三选一与反馈；场景神徽仍为占位图形。家中靠近提示、NPC立绘对白和疑影追踪随后接入，并细化会面与详情之间的确认释放及输入门槛。神明对白、组合对白和证据调查开始按已知神名、真实领取及剧情状态解锁。噬渊最终固定为无词低吟配中文字幕，燧日使用认可声线，缄夜保留本地A。见[哈迪斯流程](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/hades-boon-flow-2026-10-21/README.md)、[NPC接近与交互](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-npc-proximity-2026-10-21/README.md)、[神明对白序列](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/development/deity-dialogue-sequences-2026-10-21.md)和[语音接入](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/deity-voice-integration-2026-10-21/README.md)。各轮自动测试和截图范围见各自证据；未把它们相加成一次全量或人工体验。

### 2026-10-22：多局剧情、实体幻视和辨识度返工

按用户“肉鸽需考虑多局”的反馈，加入真实首胜后归岸调查、再次出发才开放的死讯／内闩／封窗阶段；补齐神明组合、普通会面、Boss阶段和NPC后续对白，总稿435句及22份档案。另明确人类层谜底和物证链，保留神明机制未知。用户连续反馈角色与幻视难分辨、幻视应为实体表现后，加入八向骨骼动画、导航追逐与无伤害攻击；同时修正San分段影响、提示锚点、前景遮挡和角色明暗。记录分别见[多局叙事](../development/story-walkthrough-multirun-2026-10-22.md)、[谜底和Boss对白](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/development/blessing-mystery-boss-2026-10-22.md)、[对话精修](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/development/dialogue-polish-2026-10-22.md)、[实体幻视](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/san-apparition-animation-2026-10-22/README.md)、[San与遮挡](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/occlusion-san-2026-10-22/README.md)和[角色辨识度](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/character-readability-2026-10-22/README.md)。这些分轮数字保留在原证据，不累计为同一次运行。

### 2026-10-24：图标、机关、主角配音接入与静音修复

按用户选择将45张线索图标、神徽、赐福图标和机关分件及主角立绘接入正式界面与场景；主角和缄夜新增配音共265条独立映射，覆盖267处发言。实玩时发现保存的对白音量为0，因此修复默认音量并直接检查AudioListener最终输出；原有声源存在或播放状态不足以证明用户能听见。见[生成内容整合](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/generated-content-integration-2026-10-24/README.md)、[对话配音扩展](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/dialogue-voice-expansion-2026-10-24/README.md)和[静音修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/voice-audibility-fix-2026-10-24/README.md)。相关全量及专项结果分别记在各证据中；尚未逐句人工试听或人工通关。

### 2026-10-25：存档管理、双语配音、Boss场景更新与内容清理

据用户要求将义体操作收拢到医生对话，合并档案、调查与航路界面，并加入独立存档新建、切换和确认删除；随后补齐22份档案全文及医生核对对白。用户选择的Boss座堂新图保留原图内铜管，只加入同画风钟座、三通与封窗配件，并接入铜管调查和既有封窗流程。开始菜单和设置加入持久中英切换，1,248条独立文本提供英文；新增401条英文录音，连同79条噬渊无词表演覆盖480项映射，另为主教、骸和鸦新增42条配音。旧版语音试音、退稿地图、临时材料和过时文稿依据逐项清单清理，共1,904个文件、575.11 MiB；恢复包保留在本地归档位置，仓库提交保留其历史。见[档案与存档标准](../development/home-archive-save-current-standards.md)、[Boss场景证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/boss-cathedral-rebuild-2026-10-25/README.md)、[本地化交付](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/localization-2026-10-25/README.md)、[英文配音](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/english-voices-2026-10-25/README.md)及[旧版清理清单](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/retired-content-cleanup-2026-10-25/README.md)。

**本日后续实玩修正。** 用户反馈“注意到日的声音有点小”，随后以截图明确指出“地图显示偏窄，两侧空白太多”。燧日中英文播放增益按发言者提高3 dB，保留原音和用户偏好；座堂取消整张图全部入镜的特殊分支，沿用其他房间的等比铺满与边缘跟随。检查1518×684、1280×720、1024×768的12组中心／铜管交互点镜头位置并查看实际画面；中英文代表句AudioListener输出提升约3 dB，采样无满幅值，静音和其他角色增益正常。运行中脚本重载曾丢失会话状态并出现叠加UI，暂停后取得用户明确允许才重启；随后隔离进度写入完成检查，再恢复正常开始菜单，磁盘存档与音量偏好核对见[本轮记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/sun-mix-camera-framing-2026-10-25/README.md)。本轮没有重跑NUnit全量、逐句主观试听或Windows打包。

最近一次全量为 **EditMode294/294、PlayMode230/230**；配音整包发布后另有4/4资源与最终输出复验，其他当天功能的专项结果均单独保留。完成的自动测试、两比例画面采样和独立复核不能替代逐句人工试听、人工完整通关或Windows新版打包；当前边界以[验证总览](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/README.md)为准。

## 关键方案的演进与报告表述

| 主题 | 演进 | 今天可写与不可扩大之处 |
| --- | --- | --- |
| 空间与关卡 | 单房→伪3D样板→固定八房→seed节点图→11套正式扩展图 | 二维物理斜俯视；正常路线6–8房，单局不保证出现全部新图 |
| 输入/UI | 设备直读/OnGUI→Input Actions/UI Toolkit→Canvas/TMP战斗与家具页面 | 正式菜单、剧情、档案、家具与赐福均为Canvas／TMP；Prototype HUD仍有UI Toolkit，完整手柄与发布包待验 |
| San/Boss | 独立规则→来源交易→三房后快照/末路回稳 | San39教学仍缺精确遭遇验收；San0崩溃暂访与战场恢复已有实现，人工整局待验 |
| 赐福 | 领取标记→18卡服务→具体触发/持有UI | 破雾／疑影／柔雾已接入；当前每卡只领一次，重复获取叠层及完整构筑平衡未验收 |
| PPU | 全16→分类16/24/48→新环境与家图使用48 | 新增11房及家图已按48导入；原型敌人等仍待更新 |
| 主角 | 192帧→撬棍339→机械潮钩杖→视频387 | 当前36段387帧，不混旧源稿 |
| 地面 | 噪点多→低纹理过素→成组细节 | 14.56%只适用沉水广场，不是全项目规则 |
| 手感 | 单冲刺/晚取消/逐目标反馈→双冲刺/提前取消/每挥预算 | 主角响应完成基础，敌人攻防待做 |
| 视效 | 免费适配→原生55组→逐Sprite拖尾 | 源片武器形变仍影响上限 |
| 声音 | 合成起点→港口层次→三神独立认可声线/四状态曲 | 当前声线与原音以现行声音标准／运行manifest为准；噬渊为非语言低吟配字幕，游戏混音待试听，Veil非原创 |
| Boss时长 | 低HP/只听前奏→720HP/一次回血锁P3 | 125.29秒是固定靶；正式变身未制 |
| 仓库 | 散落/只保当前交接→基线+完整史+固定索引 | 废案历史解释，不恢复作现行标准 |

## 验证里程碑索引

| 阶段 | EditMode | PlayMode/运行 | 适用范围 |
| --- | --- | --- | --- |
| 09-23整改/滑行/伪3D/输入/San | 14→15→21→23→30各轮通过 | 直接运行/输入检查；San自动Runner未成功 | [历史证据索引](development-history-index.md#早期已删除资料的固定版本入口) |
| 09-27战斗/09-28缓存 | 41/41 | 战斗9/9→10/10 | 不当成当前全量 |
| 10-01房图/赐福 | 80/80历史 | 14/14重跑 | [复核](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/repository-review.md) |
| 10-03庭院 | 未重跑80 | 原14/新增2分开通过 | [无原始JSON，不写完整16](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/courtyard-polish-review.md) |
| 10-03动作/握持/效果 | 未跑 | 编译/运行画面与数值 | 不借历史80/14/2 |
| 10-04审计/入口 | 80/80→83/83 | 都15/16，1失败 | [审计](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/project-audit-2026-10-04.md)、[入口](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md) |
| 10-05武器/地图 | 83/83 | 22/22→23/23 | [地图最终](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md) |
| 10-16主角 | 83/83 | 30/30 | [完整](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/player-combat-rework-2026-10-16.md) |
| 10-18 UI修复 | 103/103 | 43/43 | [原144/146失败后修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/role6-review-validation.md) |
| 10-18视觉清理 | 106/106 | 61/61 | [隔离工程](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/legacy-visual-cleanup-2026-10-18.md) |
| 10-18遮挡/HUD | 专项8/8、1/1 | 专项33/33、6/6 | 两组分别运行，不能相加成全量 |
| 10-18声音/音乐/真身 | 专项1/1、5/5 | 专项13/13、11/11、10/10 | 详见各专项记录 |
| 10-18总同步（历史） | **111/111** | **74/74** | [当时制作完整185项](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/repository-sync-2026-10-18/README.md) |
| 10-20系统接入全量（历史） | **183/183** | **116/116** | [当时证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/home-integration-2026-10-20/README.md)；已由后续轮次扩展 |
| 10-22实体幻视全量 | **227/227** | **174/174** | [当轮证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/san-apparition-animation-2026-10-22/README.md)；与前后轮次不相加 |
| 10-25双语与完整对白全量 | **294/294** | **230/230** | [当轮总览](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/localization-2026-10-25/README.md)；其他专项另列，不累计 |

数量增长表示覆盖增加，不可计算“质量提高百分比”；GitHub目录检查不等于Unity测试，旧Windows启动不等于当前包和人工视觉验收。

## 后续报告如何复用

| 报告章节 | 可组织内容 | 首选依据 |
| --- | --- | --- |
| 背景/目标 | San风险、三神构筑、六周范围 | [主企划](../../gdd/design/gdd/00_游戏企划书_主文档.md)、[Must](../../gdd/production/Demo必做清单.md) |
| 方法/过程 | 原型、样板、切片、正式样例的分阶段验证 | 本文时间线、[全部提交](development-history-index.md) |
| 技术 | 生命周期/终局、事件、seed/节点去重、交易/UI换绑 | [架构](../../gdd/Unity技术架构与ADR.md)、[ADR](../decisions/README.md)、[接口](../development/房图与赐福接口.md) |
| 美术/反馈 | 分层/配准/限色/Tilemap/回导、噪点/过素/脱手/遮挡返工 | 对应日期及专项前后图 |
| 研究与手感 | 区分静态推断/实测，取消/缓存/反馈预算 | [研究](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/hades-feel-report-review-2026-10-16.md)、[重做](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/player-combat-rework-2026-10-16.md) |
| 音频 | 声景层、对白压低、交叉淡入、代表性声线小样 | [声景](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/harbor-audio-2026-10-18.md)、[B（旧版已备份）](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/retired-content-cleanup-2026-10-25/README.md)、[音乐](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/game-music-2026-10-18/README.md) |
| 验证/局限 | 失败→修复→回归，自动与人工边界 | 上表、[验证索引](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/README.md) |
| 团队 | 责任、实际提交、审核、接口交接分别说明 | 本日组员审查记录、[原始作者索引](development-history-index.md) |
| 汇报材料 | 单页、英文讲稿、10月9日PPT | [导出](https://github.com/G0aT-Shen/4122_GroupProject/blob/47f928c0800760a78d5e2bcca8411260f860c5e6/docs/exports/README.md)，更新过期数字 |

截图需标日期/版本及固定姿势、合成输入或固定靶条件；历史引用使用固定SHA链接，不用今天README代替9月证据。没有测量的工时、用户研究样本量、FPS、整局通关率和成员贡献比例不补数。

可用于当前报告的成果表述：截至2026-10-25，Playable已接入11套扩展地图和单向路线、正式据点及渡船、义肢与赐福、22份完整档案和多局叙事、Boss座堂调查与封窗流程、中英文文本和语音。最近一次完整全量EditMode294/294、PlayMode230/230；不同专项结果不相加。完整六周Demo、正式敌人和三阶段Boss表现、地图与构筑平衡、逐句人工试听、完整人工通关及Windows最新版发布体验仍未完成。

## 当前缺口与后续记录要求

完整代表性房间仍需把主角、武器轨迹、敌人预警/反击、遮挡、UI和声音一起人工试玩/试听。已做的家图、家具、义肢、UI和地图系统仍待美术体验及平衡确认；地图候选/路线San预算、逐卡赐福叠加、正式敌人阵容、三阶段Boss表现、独立雾层/隐藏敌人、独立应用重启与Windows最新版、完整手柄/分辨率验收和三神游戏内混音仍缺证据或未实现，按[任务板](../../gdd/production/Must任务板与接口收口.md)收口。

今后每次实质进展更新本文对应日期：写触发需求/反馈、制作内容/提交、取舍或返工、实际验证条件、未验项和下一步；专项原始数据放docs/evidence，当前标准直接更新原文件。区分制作日/合并日，保存已认可小样和纠正，避免每次重新询问方向。索引只收main可追溯提交，不把stash/索引备份当正式里程碑；废案只由Git历史恢复。暂存后跑目录/链接/署名检查并核对Git差异再同步。

## 接手项目

- Unity：`6000.6.2f1`，版本以 `ProjectSettings/ProjectVersion.txt` 为准。
- 主场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。
- 当前实现与限制：[当前项目基线](../current-baseline.md)。
- 企划、美术、排期和质量规范：[现行文档索引](../README.md)。
- Git 协作：[CONTRIBUTING.md](../../CONTRIBUTING.md)。

## 2026-10-18 制作增量整合（95d60de历史同步明细）

以下保留10月18日上午95d60de提交的同步明细；本节中的“本轮”均指当时的制作同步，非本次开发史文档补编。制作、专项验证和当时的完整复验分别记录。

- **战斗操作（2026-10-16）**：缩短第一、二段起手，加入按住普攻循环三连、逐招式提前冲刺取消、两次冲刺储备与逐次回复、冲刺中攻击、按攻击阶段采样动画，以及每挥只触发一次命中反馈。按用户要求暂缓敌人行为与正式美术修改；当前参数与取舍已写入[潮钩杖流程](../../gdd/design/gdd/09_潮钩杖战斗流程.md)及 [ADR-0017](../decisions/ADR-0017-responsive-player-combat.md)。
- **当前角色动作与像素特效**：将用户提供的视频处理为 36 clips / 387 帧，独立蓄力与释放；接入 55 clips / 385 帧原生像素特效。角色画布固定 256×160、PPU48、脚底 Pivot `(0.5, 0.175)`，特效保持原始尺寸、零旋转和二值透明。先完成新旧对比，用户确认采用当前版本后，删除旧动作、旧特效、F9/F10 比较入口和持久回退脚本；当前只保留新播放路径。见[动作处理](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-video-trial-2026-10-18.md)、[像素特效](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/pixel-vfx-trial-2026-10-18.md)与[最终清理](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。
- **武器轨迹**：按角色实际显示的 Sprite 逐帧选择拖尾，同步画布、锚点、翻转与视觉位移；新增拖尾只在第 6–8 帧显示，技能及重击爆点跟随当前武器端点。最终保留当前动作的 12 clips / 144 帧；背面第二段第 7 帧跳过新增拖尾。视频原片的武器伸缩、形变及部分背面出招读法仍是源素材限制，详见[轨迹修正](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/weapon-trace-fix-2026-10-18.md)。
- **遮挡与 UI 修复**：恢复玩家根 SortingGroup 的脚底排序，解决沉水广场南柱前角色被盖住；前景检测改用实际动作轮廓，并在遮挡首帧降至 42% 透明度。Campaign HUD 的 UXML 直接引用 `.uss`，修复同名 Resources 路径误加载空样式；补充实际布局断言，并完成两个分辨率下的真实鼠标检查。详见[遮挡修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/foreground-occlusion-fix-2026-10-18.md)及 [UI 样式修复](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md)。
- **环境、机械、低语与音乐**：接入海潮、木绳、远钟、武器机械声及三神低语共 12 个素材，增加字幕、独立音量与暂停/重开清理；随后接入探索《微光与齿轮》、战斗《逆潮破阵》、Boss 初相《沉没圣座》和用户选定的真身曲《Veil》。音乐随真实遭遇/阶段切换，固定双声源交叉淡入，普通/精英战斗曲同局跨房续播、新局归零。声音素材阶段报告中的“BGM 待接入”描述属于音乐接入前状态；现行曲目见[游戏音乐记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/game-music-2026-10-18/README.md)。环境/机械/低语来源与验证见[声音接入记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/harbor-audio-2026-10-18.md)。
- **战斗时长小样**：依据用户“战斗过短、Boss 音乐只能听到前奏”的试玩反馈，将普通/精英/Boss 生命调整为 24/96/720；首次到 240HP 暴露真身并回到 480HP，每场一次并锁定 P3，《Veil》持续播放。变身取消旧阶段预警，避免攻击范围错位。数值作为当前代表性战斗样本的起点，见[当前试玩基准](../development/encounter-pacing-2026-10-18.md)。

### 已有验证与适用范围

以下结果均来自原制作过程保存的证据，不能作为本轮 GitHub 同步重新执行测试或人工试玩的记录；各专项数量也不能相加当成一次完整项目测试。

| 制作/修复 | 当时的验证 | 证据 |
| --- | --- | --- |
| 主角战斗重做（2026-10-16） | 完整 EditMode 83/83、PlayMode 30/30 | [战斗记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/player-combat-rework-2026-10-16.md) |
| 当前视觉清理（2026-10-18） | 隔离工程完整 EditMode 106/106、PlayMode 61/61；159 个运行脚本及当前视觉文件哈希一致，原 GUID 保持 | [最终清理](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/legacy-visual-cleanup-2026-10-18.md) |
| 前景遮挡（2026-10-18） | 专项 EditMode 8/8、PlayMode 33/33；同位置柱前/柱后实机对比 | [遮挡记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/foreground-occlusion-fix-2026-10-18.md) |
| HUD 样式（2026-10-18） | 专项 EditMode 1/1、PlayMode 6/6；1470×684、640×480 实际 Game View 与鼠标交互 | [UI 记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md) |
| 环境/机械/低语（2026-10-18） | 资源 EditMode 1/1；音频及 UI PlayMode 13/13；实际场景主输出非零 | [声音记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/harbor-audio-2026-10-18.md) |
| 音乐首次接入（2026-10-18） | EditMode 5/5、PlayMode 11/11；状态切曲、音量、淡入淡出与声源上限 | [音乐记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/game-music-2026-10-18/README.md) |
| 真身回血与续播（2026-10-18） | 后续专项 PlayMode 10/10；固定靶、无赐福的真实三连测量总时长 125.29 秒、P3 62.82 秒、累计实际伤害 960、回血一次 | [时长与方法](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/encounter-pacing-2026-10-18/README.md) |

固定靶计时不等于人工走位实战；声音输出与曲目游标检查不等于人工混音试听。普通/精英实际清房时间、Boss 时长与重复感仍需用户试玩判断；其余六房环境、正式敌人阵容、完整 Boss 视觉变身及三阶段玩法、义肢、构筑平衡、独立迷雾/隐藏敌人和局外存档仍待制作。HUD 样式专项通过也不替代完整 UI、手柄及所有分辨率验收。

### 95d60de GitHub 同步整理（历史）

按用户要求，使用SSH fetch与现有Git凭据调用GitHub API，确认私有仓库 `G0aT-Shen/4122_GroupProject`、默认分支main、无未合并PR，同步前main为 `9034265` 且GitHub检查通过。

本轮实际完成：

- 更新README、项目基线、文档索引、动画及武器现行规格、工具说明，修正音乐“待接入”和旧动作源稿等过期内容；补齐7份新文档署名。把课程PDF、Word及演示材料放入规范的导出目录并补入口。
- 在当前Unity编辑器刷新后完整运行EditMode **111/111**、PlayMode **74/74**，共185项通过，零失败、零跳过；保存原始JSON与编辑器最终状态。本轮未重新打包、未人工混音试听或实战试玩。
- 按用户追加“清理废案，GitHub里的也清理”，移出旧企划原件、287个旧角色源稿／帧／GIF、旧角色生成器、两份免费素材压缩包、旧运行资源与比较回退入口；另清理51个淘汰音频、MiniMax试作资料、重复GIF、测点中间图及真身回血前证据，合计47,832,619字节。未提交废案可恢复移到忽略的 `Temp/retired-2026-10-18/`，GitHub当前分支通过删除提交清理，历史保留在Git。
- 保留当前武器参考、地图注册输入与认可的噬渊B声线，批准文件和原干声哈希不变；同步移除失效Restore操作和文档链接，保留最终MP4、QA、UI／遮挡／trueform证据。
- 把战斗房仍借用的ASE写入逻辑提取为独立 `ase_writer.py`，移除旧角色导入副作用。真实重建结果与原16层／2帧／30 cels源文件逐字节、逐像素一致。
- 目录检查器从冻结旧企划原件改为拒绝废案回流，保留资产meta、有效规则、文档署名和链接检查；独立负面用例验证8条退休路径、2个旧企划名、meta和权威文档守卫均生效。
- 已核对并删除GitHub四个已合并且独有提交为0的旧分支：`codex/week1-acceptance-follow-up`、`feat/combat-room-artwork-and-character-polish`、`feat/unify-playable-san-flow`、`feature/role6-ui-qa`；同时删除本地三个对应旧分支。

提交前仓库检查通过：2340个文件、493个本地链接、69份开发署名、8条废案禁入规则；UI资源与源码／文档差异检查也通过。

本轮原始证据与验证边界见[同步与废案清理验证](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/repository-sync-2026-10-18/README.md)。提交记录按Git历史追溯。

## 2026-10-05 交接快照（历史）

以下保留当时的交接上下文，其中旧角色规格、HUD、验证数量和待办不得替代上方 2026-10-18 记录或[当前项目基线](../current-baseline.md)。

### 当时地图与美术接入

入口潮蚀庭院采用1648×1056 / PPU48分层图，房间JSON与碰撞仍按原1280×820逻辑坐标换算。普通战斗房沉水广场使用1920×1344 / PPU48、40×28格Tilemap与16层2帧ASE；低纹理石板上添加独立8类18处地表Tile，占14.56%地表面积，Tilemap无碰撞。两房原逻辑尺寸、出生点、门位和CSV碰撞不变。其余六房仍待完成环境重绘。最新接入、MCP记录和实机截图见[战斗房验收记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

修改入口贴图或元数据后，通过 `Whisper > Levels > Build Entrance Room` 重建入口 prefab。修改战斗房后通过 `Whisper > Levels > Rebuild Combat Tilemap 48` 重建战斗房prefab与预览场景。两者均不重写角色或敌人模板。只有需要重新生成可玩场景时才运行 `Build Playable Drowned Port`；它从Week2CombatRoom拷贝角色和敌人模板，不能删除依赖场景。

庭院增强素材由 `tools/polish_courtyard_art.py` 从保留的原图重建，然后运行 `Whisper > Levels > Import Courtyard Polish` 导入 Point / 无压缩 Sprite 并更新入口 prefab。运行时 `CourtyardPresentation` 添加 7 个遮挡层、9 处水波、9 处灯焰和 5 个可调查地点。21 个障碍的原坐标不变。试玩 HUD 的中文字体在 `Resources/UI`，OFL 随资源交付；`CrispHud` 只缩放布局坐标，字体按最终像素字号绘制。Game View 关闭 Low Resolution Aspect Ratios。

CA-01 使用256×160动作画布、PPU48，现装配黄铜机械潮钩杖。三方向 / 左侧镜像30 clips、339帧保持原锚点。五种Demo小怪和精英按Art Bible §4使用差异画布，所有敌人目标PPU48；当前三种敌人仍是40×56 / PPU24旧图，战斗房地面敌人也仍为占位素材。资源迁移详见[潮钩杖与重抠透明验收](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房重绘](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)与[Art Bible](../../gdd/design/art/像素美术与UI风格圣经.md)。

角色使用原CA-01八部件。潮钩杖三个攻击动作分别横扫、回钩牵引、展钩重砸；Q蓄力至松键或0.65秒满蓄释放。首次三视图透明修复以LibreSprite MCP对照原画完成，PPU、画布及脚底锚点不变。18条赐福描述触发、独立选择 / 主动San成本仍由原服务维护；主动Z破雾 / X献祭，持续状态由`FreeBlessingEffects`读取。完整攻击、实机帧和PlayMode结果见[潮钩杖交付](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-tidehook-2026-10-05.md)；地表层与MCP验收见[战斗房交付](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。清雾需要场景独立雾层 / 隐藏敌人对象，当前组合底图中的雾仍保留。

### 当时验证

- 2026-10-05最新完整项目运行：[EditMode 83/83](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-2026-10-05/surface-editmode-results.json)、[PlayMode 23/23](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-2026-10-05/surface-playmode-results.json)，新增测试覆盖新战斗房Tilemap和领奖后开门。武器、透明修复、MCP与实机结果：[交付记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/ca01-tidehook-2026-10-05.md)、[战斗房记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。
- 最新验证说明：[当前验证记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/README.md)。
- 入口物理与窗口检查：[碰撞适配记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/entrance-alignment-2026-09-29.md)。
- [完善后的庭院](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/screenshots/courtyard-polished-gameview.png)、[攻击画面](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/screenshots/courtyard-attack-polished.png)及[碰撞对照图](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/screenshots/entrance-collision-overlay.png)。

### 当时任务快照的适用范围

当时其余六房、义肢、存档、主菜单和音频等待办，已有多项在后续日期完成，旧周计划不再作为接手入口；现行缺口统一见[任务板](../../gdd/production/Must任务板与接口收口.md)。此处只保留当时已完成的技术和验证条件，避免把过期顺序重新执行。

房图、奖励、San 边界与 UI 重绑定见 [接口说明](../development/房图与赐福接口.md)。入口自动打开第一次赐福；F8 可指定 seed 重开、准备 San=39/40 检查和击败测试遭遇。联调按钮检查流程，不替代人工战斗与教学脚本验收。
