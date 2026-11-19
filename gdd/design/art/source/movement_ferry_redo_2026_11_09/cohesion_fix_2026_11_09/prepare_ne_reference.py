"""Native image acquisition, single-pose registration and video plate. Shen Hanyang."""
from pathlib import Path
import argparse,hashlib,json
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from palette import fit,apply
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[5]
p=argparse.ArgumentParser();p.add_argument('--attempt',type=int,default=1);args=p.parse_args()
FOLDER=HERE/f'results/direction-ne/attempt-{args.attempt}'
source=FOLDER/'source.png';im=Image.open(source).convert('RGBA')
a=np.array(im);a[:,:,3]=np.where(a[:,:,:3].min(2)>210,0,255);a[a[:,:,3]==0,:3]=0;im=Image.fromarray(a)
b=im.getbbox();crop=im.crop(b);scale=464/crop.height
sprite=crop.resize((round(crop.width*scale),464),Image.Resampling.NEAREST)
plate=Image.new('RGB',(768,768),'white');plate.paste(sprite,(round((768-sprite.width)/2),184),sprite)
plate.save(FOLDER/'video-reference-white.png')
old=Image.open(HERE.parent/'identity_correction_2026_11_09/references/legacy-walk_b-frame-0.png').convert('RGBA')
native=Image.new('RGBA',(256,160));s=crop.resize((round(crop.width*116/crop.height),116),Image.Resampling.NEAREST);native.alpha_composite(s,(round(128-s.width/2),17));native.save(FOLDER/'native-reference.png')
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
sheet=Image.new('RGB',(768,620),(24,34,43));d=ImageDraw.Draw(sheet)
for i,(label,s) in enumerate([('旧主角背面母版',old),('GPT-Image-2 右后方向',native)]):
    sheet.paste(s,(i*384+64,32),s);big=s.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST);sheet.paste(big,(i*384,164),big);d.text((i*384+8,5),label,font=font,fill='white')
e=ROOT/'docs/evidence/current/movement-cohesion-fix-2026-11-09';sheet.save(e/f'ne-reference-native-compare-{args.attempt}.png')
sha=hashlib.sha256(source.read_bytes()).hexdigest()
record=dict(author='Shen Hanyang',model='OpenAI GPT-Image-2 via ZenMux image editor',nativeSize=list(Image.open(source).size),sourceSha256=sha,sourceUrl=f'https://zenmux.ai/api/frontend/public/image/attachment/{sha[:2]}/{sha}.png',input='Original legacy walk_b reference in existing image edit session' if args.attempt==1 else 'Previously generated direction-ne/attempt-1/source.png; further 35 degree turn requested',prompt=(HERE/('direction-ne-prompt.txt' if args.attempt==1 else 'direction-ne-refine-prompt.txt')).read_text(),sourceBbox=b,videoPlate='video-reference-white.png',videoPlateSha256=hashlib.sha256((FOLDER/'video-reference-white.png').read_bytes()).hexdigest(),registration='one whole-sprite nearest transform; white padding only; colours unchanged',userApproved=False)
(FOLDER/'generation.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(json.dumps(record,ensure_ascii=False))
