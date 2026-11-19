"""Current art standard and factual delivery boundaries. Shen Hanyang."""
from pathlib import Path
import json,re
H=Path(__file__).resolve().parent;R=H.parents[5];E=R/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
def put(p,s):p.write_text(s.strip()+'\n',encoding='utf-8')
report='''# 主角移动精度、色调与全动作比例修正

> 开发记录署名：Shen Hanyang · 2026-11-09

右上跑步和冲刺已从真正旧主角母版重新生成并接入，左下跑步等其余移动素材已逐片固定校色，左上独立跑步补齐。32条AP动作统一基础比例和衣料色。**本轮方向修正与技术验证已完成，但“所有动作材质完全一致”仍有缺口：部分AP机械臂原素材偏银灰，不能把整套美术判为完成或用户已认可。**

[打开八方向审片页](../evidence/current/movement-cohesion-fix-2026-11-09/review.html) · [逐方向资源及视频](../evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md) · [技术核验](../evidence/current/movement-cohesion-fix-2026-11-09/delivery-audit.json)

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

![修前／修后右上与左下细节](../evidence/current/movement-cohesion-fix-2026-11-09/candidate-ne-sw-detail.png)

## 实际验证与边界

- Unity6000.6.2f1，8条斜向移动资源导入核对通过：256×160、RGBA、Point、无压缩、PPU48、pivot(128,28)。正式替换3985帧，保留3968个仍存在的原meta；被淘汰帧及meta保存在完整before-runtime备份。
- 本轮两项PlayMode资源检查实际2通过、0失败、0跳过，覆盖四斜向run/dash、旧下跑步回退、AP32条独立方向与可用导入。未重跑项目全量测试，前轮18项不累计成本轮20项。
- 正式场景新录1631张实际GameView：真实手柄八向跑步、八向TryDash、四斜向走跑停冲刺切换与真实碰墙。八向冲刺实测约2.8单位，墙前0位移、0残影；固定60fps模拟录制不等于性能帧率。
- 另外240张实际GameView固定时间采样覆盖16组旧动作与32组AP动作、每组5帧。SpriteRenderer色为白、transform scale均为1；这用于人物渲染对照，不冒充真实攻击输入或完整战斗试玩。
- 主审检查新方向、四斜向切换及动作族对照，独立复核检查45张新增移动帧、此前其余固定映射与实际采样图。未人工连续看完全部动作／过场，未逐句试听、未打包发布。
- 退出PlayMode，场景未脏，captureFramerate=0、timeScale=1、临时profile／手柄／墙与姿态覆盖均清理。

[实际八向录像](../evidence/current/movement-cohesion-fix-2026-11-09/movement-runtime-review.mp4) · [NE逐帧冲刺](../evidence/current/movement-cohesion-fix-2026-11-09/dash-ne-dense-game-contact.jpg) · [动作族实际画面](../evidence/current/movement-cohesion-fix-2026-11-09/action-family-game-contact.jpg) · [独立运行复核](../evidence/current/movement-cohesion-fix-2026-11-09/independent-review/final-runtime-review.md)

## 仍未达到的部分

AP原PNG中的部分机械臂本来偏银灰，固定校色改善暖色但没有完整恢复黄铜，最明确的代表为interact_s、death_n、whirl_sw；interact/death/whirl在s/n/sw共9条是最小可见复核集，其他遮挡方向不能据此宣布全部通过。当前只有已导入RGBA，历史AP原视频在本机原路径不可用；未声称重新看过这些原视频。

已验证三种局部处理：精确RGB也与衣料重叠，安全LUT无有效可改颜色；光流在第54帧变姿时有效率降至62.8%、反传IoU0.545；12手工关键帧空间mask全121帧也有边界不稳且收益不足。**这三项实验均未接入、未扩散到32条。** 后续需要可靠的逐帧材质分区重绘或以真正母版重制相关AP源，当前不能用整图染色或错位贴旧手臂掩盖。详见[银灰归因与实验](../evidence/current/movement-cohesion-fix-2026-11-09/independent-review/ap-silver-origin-and-spatial-trial.md)。

新NE与NW仍是模型生成的独立表演；新NE衣料部分中间调较旧正背略平滑，dash中段有抬臂迈步样式。游戏内0.21秒完整起／冲／止、角色实体与位移正常，力度和最终人物观感仍需用户审阅，不能继承历史NE样板的用户批准。

## 模型、费用与保留

本轮图片OpenAI GPT-Image-2两张；视频MiniMax H3 Highspeed六条，1:1、768P、UI4秒，原生3.75秒90帧。选择三条，其余保留为失败／未选。网页余额$2.97094649→$1.88843549，差额$1.082511；未充值、未订阅，未核对逐项账单。

![新NE冲刺生成网页凭据](../evidence/current/movement-cohesion-fix-2026-11-09/ne-final-generation-ui.png)

来源、固定参数、接入清单和不可覆盖的备份位于[本轮制作目录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09/README.md)。没有commit、push或PR，保留工作区既有改动。
'''
put(R/'docs/development/movement-cohesion-fix-2026-11-09.md',report)
put(E/'README.md','''# 本轮主角一致性修正证据

> 开发记录署名：Shen Hanyang · 2026-11-09

右上换旧主角纹理母版重做，左下等移动素材逐片校色，左上独立跑步补齐；32条AP统一比例与衣料色。技术接入已验证，AP部分机械臂仍偏银灰，整套美术未获用户认可。

- [八向审片页](review.html)与[逐方向索引](eight-directions/README.md)：每向行走／跑步／冲刺、原速和慢放、真实冲刺录像。
- [完整报告与限制](../../../development/movement-cohesion-fix-2026-11-09.md)、[最终技术核验](delivery-audit.json)、[两项PlayMode结果](playmode-results.json)、[导入核对](import-audit.json)。
- [八向实际录像](movement-runtime-review.mp4)、[1631帧验证](movement-runtime-validation.json)、[四斜向切换](transition-validation.json)。
- [右上／左下细节](candidate-ne-sw-detail.png)、[全部移动对照](candidate-movement-native.png)、[AP尺寸与材质对照](candidate-ap-detail.png)。
- [240张动作族采样](action-family-validation.json)、[游戏内对照](action-family-game-contact.jpg)。family-*-game-contact.jpg包含每组五个实际渲染时间点，非战斗输入录像。
- [新增方向源帧复核](independent-review/final-ne-nw-candidate-review.md)、[实际运行独立复核](independent-review/final-runtime-review.md)、[银灰归因与无效实验](independent-review/ap-silver-origin-and-spatial-trial.md)。
- [交付编辑器状态](editor-final-state.json)：Play已退出、场景未脏、临时内容清理。

八条已剪辑过场沿用前轮[影片](../movement-ferry-revision-2026-11-09/movies)与[报告](../../../development/movement-ferry-revision-2026-11-09.md)，字节未改；本轮未重新逐句试听或连续看完过场。新生成原片与失败尝试全部保留，旧CA01 76文件SHA一致。
''')
put(H/'README.md','''# 主角移动与全动作一致性修正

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
''')
put(H.parent/'README.md','''# 八向动作与渡船过场：当前制作标准

> 开发记录署名：Shen Hanyang · 2026-11-09

最新是[精度／色调／比例修正报告](../../../../../docs/development/movement-cohesion-fix-2026-11-09.md)、[八方向入口](../../../../../docs/evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md)与cohesion_fix_2026_11_09/integration.json。方向修正和技术验证已完成；AP部分机械臂银灰仍是明确缺口，整套美术未获用户认可。旧identity_correction与revision目录保留为历史和备份，旧finalize脚本不可重跑。

## 当前资源

- NE跑步／冲刺：旧CA01纹理母版衍生的新方向图重生成，16帧24fps／12帧0.21秒。历史NE样板认可不等于本次新源已批准。
- NW跑步：独立17帧24fps，不再用正背回退。SW／SE跑步15／17帧24fps；SW／SE／NW冲刺各12帧0.21秒，保持此前动作并逐片固定校色。
- 向下跑步保留旧CA01VideoTrial/run_f。四正向移动、旧36动作保留；斜向行走仍复用旧前／背，左右保留旧侧向及镜像。八向入口如实标明复用。
- AP04死亡／交互／撕裂／旋击32条统一×116/128基础比例、固定逐片衣料色。动作帧序、事件标记、播放时序保留，部分银灰机械臂仍需源材质重绘。
- C01/C02/C03/C04/C05/C06/T02/C10沿用已完成八条剪辑，本轮字节未改。C04保持坐姿末帧；C10接同版C01起身一次；C06/C10淡回游戏。T02约0.7秒、全遮罩时至多一次提交；M2撤回、32–35停用保持。

## 持续标准

唯一人物母版为真正旧CA01VideoTrial。比较帽形、头身比、灰蓝高翻领、贴颈围巾、红褐内摆、紧凑黄铜机械拳与原武器，身份、材质细节、色调和体型要在实际游戏跨动作核对。站姿约116px，不能用256×160同画布或平均颜色相近代替人物一致。

先同向定帧再动作；图片本轮OpenAI GPT-Image-2、视频MiniMax H3 Highspeed。用户允许必要换模型，仅用现有余额，不充值、不订阅。每片完整解码90帧，按实际背景去背，以一个固定尺度及共同脚点配准；不逐帧缩放／重居中／追色。输出256×160 RGBA、Point、无压缩、PPU48、pivot(128,28)。

动作必须保持实体、关节连接和刚性武器；游戏控制位移／碰撞／战斗时序与短残影。原片、失败尝试、SHA、meta和首次备份保留。用户反馈持续更新标准，技术通过与美术认可分开。

## 当前验证

本轮8条移动导入通过，资源PlayMode实际2/2，3985帧接入，旧CA01 76文件及过场SHA保留。新录1631张真实GameView移动、八向冲刺各约2.8单位、墙前0位移0残影；另240张动作族固定age实际渲染采样，scale/tint均1。非性能测试、完整人工战斗或逐句试听；前轮测试数不累加。

编辑器退出Play，场景未脏、临时profile／输入／墙清理。来源与独立复核在cohesion_fix_2026_11_09。余额$2.97094649→$1.88843549、差额$1.082511，未核逐项账单。剩余AP材质缺口及未选无效实验详见最新报告。
''')
baseline=R/'docs/current-baseline.md';text=baseline.read_text(encoding='utf-8')
text=re.sub(r'核对日期：\*\*2026-11-09\*\*.*?\n', '核对日期：**2026-11-09**（最新NE精度／色调与NW缺向修正已接入，AP基础比例已统一，部分机械臂银灰仍待修；最终美术未获用户认可）。当前看[最新报告](development/movement-cohesion-fix-2026-11-09.md)、[八向入口](evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md)及[验证索引](evidence/current/README.md)。功能接入、自动测试与用户体验认可分别记录。\n',text,count=1)
text=re.sub(r'2026-11-09人物一致性六项返工.*?\n','2026-11-09最新人物修正：NE跑步和冲刺以旧CA01纹理母版重生成，NW补独立跑步；四斜向run/dash共8条，SW等逐片固定校色。AP32条固定×116/128并逐片匹配衣料色，动作帧序与事件标记保留，部分机械臂银灰仍是美术缺口。旧CA01 76文件、旧下跑步及八条已剪辑过场字节保留；斜向行走仍复用旧前／背。新资源测试实际2/2，1631帧真实移动／冲刺／碰墙、240张全动作族固定age渲染对照；未称全动作材质一致或用户已认可。见[最新报告](development/movement-cohesion-fix-2026-11-09.md)与[当前八向预览](evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md)。\n',text,count=1)
text=re.sub(r'2026-11-09人物修正后专项PlayMode.*?\n','2026-11-09最新一致性修正资源PlayMode实际2/2，导入8条通过，1631帧真实移动／切换／碰墙与240张动作族固定age渲染采样。前轮18/18及2088帧保留为历史，不能累计。本轮未重跑全量、未完整人工战斗／逐句试听。见[最新证据](evidence/current/movement-cohesion-fix-2026-11-09/README.md)。\n',text,count=1);put(baseline,text)
for path,old,new in [
(R/'docs/evidence/current/README.md','当前八向人物见','当前八向见[最新精度／色调／比例证据](movement-cohesion-fix-2026-11-09/README.md)：资源测试2/2、1631张真实移动与240张动作族采样；AP部分机械臂银灰仍待修。此前18项等为历史，不能累计。'),
(R/'docs/handoffs/README.md','当前移动人物请看','当前移动人物见[最新精度／色调／比例报告](../development/movement-cohesion-fix-2026-11-09.md)；NE重生成、NW跑步补齐、AP比例统一，部分机械臂银灰仍待修。最终美术未获用户认可。')]:
    text=path.read_text(encoding='utf-8');text=re.sub(re.escape(old)+r'.*?\n',new+'\n',text,count=1);put(path,text)
