"""Publish current evidence and standards only after concrete verification. Shen Hanyang."""
from pathlib import Path
import hashlib,json,re,shutil
here=Path(__file__).resolve().parent;production=here.parent;root=here.parents[5]
out=root/'docs/evidence/current/movement-identity-correction-2026-11-09'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
tests=read(out/'playmode-final-results.json')['data'];assert tests['passed']==18 and tests['failed']==0 and tests['phase']=='finished'
runtime=read(out/'movement-runtime-validation.json');north=read(out/'northern-runtime-validation.json');assert runtime['actualFrames']==1631 and north['actualFrames']==457
state=read(out/'editor-final-state.json');assert not state['sceneDirty'] and not state['isPlaying'] and state['profileOverride'] is None and state['temporaryWallCount']==0 and state['captureFramerate']==0 and state['timeScale']==1
assert (out/'independent-review/final-runtime-visual-review.md').exists()
preserved=read(here/'before-runtime/preserved-fingerprints.json')
for group in preserved.values():
 for path,digest in group.items():assert sha(root/path)==digest,path
status='runtime_verified_pending_user_visual_acceptance'
integration=read(here/'integration.json');integration.update(status=status,verification=dict(playModePassed=18,playModeFailed=0,runId=tests['runId'],actualGameViewFrames=2088,firstCaptureFrames=1631,northernFollowupFrames=457,performanceFpsMeasured=False,independentVisualReview='docs/evidence/current/movement-identity-correction-2026-11-09/independent-review/final-runtime-visual-review.md'))
write(here/'integration.json',integration)
ledger=read(here/'generation-log.json');ledger.update(status=status,nextStep='User review of current eight-direction previews and gameplay; do not repeat paid generation or replace approved NE without new feedback.')
for record in ledger['attempts']:
 if record.get('kind')=='animation':record.update(status=status,productionIntegrated=True)
write(here/'generation-log.json',ledger)
for change in integration['changes']:
 folder=root/change['source'];proc=read(folder/'processing.json');proc['runtimeVerified']=True;write(folder/'processing.json',proc)
 if (folder/'generation.json').exists():
  record=read(folder/'generation.json');record.update(status=status,productionIntegrated=True);write(folder/'generation.json',record)

manifest=read(production/'manifest.json')
manifest.setdefault('historicalIdentityDiagnosis',manifest.get('latestIdentityFeedback'))
feedback=read(here/'feedback.json')
resolution=dict(date='2026-11-09',author='Shen Hanyang',status=status,runtimeAssetsChanged=True,newImageCount=6,newVideoCount=5,
 source='identity_correction_2026_11_09/identity-source.json',generationLog='identity_correction_2026_11_09/generation-log.json',integration='identity_correction_2026_11_09/integration.json',
 evidence=out.relative_to(root).as_posix()+'/README.md',report='docs/development/movement-identity-correction-2026-11-09.md',
 userApproved=False,runtimeNote='Rejected previous SW/SE/NW replacements have been replaced by current legacy-identity candidates; NE run reuses original source with corrected fixed scale. Approved NE dash and legacy down run remain byte-identical.')
manifest.update(status=status,runtimeIntegrated=True,identityCorrection=resolution)
manifest['latestIdentityFeedback']={**resolution,'userFeedback':feedback['userFeedback'],'historicalDiagnosis':'identity_correction_2026_11_09/feedback.json','sourceOfTruth':feedback['sourceOfTruth']}
write(production/'manifest.json',manifest)
feedback['recordKind']='historical_feedback_and_diagnosis_with_current_resolution';feedback['resolution']=resolution;write(here/'feedback.json',feedback)
old=production/'revision_2026_11_09/revision-manifest.json';revision=read(old)
revision['status']='historical_replacements_superseded_by_identity_correction';revision['identityCorrectionResolution']=resolution;write(old,revision)

