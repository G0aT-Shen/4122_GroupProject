# 主角移动精度、色调与全动作比例修正

> 开发记录署名：Shen Hanyang · 2026-11-09

右上跑步和冲刺已从真正旧主角母版重新生成并接入，左下跑步等其余移动素材已逐片固定校色，左上独立跑步补齐。32条AP动作统一基础比例和衣料色。**本轮方向修正与技术验证已完成，但“所有动作材质完全一致”仍有缺口：部分AP机械臂原素材偏银灰，不能把整套美术判为完成或用户已认可。**

[打开八方向审片页](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/review.html) · [逐方向资源及视频](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md) · [技术核验](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/delivery-audit.json)

## 本轮改动

| 内容 | 当前结果 |
| --- | --- |
| 右上NE跑步 | 换用旧CA01母版衍生的明确右后方向图重新生成，源40–55共16帧、24fps；补回帽沿、衣缝、细小材质簇，纠正原来的大块平色和蓝偏 |
| 右上NE冲刺 | 同一新方向母图重新生成，12个源样本重定时到0.21秒，保留旧样板紧凑突进的制作目的；这是新源表演，不能称原帧未变或只有滤镜 |
| 左上NW跑步 | 独立原片；源49–65共17帧、24fps；不再回退正背跑步 |
| SW跑步／冲刺、SE跑步／冲刺、NW冲刺 | 保留此前重做的动作帧序及固定尺度；各片单独拟合一次衣料／暖色参数，整片固定，不逐帧追色；SW帽宽曾混入杖钩，不再错误整体缩小 |
| AP04死亡／交互／撕裂／旋击32条 | 以固定116/128=0.90625缩放整片，绕原脚点(128,132)；逐片固定校色。动作帧序、事件标记、播放范围、伤害时序保持 |
| 旧库与过场 | CA01VideoTrial 76文件逐字节保留，含旧向下run_f；既有八条已剪辑过场逐字节保留，本轮不重新宣称剪辑或试听 |

右上旧片缺少细节，因此单纯放大／调色失败后才换源。新母图先有一次朝向偏正背的失败，再修成右后；NE第二次dash因网页“编辑”异步恢复把run提示拼接进去而被拒收，未拿跑步冒充dash。所有尝试、原片及SHA均保留。

[修前／修后右上与左下细节](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/candidate-ne-sw-detail.png)

## 实际验证与边界

- Unity6000.6.2f1，8条斜向移动资源导入核对通过：256×160、RGBA、Point、无压缩、PPU48、pivot(128,28)。正式替换3985帧，保留3968个仍存在的原meta；被淘汰帧及meta保存在完整before-runtime备份。
- 本轮两项PlayMode资源检查实际2通过、0失败、0跳过，覆盖四斜向run/dash、旧下跑步回退、AP32条独立方向与可用导入。未重跑项目全量测试，前轮18项不累计成本轮20项。
- 正式场景新录1631张实际GameView：真实手柄八向跑步、八向TryDash、四斜向走跑停冲刺切换与真实碰墙。八向冲刺实测约2.8单位，墙前0位移、0残影；固定60fps模拟录制不等于性能帧率。
- 另外240张实际GameView固定时间采样覆盖16组旧动作与32组AP动作、每组5帧。SpriteRenderer色为白、transform scale均为1；这用于人物渲染对照，不冒充真实攻击输入或完整战斗试玩。
- 主审检查新方向、四斜向切换及动作族对照，独立复核检查45张新增移动帧、此前其余固定映射与实际采样图。未人工连续看完全部动作／过场，未逐句试听、未打包发布。
- 退出PlayMode，场景未脏，captureFramerate=0、timeScale=1、临时profile／手柄／墙与姿态覆盖均清理。

[实际八向录像](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/movement-runtime-review.mp4) · [NE逐帧冲刺](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/dash-ne-dense-game-contact.jpg) · [动作族实际画面](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/action-family-game-contact.jpg) · [独立运行复核](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/independent-review/final-runtime-review.md)

## 仍未达到的部分

AP原PNG中的部分机械臂本来偏银灰，固定校色改善暖色但没有完整恢复黄铜，最明确的代表为interact_s、death_n、whirl_sw；interact/death/whirl在s/n/sw共9条是最小可见复核集，其他遮挡方向不能据此宣布全部通过。当前只有已导入RGBA，历史AP原视频在本机原路径不可用；未声称重新看过这些原视频。

已验证三种局部处理：精确RGB也与衣料重叠，安全LUT无有效可改颜色；光流在第54帧变姿时有效率降至62.8%、反传IoU0.545；12手工关键帧空间mask全121帧也有边界不稳且收益不足。**这三项实验均未接入、未扩散到32条。** 后续需要可靠的逐帧材质分区重绘或以真正母版重制相关AP源，当前不能用整图染色或错位贴旧手臂掩盖。详见[银灰归因与实验](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/independent-review/ap-silver-origin-and-spatial-trial.md)。

新NE与NW仍是模型生成的独立表演；新NE衣料部分中间调较旧正背略平滑，dash中段有抬臂迈步样式。游戏内0.21秒完整起／冲／止、角色实体与位移正常，力度和最终人物观感仍需用户审阅，不能继承历史NE样板的用户批准。

## 模型、费用与保留

本轮图片OpenAI GPT-Image-2两张；视频MiniMax H3 Highspeed六条，1:1、768P、UI4秒，原生3.75秒90帧。选择三条，其余保留为失败／未选。网页余额$2.97094649→$1.88843549，差额$1.082511；未充值、未订阅，未核对逐项账单。

[新NE冲刺生成网页凭据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/movement-cohesion-fix-2026-11-09/ne-final-generation-ui.png)

来源、固定参数、接入清单和不可覆盖的备份位于[本轮制作目录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09/README.md)。没有commit、push或PR，保留工作区既有改动。
