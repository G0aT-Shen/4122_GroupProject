"""Acquire an observed native production result, preserving the source. Shen Hanyang."""
from pathlib import Path
import hashlib,json,urllib.request
HERE=Path(__file__).resolve().parent;OUT=HERE/'results/run-nw/attempt-1';OUT.mkdir(parents=True,exist_ok=True)
URL='https://video-product.cdn.minimax.io/h3-768p/2026/11/09/style1/461415411569038-1-8aa6d142f9beb27e_aigc.mp4'
dest=OUT/'source.mp4'
if not dest.exists():
    with urllib.request.urlopen(URL,timeout=25) as response: dest.write_bytes(response.read())
record=dict(author='Shen Hanyang',kind='animation',model='MiniMax H3 Highspeed',settings='1:1, 768P, 4 seconds',actualDuration=3.75,nativeSize=[768,768],
 sourceURL=URL,sourceSha256=hashlib.sha256(dest.read_bytes()).hexdigest(),reference='../identity_correction_2026_11_09/results/direction-nw/attempt-1/video-reference-white.png',
 referenceNote='Existing NW reference restored through Edit on the prior NW dash; no new direction image submitted.',prompt='run-nw-prompt.txt',productionIntegrated=False,userApproved=False)
(OUT/'generation.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(record))
