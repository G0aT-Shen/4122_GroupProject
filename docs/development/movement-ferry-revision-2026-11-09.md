# 移动动作返工与全部过场剪辑交付

> **历史动作已被替换。** 此批人物被用户反馈否决后，已按真正旧主角完成新一轮修正与验证；当前见[人物修正报告](movement-identity-correction-2026-11-09.md)。本页过场剪辑及其原验证继续有效。

> **2026-11-09最新反馈：用户否决本轮移动人物一致性。** 附图中的左下跑步／冲刺动作方向虽对，人物已偏离真正旧主角；前文及独立复核的“无明显换人／人物一致性通过”结论撤销。六条新动作进入身份复核／修正，不能标作已完成美术。过场剪辑和18/18技术验证保留其原有范围。[偏差证据与修正记录](../evidence/current/movement-identity-correction-2026-11-09/README.md)。

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1，feature/taskpack04-actions-integration；未提交、推送或开PR。

六条动作已制作并技术接入，但最新用户反馈否决人物一致性，当前返工未完成；下跑步已恢复旧版。八条过场均已剪辑，保留完整登船、坐下、调查与配音；落座后保持影片坐姿作为对话背景，死亡归家合为一条，末尾淡回游戏。本轮SW再次被否决；追溯发现实际身份参考误用了ActionPack04衍生帧，不能声称已按真正旧主角重做。

## 直接查看

- [八方向逐个预览与原资源](../evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md)：每向独立GIF、MP4和真实冲刺原速×3。
- [本轮移动实机录像](../evidence/current/movement-ferry-revision-2026-11-09/movement-runtime-review.mp4)：八向跑步、冲刺及真实碰墙，1123张GameView帧。
- [本轮最终过场实机录像](../evidence/current/movement-ferry-revision-2026-11-09/sequence-runtime-review.mp4)：423张GameView帧，约28.86秒；含真实档案、对话和目的地UI。该录像无声，不能用于试听混音。
- [独立复核与修正](../evidence/current/movement-ferry-revision-2026-11-09/independent-review.md)、[原始证据索引](../evidence/current/movement-ferry-revision-2026-11-09/README.md)。

## 动作结果

| 动作 | 正式选段 | 单独预览 |
| --- | --- | --- |
| 右上跑步 | 14帧 / 24.00fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-ne.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-ne.mp4) |
| 右下跑步 | 20帧 / 30.00fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-se.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-se.mp4) |
| 右下冲刺 | 12帧 / 57.14fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-se.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-se.mp4) |
| 左下跑步 | 16帧 / 24.00fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-sw.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/run-sw.mp4) |
| 左下冲刺 | 12帧 / 57.14fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-sw.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-sw.mp4) |
| 左上冲刺 | 12帧 / 57.14fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-nw.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/dash-nw.mp4) |

三条冲刺各12帧重定时至0.21秒。下跑步明确回退CA01VideoTrial/run_f；新run_s资源留存但不再引用。NE冲刺保留认可样板，四正向动作保留。行走未被要求重做，四斜向行走继续复用正背／正面，NW跑步仍复用正背；不能把索引称为24条独立方向新动画。

六条新动作均来自同方向单图、MiniMax H3 Highspeed视频；全90帧解码，固定配准到256×160透明PNG、Point、PPU48、脚点(128,28)，不逐帧缩放。SE/SW参考由原hero-se/hero-sw身份图重新定向，保留帽、围巾、窄肩、长衣、机械臂与小钩杖。两张方向参考取自网站实际可见生成画布的无损截图，未冒充原生下载。SW跑步首轮黑底损伤暗衣，冲刺首轮动作／武器不符，均否决并保留；第二轮实际为绿底／白底，按真实底色去背。

## 过场剪辑

| 内容 | 输出时长 | 剪辑 | 查看 |
| --- | --- | --- | --- |
| 归家起身 | 2.375秒 | 取1.70–3.75秒，速度0.85倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c01_home_rise.mp4) |
| 调查 | 2.333秒 | 取0.75–2.75秒，速度0.85倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c02_investigate.mp4) |
| 登船 | 3.667秒 | 取0.12–3.80秒，速度1倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c03_board.mp4) |
| 落座 | 2.250秒 | 取0.50–2.60秒，速度0.95倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c04_sit.mp4) |
| 离港 | 4.333秒 | 取0.24–4.80秒，速度1.05倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c05_depart.mp4) |
| 抵达 | 2.792秒 | 取0.70–3.50秒，速度1倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c06_arrive.mp4) |
| 换房墨潮 | 0.708秒 | 取0.45–3.30秒，速度4.07倍 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/t02_room_tide.mp4) |
| 死亡归家＋同版起身 | 4.167秒 | 死亡闭合＋0.20秒黑场＋剪好C01；一次解码播放 | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/c10_death_home.mp4) |

