"""Synchronize the current delivery from saved evidence. Shen Hanyang."""
from pathlib import Path
import collections,copy,csv,hashlib,json,re,shutil

root=Path.cwd();rev=Path(__file__).resolve().parent;production=rev.parent
if (production/'identity_correction_2026_11_09/feedback.json').exists():
    raise SystemExit('This historical finalizer predates the user identity rejection. Do not overwrite the current correction status or report with superseded completion claims.')
evidence=root/'docs/evidence/current/movement-ferry-revision-2026-11-09'
report=root/'docs/development/movement-ferry-revision-2026-11-09.md'
runtime=root/'Assets/_Project/Resources/MovementFerry'
author='Shen Hanyang'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def prefix(p,text,marker):
    s=p.read_text(encoding='utf-8-sig')
    if marker not in s:
        parts=s.split('\n',1);s=parts[0]+'\n\n'+text+'\n'+parts[1]
    p.write_text(s,encoding='utf-8')

clips=read(runtime/'movement-manifest.json')['clips']
new=[c for c in clips if 'revision_2026_11_09' in c['source']]
assert len(new)==6 and not any(c['action']=='run' and c['direction']=='s' for c in clips)
attempts=[]
for path in sorted((rev/'results').glob('*/*/generation.json')):
    action=path.parent.parent.name;attempt=int(path.parent.name.split('-')[-1]);a=read(path)
    approved=not(action in ('run-sw','dash-sw') and attempt==1)
    reference='../references/18-ne-user-single-magenta.png' if action=='run-ne' else '../references/direction-nw-generated.png' if action=='dash-nw' else f'references/direction-{action[-2:]}.png'
    prompt=f'prompts/{action}'+('-attempt-2' if attempt==2 else '')+'.txt'
    assert (rev/reference).exists() and (rev/prompt).exists()
    a.update(author=author,sha256=sha(path.parent/'source.mp4'),model='minimax/minimax-h3-highspeed',uiSettings='1:1, 768P, 4 seconds',reference=reference,referenceSha256=sha(rev/reference),referenceBase='revision root',prompt=prompt,status='integrated_runtime_validated_user_review_pending' if approved else 'rejected_not_integrated')
    if not approved:a['rejectionReason']='Model substituted black background; keying removed dark clothing.' if action=='run-sw' else 'Model substituted blue/white background, ran instead of dashing and changed the staff head.'
    write(path,a);attempts.append(dict(action=action,attempt=attempt,record=path.relative_to(rev).as_posix(),**a))

test=read(evidence/'playmode-final-results.json')['data'];assert test['passed']==18 and test['failed']==0 and test['phase']=='finished'
movement=read(evidence/'movement-runtime-validation.json');sequence=read(evidence/'sequence-runtime-validation.json')
assert movement['actualFrames']==1123 and sequence['actualFrames']>400
assert all(x['opaque']=='True' for x in sequence['worldChanges'] if not x['debugSetup'])
decisions=read(rev/'movie-edit/edit-decisions.json')
for c in decisions['clips']:assert sha(runtime/'Movies'/f"{c['id']}.mp4")==c['outputSha256']
rows=list(csv.DictReader((evidence/'sequence-runtime-frames/capture.csv').open()))
groups=collections.defaultdict(list)
for row in rows:groups[row['movie'] or row['phase']].append(row)
for phase in ['courtyard_control','home_control','destination_control']:
    assert all(x['controls']=='True' and x['timeScale']=='1.00' for x in groups[phase])

actions=[]
for c in new:
    attempt=root/c['source'];processing=read(attempt/'processing.json')
    actions.append(dict(action=c['action'],direction=c['direction'],status='integrated_runtime_validated_user_review_pending',source=c['source'],nativeFrames=processing['nativeFrameCount'],selectedSourceFrames=processing['selectedSourceFrames'],resource=c['resource'],frameCount=c['count'],fps=c['fps'],frameSize=[256,160],pixelsPerUnit=48,pivot=[128,28]))
