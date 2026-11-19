"""Cohort-scale and material comparison with untouched legacy actions. Shen Hanyang."""
from pathlib import Path
import re,json
from PIL import Image,ImageDraw,ImageFont
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[5];RES=ROOT/'Assets/_Project/Resources';OUT=HERE/'candidates';E=ROOT/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',13)
def legacy(name):
    f=RES/'CA01VideoTrial'/(name+'.png');im=Image.open(f).convert('RGBA')
    blocks=re.findall(r'      name: ([^\n]+)\n      rect:\n        serializedVersion: \d+\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)',Path(str(f)+'.meta').read_text())
    return [im.crop((int(x),im.height-int(y)-int(h),int(x)+int(w),im.height-int(y))) for n,x,y,w,h in sorted(blocks)]
sheet=Image.new('RGB',(256*7,180*8),(24,34,43));d=ImageDraw.Draw(sheet)
for row,direction in enumerate(('s','sw','w','nw','n','ne','e','se')):
    face='b' if direction in ('n','ne','nw') else 'f' if direction in ('s','sw') else 's'
    items=[('旧待机',legacy('walk_'+face)[0]),('旧攻击',legacy('attack_'+face)[0]),('旧受击',legacy('hit_'+face)[0])]
    for action in ('interact','rend','whirl','death'):
        fs=sorted((OUT/f'ActionPack04/{action}_{direction}').glob('*.png'));items.append((action,Image.open(fs[0]).convert('RGBA')))
    for col,(label,im) in enumerate(items):
        x=col*256;y=row*180;sheet.paste(im,(x,y+20),im);d.text((x+5,y+2),direction+' '+label,font=font,fill='white');d.line((x,y+152,x+255,y+152),fill=(75,90,95))
sheet.save(E/'candidate-ap-legacy-native.png')
sheet=Image.new('RGB',(384*6,500*2),(24,34,43));d=ImageDraw.Draw(sheet)
for c,(name,im) in enumerate([('旧正面',legacy('walk_f')[0]),('旧背面',legacy('walk_b')[0])]+[(name,None) for name in ('interact_s','death_n','rend_ne','whirl_sw')]):
    for row in (0,1):
        sprite=im if im else Image.open(sorted(((OUT if row else HERE/'before-runtime')/f'ActionPack04/{name}').glob('*.png'))[0]).convert('RGBA')
        crop=sprite.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST);sheet.paste(crop,(c*384,row*500+30),crop);d.text((c*384+5,row*500+4),name+(' 候选' if row else '修前'),font=font,fill='white')
sheet.save(E/'candidate-ap-detail.png')
print('Compared legacy movement/attack/hit with AP 32 clips at shared native scale.')
