"""Choose a full repeating gait without per-frame registration. Shen Hanyang."""
from pathlib import Path
import json
import numpy as np
from PIL import Image
HERE=Path(__file__).resolve().parent
folder=HERE/'results/run-ne/attempt-2';images=[Image.open(p).convert('RGBA') for p in sorted((folder/'normalized').glob('*.png'))]
arrays=[np.array(im).astype(float) for im in images];rank=[]
for start in range(28,65):
    for period in range(12,23):
        if start+period+2>=len(images):continue
        errors=[]
        for j in range(3):
            a,b=arrays[start+j],arrays[start+period+j];m=(a[:,:,3]>0)|(b[:,:,3]>0);errors.append(float(np.abs(a-b)[m].mean()))
        rank.append((float(np.mean(errors)),start,period))
rank.sort();score,start,period=rank[0];selected=list(range(start,start+period))
(folder/'loop-ranking.json').write_text(json.dumps(rank[:30],indent=2)+'\n')
spec=json.loads((folder/'processing.json').read_text());spec.update(selectedSourceFrames=selected,loopSeamError=score,fps=24);(folder/'processing.json').write_text(json.dumps(spec,indent=2)+'\n')
print(dict(runFrames=selected,seam=score))
