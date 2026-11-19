"""Targeted follow-up: long north strides away from room obstacles. Shen Hanyang."""
from pathlib import Path
import csv,json,collections,subprocess,math
from PIL import Image,ImageDraw
here=Path(__file__).resolve().parent;root=here.parents[5]
out=root/'docs/evidence/current/movement-identity-correction-2026-11-09';folder=out/'northern-runtime-frames'
rows=list(csv.DictReader((folder/'capture.csv').open()));assert len(rows)==457,len(rows)
groups=collections.defaultdict(list)
for row in rows:groups[row['phase']].append(row)
summary={}
for phase,values in groups.items():
 summary[phase]=dict(frames=len(values),clips=sorted(set(r['clip'] for r in values)),peakEchoes=max(int(r['echoes']) for r in values),start=[float(values[0]['x']),float(values[0]['y'])],end=[float(values[-1]['x']),float(values[-1]['y'])])
 if phase.startswith('transition_'):
  sheet=Image.new('RGB',(1280,408),(20,29,37));draw=ImageDraw.Draw(sheet)
  for n,offset in enumerate([16,24,36,60,76,87,97,102,106,125]):
   r=values[offset];im=Image.open(folder/f"frame_{int(r['frame']):04d}.jpg");x=float(r['screenX']);y=im.height-float(r['screenY'])
   crop=im.crop((round(x-128),round(y-145),round(x+128),round(y+35)))
   cx=n%5*256;cy=n//5*204;sheet.paste(crop,(cx,cy+24));draw.text((cx+4,cy+4),f"{offset}: {r['clip']} f{r['clipFrame']}",fill='white')
  sheet.save(out/f'northern-{phase}-game-contact.jpg',quality=96)
wall=summary['wall'];wall['actualDisplacement']=math.dist(wall['start'],wall['end'])
assert wall['actualDisplacement']<.05 and wall['peakEchoes']==0,wall
for key in ['transition_ne','transition_nw']:
 assert summary[key]['peakEchoes']>0,summary[key]
ff=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
video=out/'northern-runtime-review.mp4'
subprocess.run([str(ff),'-hide_banner','-loglevel','error','-y','-framerate','60','-i',str(folder/'frame_%04d.jpg'),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-an','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(video)],check=True)
subprocess.run([str(ff),'-hide_banner','-loglevel','error','-i',str(video),'-f','null','-'],check=True)
record=dict(author='Shen Hanyang',actualFrames=len(rows),fixedSimulationRate=60,performanceFpsMeasured=False,reason='First northward route reached the production room boundary; this follow-up starts in clear southern space. Wall placed outside current collider bounds to avoid initial depenetration.',phases=summary)
(out/'northern-runtime-validation.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(record))
