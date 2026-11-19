"""Fixed cohort registration and material colour; never writes Assets. Shen Hanyang."""
from pathlib import Path
import hashlib,json,re
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from palette import fit,apply
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[5];BASE=HERE.parent;OLD=BASE/'identity_correction_2026_11_09'
RES=ROOT/'Assets/_Project/Resources';SNAP=HERE/'before-runtime';OUT=HERE/'candidates';EVIDENCE=ROOT/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)
def legacy(name):
    f=RES/'CA01VideoTrial'/(name+'.png');im=Image.open(f).convert('RGBA')
    blocks=re.findall(r'      name: ([^\n]+)\n      rect:\n        serializedVersion: \d+\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)',Path(str(f)+'.meta').read_text())
    return [im.crop((int(x),im.height-int(y)-int(h),int(x)+int(w),im.height-int(y))) for n,x,y,w,h in sorted(blocks)]
def targets(direction):
    face='b' if direction in ('n','ne','nw') else 'f' if direction in ('s','sw') else 's'
    return [legacy('walk_'+face)[0]]
def fixed_size(im,scale):
    if scale==1:return im.copy()
    s=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160));canvas.alpha_composite(s,(round(128-128*scale),round(132-132*scale)));return canvas
def key(raw):
    rgb=np.array(raw.convert('RGB'));r,g,b=[rgb[:,:,i].astype(float) for i in range(3)]
    border=np.median(np.concatenate([rgb[0],rgb[-1],rgb[:,0],rgb[:,-1]]),axis=0)
    magenta=(r>140)&(r-g>75)&(b-g>30)
    if min(border)>210:bg=rgb.min(2)>210
    elif border[1]>border[0]+50:bg=(g>100)&(g-r>50)&(g-b>30)
    else:bg=magenta
    a=np.where(bg,0,255).astype('uint8');rgb[bg]=0
    spill=(r-g>30)&(b-g>8)&~bg;rgb[:,:,0][spill]=np.minimum(rgb[:,:,0][spill],rgb[:,:,1][spill]+12)
    return Image.fromarray(np.dstack([rgb,a]))
def direct_ne(name):
    folder=HERE/('results/run-ne/attempt-2' if name=='run_ne' else 'results/dash-ne/attempt-3')
    spec=json.loads((folder/'processing.json').read_text());indices=spec['selectedSourceFrames']
    def frame(i):return Image.open(folder/'normalized'/f'{i:04d}.png').convert('RGBA')
    return [frame(i) for i in indices],[frame(i) for i in range(3)],indices
def nw_loop():
    folder=HERE/'results/run-nw/attempt-1/normalized'
    imgs=[Image.open(p).convert('RGBA') for p in sorted(folder.glob('*.png'))]
    data=[np.array(im).astype(float) for im in imgs];rank=[]
    for start in range(28,65):
        for period in range(12,23):
            if start+period+2>=len(imgs):continue
            errors=[]
            for j in range(3):
                a,b=data[start+j],data[start+period+j];m=(a[:,:,3]>0)|(b[:,:,3]>0)
                errors.append(float(np.abs(a-b)[m].mean()))
            rank.append((float(np.mean(errors)),start,period))
    rank.sort();(HERE/'results/run-nw/attempt-1/loop-ranking.json').write_text(json.dumps(rank[:30],indent=2)+'\n')
    # Pick the strongest phase match; all candidate source frames remain recorded.
    score,start,period=rank[0];indices=list(range(start,start+period))
    return [imgs[i] for i in indices],imgs[:3],indices,score
manifest=json.loads((SNAP/'MovementFerry/movement-manifest.json').read_text());mfs={};sources={};anchors={}
for clip in manifest['clips']:
    name=clip['action']+'_'+clip['direction']
    if name in ('run_ne','dash_ne'):
        frames,base,indices=direct_ne(name);mode='new-legacy-derived-textured-native-video-fixed-registration'
    else:
        frames=[Image.open(p).convert('RGBA') for p in sorted((SNAP/clip['resource']).glob('*.png'))]
        folder=ROOT/clip['source'];proc=json.loads((folder/'processing.json').read_text());indices=proc['selectedSourceFrames']
        base=[Image.open(folder/'normalized'/f'{i:04d}.png').convert('RGBA') for i in range(3)];mode='original-native-frame-scale'
    mfs[name]=frames;anchors[name]=base
    source=(HERE/('results/run-ne/attempt-2' if name=='run_ne' else 'results/dash-ne/attempt-3')).relative_to(ROOT).as_posix() if name.endswith('_ne') else clip['source']
    sources[name]=dict(sourceFrames=indices,source=source,scale=1,processing=mode,sourceReplaced=name.endswith('_ne'))