report='''# 移动人物一致性修正与最终审片

> 开发记录署名：Shen Hanyang
>
> 2026-11-09。当前六项替换已接入并通过本轮内部复核和运行验证；最终人物观感待用户审阅。

已按用户指出的“动作对了、人物却变了”重新制作。身份母版改回真正旧主角 CA01VideoTrial；左下／右下跑步与冲刺、左上冲刺重做，右上跑步沿用原片修正固定尺度。向下跑步保留旧版，已认可右上冲刺逐字节保留。此前被否决的图和视频只留在历史制作目录，已不在这六项正式映射中。

## 直接查看

- [可播放的八向审片页](../evidence/current/movement-identity-correction-2026-11-09/review.html)：八方向单独切换、原地对比、原速实机、过场入口。
- [八方向逐个文件及原资源](../evidence/current/movement-identity-correction-2026-11-09/eight-directions/README.md)：每向独立 GIF、MP4、实机冲刺与资源映射。
- [完整实机录像](../evidence/current/movement-identity-correction-2026-11-09/movement-runtime-review.mp4)及[北向空地补录](../evidence/current/movement-identity-correction-2026-11-09/northern-runtime-review.mp4)。
- [八条过场剪辑](../evidence/current/movement-ferry-revision-2026-11-09/README.md)：沿用已完成剪辑及原过场实机记录，本次影片字节未变。

## 本次动作

| 动作 | 当前处理 | 游戏帧与时序 |
| --- | --- | --- |
| 右上跑步 NE | 保留原视频与获认可单方向参考，只修正100px误配准至旧主角116px | 14帧，24fps，源54–67 |
| 右下跑步 SE | 旧侧面定向，局部恢复旧领口／内搭，再生成动作 | 17帧，24fps，源51–67 |
| 右下冲刺 SE | 与跑步使用同一修正参考 | 12帧，0.21秒 |
| 左下跑步 SW | 旧正面定向，局部恢复原机械拳／武器，再生成动作 | 15帧，24fps，源30–44 |
| 左下冲刺 SW | 与跑步使用同一修正参考 | 12帧，0.21秒 |
| 左上冲刺 NW | 真正旧背面定向，保留原右手武器遮挡关系 | 12帧，0.21秒 |

方向图改用 GPT-Image-2，视频仍为 MiniMax H3 Highspeed。每条新原片均完整解码90帧；SW跑步舍弃模型自行放大的起步段，采用稳定跑步段，并用同一个固定变换整理全片。没有逐帧缩放或重居中，也没有镜像斜向冒充新方向。全部正式帧为256×160、PPU48、Point、无压缩、脚点(128,28)。具体帧映射、来源和哈希见[接入记录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/integration.json)。

斜向行走仍复用旧正面／背面，左上跑步仍复用旧背面；旧左右侧向的既有镜像保留。八向索引如实列出这些映射，没有声称已新做24套动作。

## 过场与保留项

八条剪辑继续有效：C01起身2.375秒、C02调查2.333秒、C03登船3.667秒、C04落座2.25秒、C05离港4.333秒、C06抵达2.792秒、T02游戏运行约0.7秒、C10死亡归家接同版起身4.167秒。落座末帧供真实对白保持，C06/C10末尾淡回游戏；死亡归家只起身一次。配音按实际音频长度保留字幕／末帧，支持跳过，切场在实心遮罩内至多提交一次。

本轮没有重剪或替换这些影片，16个影片／meta文件与接入前指纹一致。另核对已认可NE冲刺24个文件、旧CA01VideoTrial76个文件完全一致。M2撤回、32–35停用及其他32段主角动作保持既有决定。

## 验证与限制

新一轮相关PlayMode实际 **18/18通过**，runId `90c68d7b-38e7-407b-839b-e8a2b2b63afe`。7条正式覆盖的全部帧通过导入检查；六项82个替换PNG逐帧哈希等于选帧来源，存续meta与备份一致，退役4帧及meta已归档。测试工具曾因禁用domain reload时的包内缓存问题返回0项，空套未计通过；正常脚本重编译后实际跑完18项，未改包或项目设置。见[测试结果](../evidence/current/movement-identity-correction-2026-11-09/playmode-final-results.json)及[诊断](../evidence/current/movement-identity-correction-2026-11-09/independent-review/test-discovery-review.md)。

实际GameView录制 **2088帧**：首轮1631帧含八向run/dash、四斜向切换与碰墙；北向路线遇生产场景障碍后，另补457帧空地长跑／完整切换／碰墙。八向独立冲刺位移均约2.8单位，残影峰值4层；补录真实碰墙零位移、零残影堆积。这是固定60fps模拟步长的截图录像，不能当作性能帧率。

主审查看实际切换和冲刺接触表；独立复核进一步抽查源分辨率及旧walk→新run边界、完整冲刺主姿／结束帧，未发现持续放大、断肢或明显白色晕圈。浏览器原速循环播放有画面抽查；这不等于完整人工操控战斗或逐帧连续目测。左上冲刺俯身较轻、局部有细亮边，按现有效果与成本取舍保留，最终动作质感仍由用户体验判断。见[独立复核](../evidence/current/movement-identity-correction-2026-11-09/independent-review/final-runtime-visual-review.md)。

已退出PlayMode，正式Playable场景无未保存改动；临时输入、墙体、录制帧率及profile override已清理。没有新打包、提交、推送或PR，没有逐句重新试听；过场人工动态审片沿用上一轮423帧记录，本轮测试覆盖相关时序行为，不冒称新过场录制。

## 费用与追溯

本次身份修正共6张方向图尝试（含3张否决）与5条新动作视频；NE跑步无新生成费用。记录起点$4.26540749，最终可见余额 **$2.97094649**，差额$1.29446100。差额包含图片及视频，逐项账单未核实。按用户最新授权换了图片模型；没有充值或增加订阅。

所有原片、方向图原生文件、失败记录、提示词、局部修正、固定配准参数、逐帧映射和接入前备份保存在[本轮制作目录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/)。

![定向与原主角对照](../evidence/current/movement-identity-correction-2026-11-09/identity-final-comparison.png)

![生成结果网页凭据](../evidence/current/movement-identity-correction-2026-11-09/generation-result-proof.png)
'''
(root/'docs/development/movement-identity-correction-2026-11-09.md').write_text(report,encoding='utf-8')
history=out/'identity-diagnosis-history.md'
if not history.exists():shutil.copy2(out/'README.md',history)
(out/'README.md').write_text('''# 移动人物一致性修正：当前结果

> 开发记录署名：Shen Hanyang
>
> 2026-11-09。六项替换已接入并完成内部复核及实际游戏验证，最终美术体验待用户审阅。

- [可播放审片页](review.html)、[八方向逐个预览与原资源](eight-directions/README.md)。
- [完整报告](../../../development/movement-identity-correction-2026-11-09.md)、[原始偏差诊断（历史）](identity-diagnosis-history.md)。
- [本轮实际18/18结果](playmode-final-results.json)、[七条覆盖导入检查](import-audit.json)。
- [1631帧实机](movement-runtime-review.mp4)、[457帧北向补录](northern-runtime-review.mp4)、[八向数据](movement-runtime-validation.json)、[补录与碰墙数据](northern-runtime-validation.json)。
- [SW切换](transition_sw-game-contact.jpg)、[SE切换](transition_se-game-contact.jpg)、[NE空地切换](northern-transition_ne-game-contact.jpg)、[NW空地切换](northern-transition_nw-game-contact.jpg)。
- [独立实机复核](independent-review/final-runtime-visual-review.md)、[测试缓存问题与恢复](independent-review/test-discovery-review.md)、[编辑器最终状态](editor-final-state.json)。
- [八条已剪辑过场及前轮真实过场录像](../movement-ferry-revision-2026-11-09/README.md)。

图片模型已换GPT-Image-2，视频为MiniMax H3 Highspeed。以真正旧CA01VideoTrial为身份母版，旧下跑步与已认可NE冲刺逐字节保留。NE跑步仅复用原片修正尺度；另外五条为新生成片。全片固定配准，没有逐帧缩放。当前余额$2.97094649，未充值／订阅，逐项收费未核实。

![当前左下审片](review-sw-ui.png)
''',encoding='utf-8')

