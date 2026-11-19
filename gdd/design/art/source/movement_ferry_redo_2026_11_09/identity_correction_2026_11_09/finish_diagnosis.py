"""Save unsuccessful single-frame calibration honestly. Shen Hanyang."""
from pathlib import Path
import hashlib
import json

HERE=Path(__file__).resolve().parent
PROJECT=HERE.parents[5]
EV=PROJECT/'docs/evidence/current/movement-identity-correction-2026-11-09'
def read(p): return json.loads(p.read_text(encoding='utf-8'))
def write(p,v): p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
source=read(HERE/'identity-source.json')
reference=HERE/source['referenceForSW']
attempts=[]
for i in (1,2):
    proof=EV/f'direction-attempt-{i}-ui.png'
    prompt=HERE/('sw-direction-edit-prompt.txt' if i==1 else 'sw-direction-edit-prompt-2.txt')
    attempts.append({
        'attempt':i,'status':'rejected_not_integrated','modelDisplayName':'Nano Banana 2',
        'uiSettings':'1:1, 1K, PNG; existing selected model retained; UI smart edit',
        'reference':reference.relative_to(PROJECT).as_posix(),'referenceSha256':sha(reference),
        'inputSelection':'Original legacy protagonist selected before submission; not attempt 1 output',
        'prompt':prompt.relative_to(PROJECT).as_posix(),'promptSha256':sha(prompt),
        'page':'https://zenmux.ai/platform/image?sessionId=2646ISidBHHk14620777&type=edit',
        'proof':proof.relative_to(PROJECT).as_posix(),'proofSha256':sha(proof),
        'acquisition':'Screenshot of the visible editor preview, not a native generated image download',
        'nativeDownloadObtained':False,'nativeDimensionsVerified':False,
        'rejectionReason':'Still substantially front-facing rather than a clear southwest turn; hook/cane and costume details are redrawn. Does not pass direction and identity gate.'
    })
log={'author':'Shen Hanyang','date':'2026-11-09','status':'calibration_failed_no_direction_accepted',
     'newImageCount':2,'newVideoCount':0,'runtimeAssetsChanged':False,'attempts':attempts,
     'budget':{'lastRecordedBalanceUSD':4.26540749,'lastRecordedBalanceSource':'Previous movement revision balance reading; not a fresh pre-calibration reading',
               'endBalanceUSD':4.12958949,'endBalanceSource':'Visible PAYG page total balance',
               'differenceFromLastRecordUSD':0.135818,'individualChargesVerified':False,
               'topUp':False,'subscriptionAdded':False,'modelUpgraded':False},
     'nextStep':'The selected image editor did not produce a qualified SW direction while preserving identity. No action videos or production replacement were made. Continue from actual legacy source; do not batch-expand these failed samples.'}
write(HERE/'generation-log.json',log)
source['status']='source_verified_direction_calibration_failed_no_sample_accepted'
source['calibrationLog']='generation-log.json'
write(HERE/'identity-source.json',source)
feedback=read(HERE/'feedback.json')
feedback.update(newDirectionImageCount=2,newVideoGenerationCount=0,
                calibrationStatus=log['status'],calibrationLog='identity_correction_2026_11_09/generation-log.json')
write(HERE/'feedback.json',feedback)

rootManifest=HERE.parent/'manifest.json'
manifest=read(rootManifest)
manifest['latestIdentityFeedback']=feedback
manifest['identityCorrection']={
    'status':'identity_rejected_calibration_failed_no_replacement_ready',
    'source':'identity_correction_2026_11_09/identity-source.json',
    'generationLog':'identity_correction_2026_11_09/generation-log.json',
    'evidence':EV.relative_to(PROJECT).as_posix()+'/README.md',
    'newImageCount':2,'newVideoCount':0,'runtimeAssetsChanged':False}
manifest['budget'].update(verifiedBalance=4.12958949,currentBalanceVerified=True,
                           verifiedBalanceIsHistorical=False,identityCorrectionBalanceDifference=0.135818)
write(rootManifest,manifest)
revisionManifest=HERE.parent/'revision_2026_11_09/revision-manifest.json'
revision=read(revisionManifest)
revision['latestUserFeedback']=feedback
revision['identityCalibrationStatus']=log['status']
write(revisionManifest,revision)
for attempt in revision['attempts']:
    if attempt['status'] not in ('user_rejected_identity_pending_correction',
                                 'technical_candidate_identity_recheck_required'):
        continue
    generationPath=HERE.parent/'revision_2026_11_09'/attempt['record']
    generation=read(generationPath)
    generation.setdefault('statusBeforeIdentityFeedback',generation['status'])
    generation['status']=attempt['status']
    generation['latestIdentityFeedback']='User rejected the protagonist identity; see identity_correction_2026_11_09/feedback.json. Technical import is not art acceptance.'
    write(generationPath,generation)

report=EV/'README.md'
text=report.read_text(encoding='utf-8')
marker='## 本次定帧校准结果'
if marker not in text:
    text+='''
## 本次定帧校准结果

只试了两张单帧，沿用ZenMux图片页原选Nano Banana 2模型，设置1K／PNG；每次均从真正旧原图重新编辑，未以第一次结果继续重绘。两次服装比上一批接近，但仍主要正面，未得到明确SW朝向，钩杖也被重绘，均内部判为不合格。**没有制作新动作视频，没有把这些小样接入正式资源，人物修正尚未完成。**

- [第一次网页原貌](direction-attempt-1-ui.png)、[可见画布截图](direction-attempt-1-visible.png)。
- [第二次可见预览截图](direction-attempt-2-ui.png)。截图不是原生生成文件，下载未取得，不虚构原图规格或哈希。
- [全部六条新动作与真正旧前／侧／背面的等高接触表](all-six-equal-height.png)、[测量](all-six-measurements.json)。只有实际姿势的bbox测量，不把首帧高度差直接当同一姿势的体积误差。

当前余额实查$4.12958949；相对上次记录$4.26540749差额$0.135818，两张图的逐项收费未核实，未充值或升级模型。已停止用不合格定帧扩展视频。

当前缺口是选定图片编辑器尚未同时保住原人物并完成所需转向。继续制作应从本目录可追溯的真正旧主角出发，不沿用失真的SW／SE参考，不以放大或换色代替人物修复。
'''
    report.write_text(text,encoding='utf-8')
print(json.dumps({'status':log['status'],'endBalanceUSD':4.12958949,'newImages':2,'newVideos':0,'runtimeChanged':False}))
