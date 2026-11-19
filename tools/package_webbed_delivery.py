"""Normalize the render deterministically and build reviewable deliverables."""
from pathlib import Path
import json,shutil,hashlib
import numpy as np
from PIL import Image,ImageFilter,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
OUT=SOURCE/'delivery';RAW=ROOT/'Temp/WebbedBlender/delivery-raw'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
DIRS=['s','sw','w','nw','n','ne','e','se']

def normalize(file,outline=True):
    im=Image.open(file).convert('RGBA').resize((256,256),Image.Resampling.NEAREST)
    a=np.array(im);mask=a[:,:,3]>=160;a[:,:,3]=mask*255
    # Quantize only RGB precision, never alpha coverage or character size.
    a[:,:,:3]=(a[:,:,:3]//4*4).astype('uint8')
    a[~mask]=0;im=Image.fromarray(a)
    if outline:
        # Freestyle supplies fine overlap ink. Put the final one-pixel edge
        # inside existing coverage so it cannot accumulate a second outer ring.
        m=Image.fromarray((mask*255).astype('uint8'));inside=m.filter(ImageFilter.MinFilter(3))
        edge=mask&~(np.array(inside)>0)
        a[edge]=[0,0,0,255];im=Image.fromarray(a)
    return im

def static_only():
    preview=OUT/'previews';preview.mkdir(parents=True,exist_ok=True)
    board=Image.new('RGB',(4*440,2*300),'#26333e');d=ImageDraw.Draw(board)
    for i,k in enumerate(DIRS):
        x=i%4*440;y=i//4*300
        ref=Image.open(SOURCE/f'textures/reference_{k}.png').convert('RGBA')
        file=ROOT/f'Temp/WebbedBlender/textured-candidate/static_{k}.png'
        rendered=RAW/f'skin/idle_{k}.png'
        if rendered.exists() and rendered.stat().st_mtime>=file.stat().st_mtime:file=rendered
        new=normalize(file)
        d.text((x+10,y+8),k.upper()+' · 原图 / 三渲二候选',font=FONT,fill='white')
        for col,im in enumerate([ref,new]):
            cut=im.crop((74,106,182,226)).resize((216,240),Image.Resampling.NEAREST);board.paste(cut,(x+col*220,y+35),cut)
    board.save(preview/'eight-view-textured.png')
    print(preview/'eight-view-textured.png')

def package():
    records=[]
    for style in ['skin','clay']:
        for file in sorted((RAW/style).rglob('*.png')):
            dest=OUT/style/file.relative_to(RAW/style);dest.parent.mkdir(parents=True,exist_ok=True)
            im=normalize(file,outline=style=='skin');im.save(dest)
            a=np.array(im);bb=im.getbbox()
            records.append(dict(path=dest.relative_to(OUT).as_posix(),bbox=bb,alphaValues=np.unique(a[:,:,3]).tolist(),size=im.size,edgeClipped=bb is not None and (bb[0]<=0 or bb[1]<=0 or bb[2]>=256 or bb[3]>=256),colors=len(np.unique(a[a[:,:,3]>0,:3],axis=0))))
    for source,name in [('webbed_juvenile_rig_candidate.blend','webbed_juvenile_clay.blend'),('webbed_juvenile_textured_candidate.blend','webbed_juvenile.blend')]:
        shutil.copy2(SOURCE/source,OUT/name)
    static_only()
    (OUT/'qa.json').write_text(json.dumps(dict(render=json.loads((RAW/'complete.json').read_text()),files=len(records),all256=all(r['size']==(256,256) for r in records),allBinaryAlpha=all(set(r['alphaValues'])<={0,255} for r in records),clipped=[r['path'] for r in records if r['edgeClipped']],records=records),indent=2))
    print('Packaged',len(records),'frames; clipped:',sum(r['edgeClipped'] for r in records))

if __name__=='__main__':
    import sys
    static_only() if '--static-only' in sys.argv else package()