record=read(rev/'revision-manifest.json')
record.update(status='complete_runtime_validated_user_art_review_pending',actions=actions,southRun='legacy CA01VideoTrial/run_f restored; MovementFerry/run_s is retained but unreferenced',endBalanceUSD=4.26540749,balanceDifferenceUSD=1.179854,individualChargesVerified=False,newVideoCount=8,newDirectionImageCount=2,attempts=attempts,report='docs/development/movement-ferry-revision-2026-11-09.md',evidence='docs/evidence/current/movement-ferry-revision-2026-11-09/README.md',testRun=test,editedMovies=decisions['clips'],actualMovementFrames=movement['actualFrames'],actualSequenceFrames=sequence['actualFrames'],userArtApproval=False,independentReview='docs/evidence/current/movement-ferry-revision-2026-11-09/independent-review.md')
write(rev/'revision-manifest.json',record)

manifest=read(production/'manifest.json')
if 'historicalBeforeRevision' not in manifest:
    manifest['historicalBeforeRevision']=copy.deepcopy({k:manifest[k] for k in ['generatedCount','submittedCount','status','budget','sequenceValidation']})
manifest.update(generatedCount=22,submittedCount=22,status='revision_complete_runtime_validated_user_art_review_pending',latestUserRequirement=record['request'])
manifest['budget'].update(verifiedBalance=4.26540749,verifiedBalanceIsHistorical=False,currentBalanceVerified=True,revisionStartBalance=5.44526149,revisionBalanceDifference=1.179854,individualNewChargesVerified=False)
manifest['revision']={k:record[k] for k in ['status','newVideoCount','newDirectionImageCount','report','evidence','testRun','endBalanceUSD','balanceDifferenceUSD']}
manifest['revision']['manifest']='revision_2026_11_09/revision-manifest.json'
manifest['continuation']['supersededByRevision']='revision_2026_11_09/revision-manifest.json'
for t in manifest['tasks']:
    n=t['number']
    if n in (14,16,20,22,24):t.update(state='superseded_by_user_requested_revision',currentRevision='revision_2026_11_09/revision-manifest.json',previousBatchArtApproved=False)
    if n==15:t.update(state='legacy_restored_new_override_removed',currentRuntimeResource='CA01VideoTrial/run_f')
    if n==14:t['latestUserFeedback']='Previous SW run and dash rejected: character no longer resembles the protagonist; remake from original identity.'
    if n in (25,26,27,28,29,30,31,37):t['currentMovieEdits']='revision_2026_11_09/movie-edit/edit-decisions.json'
manifest['sequenceValidation'].update(death='Single combined C10 death/black join/original C01 rise, opaque commit at source 1.50 seconds, short fade to gameplay.',ferry='C03/C04/C05 retain actual voice duration; seated C04 frame held beneath interactive menu until departure or disembark; C06 fades back to gameplay.',latestEvidence=record['evidence'])
write(production/'manifest.json',manifest)

action_labels={'run-ne':'右上跑步','run-se':'右下跑步','dash-se':'右下冲刺','run-sw':'左下跑步','dash-sw':'左下冲刺','dash-nw':'左上冲刺'}
table=[]
for name,label in action_labels.items():
    c=next(x for x in actions if x['action']+'-'+x['direction']==name)
    table.append(f"| {label} | {c['frameCount']}帧 / {c['fps']:.2f}fps | [GIF](../evidence/current/movement-ferry-revision-2026-11-09/actions/{name}.gif) · [MP4](../evidence/current/movement-ferry-revision-2026-11-09/actions/{name}.mp4) |")
movie_labels={'c01_home_rise':'归家起身','c02_investigate':'调查','c03_board':'登船','c04_sit':'落座','c05_depart':'离港','c06_arrive':'抵达','t02_room_tide':'换房墨潮','c10_death_home':'死亡归家＋同版起身'}
movie_rows=[]
for c in decisions['clips']:
    note='死亡闭合＋0.20秒黑场＋剪好C01；一次解码播放' if c['id']=='c10_death_home' else f"取{c['sourceRange'][0]:.2f}–{c['sourceRange'][1]:.2f}秒，速度{c['speed']:.3g}倍"
    movie_rows.append(f"| {movie_labels[c['id']]} | {c['afterSeconds']:.3f}秒 | {note} | [片段](../evidence/current/movement-ferry-revision-2026-11-09/movies/{c['id']}.mp4) |")