for path,entry in [
(R/'docs/handoffs/DEVELOPMENT.md','2026-11-09最新一致性修正：右上细节与色调否决后从旧CA01母版重制NE run/dash，补NW独立run，SW等逐片固定校色；AP32条整片×116/128并匹配衣料色。资源2/2、1631帧真实移动及240张动作族渲染采样，旧76文件／过场SHA和现存meta保留。AP部分银灰机械臂仍待修，三种无可靠收益实验未接入，不能判全动作美术一致完成。余额$1.88843549，未充值／订阅。见[最新报告](../development/movement-cohesion-fix-2026-11-09.md)。'),
(R/'docs/handoffs/movement-animation-handoff-2026-11-09.md','> **最新状态（覆盖下方历史结论）：** NE跑步／冲刺换旧主角纹理母版重生成，NW独立跑步已补；8条斜向run/dash与32条AP固定比例／衣料色已接入验证。旧下跑步、CA01 76文件及八条过场保留；历史“NE冲刺原片不改／NW仍回退”已失效。AP部分机械臂仍银灰，整套美术未获用户认可。见[最新报告](../development/movement-cohesion-fix-2026-11-09.md)与[八向入口](../evidence/current/movement-cohesion-fix-2026-11-09/eight-directions/README.md)。'),
(R/'docs/README.md','当前主角移动看[最新精度／色调／比例报告](development/movement-cohesion-fix-2026-11-09.md)与[八向审片](evidence/current/movement-cohesion-fix-2026-11-09/review.html)。方向修正已接入，部分AP机械臂银灰仍待修，未宣称全动作材质一致或用户已认可。')]:
    text=path.read_text(encoding='utf-8')
    if entry not in text:
        first,rest=text.split('\n',1);put(path,first+'\n\n'+entry+'\n'+rest)
p=H.parent/'manifest.json';data=json.loads(p.read_text(encoding='utf-8'));data['cohesionFix']=dict(record='cohesion_fix_2026_11_09/integration.json',report='docs/development/movement-cohesion-fix-2026-11-09.md',status='runtime_verified_with_known_material_gaps',newVideos=6,newImages=2,selectedNewVideos=3,newDirection='run_nw',sourceReplaced=['run_ne','dash_ne'],APFixedScale=116/128,APMaterialCohesionComplete=False,userApproved=False)
data['budget'].update(verifiedBalance=1.88843549,verifiedBalanceIsHistorical=False,currentBalanceVerified=True,cohesionFixBalanceDifference=1.082511)
put(p,json.dumps(data,ensure_ascii=False,indent=2))
print('Current report, standards and indices updated; known AP gaps explicit.')
