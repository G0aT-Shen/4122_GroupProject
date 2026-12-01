"""Verify preserved actor alpha/windup frames and the authored hazard bounds."""
import json
from pathlib import Path
import numpy as np
import cv2
from PIL import Image
from prepare_pixelfx import ROOT,RES,read,write

source=ROOT/'gdd/design/art/source/pixelfx_registration'
failures=[]; checked=0; windups=0
for original in sorted(source.rglob('*.png')):
    rel=original.relative_to(source); group,key,filename=rel.parts
    if key.startswith('gaze_'): continue
    manifest=read(RES/group/'clips.json')
    clip=next(c for c in manifest['clips'] if c.get('key',c.get('attack','')+'_'+c.get('direction',''))==key)
    windup=clip.get('windupFrames',clip.get('parts',[{'frames':0}])[0]['frames'])
    index=int(original.stem.split('_')[-1]); output=RES/rel
    before=np.array(Image.open(original).convert('RGBA')); after=np.array(Image.open(output).convert('RGBA'))
    body = before[:,:,3] != 0
    if not np.array_equal(before[body,3],after[body,3]): failures.append(str(rel)+': actor coverage changed')
    changed=np.any(before!=after,axis=2)
    permitted=(before[:,:,1]>180)&(before[:,:,2]>155)&(before[:,:,3]>8)
    count, labels, stats, _ = cv2.connectedComponentsWithStats(permitted.astype(np.uint8), 8)
    trails = np.zeros(permitted.shape, bool)
    for k in range(1, count):
        x, y, w, h, area = stats[k]
        if area >= 100 and max(w,h) >= 40: trails |= labels == k
    distance = cv2.distanceTransform((~trails).astype(np.uint8), cv2.DIST_L2, 5)
    permitted = trails | (~body & (distance <= 6.01))
    if np.any(changed&~permitted): failures.append(str(rel)+': changed pixels outside registered trail and rim')
    if index<windup:
        windups+=1
        if original.read_bytes()!=output.read_bytes(): failures.append(str(rel)+': windup differs from input')
    checked+=1

heights=[]
for p in sorted((RES/'BishopP2Attacks/fx_tide').glob('*.png')):
    a=np.array(Image.open(p).convert('RGBA'))[:,:,3]
    y,x=np.nonzero(a>=32)
    if len(y):
        world_height=(int(y.max())-int(y.min())+1)*3/204
        heights.append(world_height)
        if world_height>.65+.001: failures.append(str(p)+': water bed exceeds slow rectangle')
report=dict(actorFrames=checked,unchangedWindupFrames=windups,tideMaximumWorldHeight=max(heights),
            failures=failures,passed=not failures)
write(ROOT/'docs/evidence/pixelfx-2026-12-01/registration-verification.json',report)
print(json.dumps(report,ensure_ascii=False))
raise SystemExit(1 if failures else 0)