report.write_text(f'''# 移动动作返工与全部过场剪辑交付

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1，feature/taskpack04-actions-integration；未提交、推送或开PR。

用户点名的六条动作已重新制作并接入；下跑步恢复旧版。八条过场均已剪辑，保留完整登船、坐下、调查与配音；落座后保持影片坐姿作为对话背景，死亡归家合为一条，末尾淡回游戏。上一批SW人物差异已被用户否决，本次按原主角身份重做，不再沿用旧结论。

## 直接查看

- [八方向逐个预览与原资源](../evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md)：每向独立GIF、MP4和真实冲刺原速×3。
- [本轮移动实机录像](../evidence/current/movement-ferry-revision-2026-11-09/movement-runtime-review.mp4)：八向跑步、冲刺及真实碰墙，{movement['actualFrames']}张GameView帧。
- [本轮最终过场实机录像](../evidence/current/movement-ferry-revision-2026-11-09/sequence-runtime-review.mp4)：{sequence['actualFrames']}张GameView帧，约{float(rows[-1]['realtime']):.2f}秒；含真实档案、对话和目的地UI。该录像无声，不能用于试听混音。
- [独立复核与修正](../evidence/current/movement-ferry-revision-2026-11-09/independent-review.md)、[原始证据索引](../evidence/current/movement-ferry-revision-2026-11-09/README.md)。

## 动作结果

| 动作 | 正式选段 | 单独预览 |
| --- | --- | --- |
{chr(10).join(table)}

三条冲刺各12帧重定时至0.21秒。下跑步明确回退CA01VideoTrial/run_f；新run_s资源留存但不再引用。NE冲刺保留认可样板，四正向动作保留。行走未被要求重做，四斜向行走继续复用正背／正面，NW跑步仍复用正背；不能把索引称为24条独立方向新动画。

六条新动作均来自同方向单图、MiniMax H3 Highspeed视频；全90帧解码，固定配准到256×160透明PNG、Point、PPU48、脚点(128,28)，不逐帧缩放。SE/SW参考由原hero-se/hero-sw身份图重新定向，保留帽、围巾、窄肩、长衣、机械臂与小钩杖。两张方向参考取自网站实际可见生成画布的无损截图，未冒充原生下载。SW跑步首轮黑底损伤暗衣，冲刺首轮动作／武器不符，均否决并保留；第二轮实际为绿底／白底，按真实底色去背。

## 过场剪辑

| 内容 | 输出时长 | 剪辑 | 查看 |
| --- | --- | --- | --- |
{chr(10).join(movie_rows)}

前五条原片约5.02秒；接触表按24fps规范采样计为5.042秒，不是12.5秒。早期检查工具曾按60fps补帧、却除以24.12得到错误时长，已修正并重建接触表；未据此将前五条强制两倍加速。所有输出直接读取剪前备份，不反复压缩已剪结果；参数、前后哈希见[剪辑决定](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/revision_2026_11_09/movie-edit/edit-decisions.json)。

剪后调查、登船、离港文件的末帧数值检查为全黑。独立复核发现播放器提前在倒数第二帧结束会丢失片尾淡出，已改为等最后帧并再让画面呈现两帧；登船淡出延长至0.18秒。最终实机采到C03渐暗至全黑，C02/C05采到明显变暗，15fps未捕捉它们各自完整尾黑，见[片尾数据](../evidence/current/movement-ferry-revision-2026-11-09/movie-tail-validation.json)。C04末帧在对话期间保留在菜单下方，避免坐下后又站起来；退出对话回码头时淡回真实场景。配音长度来自实际AudioClip，影片结束后保留字幕和末帧直至说完，Esc/B仍可跳过。C06末尾与C10起身末尾均用短淡黑衔接全景。死亡C10直接接同一C01的家园纹理和起身，剪去原生成的另一版家园画面；运行只播一次C10，不再额外起身一次。C10在源视频1.30秒遮黑、1.50秒提交、1.75秒揭开；T02仍由Unity实心全屏遮罩保证提交安全。

## 验证与修复

最终相关PlayMode **{test['passed']}通过、{test['failed']}失败、{test['skipped']}跳过**，runId `{test['runId']}`，{test['durationSeconds']:.2f}秒。覆盖MovementFerry、HomeDeparture、CA01DashTrail三组，新增向下旧版回退、C10黑场时点、配音片尾等待／跳过和对话背景层级／退船清理断言。[最终结果](../evidence/current/movement-ferry-revision-2026-11-09/playmode-final-results.json)与[请求](../evidence/current/movement-ferry-revision-2026-11-09/playmode-request.json)已保存。首轮17/18的新增测试空文本访问已修；边界补修首轮17/18中，新增断言误选全部RawImage，已限定Silent movie后全部复跑通过。中途18/18及两次失败原始结果单独存档，不相加。

本轮移动录制使用真实Gamepad输入、TryDash与Collider。八向冲刺实际位移均约2.8，拖尾峰值4层，抽查没有盖住本体；碰墙样例受碰撞推出约0.215单位、峰值0拖尾。NE/SE/SW跑步使用新资源，S使用旧run_f。录制60fps是固定模拟步长，不是性能测试。[移动数据](../evidence/current/movement-ferry-revision-2026-11-09/movement-runtime-validation.json)。

最终过场自然播放确认调查仅开一次档案、渡船仅一次crossing、死亡与换房各提交一次；正常世界变化采样均处于不透明覆盖。DebugPrepareBossBoundary的一次跳转只用来布置出口样例，JSON明确标注，不当成正常切场。抵达、归家、换房后controls=True、timeScale=1。C03/C04/C05记录到真实voicePlaying与非零声源输出；最终AudioListener亦有信号，未在本轮隔离重测混音或逐句试听。[过场数据](../evidence/current/movement-ferry-revision-2026-11-09/sequence-runtime-validation.json)。

独立复核先发现落座回实景站姿、起身末尾硬切，两处已修；随后补修播放器提前结束丢失片尾淡出，并重新回归／录制；修前417帧保留在before-boundary-fix，片尾补修前417帧在before-tail-fix；录制器附加日志失败的35帧单独标为无效，均不能作为最终录像。复核查看静态实机帧和CSV，未声称连续播放、完整战斗或试听。最终编辑器状态见[交付状态](../evidence/current/movement-ferry-revision-2026-11-09/delivery-state.json)。

## 费用与体验边界

本轮开始余额$5.44526149，网站最终实查$4.26540749，差额 **$1.17985400**，包含8条视频尝试（6条采用、2条否决）及2张方向图；没有逐项核账，不把差额写成单条标价。未充值、未订阅、未升级模型。前一批差额$2.38843851另记历史，不与本轮混淆。

人物一致性、方向、去背、脚点和过场边界已检查；最终美术观感、跑步力度与循环自然程度仍由用户体验判断。没有把技术验证写成用户美术认可；未进行完整战斗整局、逐句试听或最新版Windows打包。影片与实景镜头距离仍不同，短淡黑用于衔接，未宣称逐像素无缝。源文件、失败尝试、剪前备份、处理脚本和哈希均保留。

网站实际生成记录截图：

![本轮网站生成记录](../evidence/current/movement-ferry-revision-2026-11-09/generation-ui-proof.png)
''',encoding='utf-8')

