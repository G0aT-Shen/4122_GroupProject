"""CA-01: reference-matched pixel cleanup, articulated animation, ASE source and Unity sheets.
Uses the user-supplied reference; no third-party art or animation is included.
Run using Python + Pillow + numpy. Paths resolve relative to this repository.
"""
from pathlib import Path
from collections import deque
import json, math, struct, zlib, hashlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT=Path(__file__).resolve().parents[4]
REF=ROOT/'gdd/design/art/concepts/pixel_art_character_sprite_she_2026-09-26T12-28-54.png'
SRC=ROOT/'gdd/design/art/source/chr_hushed_ca01'
DST=ROOT/'Assets/_Project/Art/Sprites/chr_hushed_ca01'
W,H=256,160
PX,PY=128,132
PPU=48
NEAR=Image.Resampling.NEAREST
for p in [SRC/'layers',SRC/'previews',SRC/'gifs',SRC/'frames',DST]: p.mkdir(parents=True,exist_ok=True)

def extract():
    ref=Image.open(REF).convert('RGB')
    seeds={}
    # Camera and costume are retained from the three user-approved orthographic drawings.
    for direction,rect in {'f':(32,30,320,488),'b':(363,30,675,488),'s':(704,30,995,488)}.items():
        crop=ref.crop(rect)
        a=np.array(crop,dtype=np.int16)
        r,g,b=a[:,:,0],a[:,:,1],a[:,:,2]
        candidate=(r>=26)&(r<=68)&(g-r>=0)&(g-r<=16)&(b-g>=0)&(b-g<=17)&(b<=87)
        seen=np.zeros(candidate.shape,dtype=bool)
        hh,ww=candidate.shape
        q=deque([(x,0) for x in range(ww)]+[(x,hh-1) for x in range(ww)]+[(0,y) for y in range(hh)]+[(ww-1,y) for y in range(hh)])
        while q:
            x,y=q.popleft()
            if x<0 or y<0 or x>=ww or y>=hh or seen[y,x] or not candidate[y,x]:continue
            seen[y,x]=True
            q.extend(((x-1,y),(x+1,y),(x,y-1),(x,y+1)))
        rgba=np.array(crop.convert('RGBA'));rgba[seen]=0
        # Clean isolated exterior JPEG-like flecks; retain the continuous black character outline.
        mask=Image.fromarray((~seen).astype('uint8')*255).filter(ImageFilter.MedianFilter(3))
        rgba[:,:,3]=np.array(mask)
        clean=Image.fromarray(rgba)
        clean=clean.crop(clean.getbbox())
        # Same character height and foot baseline in all views; no per-frame autosizing.
        sz=(round(clean.width*116/clean.height),116)
        clean=clean.resize(sz,NEAR)
        canvas=Image.new('RGBA',(96,128));canvas.alpha_composite(clean,((96-sz[0])//2,8))
        seeds[direction]=canvas
    samples=np.concatenate([np.array(im)[:,:,:3][np.array(im)[:,:,3]>0] for im in seeds.values()])
    swatch=Image.fromarray(samples.astype('uint8').reshape(1,-1,3))
    pal=swatch.quantize(colors=40,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
    colors=pal.getpalette()[:120]
    palette=Image.new('P',(1,1));palette.putpalette(colors+[0]*(768-len(colors)))
    for d,im in seeds.items():
        out=im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA');out.putalpha(im.getchannel('A'))
        aa=np.array(out);aa[aa[:,:,3]==0]=0
        seeds[d]=Image.fromarray(aa)
        seeds[d].save(SRC/f'chr_hushed_idle_{d}_96x128.png')
    sheet=Image.new('RGB',(3*96*4,128*4+34),(25,33,44));draw=ImageDraw.Draw(sheet)
    for i,(d,im) in enumerate(seeds.items()):sheet.paste(im.resize((384,512),NEAR),(i*384,30),im.resize((384,512),NEAR));draw.text((i*384+10,8),d+' / 96 x 128 / reference cleanup',fill='#e0c38e')
    sheet.save(SRC/'previews/01_identity.png')
    return seeds,colors

def poly_mask(points):
    m=Image.new('L',(96,128));ImageDraw.Draw(m).polygon(points,fill=255);return m

def split_parts(im,d):
    # Semantic masks are hand placed over the reference-cleaned pixel drawing.
    # Retouched hidden cloth is kept as its own layer underneath the articulated limbs.
    a=np.array(im)
    parts={}
    def take(name,points):
        nonlocal a
        m=np.array(poly_mask(points))>0
        out=np.zeros_like(a);out[m]=a[m];a[m]=0;parts[name]=Image.fromarray(out)
    if d=='f':
        take('weapon_arm',[(12,54),(22,54),(23,77),(29,73),(33,64),(39,67),(34,82),(25,88),(23,124),(12,124)])
        take('brass_arm',[(65,57),(75,59),(77,73),(80,79),(75,91),(72,99),(62,97),(61,88),(64,77),(59,63)])
        take('boot_far',[(30,110),(47,110),(47,125),(29,125)])
        take('boot_near',[(57,110),(73,110),(75,125),(56,125)])
        anchors={'weapon_arm':(32,66),'brass_arm':(67,63),'boot_far':(39,108),'boot_near':(63,108)}
    elif d=='b':
        take('weapon_arm',[(68,68),(77,69),(78,85),(88,116),(84,122),(75,112),(70,92),(65,84)])
        take('brass_arm',[(24,61),(31,59),(33,72),(30,80),(30,98),(21,95),(19,80)])
        take('boot_far',[(27,114),(45,114),(45,125),(27,125)])
        take('boot_near',[(54,114),(71,114),(71,125),(53,125)])
        anchors={'weapon_arm':(70,66),'brass_arm':(27,64),'boot_far':(37,111),'boot_near':(62,111)}
    else:
        take('weapon_arm',[(9,55),(25,52),(28,59),(23,62),(32,83),(39,90),(46,125),(39,125),(34,96),(28,89),(20,66),(13,69),(9,66)])
        take('brass_arm',[(48,55),(62,55),(65,65),(62,74),(58,84),(50,94),(49,100),(45,104),(38,102),(35,98),(38,87),(47,83),(49,70)])
        take('boot_far',[(41,112),(62,112),(62,125),(42,125)])
        take('boot_near',[(31,113),(49,113),(49,126),(28,126)])
        anchors={'weapon_arm':(55,60),'brass_arm':(55,60),'boot_far':(54,109),'boot_near':(40,111)}
    take('head',[(0,0),(96,0),(96,58),(0,58)])
    take('coat_tails',[(0,89),(96,89),(96,128),(0,128)])
    parts['torso']=Image.fromarray(a)
    # Paint hidden continuation of coat/hip/legs so an articulated pose never opens transparent joints.
    fill=Image.new('RGBA',(96,128));p=ImageDraw.Draw(fill)
    if d in ('f','b'):
        p.polygon([(32,57),(61,57),(70,88),(66,108),(58,117),(35,117),(27,96)],fill=(38,47,54,255))
        p.polygon([(34,91),(45,92),(43,118),(32,118)],fill=(29,35,43,255))
        p.polygon([(55,91),(64,91),(69,118),(56,119)],fill=(29,35,43,255))
    else:p.polygon([(42,53),(60,56),(67,98),(61,116),(34,117),(32,101),(40,84)],fill=(38,47,54,255))
    parts['underpaint']=fill
    anchors.update(head=(48,55),torso=(48,88),coat_tails=(48,89),underpaint=(48,88))
    # Neutral pose must remain faithful; hidden fill is only enabled when the pose moves.
    for name,layer in parts.items():layer.save(SRC/'layers'/f'{d}_{name}.png')
    return parts,anchors

def T(x=0,y=0):return np.array([[1.,0,x],[0,1.,y],[0,0,1.]])
def about(x,y,angle=0,sx=1,sy=1):
    a=math.radians(angle);c,s=math.cos(a),math.sin(a)
    return T(x,y)@np.array([[c*sx,-s*sy,0],[s*sx,c*sy,0],[0,0,1.]])@T(-x,-y)

ACTIONS=[('idle',1,8,True),('walk',8,12,True),('run',8,12,True),('attack',8,16,False),('attack2',8,16,False),('attack3',8,14,False),('dash',6,20,False),('hit',3,12,False),('death',8,8,False),('interact',6,10,False)]

def render(parts,anchors,d,action,i,n):
    phase=2*math.pi*i/n
    p={'tilt':0,'dy':0,'dx':0,'head':0,'weapon':0,'brass':0,'tail':0,'step':0,'stride':0,'collapse':0,'fall':0}
    if action in ('walk','run'):
        amp=1 if action=='walk' else 1.6
        p.update(tilt=(math.sin(phase)*2 if d!='s' else -7*amp),dy=-abs(math.sin(phase))*amp*2,weapon=math.sin(phase)*8*amp,brass=-math.sin(phase)*7*amp,tail=-math.sin(phase)*3,step=math.sin(phase)*amp*2,stride=math.sin(phase)*amp*3)
    elif action.startswith('attack'):
        swing=[0,22,48,70,-76,-49,-17,0]
        if action=='attack2':swing=[0,-18,-42,-62,80,48,12,0]
        if action=='attack3':swing=[0,32,70,118,-100,-62,-23,0]
        p.update(weapon=swing[i],tilt=[0,3,6,8,-14,-9,-4,0][i],dx=[0,0,1,1,-5,-3,-1,0][i],dy=[0,1,2,3,1,1,0,0][i],brass=[0,-3,-10,-18,20,14,5,0][i],head=[0,-2,-3,-4,5,3,0,0][i],tail=[0,0,2,3,7,5,2,0][i])
        if action=='attack3':p['dy']+= [0,0,-2,-6,3,2,0,0][i]
    elif action=='dash':
        p.update(tilt=[0,-12,-27,-30,-18,0][i],dy=[0,4,9,9,5,0][i],weapon=[0,20,47,47,25,0][i],brass=[0,12,25,25,12,0][i],tail=[0,4,12,14,7,0][i],stride=[0,3,6,6,3,0][i])
    elif action=='hit':p.update(tilt=[10,6,0][i],dy=[1,1,0][i],head=[8,4,0][i],weapon=[-15,-6,0][i],brass=[12,6,0][i])
    elif action=='death':p.update(tilt=[0,4,8,14,18,18,18,18][i],head=[0,5,10,15,20,20,20,20][i],weapon=[0,-10,-25,-45,-65,-80,-80,-80][i],brass=[0,10,18,25,30,35,35,35][i],collapse=[0,0.06,0.13,0.22,0.27,0.28,0.28,0.28][i],fall=[0,5,15,34,57,78,88,88][i])
    elif action=='interact':p.update(tilt=[0,2,4,4,2,0][i],head=[0,3,6,6,3,0][i],brass=[0,-18,-38,-38,-18,0][i],weapon=[0,3,6,6,3,0][i])
    # Back-view swing is mirrored; screen-left side comes from the source and is flipped after rendering.
    sign=-1 if d=='b' else 1
    torso=T(p['dx'],p['dy'])@about(48,89,p['tilt']*sign)
    base=T(PX-48,PY-124)
    root=about(PX,PY,p['fall'],1,1-p['collapse'])
    layers={}
    order=['underpaint','boot_far','boot_near','coat_tails','torso','head','weapon_arm','brass_arm']
    if d=='b':order=['underpaint','boot_far','boot_near','weapon_arm','brass_arm','coat_tails','torso','head']
    for name in order:
        layer=parts[name]
        if name=='underpaint' and action=='idle':continue
        x,y=anchors[name]
        m=torso
        if name=='head':m=torso@about(x,y,p['head']*sign)
        elif name=='weapon_arm':m=torso@about(x,y,p['weapon']*(-1 if d=='s' else sign))
        elif name=='brass_arm':m=torso@about(x,y,(-p['weapon'] if d=='s' else p['brass']*sign))
        elif name=='coat_tails':m=T(p['dx'],p['dy']/2)@about(x,y,p['tail']*sign+p['tilt']*sign*.3)
        elif name.startswith('boot'):
            side=-1 if name=='boot_far' else 1
            m=T(p['stride']*side, -max(0,p['step']*side))@about(x,y,p['stride']*side)
        outm=root@base@m
        inv=np.linalg.inv(outm)
        out=layer.transform((W,H),Image.Transform.AFFINE,tuple(inv[:2].flatten()),resample=NEAR)
        layers[name]=out
    result=Image.new('RGBA',(W,H))
    for layer in layers.values():result.alpha_composite(layer)
    if action=='death' and i>0:
        box=result.getbbox();dy=PY-box[3]
        layers={k:v.transform((W,H),Image.Transform.AFFINE,(1,0,0,0,1,-dy),NEAR) for k,v in layers.items()}
    if d=='s':layers={k:v.transpose(Image.Transpose.FLIP_LEFT_RIGHT) for k,v in layers.items()}
    result=Image.new('RGBA',(W,H))
    for layer in layers.values():result.alpha_composite(layer)
    return result,layers

def chunk(kind,data):return struct.pack('<IH',6+len(data),kind)+data
def string(s):
    b=s.encode('utf8');return struct.pack('<H',len(b))+b
def write_ase(path,frames,tags,layer_names):
    # Aseprite file-format v1, RGBA compressed cels; LibreSprite-native, fully editable timeline.
    blocks=[]
    for fi,(layers,ms) in enumerate(frames):
        chunks=[]
        if fi==0:
            for name in layer_names:
                chunks.append(chunk(0x2004,struct.pack('<HHHHHHB',3,0,0,W,H,0,255)+b'\0'*3+string(name)))
            data=struct.pack('<H',len(tags))+b'\0'*8
            for name,start,end in tags:
                data+=struct.pack('<HHB',start,end,0)+b'\0'*8+bytes((201,168,106,0))+string(name)
            chunks.append(chunk(0x2018,data))
        for li,name in enumerate(layer_names):
            im=layers.get(name)
            if im is None or im.getbbox() is None:continue
            x,y,x2,y2=im.getbbox();im=im.crop((x,y,x2,y2))
            cel=struct.pack('<HhhBH',li,x,y,255,2)+b'\0'*7+struct.pack('<HH',im.width,im.height)+zlib.compress(im.tobytes(),9)
            chunks.append(chunk(0x2005,cel))
        data=b''.join(chunks)
        blocks.append(struct.pack('<IHHH',16+len(data),0xF1FA,len(chunks),ms)+b'\0'*2+struct.pack('<I',0)+data)
    header=bytearray(128)
    struct.pack_into('<IHHHHHIH',header,0,128+sum(map(len,blocks)),0xA5E0,len(frames),W,H,32,1,100)
    header[34]=1;header[35]=1
    path.write_bytes(bytes(header)+b''.join(blocks))

def build():
    seeds,colors=extract()
    manifest={'asset':'chr_hushed_ca01','version':'1.0.0','canvasWidth':W,'canvasHeight':H,'identityWidth':96,'identityHeight':128,'ppu':PPU,'pivotX':.5,'pivotY':(H-PY)/H,'directions':['f','b','s'],'sideFacing':'right','mirrorForLeft':True,'sourceReference':str(REF.relative_to(ROOT)).replace('\\','/'),'sourceSHA256':hashlib.sha256(REF.read_bytes()).hexdigest(),'method':'user-reference pixel cleanup; hand-masked layers; authored articulated key poses; nearest pixel resampling','externalAssets':[],'clips':[]}
    contacts=[];qa=[]
    names=['underpaint','boot_far','boot_near','coat_tails','torso','head','weapon_arm','brass_arm']
    for d,seed in seeds.items():
        parts,anchors=split_parts(seed,d)
        allframes=[];tags=[];sheet=Image.new('RGBA',(W*8,H*len(ACTIONS)))
        for row,(action,n,fps,loop) in enumerate(ACTIONS):
            flat=[];start=len(allframes)
            for i in range(n):
                im,layers=render(parts,anchors,d,action,i,n)
                im.save(SRC/'frames'/f'chr_hushed_{action}_{d}_{i+1:02}.png')
                sheet.alpha_composite(im,(i*W,row*H));flat.append(im)
                allframes.append((layers,round(1000/fps)))
                bbox=im.getbbox();assert bbox and bbox[0]>0 and bbox[1]>0 and bbox[2]<W and bbox[3]<H,(d,action,i,bbox)
                assert set(np.unique(np.array(im)[:,:,3]))<={0,255}
            tags.append((f'{action}_{d}',start,len(allframes)-1))
            manifest['clips'].append({'name':f'{action}_{d}','action':action,'direction':d,'row':row,'count':n,'fps':fps,'loop':loop,'sheet':f'chr_hushed_{d}.png','frames':[f'chr_hushed_{action}_{d}_{i+1:02}' for i in range(n)]})
            # GIFs use a clean background; PNG/ASE assets retain true alpha.
            gifframes=[]
            preview_indices=list(range(n))
            if not loop:preview_indices+=[n-1]*3
            if action=='idle':preview_indices=[0,0]
            for index in preview_indices:
                bg=Image.new('RGB',(W,H),(22,29,40));bg.paste(flat[index],(0,0),flat[index]);gifframes.append(bg.resize((W*3,H*3),NEAR))
            gifframes[0].save(SRC/'gifs'/f'chr_hushed_{action}_{d}.gif',save_all=True,append_images=gifframes[1:],duration=round(1000/fps/10)*10,loop=0,disposal=2,optimize=False)
            # Focus side view action poses in the human review sheet.
            if d=='s':contacts.append((action,flat))
            qa.append({'clip':f'{action}_{d}','frames':n,'uniqueFrames':len({im.tobytes() for im in flat}),'alphaBinary':True,'unclipped':True})
        sheet.save(DST/f'chr_hushed_{d}.png')
        ase_names=['underpaint','boot_far','boot_near','weapon_arm','brass_arm','coat_tails','torso','head'] if d=='b' else names
        write_ase(SRC/f'chr_hushed_{d}.ase',allframes,tags,ase_names)
    (DST/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    (SRC/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    (SRC/'qa.json').write_text(json.dumps(qa,indent=2),encoding='utf8')
    (SRC/'chr_hushed.gpl').write_text('GIMP Palette\nName: CA01 reference palette\nColumns: 8\n# User-provided reference + hidden cloth paint\n'+'\n'.join(f'{colors[i]} {colors[i+1]} {colors[i+2]}' for i in range(0,len(colors),3))+'\n38 47 54\n29 35 43\n',encoding='utf8')
    review=Image.new('RGB',(W*4,H*len(contacts)+28*len(contacts)),(22,29,40));dr=ImageDraw.Draw(review)
    for row,(action,flat) in enumerate(contacts):
        yy=row*(H+28);dr.text((12,yy+8),action.upper(),fill='#dfc08c')
        ids=[0, min(2,len(flat)-1),min(4,len(flat)-1),len(flat)-1]
        for c,idx in enumerate(ids):review.paste(flat[idx],(c*W,yy+28),flat[idx])
    review.save(SRC/'previews/02_action_contact_sheet.png')
    print(json.dumps({'frames':sum(c['count'] for c in manifest['clips']),'clips':len(manifest['clips']),'source':str(SRC),'unity':str(DST)},indent=2))

if __name__=='__main__':build()
