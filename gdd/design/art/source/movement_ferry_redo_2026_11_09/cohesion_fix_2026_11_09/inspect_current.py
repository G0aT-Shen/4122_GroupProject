"""Native-scale and palette evidence, without runtime mutations. Shen Hanyang."""
from pathlib import Path
import json,re
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[6]
HERE=Path(__file__).resolve().parent
OUT=ROOT/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
OUT.mkdir(parents=True,exist_ok=True)
RES=ROOT/'Assets/_Project/Resources'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)
def legacy(key):
    f=RES/'CA01VideoTrial'/(key+'.png');im=Image.open(f).convert('RGBA')
    blocks=re.findall(r'      name: ([^\n]+)\n      rect:\n        serializedVersion: \d+\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)',Path(str(f)+'.meta').read_text())
    return [im.crop((int(x),im.height-int(y)-int(h),int(x)+int(w),im.height-int(y))) for n,x,y,w,h in sorted(blocks)]
def stats(im):
    a=np.array(im);m=a[:,:,3]>128;y,x=np.where(m);rgb=a[:,:,:3].astype(float);l=rgb@np.array([.2126,.7152,.0722]);
    # Low-chroma blue/neutral coat range; material-specific rather than whole-character mean.
    cool=m&(rgb[:,:,2]>=rgb[:,:,0])&(np.max(rgb,axis=2)-np.min(rgb,axis=2)<45)&(l>22)&(l<155)
    yy,xx=np.where(m);top=yy.min();bottom=yy.max();h=bottom-top+1
    hat=m&(np.indices(m.shape)[0]<top+h*.28)
    hx=np.where(hat)[1]
    return dict(bbox=list(im.getbbox()),height=int(h),width=int(xx.max()-xx.min()+1),area=int(m.sum()),hatWidth=int(hx.max()-hx.min()+1),coolRGB=np.round(np.median(rgb[cool],axis=0),2).tolist(),coolLumaMedian=round(float(np.median(l[cool])),2),coolLumaQ=np.round(np.quantile(l[cool],[.1,.5,.9]),2).tolist())
keys=['run_ne','run_se','run_sw','dash_se','dash_sw','dash_nw','dash_ne']
rows=[];record={}
for key in keys:
    d=key.split('_')[1];face='b' if d in ('ne','nw') else 's' if d=='se' else 'f'
    old=legacy('walk_'+face)[0]
    frames=[Image.open(f).convert('RGBA') for f in sorted((RES/'MovementFerry'/key).glob('*.png'))]
    pick=[0,len(frames)//4,len(frames)//2,len(frames)*3//4,len(frames)-1]
    rows.append((key,[('旧walk_'+face,old)]+[(str(i),frames[i]) for i in pick]))
    record[key]=dict(legacy=stats(old),frames=[stats(im) for im in frames])
sheet=Image.new('RGB',(1536,200*len(rows)),(24,34,43));draw=ImageDraw.Draw(sheet)
for r,(key,items) in enumerate(rows):
    for c,(label,im) in enumerate(items):
        x=c*256;y=r*200;draw.text((x+8,y+3),f'{key} | {label}',font=FONT,fill='white');sheet.paste(im,(x,y+27),im)
        draw.line((x,y+159,x+255,y+159),fill=(75,90,95))
        s=stats(im);draw.text((x+8,y+182),f'H{s["height"]} 帽宽{s["hatWidth"]} 衣L{s["coolLumaMedian"]}',font=FONT,fill=(188,203,205))
sheet.save(OUT/'before-native-contact.png')
(OUT/'before-measurements.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:{'legacy':v['legacy'],'currentMedians':{s:round(float(np.median([f[s] for f in v['frames']])),2) for s in ('height','hatWidth','area','coolLumaMedian')}} for k,v in record.items()},ensure_ascii=False))