evidence_text=f'''# 本轮动作返工与过场剪辑证据

> 开发记录署名：Shen Hanyang

当前结果见[交付报告](../../../development/movement-ferry-revision-2026-11-09.md)。本目录为用户点名返工后的新证据，旧movement-ferry-redo目录保留历史。

- [八方向逐个预览](eight-directions/README.md)：每向行走／跑步／冲刺映射、GIF、MP4、实际冲刺原速×3。
- [移动实机](movement-runtime-review.mp4)、[跑步接触表](movement-run-game-contact.jpg)、[冲刺接触表](movement-dash-game-contact.jpg)、[原始1123帧与CSV](movement-runtime-frames/capture.csv)、[位移与映射](movement-runtime-validation.json)。
- [最终过场实机](sequence-runtime-review.mp4)、[接触表](sequence-game-contact.jpg)、[原始{sequence['actualFrames']}帧与CSV](sequence-runtime-frames/capture.csv)、[切场／语音信号](sequence-runtime-validation.json)、[最后片尾实机核对](movie-tail-validation.json)、[边界接触表](sequence-boundaries.jpg)。无声录屏；不代替试听。
- [六动作单独预览](actions/)、[八条剪后影片](movies/)、[剪辑决定](../../../../gdd/design/art/source/movement_ferry_redo_2026_11_09/revision_2026_11_09/movie-edit/edit-decisions.json)。
- [最终18/18测试](playmode-final-results.json)、[测试请求](playmode-request.json)、[首轮17/18](playmode-first-results.json)、[边界补修前18/18](playmode-before-boundary-fix-results.json)、[片尾补修前18/18](playmode-before-tail-fix-results.json)、[边界断言首次17/18](playmode-boundary-first-results.json)。专项与重叠复跑不累计。
- [独立复核](independent-review.md)、[交付状态](delivery-state.json)、[运行清理状态](runtime-final-state.json)、[编辑器清理状态](editor-final-state.json)、[网站实际生成截图](generation-ui-proof.png)。

before-boundary-fix为坐姿回站姿与起身硬切时的417帧；before-tail-fix为片尾呈现修正前的417帧；recording-debug-inactive-canvas为录制器失败的无效35帧。最终录像重新录制，不混用这些历史帧。测试与录制均使用隔离进度路径，没有操作用户正式存档。模拟录制60fps不是性能FPS。未完整战斗、逐句试听或新打包。
'''
(evidence/'README.md').write_text(evidence_text,encoding='utf-8')

