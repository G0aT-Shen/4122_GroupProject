"""Normalize one direction trial against the real legacy standing scale. Shen Hanyang."""
from pathlib import Path
import argparse, hashlib, json
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import numpy as np

p=argparse.ArgumentParser()
p.add_argument('attempt',type=int)
p.add_argument('--direction',default='sw')
a=p.parse_args()
here=Path(__file__).resolve().parent
root=here.parents[5]
folder=here/'results'/f'direction-{a.direction}'/f'attempt-{a.attempt}'
paths=list(folder.glob('source.*'))
assert len(paths)==1,paths
source=paths[0]
im=Image.open(source).convert('RGBA')
rgb=np.asarray(im)[:,:,:3].copy()
eligible=np.min(rgb,axis=2)>210
flood=Image.fromarray(np.where(eligible,255,0).astype('uint8'))
ImageDraw.floodfill(flood,(0,0),128)
outside=np.asarray(flood)==128
# White holes in the hook/arm are also white background, rather than opaque paint.
background=outside | (np.min(rgb,axis=2)>210)
alpha=np.where(background,0,255).astype('uint8')
row=int(np.argmax(np.count_nonzero(alpha,axis=1)))
columns=np.flatnonzero(alpha[row])
seed=(int(columns[len(columns)//2]),row)
component=Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3))
ImageDraw.floodfill(component,seed,128)
discard=(np.asarray(component)!=128)&(alpha>0)
discarded=int(np.count_nonzero(discard))
alpha[discard]=0
rgb[background]=0
keyed=Image.fromarray(np.dstack([rgb,alpha]))
box=keyed.getbbox()
assert box is not None
height=box[3]-box[1]
footmask=(alpha>0)
footmask[:box[3]-max(4,int(height*.09)),:]=False
yy,xx=np.where(footmask)
anchor=(float(np.median(xx)),float(box[3]-1))
scale=116/height
scaled=keyed.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
frame=Image.new('RGBA',(256,160))
frame.alpha_composite(scaled,(round(128-anchor[0]*scale),round(132-anchor[1]*scale)))
frame.save(folder/'standing-sprite.png')
keyed.crop(box).save(folder/'keyed-native.png')
plate=Image.new('RGB',(768,768),'white')
piece=keyed.crop(box)
refscale=464/piece.height
piece=piece.resize((round(piece.width*refscale),464),Image.Resampling.NEAREST)
plate.paste(piece,((768-piece.width)//2,650-piece.height),piece)
plate.save(folder/'video-reference-white.png')
record={'author':'Shen Hanyang','sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),
        'sourceSize':list(im.size),'sourceFormat':Image.open(source).format,
        'sourceBbox':list(box),'sourceFootAnchor':list(anchor),'fixedScale':scale,
        'targetStandingHeight':116,'frameSize':[256,160],'pivotFromBottom':[128,28],
        'backgroundMethod':'white/JPEG halo min(RGB)>210; actual legacy opaque pixels never exceed min(RGB)=204',
        'discardedDisconnectedPixels':discarded,'componentSeed':list(seed),
        'normalizationOnly':True,'productionIntegrated':False}
(folder/'processing.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',20)
small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',15)
legacy_view='s' if a.direction=='se' else 'b' if a.direction=='nw' else 'f'
items=[('真正旧主角',here/f'references/legacy-walk_{legacy_view}-frame-0.png'),
       (f'新模型方向小样 {a.attempt}',folder/'standing-sprite.png'),
       ('此前的方向候选',root/f'Assets/_Project/Resources/MovementFerry/{"dash_nw" if a.direction=="nw" else "run_"+a.direction}/frame_0000.png')]
comparison=Image.new('RGB',(1050,410),(24,34,43));d=ImageDraw.Draw(comparison)
for i,(label,path) in enumerate(items):
    sprite=Image.open(path).convert('RGBA')
    originalBox=sprite.getbbox()
    # Equal-height view is diagnostic; these transforms never touch the source sprites.
    crop=sprite.crop(originalBox)
    crop=crop.resize((round(crop.width*232/crop.height),232),Image.Resampling.NEAREST)
    comparison.paste(crop,(i*350+(350-crop.width)//2,80),crop)
    d.text((i*350+12,15),label,font=font,fill='white')
    d.text((i*350+12,335),f'原生高 {originalBox[3]-originalBox[1]}px',font=small,fill='#aabcc6')
ev=root/'docs/evidence/current/movement-identity-correction-2026-11-09'
comparison.save(ev/f'direction-{a.direction}-attempt-{a.attempt}-comparison.png')
print(json.dumps(record))