前五条原片约5.02秒；接触表按24fps规范采样计为5.042秒，不是12.5秒。早期检查工具曾按60fps补帧、却除以24.12得到错误时长，已修正并重建接触表；未据此将前五条强制两倍加速。所有输出直接读取剪前备份，不反复压缩已剪结果；参数、前后哈希见[剪辑决定](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/revision_2026_11_09/movie-edit/edit-decisions.json)。

剪后调查、登船、离港文件的末帧数值检查为全黑。独立复核发现播放器提前在倒数第二帧结束会丢失片尾淡出，已改为等最后帧并再让画面呈现两帧；登船淡出延长至0.18秒。最终实机采到C03渐暗至全黑，C02/C05采到明显变暗，15fps未捕捉它们各自完整尾黑，见[片尾数据](../evidence/current/movement-ferry-revision-2026-11-09/movie-tail-validation.json)。C04末帧在对话期间保留在菜单下方，避免坐下后又站起来；退出对话回码头时淡回真实场景。配音长度来自实际AudioClip，影片结束后保留字幕和末帧直至说完，Esc/B仍可跳过。C06末尾与C10起身末尾均用短淡黑衔接全景。死亡C10直接接同一C01的家园纹理和起身，剪去原生成的另一版家园画面；运行只播一次C10，不再额外起身一次。C10在源视频1.30秒遮黑、1.50秒提交、1.75秒揭开；T02仍由Unity实心全屏遮罩保证提交安全。

## 验证与修复

最终相关PlayMode **18通过、0失败、0跳过**，runId `9d7968ce-fddf-4d87-a4b5-406cd827cb4d`，59.10秒。覆盖MovementFerry、HomeDeparture、CA01DashTrail三组，新增向下旧版回退、C10黑场时点、配音片尾等待／跳过和对话背景层级／退船清理断言。[最终结果](../evidence/current/movement-ferry-revision-2026-11-09/playmode-final-results.json)与[请求](../evidence/current/movement-ferry-revision-2026-11-09/playmode-request.json)已保存。首轮17/18的新增测试空文本访问已修；边界补修首轮17/18中，新增断言误选全部RawImage，已限定Silent movie后全部复跑通过。中途18/18及两次失败原始结果单独存档，不相加。

本轮移动录制使用真实Gamepad输入、TryDash与Collider。八向冲刺实际位移均约2.8，拖尾峰值4层，抽查没有盖住本体；碰墙样例受碰撞推出约0.215单位、峰值0拖尾。NE/SE/SW跑步使用新资源，S使用旧run_f。录制60fps是固定模拟步长，不是性能测试。[移动数据](../evidence/current/movement-ferry-revision-2026-11-09/movement-runtime-validation.json)。

最终过场自然播放确认调查仅开一次档案、渡船仅一次crossing、死亡与换房各提交一次；正常世界变化采样均处于不透明覆盖。DebugPrepareBossBoundary的一次跳转只用来布置出口样例，JSON明确标注，不当成正常切场。抵达、归家、换房后controls=True、timeScale=1。C03/C04/C05记录到真实voicePlaying与非零声源输出；最终AudioListener亦有信号，未在本轮隔离重测混音或逐句试听。[过场数据](../evidence/current/movement-ferry-revision-2026-11-09/sequence-runtime-validation.json)。

独立复核先发现落座回实景站姿、起身末尾硬切，两处已修；随后补修播放器提前结束丢失片尾淡出，并重新回归／录制；修前417帧保留在before-boundary-fix，片尾补修前417帧在before-tail-fix；录制器附加日志失败的35帧单独标为无效，均不能作为最终录像。复核查看静态实机帧和CSV，未声称连续播放、完整战斗或试听。最终编辑器状态见[交付状态](../evidence/current/movement-ferry-revision-2026-11-09/delivery-state.json)。

## 费用与体验边界

本轮开始余额$5.44526149，网站最终实查$4.26540749，差额 **$1.17985400**，包含8条视频尝试（6条采用、2条否决）及2张方向图；没有逐项核账，不把差额写成单条标价。未充值、未订阅、未升级模型。前一批差额$2.38843851另记历史，不与本轮混淆。

方向、去背、脚点和过场边界有技术检查记录；人物一致性检查失准，用户已明确否决，必须修正后重新审阅。没有把技术验证写成用户美术认可；未进行完整战斗整局、逐句试听或最新版Windows打包。影片与实景镜头距离仍不同，短淡黑用于衔接，未宣称逐像素无缝。源文件、失败尝试、剪前备份、处理脚本和哈希均保留。

网站实际生成记录截图：

![本轮网站生成记录](../evidence/current/movement-ferry-revision-2026-11-09/generation-ui-proof.png)