production_readme=f'''# 八向动作与渡船过场：当前制作标准

> 开发记录署名：Shen Hanyang

2026-11-09最新反馈返工已完成接入。当前看[返工与剪辑报告](../../../../../docs/development/movement-ferry-revision-2026-11-09.md)、[八方向逐个预览](../../../../../docs/evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md)及revision_2026_11_09/revision-manifest.json。原批完成报告保留历史；旧SW被用户否决，旧下跑步新增覆盖已撤销。

## 当前资源

| 范围 | 现行结果 |
| --- | --- |
| NE冲刺 | 用户认可的18号单图第二版，继续保留 |
| NW/SW/SE冲刺 | 本轮重做，各12帧，0.21秒；真实2.8单位位移由游戏控制 |
| NE/SW/SE跑步 | 本轮14/16/20帧循环，24/24/30fps |
| 正下跑步 | 旧CA01VideoTrial/run_f；MovementFerry/run_s留存、不引用 |
| 其他旧正向及行走 | 保留；斜向行走仍复用前／背，NW跑步仍复用背；旧左右镜像继续沿用 |
| C01/C02/C03/C04/C05/C06/T02/C10 | 全部本轮剪辑；C10合成死亡黑场与同版C01起身，仅播一次；C04保持坐姿末帧供真实对话，C06/C10末尾淡回游戏 |
| 出口／换房 | 出口沿用真实门上方144屏幕像素的独立符号；目的地由真实UI给出；T02运行约0.7秒，只在全屏实心遮罩中提交 |
| M2、32–35 | 继续撤回／停用 |

正式manifest为7条动作覆盖（三跑步、四斜向冲刺），另1组出口帧和8条影片；未引用旧run_s。角色256×160 RGBA、Point、无压缩、PPU48、脚点(128,28)，固定配准不逐帧缩放。影片H264/yuv420p、BT709、无音轨，配音独立播放。

## 持续生效的用户标准

新增或返工方向先在ZenMux图片页固定同方向单图，再用MiniMax H3 Highspeed视频；复用通过的同方向参考，避免多角度混用让模型猜方向。保持原主角帽、围巾、窄肩、长衣、机械臂连接与钩杖；转错方向、明显换人／变形、断臂、武器突变、背景损坏必须修。用户认可NE样板和成本取舍，不为轻微力度不足无限付费；新SW仍须用户体验判断，不能恢复旧“仅轻微差异”结论。

全源90帧解码，按真实品红／绿／白背景去背去溢色；固定尺度、脚点、PPU后选有效动作段。游戏负责位移、伤害、碰撞、无敌与短拖尾，人物冲刺全程实体可见。配音在影片结束后仍保留字幕／末帧到实际clip时长；Esc/B可跳过。切场事务不透明且至多一次，取消要废弃旧回调并恢复控制。

## 制作与验证记录

本轮revision_2026_11_09保存八条视频尝试（两条否决）、两张方向参考、prompts、全解码、选帧参数、before-runtime备份、剪辑决定与可复现脚本。参考图来自可见生成画布截图，provenance如实注明。root manifest保留原批历史，revision manifest是本轮明细。旧tools和encode_runtime_movies.py属于历史，不对当前正式资源盲目重跑。

本轮最终PlayMode18/18，实机1123帧移动与{sequence['actualFrames']}帧自然过场；独立复核后补修坐姿背景和起身末尾衔接并重新验证。非项目全量、未逐句试听或完整战斗／新打包。最终美术与混音待用户体验。

本轮余额$5.44526149→$4.26540749，差额$1.17985400；前一批差额$2.38843851保留历史。均包含图片，逐项费用未核实；不充值、不订阅、不换贵模型。
'''
(production/'README.md').write_text(production_readme,encoding='utf-8')

