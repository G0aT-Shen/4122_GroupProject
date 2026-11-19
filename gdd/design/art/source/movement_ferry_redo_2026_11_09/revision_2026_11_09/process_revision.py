"""Full decode, connected border key, fixed registration and review. Shen Hanyang."""
from pathlib import Path
import argparse, hashlib, json, shutil, subprocess
import numpy as np
from PIL import Image, ImageDraw

p=argparse.ArgumentParser();p.add_argument('name');p.add_argument('--anchor-frame',type=int,default=0)
p.add_argument('--select',default='');p.add_argument('--fps',type=float,default=24)
p.add_argument('--attempt',default='1')
a=p.parse_args();root=Path.cwd();revision=Path(__file__).resolve().parent
attempt=revision/'results'/a.name/f'attempt-{a.attempt}';action,direction=a.name.split('-')
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
frames=attempt/'frames';frames.mkdir(exist_ok=True)
subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',str(attempt/'source.mp4'),'-start_number','0',str(frames/'%04d.png')],check=True)
keyed=[];backgrounds=[]
for path in sorted(frames.glob('*.png')):
    rgb=np.array(Image.open(path).convert('RGB'));r,g,b=[rgb[:,:,i].astype(float) for i in range(3)]
    magenta=(r>140)&(r-g>75)&(b-g>30)
    green=(g>100)&(g-r>50)&(g-b>30)
    border=np.median(np.concatenate([rgb[0],rgb[-1],rgb[:,0],rgb[:,-1]]),axis=0)
    # The model occasionally replaces the plate with black. Remove only the connected
    # outside region; dark clothes enclosed by the silhouette remain opaque.
    if max(border)<70:
        distance=np.max(np.abs(rgb.astype(float)-border),axis=2)
        eligible=(distance<25)|magenta
        flood=Image.fromarray(np.where(eligible,255,0).astype('uint8')).copy()
        ImageDraw.floodfill(flood,(0,0),128)
        bg=(np.array(flood)==128)|magenta
        method='border-connected-dark-plate'
    elif border[1]>border[0]+50 and border[1]>border[2]+30:
        bg=green;method='green-model-substituted-plate'
    elif min(border)>210:
        bg=np.min(rgb,axis=2)>195;method='white-model-substituted-plate'
    else: bg=magenta;method='magenta'
    alpha=np.where(bg,0,255).astype('uint8');rgb[bg]=0
    spill=(r-g>30)&(b-g>8)&~bg
    rgb[:,:,0][spill]=np.minimum(rgb[:,:,0][spill],rgb[:,:,1][spill]+12)
    greenSpill=(g-r>20)&(g-b>15)&~bg
    rgb[:,:,1][greenSpill]=np.minimum(rgb[:,:,1][greenSpill],np.maximum(rgb[:,:,0][greenSpill],rgb[:,:,2][greenSpill])+8)
    keyed.append(Image.fromarray(np.dstack([rgb,alpha])));backgrounds.append(method)
bbox=keyed[a.anchor_frame].getbbox();scale=100/(bbox[3]-bbox[1]);anchor=((bbox[0]+bbox[2])/2,bbox[3]-10)
normalized=attempt/'normalized';normalized.mkdir(exist_ok=True);stats=[]
for i,im in enumerate(keyed):
    canvas=Image.new('RGBA',(256,160));scaled=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
    canvas.alpha_composite(scaled,(round(128-anchor[0]*scale),round(132-anchor[1]*scale)))
    canvas.save(normalized/f'{i:04d}.png');stats.append({'frame':i,'bbox':canvas.getbbox(),'pixels':int(np.count_nonzero(np.asarray(canvas)[:,:,3])),'key':backgrounds[i]})
selected=[int(x) for x in a.select.split(',') if x]
indices=selected if selected else np.linspace(0,len(keyed)-1,24).round().astype(int).tolist()
cols=6;rows=(len(indices)+cols-1)//cols
sheet=Image.new('RGB',(cols*256,rows*181),(24,34,43));d=ImageDraw.Draw(sheet)
for j,i in enumerate(indices):
    im=Image.open(normalized/f'{i:04d}.png');x=j%cols*256;y=j//cols*181
    sheet.paste(im,(x,y+20),im);d.text((x+5,y+3),f'{a.name} native {i}',fill='white')
sheet.save(attempt/('selected.jpg' if selected else 'review.jpg'),quality=94)
record={'author':'Shen Hanyang','sourceSha256':hashlib.sha256((attempt/'source.mp4').read_bytes()).hexdigest(),'nativeFrameCount':len(keyed),
 'anchorFrame':a.anchor_frame,'sourceBbox':bbox,'fixedScale':scale,'sourceAnchor':anchor,'selectedSourceFrames':selected,
 'frameSize':[256,160],'pixelsPerUnit':48,'targetPivot':[.5,.175],'synthesizedPoses':False,'frames':stats}
(attempt/'processing.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
if selected:
    resource=root/f'Assets/_Project/Resources/MovementFerry/{action}_{direction}';resource.mkdir(exist_ok=True)
    removed=revision/'removed-extra-frames'/f'{action}_{direction}';removed.mkdir(parents=True,exist_ok=True)
    for old in resource.glob('frame_*.png'):
        if int(old.stem.split('_')[-1])>=len(selected):
            shutil.move(str(old),str(removed/old.name))
            meta=Path(str(old)+'.meta')
            if meta.exists():shutil.move(str(meta),str(removed/meta.name))
    for j,i in enumerate(selected):shutil.copy2(normalized/f'{i:04d}.png',resource/f'frame_{j:04d}.png')
    mp=resource.parent/'movement-manifest.json';manifest=json.loads(mp.read_text(encoding='utf-8'))
    manifest['clips']=[c for c in manifest['clips'] if (c['action'],c['direction'])!=(action,direction)]
    manifest['clips'].append({'action':action,'direction':direction,'resource':f'MovementFerry/{action}_{direction}',
        'source':str(attempt.relative_to(root)).replace('\\','/'),'count':len(selected),'fps':len(selected)/.21 if action=='dash' else a.fps,'loop':action!='dash'})
    mp.write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in record.items() if k!='frames'}))
