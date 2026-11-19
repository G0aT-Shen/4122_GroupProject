"""Contact sheets for actual state transitions, retaining camera pixels. Shen Hanyang."""
from pathlib import Path
import csv,json,collections
from PIL import Image,ImageDraw,ImageFont
here=Path(__file__).resolve().parent;root=here.parents[5]
out=root/'docs/evidence/current/movement-identity-correction-2026-11-09';frames=out/'movement-runtime-frames'
rows=list(csv.DictReader((frames/'capture.csv').open()));assert len(rows)==1631,len(rows)
groups=collections.defaultdict(list)
for row in rows:groups[row['phase']].append(row)
assert len(groups)==21,len(groups)
for phase,values in groups.items():
 if phase.startswith('transition_'):
  sheet=Image.new('RGB',(5*256,2*204),(20,29,37));d=ImageDraw.Draw(sheet)
  for n,offset in enumerate([16,24,36,60,76,87,97,102,109,125]):
   row=values[offset];im=Image.open(frames/f"frame_{int(row['frame']):04d}.jpg")
   x=float(row['screenX']);y=im.height-float(row['screenY'])
   crop=im.crop((round(x-128),round(y-145),round(x+128),round(y+35)))
   cx=n%5*256;cy=n//5*204;sheet.paste(crop,(cx,cy+24));d.text((cx+4,cy+4),f"{offset}: {row['clip']} f{row['clipFrame']}",fill='white')
  sheet.save(out/f'{phase}-game-contact.jpg',quality=96)
# Source-to-current identity comparison, fixed canvases and native size only.
specs=[('旧前面',here/'references/legacy-walk_f-frame-0.png'),('左下定帧',here/'results/direction-sw/attempt-3/standing-sprite-corrected.png'),('右下定帧',here/'results/direction-se/attempt-2/standing-sprite-corrected.png'),('旧背面',here/'references/legacy-walk_b-frame-0.png'),('左上定帧',here/'results/direction-nw/attempt-1/standing-sprite.png')]
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',18)
sheet=Image.new('RGB',(5*256,200),(23,34,42));d=ImageDraw.Draw(sheet)
for i,(label,path) in enumerate(specs):
 im=Image.open(path).convert('RGBA');assert im.size==(256,160),(path,im.size)
 sheet.paste(im,(i*256,30),im);d.text((i*256+10,5),label,font=font,fill=(230,219,190))
sheet.save(out/'identity-final-comparison.png')
summary=dict(actualGameViewFrames=len(rows),phases={k:dict(frames=len(v),clips=sorted(set(r['clip'] for r in v))) for k,v in groups.items()},
             verification='Actual production scene, temporary review profile; fixed 60fps simulation, not measured performance.')
(out/'transition-validation.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(frames=len(rows),phases=len(groups))))