standard=production/'README.md'
if not (here/'README-before-identity-delivery.md').exists():shutil.copy2(standard,here/'README-before-identity-delivery.md')
standard.write_text('''# 八向动作与渡船过场：当前制作标准

> 开发记录署名：Shen Hanyang

2026-11-09人物一致性返工已正式替换并完成内部验证，最终观感待用户审阅。当前看[修正报告](../../../../../docs/development/movement-identity-correction-2026-11-09.md)、[八方向逐个入口](../../../../../docs/evidence/current/movement-identity-correction-2026-11-09/eight-directions/README.md)和 identity_correction_2026_11_09/integration.json。revision_2026_11_09为被反馈否决后的历史动作与当前过场剪辑来源，旧finalize脚本不可重跑。

## 当前资源

- NE冲刺：用户认可的18号单图第二版，保持原图和meta。
- NE跑步：复用原视频与获认可方向参考，仅修正固定尺度，14帧24fps。
- SW／SE跑步：按真正旧主角重做，15／17帧24fps。
- SW／SE／NW冲刺：按真正旧主角重做，各12帧0.21秒；游戏负责位移与碰撞。
- 向下跑步：旧CA01VideoTrial/run_f，未启用MovementFerry/run_s。其余旧正向保留；斜向行走复用前／背，NW跑步复用背，既有左右镜像保留。
- C01/C02/C03/C04/C05/C06/T02/C10：保留已完成八条剪辑。C04保持坐姿末帧供对白；C10死亡归家接同版C01起身只播一次；C06/C10末尾淡回游戏。
- 出口符号位于真实门上方144屏幕像素，目的地信息由真实UI给出；T02约0.7秒，只在完全不透明时提交。M2撤回、32–35停用。

## 持续生效的制作依据

人物身份只以真正旧CA01VideoTrial原帧为母版，不能从ActionPack04/interact_*或hero-*衍生图递归重画。核对帽形、头身比、蓝灰高翻领、贴颈围巾、红褐内摆、紧凑机械拳和原武器。站姿约116px，禁止盲目统一100px；放大或换色不足以修复身份。原正面／侧面／背面保留各自武器可见与遮挡关系，不按正面武断修改获认可NE。左上背面原武器本来只露小段，不把完整杖强贴到外侧。

先在图片页定同方向单图，再以唯一参考生成动作。当前图片GPT-Image-2，视频MiniMax H3 Highspeed；用户允许必要时换模型，仍仅现有余额，不充值、不订阅。已有认可样板与成本取舍持续有效，不为轻微力度无限付费。

每条新原片完整90帧解码，按实际背景去背；固定尺度和共同脚点，无逐帧缩放／重居中。画布256×160、RGBA、Point、无压缩、PPU48、脚点(128,28)。起步持续放大、换人／转向、断肢、武器突变、背景损坏须在有效段筛选或源素材阶段处理。

冲刺身体保持实体可见，位移、碰撞、伤害、无敌和短残影由游戏实现。配音按实际clip长度保持字幕／末帧，Esc/B可跳过。切场事务完全不透明且至多一次，取消必须废弃旧回调并恢复控制。

## 当前验证

身份本轮专项PlayMode实际18/18；七条覆盖导入通过，六项82帧哈希／GUID与源及备份一致；实际GameView1631＋457帧，八向冲刺约2.8单位、残影峰4、补录贴墙0位移0残影。主审和独立静帧复核未见阻塞，浏览器循环有播放抽查；非完整人工战斗或性能测量。NW俯身较轻和细亮边按成本取舍保留，最终人物／混音待用户体验。

前轮过场423帧及对应验证保留；本轮影片字节未变，未重新逐句试听或新打包。最终退出PlayMode、场景clean、临时输入／墙／profile清理。源片、失败记录、模型授权、费用、固定配准与接入前备份在 identity_correction_2026_11_09。身份本轮余额$4.26540749→$2.97094649，差额$1.29446100，逐项账单未核实。
''',encoding='utf-8')