baseline=root/'docs/current-baseline.md';s=baseline.read_text(encoding='utf-8-sig')
s=s.replace('[完成报告](development/movement-ferry-completion-2026-11-09.md)','[最新返工报告](development/movement-ferry-revision-2026-11-09.md)')
paragraph='2026-11-09最新返工已完成：NE跑步新增；SE跑步／冲刺、SW跑步／冲刺、NW冲刺重做；向下跑步恢复旧run_f，认可NE冲刺与其余旧正向保留。用户否决的旧SW不再作为现行人物基准。八条过场全部剪辑，C04末帧保持坐姿作为真实对话背景，C10合成死亡黑场与同版C01起身且只播放一次，C06/C10短淡黑回实景；配音保留到实际clip时长、可跳过，正常切场只在不透明覆盖下提交。八向独立入口如实标明旧方向复用，未扩大成24条全新方向动画。新美术与混音仍待用户体验。详见[返工报告](development/movement-ferry-revision-2026-11-09.md)、[现行制作标准](../gdd/design/art/source/movement_ferry_redo_2026_11_09/README.md)与[最新证据](evidence/current/movement-ferry-revision-2026-11-09/README.md)。'
s=re.sub(r'2026-11-09已按用户认可NE.*?\n\n',paragraph+'\n\n',s,flags=re.S)
s=re.sub(r'2026-11-09(?:本批移动／渡船相关PlayMode|最新返工相关PlayMode).*?\n\n',f'2026-11-09最新返工相关PlayMode18/18，含独立复核指出的坐姿背景／起身末尾衔接修正后复跑；实机1123帧移动与{sequence["actualFrames"]}帧自然过场，声源及AudioListener信号有记录。旧批22/22及出口2/2保留历史，专项／重复子集不相加。最新记录见[返工证据](evidence/current/movement-ferry-revision-2026-11-09/README.md)。\n\n',s,flags=re.S)
baseline.write_text(s,encoding='utf-8')

