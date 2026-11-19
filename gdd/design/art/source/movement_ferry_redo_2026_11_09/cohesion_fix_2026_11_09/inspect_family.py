"""Compare actual game render samples without scaling or palette compensation. Shen Hanyang."""
from pathlib import Path
import csv,json,collections
from PIL import Image,ImageDraw,ImageFont
H=Path(__file__).resolve().parent;R=H.parents[5];E=R/'docs/evidence/current/movement-cohesion-fix-2026-11-09';F=E/'action-family-runtime-frames'
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',12)
rows=list(csv.DictReader((F/'capture.csv').open()));assert len(rows)==240
groups=collections.defaultdict(list)
for i,row in enumerate(rows):row['index']=i;groups[(row['action'],row['direction'])].append(row)
def crop(row,folder=F):
    im=Image.open(folder/f"frame_{int(row.get('index',row.get('frame'))):04d}.jpg")
    x=float(row['screenX']);y=im.height-float(row['screenY'])
    return im.crop((round(x-128),round(y-145),round(x+128),round(y+35)))
dirs=['s','sw','w','nw','n','ne','e','se']
for action in ['idle','attack','hit','charge','interact','rend','whirl','death']:
    ds=[d for d in dirs if (action,d) in groups];board=Image.new('RGB',(1280,204*len(ds)),(21,31,39));draw=ImageDraw.Draw(board)
    for j,d in enumerate(ds):
        for i,row in enumerate(groups[(action,d)]):
            board.paste(crop(row),(i*256,j*204+24));draw.text((i*256+4,j*204+3),f"{action}_{d} | sprite {row['clipFrame']}",font=font,fill='white')
    board.save(E/f'family-{action}-game-contact.jpg',quality=96)
board=Image.new('RGB',(256*7,204*8),(21,31,39));draw=ImageDraw.Draw(board)
for j,d in enumerate(dirs):
    baseline='n' if d in ['n','ne','nw'] else 's' if d in ['s','sw'] else 'w' if d=='w' else 'e'
    for i,action in enumerate(['idle','attack','hit','interact','rend','whirl','death']):
        key=(action,baseline) if action in ['idle','attack','hit'] else (action,d)
        row=groups[key][0];board.paste(crop(row),(i*256,j*204+24));draw.text((i*256+4,j*204+3),f"{action}_{d} | {row['clip']}",font=font,fill='white')
board.save(E/'action-family-game-contact.jpg',quality=96)
for row in rows:
    assert all(float(row[k])==1 for k in ['scaleX','scaleY','r','g','b','a']),row
motion=list(csv.DictReader((E/'movement-runtime-frames/capture.csv').open()))
for d in ['ne','nw','sw','se']:
    active=[r for r in motion if r['phase']=='dash_'+d and r['dashing']=='True']
    board=Image.new('RGB',(7*256,204*2),(21,31,39));draw=ImageDraw.Draw(board)
    for i,row in enumerate(active[:14]):
        board.paste(crop(row,E/'movement-runtime-frames'),(i%7*256,i//7*204+24));draw.text((i%7*256+4,i//7*204+3),f"{d} t{i}/60 | {row['clip']}:{row['clipFrame']}",font=font,fill='white')
    board.save(E/f'dash-{d}-dense-game-contact.jpg',quality=96)
result=dict(author='Shen Hanyang',actualGameViewSamples=len(rows),groups=len(groups),samplesPerGroup=5,scaleAlwaysOne=True,spriteTintAlwaysWhite=True,poseOverrideCleared=(F/'restored.txt').exists(),method='Production scene and actual SpriteRenderer. Fixed-age cinematic pose sampling, not combat-input proof.',continuousPlaybackWatched=False)
(E/'action-family-validation.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8');print(result)