def prefix(path,text):
 s=path.read_text(encoding='utf-8-sig')
 if text in s:return
 first,rest=s.split('\n',1);path.write_text(first+'\n\n'+text+'\n'+rest,encoding='utf-8')
notice='> **当前结果：** 人物一致性六项替换已完成接入及本轮内部／实机验证，最终美术待用户审阅。见[最新修正报告](../development/movement-identity-correction-2026-11-09.md)。以下“身份未完成”“不换模型”及旧完成状态保留为历史，用户最新已允许换模型；旧下跑步和认可NE冲刺保留。'
prefix(root/'docs/handoffs/movement-animation-handoff-2026-11-09.md',notice)
prefix(root/'docs/development/movement-ferry-revision-2026-11-09.md','> **历史动作已被替换。** 此批人物被用户反馈否决后，已按真正旧主角完成新一轮修正与验证；当前见[人物修正报告](movement-identity-correction-2026-11-09.md)。本页过场剪辑及其原验证继续有效。')
prefix(root/'docs/evidence/current/movement-ferry-revision-2026-11-09/README.md','> **动作预览为历史。** 当前人物请看[修正结果](../movement-identity-correction-2026-11-09/README.md)；本页八条剪辑与过场实机证据继续有效。')
prefix(root/'docs/evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md','> **现行八向已更新。** 请看[人物修正后的八向入口](../../movement-identity-correction-2026-11-09/eight-directions/README.md)。以下内容用于追溯被否决的旧批。')
baseline=root/'docs/current-baseline.md';s=baseline.read_text(encoding='utf-8-sig')
s=s.replace('本批移动技术已接入但人物一致性被用户否决，身份返工未完成','人物一致性六项修正已接入并完成内部运行验证，最终观感待用户审阅')
s=s.replace('本批动作与过场结果见[最新返工报告](development/movement-ferry-revision-2026-11-09.md)','本批动作结果见[人物修正报告](development/movement-identity-correction-2026-11-09.md)，过场剪辑见[前轮报告](development/movement-ferry-revision-2026-11-09.md)')
start=s.index('2026-11-09六动作已技术接入，');end=s.index('\n\n',start)
s=s[:start]+'''2026-11-09人物一致性六项返工已替换并完成内部验证：真正旧CA01VideoTrial作为身份母版，SW/SE跑步和冲刺、NW冲刺重做，NE跑步复用原片修正固定尺度；认可NE冲刺和旧下跑步逐字节保留。新专项PlayMode实际18/18，实机1631＋457帧含空地完整走跑／冲刺切换及真实碰墙；独立复核未见阻塞，最终人物观感待用户审阅。八条过场沿用已剪辑版本：落座保持末帧、死亡归家只起身一次、末尾淡回游戏、字幕及配音可跳且切场只在不透明遮罩内提交。斜向行走及NW跑步仍如实复用旧方向，M2撤回与32–35停用保持。见[人物修正报告](development/movement-identity-correction-2026-11-09.md)、[当前八向预览](evidence/current/movement-identity-correction-2026-11-09/eight-directions/README.md)和[过场记录](development/movement-ferry-revision-2026-11-09.md)。'''+s[end:]
s=s.replace('2026-11-09最新返工相关PlayMode18/18，含独立复核指出的坐姿背景／起身末尾衔接修正后复跑；实机1123帧移动与423帧自然过场，声源及AudioListener信号有记录。旧批22/22及出口2/2保留历史，专项／重复子集不相加。最新记录见[返工证据](evidence/current/movement-ferry-revision-2026-11-09/README.md)。','2026-11-09人物修正后专项PlayMode实际18/18，实机1631＋457帧移动与切换；旧空套未计通过。前轮过场423帧及相关音频探针保留，本轮不声称重新连续过场审片或逐句试听。历史重复专项不累计。最新见[人物修正证据](evidence/current/movement-identity-correction-2026-11-09/README.md)。')
baseline.write_text(s,encoding='utf-8')
for path in [root/'docs/README.md',root/'docs/handoffs/README.md']:
 prefix(path,'当前移动人物请看['+('身份修正报告](development/movement-identity-correction-2026-11-09.md)' if path.parent==root/'docs' else '身份修正报告](../development/movement-identity-correction-2026-11-09.md)')+'；六项已内部验证，用户最终观感待审。过场剪辑沿用前轮记录。')