prefix(root/'docs/development/movement-ferry-completion-2026-11-09.md','> **已被最新返工更新：** 用户随后否决旧SE/SW人物变形并指定六动作返工、下跑步旧版、全部过场剪辑。现行结果见[返工报告](movement-ferry-revision-2026-11-09.md)，以下为原批历史，不再代表当前素材。','已被最新返工更新')
prefix(root/'docs/handoffs/movement-animation-handoff-2026-11-09.md','> **最新状态：** 六动作返工、向下旧版恢复、八条过场剪辑与实机复验已完成，见[最新返工报告](../development/movement-ferry-revision-2026-11-09.md)与[八方向逐个入口](../evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md)。以下交接及原批完成链接为历史，不可继续当待办或现行美术结论。','六动作返工、向下旧版恢复')
prefix(root/'docs/evidence/current/movement-ferry-redo-2026-11-09/README.md','> **历史证据：** 返工后的新动作与剪辑见[最新证据](../movement-ferry-revision-2026-11-09/README.md)，本目录原录像不能冒充返工后结果。','返工后的新动作与剪辑')
prefix(root/'docs/evidence/current/movement-ferry-redo-2026-11-09/eight-directions/README.md','> **此为返工前历史预览。** 当前逐方向结果请看[新八方向索引](../../movement-ferry-revision-2026-11-09/eight-directions/README.md)，其中包含本轮六动作及向下旧版恢复。','此为返工前历史预览')

index=root/'docs/evidence/current/README.md';s=index.read_text(encoding='utf-8-sig');row=f'| 2026-11-09用户指定动作返工与全部过场剪辑 | [最新独立预览、实机与验证](movement-ferry-revision-2026-11-09/README.md)：最终专项18/18，1123帧移动、{sequence["actualFrames"]}帧自然过场；独立复核后修正坐姿背景及起身末尾衔接；美术／试听待体验 |\n'
if '用户指定动作返工与全部过场剪辑' in s:s=re.sub(r'\| 2026-11-09用户指定动作返工与全部过场剪辑 \|.*?\n',row,s)
else:s=s.replace('| 2026-11-09本批移动与渡船过场 |',row+'| 2026-11-09原批移动与渡船过场（历史） |')
index.write_text(s,encoding='utf-8')
for p in [root/'docs/README.md',root/'docs/handoffs/README.md']:
    s=p.read_text(encoding='utf-8-sig').replace('movement-ferry-completion-2026-11-09.md','movement-ferry-revision-2026-11-09.md').replace('movement-ferry-redo-2026-11-09/README.md','movement-ferry-revision-2026-11-09/README.md')
    if p.parent.name=='handoffs':s=s.replace('本批10条视频及认可NE已接入','六动作返工、向下旧版恢复及八条过场剪辑已接入')
    p.write_text(s,encoding='utf-8')
timeline=root/'docs/handoffs/DEVELOPMENT.md';s=timeline.read_text(encoding='utf-8-sig')
entry=f'2026-11-09后续反馈返工：新增NE跑步，重做SE/SW跑步与冲刺、NW冲刺；下跑步回退旧版，旧SW换人问题不再称轻微差异。八条过场剪辑、保留配音时长、死亡归家合成一次；独立复核补修坐姿回站姿与起身末尾硬切。最终专项18/18，实机1123帧移动及{sequence["actualFrames"]}帧过场；本轮差额$1.17985400、余额$4.26540749，未充值。新八向入口、证据、失败尝试及体验边界见[最新返工报告](../development/movement-ferry-revision-2026-11-09.md)。\n\n'
s=re.sub(r'2026-11-09后续反馈返工：.*?\n\n','',s,flags=re.S)
s=s.replace('2026-11-09 八向移动与渡船过场：',entry+'2026-11-09 八向移动与渡船过场：',1)
timeline.write_text(s,encoding='utf-8')

shutil.copy2(root/'Temp/CSharpConsole/AgentScratch/revision-test-run.json',evidence/'playmode-request.json')
templates=rev/'recording-templates';templates.mkdir(exist_ok=True)
for name in ['revision-prepare.cs','revision-movement-record.cs','revision-sequence-record.cs','revision-final-audit.cs','revision-delivery-audit.cs']:
    shutil.copy2(root/'Temp/CSharpConsole/AgentScratch'/name,templates/(name+'.txt'))
print(json.dumps(dict(report=str(report),actions=len(actions),movies=len(decisions['clips']),movementFrames=movement['actualFrames'],sequenceFrames=sequence['actualFrames'],testRun=test['runId']),ensure_ascii=False))
