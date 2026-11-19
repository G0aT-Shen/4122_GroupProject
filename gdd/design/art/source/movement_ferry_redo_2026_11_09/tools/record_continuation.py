from pathlib import Path
import json,hashlib,copy
root=Path.cwd();prod=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
if (prod/'generation-log-continued.json').exists():
    raise SystemExit('Continuation already recorded. Preserve the ledger; do not append duplicate attempts or replace historical snapshots.')
records=[
('20-H-dash-nw','461243323982239-1-60da553e05b5a1d8',['direction-nw-generated.png']),
('30-C06','461247148396869-1-194a3f8fbf96489a',['30-courtyard-target.png']),
('31-C10','461247148396876-1-3eee28d56aca6f8c',['31-combat-start.png','31-end-match-25-start.png']),
('37-T02','461248430223622-1-16c2a99227a0c384',[]),
('22-H-dash-sw','461248118378759-1-81d5a7d4b388a93a',['direction-sw-generated.png']),
('14-H-run-sw','461249602797835-1-60d79129b4e243a7',['direction-sw-generated.png']),
('24-H-dash-se','461245375959422-1-b3458a81e2096f62',['direction-se-generated.png']),
('16-H-run-se','461248446423387-1-74bd0eefbaec8811',['direction-se-generated.png']),
('36-T01','461246660022642-1-2f4021640a8bae2c',['36-exit-symbol.png']),
('15-H-run-s','461249516462505-1-2b35fbddf2c07c2d',['direction-s-generated.png'])]
movement_common='全片锁定参考已有朝向，头、肩、胸、髋、双膝和鞋尖一起朝{direction}，不转为其他方向，不换视角。固定斜俯视正交镜头，保持同一破帽、青灰围巾、灰蓝长衣、黄铜机械左臂、靴子和同一把潮钩杖的像素风、体积、颜色、杆长与钩头。必须同一黄铜机械左手始终握同一握点，普通右手空出，肩肘腕自然连接，不换手、不背臂、无多余肢体。'
dash='4秒只做一次：0–0.6秒保持参考待机；0.6–0.85秒屈膝压低；0.85–1.25秒后脚蹬地、躯干沿朝向前压低冲，前腿折收踏稳，衣摆短促后掠；1.25–1.5秒利落收势；1.5–4秒保持同方向参考待机。后续重定时为游戏0.21秒，不连续跑步。'
run='4秒持续稳定跑步，双腿交替蹬地、折收与落脚，短促腾空、重心适度前倾，衣摆围巾随节奏小幅后掠；步频均匀，至少四个清楚完整循环，首尾跑步相位可衔接，不在末尾刹停、不换向、不把走路当跑步。'
suffix='角色全程实体可见，不闪现、不消隐、不翻滚、不跳跃攻击、不挥杖。根部锚点稳定，游戏控制世界位移。全身与整把武器完整留边、大小不变。1:1、768P、每帧纯品红#FF00FF背景，无渐变、地面、投影、场景、残影、拖尾、烟雾、能量、文字、字幕、UI、水印、配乐、音效或对白。'
directions={'sw':'屏幕左下45度SW，左前四分之三','se':'屏幕右下45度SE，右前四分之三','s':'屏幕正下S，正面面对画面下方'}
ledger=[]
for name,cdn,refs in records:
    folder=prod/'results'/name/'attempt-1';source=folder/'source.mp4'
    item=dict(id=name,attempt=1,source=str(source.relative_to(prod)).replace('\\','/'),sourceUrl=f'https://video-product.cdn.minimax.io/h3-768p/2026/11/08/style1/{cdn}_aigc.mp4',sha256=hashlib.sha256(source.read_bytes()).hexdigest(),model='minimax/minimax-h3-highspeed',resolution='768P',uiDuration=4,actualDuration=3.75,nativeFrames=90,references=refs,individualCharge=None)
    if '-H-' in name and not name.startswith('20-'):
        action=name.split('-')[2];direction=name.split('-')[3];label=directions[direction]
        prompt='只使用上传的这一张'+label+'稳定朝向图，制作同一角色的'+('一次低身冲刺。' if action=='dash' else '原地跑步循环。')+movement_common.format(direction=label)+(dash if action=='dash' else run)+suffix
        path=prod/'prompts'/(name+'-submitted.txt');path.write_text(prompt+'\n',encoding='utf-8');item['submittedPrompt']=str(path.relative_to(prod)).replace('\\','/')
    ledger.append(item)
(prod/'generation-log-continued.json').write_text(json.dumps(dict(author='Shen Hanyang',date='2026-11-09',videos=ledger,budget=dict(startObserved=7.8337,endObserved=5.44526149,difference=round(7.8337-5.44526149,8),differenceIncludesImages=True,individualChargesNotVerified=True,topUp=False)),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
manifest_path=prod/'manifest.json';m=json.loads(manifest_path.read_text(encoding='utf-8-sig'))
m['historicalBeforeContinuation']={k:copy.deepcopy(m[k]) for k in ['generatedCount','submittedCount','status','budget']}
m.update(generatedCount=14,submittedCount=14,runtimeIntegrated=True,status='integrated_runtime_validation_in_progress',authorization='Continue the approved NE quality/cost baseline; generate only named missing/rejected items inside existing balance; no top-up.')
m['budget'].update(currentBalanceVerified=True,verifiedBalance=5.44526149,verifiedBalanceIsHistorical=False,continuationStartBalance=7.8337,continuationBalanceDifference=round(7.8337-5.44526149,8),individualNewChargesVerified=False)
for task in m['tasks']:
    found=next((r for r in ledger if int(r['id'].split('-')[0])==task['number']),None)
    if found:
        task['attempts'].append(found); task.update(state='integrated_validation_in_progress',runtimeIntegrated=True,userApproved=False)
        task['references']=['references/'+p for p in found['references']]
    elif task['number']==18: task.update(state='user_approved_integrated',runtimeIntegrated=True,userApproved=True)
m['continuation']={'generationLog':'generation-log-continued.json','newVideos':10,'stableDirectionImages':['nw','sw','se','s'],'rejectedSwImageAttempts':2,'report':'../../../../../../docs/development/movement-ferry-completion-2026-11-09.md'}
manifest_path.write_text(json.dumps(m,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('Recorded 10 sources with hashes and observed ending balance; manifest includes 4 historical + 10 continued videos.')
