"""One-clip experimental semantic mask propagation. Evidence only. Shen Hanyang."""
from pathlib import Path
import sys,json,hashlib
import numpy as np
from PIL import Image,ImageDraw

ROOT=Path('E:/4122Game/4122_GroupProject')
sys.path.insert(0,str(ROOT/'tmp/cohesion-cv-deps'))
import cv2

OUT=Path(__file__).resolve().parent/'optical-flow-interact-s'
OUT.mkdir(exist_ok=True)
INPUT=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09/candidates/ActionPack04/interact_s'
files=sorted(INPUT.glob('frame_*.png'))
arrays=[np.array(Image.open(p).convert('RGBA')) for p in files]
gray=[cv2.cvtColor(a[:,:,:3],cv2.COLOR_RGB2GRAY) for a in arrays]
H,W=gray[0].shape
grid_x,grid_y=np.meshgrid(np.arange(W,dtype=np.float32),np.arange(H,dtype=np.float32))
polygon=[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)]
mask=np.zeros((H,W),np.uint8);cv2.fillPoly(mask,[np.array(polygon,np.int32)],255)
mask=cv2.erode(mask,np.ones((3,3),np.uint8),iterations=1)
mask[(arrays[0][:,:,3]==0)]=0
initial=mask.copy();masks=[mask.copy()];backflows=[];forwardflows=[];records=[]
basearea=int((mask>0).sum());stop_reason=None
SCALE=3


def flow(a,b):
    aa=cv2.resize(a,None,fx=SCALE,fy=SCALE,interpolation=cv2.INTER_CUBIC)
    bb=cv2.resize(b,None,fx=SCALE,fy=SCALE,interpolation=cv2.INTER_CUBIC)
    aa=cv2.GaussianBlur(aa,(3,3),.65);bb=cv2.GaussianBlur(bb,(3,3),.65)
    f=cv2.calcOpticalFlowFarneback(aa,bb,None,.5,3,25,5,7,1.5,0)
    return cv2.resize(f,(W,H),interpolation=cv2.INTER_AREA)/SCALE


for i in range(1,len(files)):
    f=flow(gray[i-1],gray[i]);b=flow(gray[i],gray[i-1])
    mapx=grid_x+b[:,:,0];mapy=grid_y+b[:,:,1]
    warped=cv2.remap(mask.astype(np.float32)/255,mapx,mapy,cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT)
    fs=cv2.remap(f,mapx,mapy,cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT)
    error=np.linalg.norm(b+fs,axis=2)
    preliminary=warped>.35;inside=arrays[i][:,:,3]>0
    valid=(error<1.0)&inside
    candidate=preliminary&valid
    area=int(candidate.sum());retention=float(candidate.sum()/max(1,preliminary.sum()))
    row={'frame':i,'maskPixels':area,'areaRatio':area/basearea,'fbConsistentFraction':retention,
        'medianFbError':float(np.median(error[preliminary])) if preliminary.any() else None,
        'preliminaryOutsideAlpha':int((preliminary&~inside).sum())}
    records.append(row)
    forwardflows.append(f);backflows.append(b)
    mask=np.where(candidate,255,0).astype('uint8');masks.append(mask.copy())
    if area<basearea*.45 or area>basearea*1.65 or retention<.65:
        stop_reason=f'Frame {i}: area/forward-backward confidence gate failed'
        break
    if i%20==0:print(json.dumps({'flowFrame':i,'maskPixels':area,'fbRetention':retention}),flush=True)

# Back-propagate the last mask through the same flow pair to diagnose accumulated drift.
reverse=masks[-1].astype(np.float32)/255
for f in reversed(forwardflows):
    reverse=cv2.remap(reverse,grid_x+f[:,:,0],grid_y+f[:,:,1],cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT)
reverse=reverse>.35
original=initial>0
roundtrip_iou=float((reverse&original).sum()/max(1,(reverse|original).sum()))

Y=np.array([.2126,.7152,.0722])
ref=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/references/legacy-walk_f-frame-0.png'
target=np.array(Image.open(ref).convert('RGBA'))[66:116,143:158]
tv=target[:,:,:3].astype(float);valid=(target[:,:,3]>0)&(tv[:,:,0]>tv[:,:,2]+12)&(tv[:,:,0]>tv[:,:,1]+2)&(tv@Y>35)
tv=tv[valid];tl=tv@Y
chroma=[]
for l in range(256):
    p=tv[np.abs(tl-l)<max(12,l*.12)]
    if len(p)<3:p=tv
    median=np.median(p,axis=0);chroma.append((median-float(median@Y)).tolist())
chroma=np.array(chroma)
changed=[]
for i,m in enumerate(masks):
    a=arrays[i].copy();v=a[:,:,:3].astype(float);l=v@Y
    # One fixed target chroma curve for every frame; geometry comes only from flow propagation.
    dst=l[:,:,None]+chroma[np.clip(np.rint(l),0,255).astype(int)]
    active=(m>0)&(l>35)&(a[:,:,3]>0)
    result=v*.15+dst*.85
    a[active,:3]=np.clip(np.rint(result[active]),0,255).astype('uint8')
    im=Image.fromarray(a);im.save(OUT/f'frame_{i:04d}.png')
    Image.fromarray(m).save(OUT/f'mask_{i:04d}.png')
    changed.append({'frame':i,'changedPixels':int(np.any(a[:,:,:3]!=arrays[i][:,:,:3],axis=2).sum()),
        'alphaIdentical':bool(np.array_equal(a[:,:,3],arrays[i][:,:,3]))})

sample_indices=sorted(set([0,min(30,len(masks)-1),min(60,len(masks)-1),min(72,len(masks)-1),min(90,len(masks)-1),len(masks)-1]))
board=Image.new('RGB',(1536,len(sample_indices)*500),(31,41,49));draw=ImageDraw.Draw(board)
for row,i in enumerate(sample_indices):
    before=Image.fromarray(arrays[i]);after=Image.open(OUT/f'frame_{i:04d}.png').convert('RGBA')
    mark=arrays[i].copy();mark[masks[i]>0,:3]=[255,60,150]
    for col,(label,im) in enumerate([('before',before),('flow-mask brass trial',after),('propagated mask: pink',Image.fromarray(mark))]):
        crop=im.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST)
        board.paste(crop,(col*512+64,row*500+28),crop);draw.text((col*512+5,row*500+5),f'frame {i} / '+label,fill='white')
board.save(OUT/'flow-trial-contact.png')
record={'author':'Shen Hanyang','experimentOnly':True,'formalAssetsModified':False,
    'cv2Version':cv2.__version__,'cv2Source':'tmp/cohesion-cv-deps isolated package installed by main executor',
    'sourceClip':'cohesion candidates/ActionPack04/interact_s','inputFrames':len(files),'framesProcessed':len(masks),
    'seedPolygon':polygon,'seedErodePixels':1,'initialMaskPixels':basearea,
    'flow':'Farneback on 3x algorithm-only cubic/blur input; native backward warp; 1px forward-backward residual gate',
    'stopReason':stop_reason,'reverseRoundtripIoU':roundtrip_iou,'allAlphaIdentical':all(r['alphaIdentical'] for r in changed),
    'continuousPlaybackWatched':False,'semanticValidityRequiresManualReview':True,
    'targetChromaCurve':chroma.tolist(),'records':records,'changed':changed,
    'limit':'Forward/backward agreement tests flow consistency, not whether pixels are still metal. No extrapolation to other actions or 32 clips is authorized by a one-clip result.'}
(OUT/'flow-trial.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in record.items() if k not in ['records','changed','targetChromaCurve','limit']}),flush=True)
