"""Build native pixel overlays from measured weapon points on the actual visible frames.

The renderer selects by source Sprite identity. No independent effect timer,
aim-direction rotation, fabricated circular sweep, or gameplay changes.
"""
from pathlib import Path
import json, math, hashlib
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/_Project/Resources/CA01WeaponTrails'
REVIEW = ROOT / 'docs/evidence/current/weapon-trace-fix-2026-10-18'
COLORS = {'ink':'#0E1420','brass':'#C9A86A','gold':'#F2C879','bone':'#D9D2C0','teal':'#3E6B5E','mist':'#4A6070'}

def length(v): return math.hypot(*v)
def unit(v):
    n=length(v)
    return (v[0]/n,v[1]/n) if n>0.001 else (1,0)
def add(a,b,s=1): return (a[0]+b[0]*s,a[1]+b[1]*s)
def sub(a,b): return (a[0]-b[0],a[1]-b[1])

def ribbon(draw, points, widths, color):
    sides=[[],[]]
    for i,p in enumerate(points):
        d=unit(sub(points[min(i+1,len(points)-1)],points[max(0,i-1)]))
        n=(-d[1],d[0])
        sides[0].append(tuple(round(x) for x in add(p,n,widths[i]/2)))
        sides[1].append(tuple(round(x) for x in add(p,n,-widths[i]/2)))
    draw.polygon(sides[0]+list(reversed(sides[1])),fill=color)

def trail(source, points, i, start, end, kind):
    image=Image.new('RGBA',source.size)
    if not start<=i<=end:return image
    grip=points[i][:2];tip=points[i][2:]
    shaft=unit(sub(tip,grip));shaft_length=length(sub(tip,grip))
    previous=points[max(0,i-1)][2:]
    movement=sub(tip,previous)
    if length(movement)<1 and i>=2:movement=sub(tip,points[i-2][2:])
    speed=length(movement)
    motion=unit(movement) if speed>=1 else (shaft[1],-shaft[0])
    # Keep only the last few pixels of the measured hook-head movement. Source
    # video has deliberate 5->6 pose cuts, so never span the entire jump.
    phase=(i-start)/max(1,end-start)
    tail=min(speed, (30 if kind==3 else 24)*(1-phase*.65))
    width=(5 if kind==3 else 4)*(1-phase*.55)
    primary=COLORS['teal' if kind==2 else 'brass']
    secondary=COLORS['mist' if kind==2 else 'gold']
    draw=ImageDraw.Draw(image)
    if tail>=1:
        path=[add(tip,motion,-tail),add(tip,motion,-tail*.5),tip]
        ribbon(draw,path,[.6,width,width*.45],primary)
        ribbon(draw,[add(p,shaft,1) for p in path],[.6,max(1,width*.40),.6],secondary)
    # A narrow wake against the currently visible distal shaft keeps contact
    # readable even when the source holds the same extended pose for two frames.
    inner=add(tip,shaft,-min(22,shaft_length*.32))
    side=(-shaft[1],shaft[0])
    if side[0]*motion[0]+side[1]*motion[1]>0:side=(-side[0],-side[1])
    edge=[inner,add(inner,side,width*.65),add(tip,side,width*.55),tip]
    draw.polygon([tuple(round(x) for x in p) for p in edge],fill=primary)
    draw.line([tuple(round(x) for x in add(p,side,width*.5)) for p in (inner,tip)],fill=secondary,width=1)
    if i==start:
        draw.line([tuple(round(x) for x in add(p,side,1)) for p in (add(tip,shaft,-8),tip)],fill=COLORS['bone'],width=1)
    alpha=image.getchannel('A')
    border=alpha.filter(ImageFilter.MaxFilter(3))
    result=Image.new('RGBA',source.size,COLORS['ink']);result.putalpha(border);result.alpha_composite(image)
    # This is the exact source-frame silhouette, so the wake cannot paint over
    # the hat, arm, shaft or hook even if another renderer changes sort order.
    pixels=np.array(result);pixels[np.array(source)[:,:,3]>0]=0
    return Image.fromarray(pixels)

