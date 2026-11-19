"""Download an observed native video result, never substitute a screenshot. Shen Hanyang."""
from pathlib import Path
import argparse,hashlib,json,urllib.request
p=argparse.ArgumentParser();p.add_argument('action',choices=['run','dash']);p.add_argument('url');p.add_argument('--attempt',type=int,default=1);a=p.parse_args()
HERE=Path(__file__).resolve().parent;OUT=HERE/f'results/{a.action}-ne/attempt-{a.attempt}';OUT.mkdir(parents=True,exist_ok=True)
dest=OUT/'source.mp4'
if not dest.exists():
    with urllib.request.urlopen(a.url,timeout=25) as response:dest.write_bytes(response.read())
ref=HERE/f'results/direction-ne/attempt-{min(a.attempt,2)}/video-reference-white.png'
record=dict(author='Shen Hanyang',kind='animation',model='MiniMax H3 Highspeed via ZenMux',settings='1:1, 768P, 4 seconds',sourceURL=a.url,sourceSha256=hashlib.sha256(dest.read_bytes()).hexdigest(),reference=ref.relative_to(HERE).as_posix(),referenceSha256=hashlib.sha256(ref.read_bytes()).hexdigest(),referenceNote='New GPT-Image-2 direction reference uploaded with file chooser for run; restored via Edit on that run for dash.',prompt=f'{a.action}-ne-prompt.txt',sourceReplacement=True,motionNote='Same run/compact low dash style; new generated performance, not original source frame order.',productionIntegrated=False,userApproved=False)
if a.action=='dash' and a.attempt==2:
    record.update(prompt='dash-ne-attempt-2-actual-prompt.txt',status='rejected_continuous_run',rejection='Editor restored run prompt asynchronously after fill; actual prompt concatenated dash and run. Output is continuous running, not accepted as a dash.')
if a.action=='dash' and a.attempt==3:
    record['referenceNote']='Direction-ne attempt-2 reference uploaded directly to the blank composer; exact dash-only prompt checked before submission.'
(OUT/'generation.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(json.dumps(record))