frames,base,indices,seam=nw_loop();mfs['run_nw']=frames;anchors['run_nw']=base
sources['run_nw']=dict(sourceFrames=indices,source=(HERE/'results/run-nw/attempt-1').relative_to(ROOT).as_posix(),scale=1,processing='new-native-video-fixed-registration',loopSeamError=seam)
transforms={name:fit(frames,targets(name.split('_')[1])) for name,frames in anchors.items()}
for name,transform in transforms.items():
    if not name.endswith('_ne'):
        # Existing corrected brass anatomy already matches the old protagonist closely.
        # Avoid over-brightening it while correcting the cloth's separate colour drift.
        transform['warm']['rgbDelta']=(np.array(transform['warm']['rgbDelta'])*.35).tolist()
palette_source=Image.new('RGB',(256*3,160),(0,0,0))
for i,f in enumerate(('f','s','b')):
    im=legacy('walk_'+f)[0];palette_source.paste(im,(i*256,0),im)
legacy_palette=palette_source.quantize(colors=256,method=Image.Quantize.MEDIANCUT)
record={}
for name,frames in mfs.items():
    direction=name.split('_')[1];out=OUT/'MovementFerry'/name;out.mkdir(parents=True,exist_ok=True)
    processed=[]
    for i,im in enumerate(frames):
        im=apply(im,transforms[name])
        im.save(out/f'frame_{i:04d}.png');processed.append(im)
    for obsolete in out.glob('frame_*.png'):
        if int(obsolete.stem.split('_')[-1])>=len(processed):obsolete.unlink()
    record['MovementFerry/'+name]=dict(**sources[name],count=len(processed),colourTransform=transforms[name],fixedFoot=[128,132],frameSize=[256,160],fps=24 if name.startswith('run') else len(frames)/.21)
ap=json.loads((SNAP/'ActionPack04/manifest.json').read_text());ap_transforms={}
for clip in ap['clips']:
    base=[Image.open(p).convert('RGBA') for p in sorted((SNAP/clip['resource']).glob('*.png'))[:3]]
    ap_transforms[clip['resource']]=fit(base,targets(clip['direction']))
for clip in ap['clips']:
    resource=clip['resource'];out=OUT/resource;out.mkdir(parents=True,exist_ok=True);files=sorted((SNAP/resource).glob('*.png'))
    for i,path in enumerate(files):
        im=apply(fixed_size(Image.open(path).convert('RGBA'),116/128),ap_transforms[resource]);im.save(out/path.name)
    record[resource]=dict(source='before-runtime/'+resource,count=len(files),scale=116/128,colourTransform=ap_transforms[resource],fixedFoot=[128,132],frameSize=[256,160],motionUnchanged=True)
(HERE/'candidate-manifest.json').write_text(json.dumps(dict(author='Shen Hanyang',status='staged_not_integrated',userApproved=False,clips=record),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
# Representative comparisons include the same old baseline, before, and candidate at native scale.
names=['run_ne','dash_ne','run_sw','dash_sw','run_se','dash_se','run_nw','dash_nw']
sheet=Image.new('RGB',(256*6,200*len(names)),(24,34,43));draw=ImageDraw.Draw(sheet)
for r,name in enumerate(names):
    d=name.split('_')[1];newfiles=[OUT/'MovementFerry'/name/f'frame_{i:04d}.png' for i in range(record['MovementFerry/'+name]['count'])];new=[Image.open(p).convert('RGBA') for p in newfiles]
    oldfiles=sorted((SNAP/'MovementFerry'/name).glob('*.png'));old=Image.open(oldfiles[0]).convert('RGBA') if oldfiles else legacy('run_b')[0]
    items=[('旧主角',targets(d)[0]),('修前0',old),('修后0',new[0]),('修后1/4',new[len(new)//4]),('修后中',new[len(new)//2]),('修后末',new[-1])]
    for c,(label,im) in enumerate(items):
        x=c*256;y=r*200;draw.text((x+6,y+4),f'{name} | {label}',font=FONT,fill='white');sheet.paste(im,(x,y+25),im);draw.line((x,y+157,x+255,y+157),fill=(75,90,95))
sheet.save(EVIDENCE/'candidate-movement-native.png')
sheet=Image.new('RGB',(4*384,2*500),(24,34,43));draw=ImageDraw.Draw(sheet)
for c,(family,name) in enumerate([('CA01VideoTrial','walk_b'),('MovementFerry','run_ne'),('CA01VideoTrial','walk_f'),('MovementFerry','run_sw')]):
    for r in (0,1):
        im=legacy(name)[0] if family=='CA01VideoTrial' else Image.open((OUT if r else SNAP)/family/name/'frame_0000.png').convert('RGBA')
        crop=im.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST)
        sheet.paste(crop,(c*384,r*500+35),crop);draw.text((c*384+7,r*500+6),f'{name} '+('修后' if r else '修前'),font=FONT,fill='white')
sheet.save(EVIDENCE/'candidate-ne-sw-detail.png')
print(json.dumps(dict(clips=len(record),nwFrames=len(mfs['run_nw']),nwSource=indices,nwSeamError=seam,staged=True),ensure_ascii=False))
