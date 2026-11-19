"""Build diagnostic comparisons; never edits production sprites. Shen Hanyang."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont

HERE=Path(__file__).resolve().parent
PROJECT=HERE.parents[5]
EV=PROJECT/'docs/evidence/current/movement-identity-correction-2026-11-09'
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',20)
ref=HERE/'references'
items=[('真正旧正面',ref/'legacy-walk_f-frame-0.png'),
       ('真正旧侧面',ref/'legacy-walk_s-frame-0.png'),
       ('真正旧背面',ref/'legacy-walk_b-frame-0.png')]
items += [(name,PROJECT/'Assets/_Project/Resources/MovementFerry'/name/'frame_0000.png')
          for name in ('run_ne','run_se','dash_se','dash_nw','run_sw','dash_sw')]
canvas=Image.new('RGB',(1080,1020),(23,34,41))
draw=ImageDraw.Draw(canvas)
measure=[]
for i,(label,path) in enumerate(items):
    im=Image.open(path).convert('RGBA')
    box=im.getbbox()
    piece=im.crop(box)
    piece=piece.resize((round(piece.width*220/piece.height),220),Image.Resampling.NEAREST)
    x=(i%3)*360;y=(i//3)*340
    canvas.paste(piece,(x+(360-piece.width)//2,y+60),piece)
    draw.text((x+12,y+8),label,font=font,fill='white')
    draw.text((x+12,y+295),f'原生高 {box[3]-box[1]}px',font=font,fill='#aebcc4')
    measure.append({'name':label,'path':path.relative_to(PROJECT).as_posix(),
                    'bbox':list(box),'height':box[3]-box[1]})
canvas.save(EV/'all-six-equal-height.png')
(EV/'all-six-measurements.json').write_text(json.dumps({
    'author':'Shen Hanyang','diagnosticOnly':True,'images':measure
},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'diagnosticItems':len(items),'output':str(EV/'all-six-equal-height.png')}))