prefix(root/'docs/evidence/current/README.md','当前八向人物见[本轮修正与2088帧实机证据](movement-identity-correction-2026-11-09/README.md)，专项实际18/18；较早批次保留为历史，过场证据沿用。')
prefix(root/'docs/handoffs/DEVELOPMENT.md','2026-11-09人物一致性二次返工：用户指出动作正确但已换人后，改用真正旧CA01VideoTrial母版，图片模型切GPT-Image-2，五条视频重做及NE跑步原片尺度修复；六项正式替换、旧S跑步与认可NE冲刺保留，八条过场字节未变。新专项实际18/18、实机1631＋457帧、独立复核完成；0项测试空套未计通过，测试缓存经正常编译恢复。余额$2.97094649、未充值／订阅，最终美术待用户体验。见[当前修正报告](../development/movement-identity-correction-2026-11-09.md)。')
templates=here/'recording-templates';templates.mkdir(exist_ok=True)
for name in ['identity-prepare.cs','identity-movement-record.cs','identity-northern-record.cs','identity-delivery-audit.cs','identity-import-audit.cs','identity-test-list.cs','identity-rebuild-tests.cs']:
 shutil.copy2(root/'Temp/CSharpConsole/AgentScratch'/name,templates/(name+'.txt'))
print(json.dumps(dict(status=status,tests=18,actualFrames=2088,report='docs/development/movement-identity-correction-2026-11-09.md')))
