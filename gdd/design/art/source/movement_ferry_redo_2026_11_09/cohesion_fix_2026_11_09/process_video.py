"""Full decode and fixed legacy-scale registration, without runtime writes. Shen Hanyang."""
from pathlib import Path
import argparse, hashlib, json, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

p=argparse.ArgumentParser()
p.add_argument('name');p.add_argument('--attempt',type=int,default=1)
p.add_argument('--anchor-frame',type=int,default=0)
p.add_argument('--select',default='')
a=p.parse_args()
here=Path(__file__).resolve().parent;root=here.parents[5]
folder=here/'results'/a.name/f'attempt-{a.attempt}'
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
frames=folder/'frames';frames.mkdir(exist_ok=True)
subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',str(folder/'source.mp4'),'-start_number','0',str(frames/'%04d.png')],check=True)
keyed=[];stats=[]
for path in sorted(frames.glob('*.png')):
    rgb=np.array(Image.open(path).convert('RGB'))
    border=np.median(np.concatenate([rgb[0],rgb[-1],rgb[:,0],rgb[:,-1]]),axis=0)
    if np.min(border)<210:
        raise RuntimeError(f'Unexpected nonwhite background in {path}: {border}; inspect before proceeding')
    bg=np.min(rgb,axis=2)>210
    alpha=np.where(bg,0,255).astype('uint8')
    row=int(np.argmax(np.count_nonzero(alpha,axis=1)));cols=np.flatnonzero(alpha[row])
    component=Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3))
    ImageDraw.floodfill(component,(int(cols[len(cols)//2]),row),128)
    removed=(np.array(component)!=128)&(alpha>0)
    alpha[removed]=0;rgb[alpha==0]=0
    im=Image.fromarray(np.dstack([rgb,alpha]));keyed.append(im)
    stats.append({'sourceFrame':int(path.stem),'sourceBbox':list(im.getbbox()),'discardedPixels':int(removed.sum())})
im=keyed[a.anchor_frame];bbox=im.getbbox();height=bbox[3]-bbox[1]
footmask=np.array(im)[:,:,3]>0
footmask[:bbox[3]-max(4,int(height*.09)),:]=False
yy,xx=np.where(footmask);anchor=(float(np.median(xx)),float(bbox[3]-1))
scale=116/height
out=folder/'normalized';out.mkdir(exist_ok=True)
for i,im in enumerate(keyed):
    scaled=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160))
    canvas.alpha_composite(scaled,(round(128-anchor[0]*scale),round(132-anchor[1]*scale)))
    canvas.save(out/f'{i:04d}.png')
    stats[i]['normalizedBbox']=list(canvas.getbbox())
    stats[i]['opaquePixels']=int(np.count_nonzero(np.array(canvas)[:,:,3]))
selected=[int(x) for x in a.select.split(',') if x]
indices=selected or list(range(0,len(keyed),3))
sheet=Image.new('RGB',(6*256,((len(indices)+5)//6)*180),(24,34,43));d=ImageDraw.Draw(sheet)
for j,i in enumerate(indices):
    sprite=Image.open(out/f'{i:04d}.png');x=j%6*256;y=j//6*180
    sheet.paste(sprite,(x,y+20),sprite);d.text((x+8,y+3),f'{a.name} {i}',fill='white')
sheet.save(folder/('selected.png' if selected else 'overview.png'))
# Every frame remains available at the same native scale for temporal inspection.
for start in range(0,len(keyed),30):
    sheet=Image.new('RGB',(6*256,5*180),(24,34,43));d=ImageDraw.Draw(sheet)
    for j,i in enumerate(range(start,min(start+30,len(keyed)))):
        sprite=Image.open(out/f'{i:04d}.png');x=j%6*256;y=j//6*180
        sheet.paste(sprite,(x,y+20),sprite);d.text((x+8,y+3),str(i),fill='white')
    sheet.save(folder/f'contact-{start:04d}.png')
record={'author':'Shen Hanyang','sourceSha256':hashlib.sha256((folder/'source.mp4').read_bytes()).hexdigest(),
 'nativeFrameCount':len(keyed),'anchorFrame':a.anchor_frame,'sourceAnchor':anchor,
 'sourceBbox':bbox,'targetStandingHeight':116,'fixedScale':scale,
 'registration':'single transform for the entire video; no per-frame recenter or scaling',
 'frameSize':[256,160],'pixelsPerUnit':48,'pivotFromBottom':[128,28],
 'selectedSourceFrames':selected,'frames':stats,'productionIntegrated':False}
(folder/'processing.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in record.items() if k!='frames'}))