def main():
    OUT.mkdir(parents=True,exist_ok=True);REVIEW.mkdir(parents=True,exist_ok=True)
    manifest={'version':1,'ppu':48,'clips':[],'source':'Measured visible weapon points on the current CA01 frames.',
              'sampling':'source Sprite identity, same canvas/pivot/flip/transform; only contact/follow-through frames; no independent clock'}
    qa={'clips':0,'frames':0,'visibleFrames':0,'binaryAlpha':True,'sourceFramesUnmodified':True,'maximumTipTailPixels':30,'frameLocked':True,'occludedFrames':[]}
    font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',12)
    for family, manifest_path in [('video','Assets/_Project/Resources/CA01VideoTrial/manifest.json')]:
        points_data=json.loads((ROOT/f'tools/weapon_trace_points_{family}.json').read_text(encoding='utf-8-sig'))
        source_manifest=json.loads((ROOT/manifest_path).read_text(encoding='utf-8-sig'))
        specs={s['name']:s for s in source_manifest['clips']}
        for clip, data in points_data.items():
            if clip not in specs or not isinstance(data,dict) or 'points' not in data:continue
            spec=specs[clip];pts=data['points'];assert len(pts)==spec['count'],clip
            w,h=spec['width'],spec['height'];n=spec['count'];columns=4
            src_path=ROOT/'Assets/_Project/Resources'/f"{spec['resource']}.png"
            source=Image.open(src_path).convert('RGBA')
            sheet=Image.new('RGBA',(w*columns,h*math.ceil(n/columns)))
            name=family+'_'+clip;visible=[];previews=[]
            start=max(6,data.get('trailStartFrame',6));end=min(8,data.get('endFrame',data.get('trailEndFrame',8)))
            kind=2 if clip.startswith('attack2') else 3 if clip.startswith(('attack3','charge_release')) else 1
            for i in range(n):
                x=i%spec['columns']*w;y=i//spec['columns']*h
                body=source.crop((x,y,x+w,y+h))
                skip=i in data.get('skipTrailFrames',[])
                overlay=Image.new('RGBA',(w,h)) if skip else trail(body,pts,i,start,end,kind)
                assert set(np.unique(np.array(overlay)[:,:,3]))<={0,255}
                live=overlay.getbbox() is not None;visible.append(live)
                if start<=i<=end and not skip and not live:qa['occludedFrames'].append([name,i])
                sheet.paste(overlay,(i%4*w,i//4*h))
                composite=Image.new('RGBA',(w,h),'#1C2637');composite.alpha_composite(overlay);composite.alpha_composite(body)
                ImageDraw.Draw(composite).text((5,3),f'{name} [{i}]',font=font,fill='#D9D2C0')
                previews.append(composite.convert('RGB'))
            sheet.save(OUT/f'{name}.png')
            entry={'name':name,'family':family,'sourceClip':clip,'sourceResource':spec['resource'],'resource':'CA01WeaponTrails/'+name,
                   'count':n,'width':w,'height':h,'columns':4,'pivotX':spec['pivotX'],'pivotY':spec['pivotY'],
                   'visible':visible,'tipX':[p[2] for p in pts],'tipY':[p[3] for p in pts],
                   'gripX':[p[0] for p in pts],'gripY':[p[1] for p in pts],
                   'sourceSha256':hashlib.sha256(src_path.read_bytes()).hexdigest(),'notes':data.get('notes','')}
            manifest['clips'].append(entry);qa['clips']+=1;qa['frames']+=n;qa['visibleFrames']+=sum(visible)
            board=Image.new('RGB',(w*4,h*math.ceil(n/4)),'#1C2637')
            for i,p in enumerate(previews):board.paste(p,(i%4*w,i//4*h))
            board.resize((board.width*2,board.height*2),Image.Resampling.NEAREST).save(REVIEW/f'{name}-registered.png')
            previews[0].save(REVIEW/f'{name}.gif',save_all=True,append_images=previews[1:],duration=[30]*6+[45]*3+[40]*3,loop=0,optimize=False)
    assert qa['clips']==12,qa
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf-8')
    (REVIEW/'qa.json').write_text(json.dumps(qa,indent=2),encoding='utf-8')
    print(json.dumps(qa))

if __name__=='__main__':main()
