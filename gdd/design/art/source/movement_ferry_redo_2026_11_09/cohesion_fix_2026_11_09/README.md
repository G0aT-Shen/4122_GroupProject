# 主角移动与全动作一致性修正

用户最新反馈（2026-11-09）：认可当前展示的移动效果“效果很好”，并转入过场审阅；此反馈不等于逐项批准全部AP材质细节。

> 开发记录署名：Shen Hanyang · 2026-11-09

用户最新要求：任何动作保持同一人物、色调、大小与像素精度；尤其修右上和左下跑步，补独立左上跑步。旧CA01VideoTrial是唯一人物母版，不能以AP衍生图递归重画。

当前已接入8条斜向run/dash及32条AP固定比例／校色，实际运行已检查。AP部分机械臂仍偏银灰，不能称全动作美术一致已完成；最终人物观感未获用户批准。[本轮报告](../../../../../../docs/development/movement-cohesion-fix-2026-11-09.md)与[八向入口](../../../../../../docs/evidence/current/movement-cohesion-fix-2026-11-09/review.html)。

- NE跑步使用results/run-ne/attempt-2，NE冲刺使用results/dash-ne/attempt-3，均由旧母版衍生direction-ne/attempt-2重生成；历史获认可NE动作风格可参考，最新美术反馈允许必要换源，新源没有继承用户认可。
- NW跑步使用results/run-nw/attempt-1，49–65共17帧；不再回退正背。NErun40–55共16帧；NEdash12帧0.21秒。
- SW/SE跑步和冲刺、NW冲刺保留原动作及尺度，每条只拟合一次固定材质曲线。SW不因杖钩混入帽宽统计而整体缩小。
- AP32条整片×116/128，绕脚点(128,132)。不逐帧归一化bbox或直方图；动作帧序、事件标记及播放时序不改。
- 256×160 RGBA，Point、无压缩、PPU48、pivot(128,28)。运行scale/tint为1；不靠游戏内单动作缩放或染色掩盖源问题。
- before-runtime是首次完整备份，不可重新生成覆盖；snapshot.json含7936个资源文件与76个旧CA01 SHA。integration.json记录正式3985帧、3968个保留旧meta及过场SHA。原片、全部90帧、失败实验及历史GUID可追溯。
- generation-cost.json为本轮余额差与模型记录。三条所选原片、三条未选原片、两张方向图全部保留；不充值、不订阅。
- independent-review中的LUT、光流及手工空间mask实验均未达到可靠收益，不接入。其原因及AP原视频本机不可用的限制见报告。

实际证据：两项PlayMode2/2、1631张真实手柄移动／冲刺／碰墙、240张全动作族固定age渲染采样。固定60fps不是性能测试；未声称完整人工战斗试玩、逐句试听或所有材质一致。
