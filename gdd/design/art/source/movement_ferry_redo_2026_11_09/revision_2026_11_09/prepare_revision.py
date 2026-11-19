"""Save observed CDN sources and derive fixed single-direction references. Shen Hanyang."""
from pathlib import Path
import argparse, hashlib, json, urllib.request
from PIL import Image
import numpy as np

ROOT = Path(__file__).resolve().parent
p=argparse.ArgumentParser()
p.add_argument('mode', choices=['reference','download'])
p.add_argument('name')
p.add_argument('--url')
p.add_argument('--attempt',default='1')
a=p.parse_args()
if a.mode=='reference':
    src=ROOT/'references'/f'direction-{a.name}-visible.png'
    im=Image.open(src).convert('RGB')
    dark=np.all(np.asarray(im)<170,axis=2)
    yy,xx=np.where(dark)
    box=(int(xx.min()),int(yy.min()),int(xx.max()+1),int(yy.max()+1))
    crop=(max(0,box[0]-20),max(0,box[1]-10),min(im.width,box[2]+20),min(im.height,box[3]+10))
    piece=im.crop(crop)
    canvas=Image.new('RGB',(768,768),(255,0,255))
    canvas.paste(piece,((768-piece.width)//2,650-piece.height))
    out=ROOT/'references'/f'direction-{a.name}.png';canvas.save(out)
    record={'author':'Shen Hanyang','source':str(src),'acquisition':'Lossless screenshot of the visible generated canvas, not the native downloaded original',
        'darkPixelBbox':box,'crop':crop,'output':str(out),'canvas':[768,768],'bottom':650,'resized':False}
    (out.parent/f'direction-{a.name}-provenance.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
else:
    out=ROOT/'results'/a.name/f'attempt-{a.attempt}';out.mkdir(parents=True,exist_ok=True)
    dest=out/'source.mp4'
    if not dest.exists(): urllib.request.urlretrieve(a.url,dest)
    record={'sourceUrl':a.url,'sha256':hashlib.sha256(dest.read_bytes()).hexdigest(),'model':'minimax/minimax-h3-highspeed',
        'uiSettings':'1:1, 768P, 4 seconds','reference':f'references/direction-{a.name.split("-")[-1]}.png','prompt':f'prompts/{a.name}.txt',
        'status':'generated_pending_visual_review','author':'Shen Hanyang'}
    (out/'generation.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
print(json.dumps(record))
