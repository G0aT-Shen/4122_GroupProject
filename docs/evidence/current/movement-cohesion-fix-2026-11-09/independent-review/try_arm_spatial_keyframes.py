"""One-clip manually keyed material-mask trial, evidence only. Shen Hanyang."""
from pathlib import Path
import json
import numpy as np
from PIL import Image,ImageDraw,ImageFilter

ROOT=Path('E:/4122Game/4122_GroupProject')
INPUT=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09/candidates/ActionPack04/interact_s'
OUT=Path(__file__).resolve().parent/'spatial-mask-interact-s';OUT.mkdir(exist_ok=True)
keys={
0:[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)],
53:[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)],
54:[(151,86),(156,86),(158,89),(158,100),(155,108),(150,110),(145,107),(148,102),(150,96),(150,90)],
60:[(145,94),(151,96),(151,102),(148,109),(145,116),(140,116),(137,112),(140,106),(142,101),(143,97)],
66:[(140,99),(147,101),(146,107),(142,113),(139,120),(133,122),(129,118),(133,112),(135,106),(138,102)],
72:[(139,100),(145,102),(144,108),(139,114),(137,121),(131,123),(127,120),(131,114),(134,108),(137,103)],
78:[(139,100),(145,102),(144,108),(139,114),(137,121),(131,123),(127,120),(131,114),(134,108),(137,103)],
84:[(144,97),(150,98),(150,103),(147,109),(144,116),(138,118),(135,114),(138,108),(141,103),(142,99)],
90:[(152,88),(158,88),(160,92),(158,99),(155,106),(149,107),(146,103),(149,98),(151,94),(151,90)],
100:[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)],
110:[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)],
120:[(156,86),(162,86),(164,89),(165,99),(163,104),(160,107),(155,105),(152,102),(155,98),(156,93)]}
Y=np.array([.2126,.7152,.0722])
ref=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/references/legacy-walk_f-frame-0.png'
target=np.array(Image.open(ref).convert('RGBA'))[66:116,143:158];tv=target[:,:,:3].astype(float)
tm=(target[:,:,3]>0)&(tv[:,:,0]>tv[:,:,2]+12)&(tv[:,:,0]>tv[:,:,1]+2)&(tv@Y>35);tv=tv[tm];tl=tv@Y
curve=[]
for l in range(256):
    p=tv[np.abs(tl-l)<max(12,l*.12)]
    if len(p)<3:p=tv
    med=np.median(p,axis=0);curve.append((med-float(med@Y)).tolist())
curve=np.array(curve);records=[];before_images=[];after_images=[];overlays=[]


def polygon(i):
    ticks=sorted(keys);lo=max(k for k in ticks if k<=i);hi=min(k for k in ticks if k>=i)
    if lo==hi:return np.array(keys[lo],float)
    t=(i-lo)/(hi-lo);return np.array(keys[lo],float)*(1-t)+np.array(keys[hi],float)*t


for i,path in enumerate(sorted(INPUT.glob('frame_*.png'))):
    im=Image.open(path).convert('RGBA');a=np.array(im);v=a[:,:,:3].astype(float);l=v@Y;ch=v.max(2)-v.min(2)
    mask=Image.new('L',(256,160));ImageDraw.Draw(mask).polygon([tuple(x) for x in np.rint(polygon(i)).astype(int)],fill=255)
    mask=mask.filter(ImageFilter.MinFilter(3));mm=np.array(mask)>0
    # Only neutral midtone material; fixed soft gates reduce hard colour-class boundaries.
    weight=np.clip((l-45)/20,0,1)*np.clip((195-l)/25,0,1)*np.clip((40-ch)/12,0,1)*np.clip((v[:,:,0]-v[:,:,2]+5)/8,0,1)
    weight*=mm&(a[:,:,3]>0)
    chroma=curve[np.clip(np.rint(l),0,255).astype(int)]
    dest=l[:,:,None]+chroma
    delta=np.clip(dest-v,-22,16)*(.85*weight[:,:,None])
    b=a.copy();b[:,:,:3]=np.clip(np.rint(v+delta),0,255).astype('uint8');b[a[:,:,3]==0,:3]=0
    changed=np.any(a[:,:,:3]!=b[:,:,:3],axis=2)&(a[:,:,3]>0)
    result=Image.fromarray(b);result.save(OUT/f'frame_{i:04d}.png');mask.save(OUT/f'mask_{i:04d}.png')
    marked=a.copy();marked[changed,:3]=[255,60,150]
    before_images.append(im);after_images.append(result);overlays.append(Image.fromarray(marked))
    records.append({'frame':i,'polygon':polygon(i).tolist(),'erodedMaskPixels':int(mm.sum()),'changedPixels':int(changed.sum()),
        'alphaIdentical':bool(np.array_equal(a[:,:,3],b[:,:,3]))})

# Every frame's actual changed pixels is shown against the source; native nearest 4x.
for start in range(0,len(overlays),24):
    board=Image.new('RGB',(4*240,6*320),(31,41,49));d=ImageDraw.Draw(board)
    for j,i in enumerate(range(start,min(start+24,len(overlays)))):
        crop=overlays[i].crop((122,65,178,137)).resize((224,288),Image.Resampling.NEAREST);x=j%4*240;y=j//4*320
        board.paste(crop,(x+8,y+20),crop);d.text((x+5,y+3),f'frame {i}; changed pink',fill='white')
    board.save(OUT/f'changed-contact-{start:04d}.png')
selected=[0,54,60,66,72,78,84,90,100,120]
board=Image.new('RGB',(1536,len(selected)*500),(31,41,49));d=ImageDraw.Draw(board)
for row,i in enumerate(selected):
    for col,(label,im) in enumerate([('before',before_images[i]),('manual-keyed mask brass trial',after_images[i]),('changed pixels pink',overlays[i])]):
        crop=im.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST);board.paste(crop,(col*512+64,row*500+28),crop);d.text((col*512+5,row*500+5),f'frame {i} / '+label,fill='white')
board.save(OUT/'keyframe-comparison.png')
result={'author':'Shen Hanyang','trialOnly':True,'formalAssetsModified':False,'framesProcessed':len(records),
    'manualKeyframeCount':len(keys),'manualKeyframePolygons':keys,'polygonInterpolation':'linear corresponding vertices; 1px erosion',
    'fixedTargetChromaCurve':curve.tolist(),'midGrayWeight':'soft luma45..195, chroma<40, R-B>-5; same weights/target curve for every frame',
    'allAlphaIdentical':all(r['alphaIdentical'] for r in records),'changedPixelRange':[min(r['changedPixels'] for r in records),max(r['changedPixels'] for r in records)],
    'continuousPlaybackWatched':False,'manualSemanticReviewPending':True,'records':records,
    'limit':'This is manually authored per-frame geometry interpolated from 12 keys, not an automatic reusable 32-clip fix. Exact semantic boundaries remain unproven between keys.'}
(OUT/'spatial-trial.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in result.items() if k not in ['manualKeyframePolygons','fixedTargetChromaCurve','records','limit']}))
