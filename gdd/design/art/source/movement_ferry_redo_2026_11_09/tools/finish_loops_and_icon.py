from pathlib import Path
import json, shutil
import numpy as np
from PIL import Image
root=Path.cwd(); prod=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
manifest_path=root/'Assets/_Project/Resources/MovementFerry/movement-manifest.json'
manifest=json.loads(manifest_path.read_text())
for name,direction in [('14-H-run-sw','sw'),('15-H-run-s','s'),('16-H-run-se','se')]:
    attempt=prod/'results'/name/'attempt-1'
    frames=[np.array(Image.open(p)).astype(np.float32) for p in sorted((attempt/'normalized').glob('*.png'))]
    # Compare matching phases after the initial idle; retain at least 16 native frames.
    best=min((float(np.abs(frames[a][60:]-frames[a+period][60:]).mean()),a,period)
             for a in range(12,48) for period in range(16,29) if a+period<80)
    error,start,period=best; selected=list(range(start,start+period))
    dest=root/f'Assets/_Project/Resources/MovementFerry/run_{direction}';dest.mkdir(exist_ok=True)
    for j,i in enumerate(selected): shutil.copy2(attempt/'normalized'/f'{i:04d}.png',dest/f'frame_{j:04d}.png')
    metadata=json.loads((attempt/'processing.json').read_text());metadata.update(selectedSourceFrames=selected,loopSeamMeanChannelError=error)
    (attempt/'processing.json').write_text(json.dumps(metadata,indent=2)+'\n')
    manifest['clips']=[c for c in manifest['clips'] if (c['action'],c['direction'])!=('run',direction)]
    manifest['clips'].append(dict(action='run',direction=direction,resource=f'MovementFerry/run_{direction}',source=str(attempt.relative_to(root)).replace('\\','/'),count=period,fps=24,loop=True))
    print(name,dict(start=start,count=period,seamError=error))
manifest_path.write_text(json.dumps(manifest,indent=2)+'\n')
attempt=prod/'results/36-T01/attempt-1'; selected=list(range(8,44,3)); dest=root/'Assets/_Project/Resources/MovementFerry/exit_icon';dest.mkdir(exist_ok=True)
for j,i in enumerate(selected):
    rgb=np.array(Image.open(attempt/'frames'/f'{i:04d}.png').convert('RGB'))
    r,g,b=[rgb[:,:,k].astype(float) for k in range(3)]
    bg=(r>140)&((r-g)>75)&((b-g)>30)
    alpha=np.where(bg,0,255).astype(np.uint8); rgb[bg]=0
    im=Image.fromarray(np.dstack((rgb,alpha)))
    # Fixed crop across the source: no per-frame scaling or silhouette replacement.
    im=im.crop((140,290,630,500)).resize((204,87),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160));canvas.alpha_composite(im,(26,36));canvas.save(dest/f'frame_{j:04d}.png')
(attempt/'processing.json').write_text(json.dumps(dict(selectedSourceFrames=selected,fixedCrop=[140,290,630,500],frameSize=[256,160],fps=48,independentIcon=True),indent=2)+'\n')
