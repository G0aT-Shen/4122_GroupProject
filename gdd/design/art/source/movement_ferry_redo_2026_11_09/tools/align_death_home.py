"""Fixed whole-clip registration of C10 to the original C01 opening. No frame replacement."""
from pathlib import Path
import json, subprocess
import numpy as np
from PIL import Image, ImageDraw

root=Path.cwd()
prod=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
source=prod/'results/31-C10/attempt-1'
reference=prod/'references/31-end-match-25-start.png'
size=(640,360)
im=Image.open(source/'frames/0089.png').convert('RGB').resize(size,Image.Resampling.BICUBIC)
target=np.asarray(Image.open(reference).convert('RGB').resize(size,Image.Resampling.BICUBIC),dtype=float).mean(axis=2)
# Register stable masonry, excluding the animated water, flames and the character.
mask=np.zeros(target.shape,dtype=bool)
mask[15:300,20:620]=True
mask[60:285,220:415]=False
mask[75:205,105:180]=False
mask[220:350,465:555]=False
def transform(params):
    sx,sy,dx,dy=params
    return im.transform(size,Image.Transform.AFFINE,(1/sx,0,-dx/sx,0,1/sy,-dy/sy),Image.Resampling.BICUBIC)
def score(params):
    arr=np.asarray(transform(params),dtype=float).mean(axis=2)
    return float(np.abs(arr-target)[mask].mean())
params=[1.,1.,0.,0.]; initial=score(params)
for scale_step,shift_step in [(0.01,2.),(.005,1.),(.0025,.5),(.00125,.25)]:
    for iteration in range(12):
        current=score(params); best=(current,params)
        for n,step in enumerate([scale_step,scale_step,shift_step,shift_step]):
            for sign in [-1,1]:
                candidate=params.copy();candidate[n]+=sign*step
                value=score(candidate)
                if value<best[0]:best=(value,candidate)
        if best[0]>=current:break
        params=best[1]
sx,sy,dx,dy=params
width=round(1280*sx/2)*2;height=round(720*sy/2)*2
dx=round(dx*2);dy=round(dy*2)
# The fitted clip is slightly larger than the destination, so crop a fixed viewport.
assert width>=1280 and height>=720 and dx<=0 and dy<=0,(params,width,height,dx,dy)
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
dest=root/'Assets/_Project/Resources/MovementFerry/Movies/c10_death_home.mp4'
vf=f'scale={width}:{height}:flags=bicubic,crop=1280:720:{-dx}:{-dy}'
subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',str(source/'source.mp4'),'-vf',vf,'-an','-c:v','libx264','-crf','17','-preset','fast','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-movflags','+faststart',str(dest)],check=True)
record=dict(method='One fixed scale and crop applied to every original C10 frame; no replaced or frozen tail.',source=str((source/'source.mp4').relative_to(root)),target=str(reference.relative_to(root)),output=str(dest.relative_to(root)),fitParameters=params,ffmpegFilter=vf,backgroundMeanAbsoluteErrorBefore=initial,backgroundMeanAbsoluteErrorAfter=score(params),limitations='Generated pose and local texture differences remain; a global affine transform cannot remove them.')
(source/'runtime-registration.json').write_text(json.dumps(record,indent=2)+'\n')
out=Image.new('RGB',(1920,384),(20,29,37));draw=ImageDraw.Draw(out)
for n,(label,picture) in enumerate([('C10 tail before',im),('C10 tail fixed registration',transform(params)),('C01 original first frame',Image.open(reference).resize(size))]):
    out.paste(picture,(n*640,24));draw.text((n*640+5,5),label,fill='white')
out.save(root/'docs/evidence/current/movement-ferry-redo-2026-11-09/death-home-registration.jpg',quality=95)
print(json.dumps(record,indent=2))
