"""Record observed generation provenance; no generation or runtime mutation. Shen Hanyang."""
from pathlib import Path
import hashlib,json
from PIL import Image
here=Path(__file__).resolve().parent
if (here/'integration.json').exists():raise RuntimeError('Runtime integration exists; do not reset its verification status with a pre-integration recorder.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
images=[
 ('se',1,'prompts/direction-se-gpt-image-2.txt','references/legacy-hero-front-4x-white.png','f5984996225f9f16769f93474703301d84de05ca374cd5e6d4f8da7fe39a733d','rejected_wrong_facing'),
 ('se',2,'prompts/direction-se-gpt-image-2-attempt-2.txt','references/legacy-hero-side-white.png','7e51f4d5b4c5c48206308f20e0d26e41414b475e80b746a448bcb9db8e1044e9','reference_with_local_torso_correction'),
 ('nw',1,'prompts/direction-nw-gpt-image-2.txt','references/legacy-hero-back-white.png','034cc0ae4ada52a320fd68bdc8de9f1497f28b5f3be90e3b5a2606b14304682e','reference_reviewed_for_video_trial')]
records=[]
for direction,attempt,prompt,reference,digest,status in images:
 folder=here/'results'/('direction-'+direction)/f'attempt-{attempt}';source=folder/'source.png'
 assert sha(source)==digest
 rec=dict(author='Shen Hanyang',kind='direction-reference',direction=direction,attempt=attempt,
  modelDisplayName='GPT-Image-2',uiSettings='1K, PNG selected',actualDimensions=list(Image.open(source).size),
  reference=reference,referenceSha256=sha(here/reference),prompt=prompt,promptSha256=sha(here/prompt),
  source='source.png',nativeSourceURL=f'https://zenmux.ai/api/frontend/public/image/attachment/{digest[:2]}/{digest}.png',
  sourceSha256=digest,nativeDownloadObtained=True,acquisition='Observed native pageAssets attachment bundled from image page',
  status=status,productionIntegrated=False,userApproved=False)
 if (folder/'local-correction.json').exists():rec['localCorrection']='local-correction.json'
 write(folder/'generation.json',rec);records.append(rec)
videos=[
 ('run-sw','sw',3,'461395382563162-1-4a6c0cba0a7b44c1'),
 ('dash-sw','sw',3,'461397099147687-1-0be5bcb54cf3f611'),
 ('run-se','se',2,'461398885445995-1-64df2191aff7d06f'),
 ('dash-se','se',2,'461399881163063-1-12c4c87d34955e27'),
 ('dash-nw','nw',1,'461404523995521-1-7fc7b3d32f9dea1a')]
for name,direction,attempt,identifier in videos:
 folder=here/'results'/name/'attempt-1';proc=json.loads((folder/'processing.json').read_text())
 reference=f'results/direction-{direction}/attempt-{attempt}/video-reference'+('-corrected' if direction!='nw' else '')+'-white.png'
 prompt=f'prompts/{name}-gpt-reference-attempt-1.txt'
 rec=dict(author='Shen Hanyang',kind='animation',name=name,attempt=1,modelDisplayName='MiniMax H3 Highspeed',
  uiSettings='1:1, 768P, 4 seconds',actualDuration=3.75,nativeFrameCount=proc['nativeFrameCount'],nativeSize=[768,768],
  reference=reference,referenceSha256=sha(here/reference),prompt=prompt,promptSha256=sha(here/prompt),
  sourceURL=f'https://video-product.cdn.minimax.io/h3-768p/2026/11/09/style1/{identifier}_aigc.mp4',
  sourceSha256=sha(folder/'source.mp4'),status='full_decode_reviewed_candidate',productionIntegrated=False,userApproved=False)
 write(folder/'generation.json',rec);records.append(rec)
ledger=json.loads((here/'generation-log.json').read_text())
# Keep both failed Nano Banana trials and the third SW image record intact.
ledger['attempts']=[r for r in ledger['attempts'] if r.get('kind')!='animation' and not (r.get('kind')=='direction-reference' and r.get('direction') in ('se','nw'))]+records
ledger.update(status='five_new_videos_full_decoded_awaiting_runtime_integration',newImageCount=6,newVideoCount=5,runtimeAssetsChanged=False)
ledger['nextStep']='Integrate reviewed six replacements including existing NE scale repair; validate in actual GameView. User acceptance remains pending.'
ledger['budget'].update(endBalanceUSD=2.97094649,endBalanceSource='Visible PAYG final balance after five animation trials and six direction-image trials',
 differenceFromLastRecordUSD=round(4.26540749-2.97094649,8),individualChargesVerified=False,topUp=False,subscriptionAdded=False,modelUpgraded=True)
write(here/'generation-log.json',ledger)
print(json.dumps(dict(imageTrials=6,videoTrials=5,balanceUSD=2.97094649)))
