"""Read-only runtime-library review, writing only new evidence. Shen Hanyang."""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path('E:/4122Game/4122_GroupProject')
OUT = Path(__file__).resolve().parent
RES = ROOT/'Assets/_Project/Resources'
LEGACY = json.loads((RES/'CA01VideoTrial/manifest.json').read_text())
PACK = json.loads((RES/'ActionPack04/manifest.json').read_text())


def legacy_frame(c, i):
    im = Image.open(RES/(c['resource']+'.png')).convert('RGBA')
    w,h,cols = c['width'],c['height'],c['columns']
    return im.crop((i%cols*w,i//cols*h,i%cols*w+w,i//cols*h+h))


def sheet(name, samples, columns=4):
    canvas = Image.new('RGB',(columns*256,((len(samples)+columns-1)//columns)*180),(31,41,49))
    draw = ImageDraw.Draw(canvas)
    for j,(label,im) in enumerate(samples):
        x,y=j%columns*256,j//columns*180
        canvas.paste(im,(x,y+20),im)
        draw.text((x+3,y+3),label,fill='white')
    canvas.save(OUT/name)


record={'author':'Shen Hanyang','formalResourcesModified':False,'legacy':[],'actionPack04':[]}
order=['idle','walk','run','dash','attack','attack2','attack3','charge','charge_release','hit','interact','death']
for d in ['f','s','b']:
    samples=[]
    for action in order:
        c=next(c for c in LEGACY['clips'] if c['name']==action+'_'+d)
        im=legacy_frame(c,0)
        samples.append((c['name']+' first',im))
        reg=c['registration']
        record['legacy'].append({'clip':c['name'],'count':c['count'],'source':c['source'],'sourceExists':(ROOT/c['source']).is_file(),'equivalentStandingHeight':reg.get('fittedStandingHeight',reg['targetStandingHeight']),'firstBbox':im.getbbox(),'sheetSha256':hashlib.sha256((RES/(c['resource']+'.png')).read_bytes()).hexdigest()})
    sheet('legacy-'+d+'-first-poses.png',samples)

for action in ['interact','death','rend','whirl']:
    samples=[]
    for c in [c for c in PACK['clips'] if c['action']==action]:
        start=c['startFrame']
        main=c['contactFrame'] if c['contactFrame']>=0 else (60 if action=='death' else 48)
        clips=[]
        for label,i in [('start',start),('main',main)]:
            p=RES/c['resource']/f'frame_{i:04d}.png'
            im=Image.open(p).convert('RGBA')
            samples.append((c['direction']+' '+label+' '+str(i),im))
            clips.append({'role':label,'frame':i,'bbox':im.getbbox(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
        record['actionPack04'].append({'clip':action+'_'+c['direction'],'runtimeFrames':clips,'sourceFramesRecord':c['sourceFrames']})
    sheet('ap-'+action+'-active-poses.png',samples)

(OUT/'active-action-audit.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'legacyClips':len(record['legacy']),'apClips':len(record['actionPack04']),'boards':7}))
