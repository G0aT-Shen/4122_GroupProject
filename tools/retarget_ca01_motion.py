"""Transfer CC0 motion measurements onto the project's eight CA-01 pixel layers."""
from pathlib import Path
from PIL import Image, ImageDraw
import io
import json
import math
import zipfile
import importlib.util
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
PARTS = ROOT / 'gdd/design/art/source/chr_hushed_ca01/layers'
OUT = ROOT / 'Assets/_Project/Resources/FreeVisuals'
W, H = 256, 160
ANCHORS = {
    'f': dict(weapon_arm=(32,66), brass_arm=(67,63), boot_far=(39,108), boot_near=(63,108)),
    'b': dict(weapon_arm=(70,66), brass_arm=(27,64), boot_far=(37,111), boot_near=(62,111)),
    's': dict(weapon_arm=(55,60), brass_arm=(55,60), boot_far=(54,109), boot_near=(40,111)),
}
CLIPS = {
    'idle': ('FightIdle', 1, 8, True), 'walk': ('WalkFoward', 16, 24, True),
    'run': ('Run1', 16, 24, True), 'attack': ('LeftJab', 12, 24, False),
    'attack2': ('RightJab', 12, 24, False), 'attack3': ('StraightRight', 12, 21, False),
    'dash': ('ForwardRoll', 10, 100/3, False), 'hit': ('HitHeadLight', 6, 24, False),
    'death': ('Die1', 16, 16, False), 'interact': ('Battlecry', 12, 20, False),
}

def T(x=0, y=0):
    return np.array([[1.,0,x], [0,1.,y], [0,0,1.]])

def about(x, y, angle=0, sx=1, sy=1):
    a = math.radians(angle)
    c, s = math.cos(a), math.sin(a)
    return T(x,y) @ np.array([[c*sx,-s*sy,0], [s*sx,c*sy,0], [0,0,1.]]) @ T(-x,-y)

def tidehook(layer, direction, state='folded', wrist=0):
    arm = layer.copy()
    d = ImageDraw.Draw(arm)
    if direction == 'f':
        d.rectangle((12,54,25,78), fill=(0,0,0,0))
        d.rectangle((12,89,25,127), fill=(0,0,0,0))
        grip, angle = (20,84), 0
    elif direction == 'b':
        d.rectangle((65,91,95,127), fill=(0,0,0,0))
        grip, angle = (74,86), -19
    else:
        d.rectangle((0,49,30,83), fill=(0,0,0,0))
        d.rectangle((35,105,48,127), fill=(0,0,0,0))
        grip, angle = (41,99), -36
    art=Image.open(ROOT/f'gdd/design/art/source/weapon_tidehook/{state}_{direction}.png').convert('RGBA')
    # A padded source plane permits wrist rotation without cropping the long shaft.
    # The grip remains fixed; the arm and rod then share the shoulder transformation.
    matrix=T(grip[0]+80-32,grip[1]+64-64) @ about(32,64,angle+wrist)
    inverse=np.linalg.inv(matrix)
    tool=art.transform((256,256),Image.Transform.AFFINE,tuple(inverse[:2].flatten()),resample=Image.Resampling.NEAREST)
    tool.alpha_composite(arm,(80,64))
    return tool

def metrics(image):
    a = np.array(image)
    visible = a[:,:,3] > 128
    yy, xx = np.where(visible)
    if len(xx) == 0:
        return dict(headX=63., headY=35., bodyX=63., bodyY=70., footL=45., footR=75., liftL=113., liftR=113., reach=10.)
    top, bottom = yy.min(), yy.max()
    height = max(20, bottom - top)
    ygrid, xgrid = np.indices(visible.shape)
    head = visible & (ygrid <= top + height * .24)
    body = visible & (ygrid >= top + height * .32) & (ygrid <= top + height * .67)
    def center(mask, fallback):
        y, x = np.where(mask)
        return (float(x.mean()), float(y.mean())) if len(x) else fallback
    hx, hy = center(head, (63,top+10))
    bx, by = center(body, (hx,top+height*.5))
    r,g,b = [a[:,:,i].astype(float) for i in range(3)]
    boots = visible & (ygrid >= top + height*.64) & (b > r*1.03) & (g > r*1.08)
    lx, ly = center(boots & (xgrid < bx), (bx-10,bottom))
    rx, ry = center(boots & (xgrid >= bx), (bx+10,bottom))
    # Light wrist wraps, excluding the head band and blue boots, measure striking extension.
    wrists = visible & (ygrid > top + 18) & (ygrid < top + height*.76) & (r > 170) & (g > 155) & (b > 140)
    wy, wx = np.where(wrists)
    reach = float(np.max(np.abs(wx-bx))) if len(wx) else float((xx.max()-xx.min())*.5)
    return dict(headX=hx, headY=hy, bodyX=bx, bodyY=by, footL=lx, footR=rx, liftL=ly, liftR=ry, reach=reach)

def read_motion(source, folder, direction):
    entry = next(n for n in source.namelist() if n.endswith(f'_dir{direction}.png') and n.split('/')[1] == folder)
    atlas = Image.open(io.BytesIO(source.read(entry))).convert('RGBA')
    assert atlas.width % 126 == 0 and atlas.height % 132 == 0
    cells = [atlas.crop((x,y,x+126,y+132)) for y in range(0,atlas.height,132) for x in range(0,atlas.width,126)]
    while cells and cells[-1].getbbox() is None:
        cells.pop()
    return entry, [metrics(cell) for cell in cells]

def sample_series(values, count, strike=None):
    result = []
    for i in range(count):
        t = i/max(1,count-1)
        # Source extension arrives at frame 7/12, where CA01 opens its active window.
        contact_t = .5 if count <= 1 else (count//2)/(count-1)
        if strike is not None:
            index = t/contact_t*strike if t <= contact_t else strike+(t-contact_t)/(1-contact_t)*(len(values)-1-strike)
        else:
            index = t*(len(values)-1)
        lo = min(len(values)-1, int(index))
        hi = min(len(values)-1, lo+1)
        f = index-lo
        result.append({k:values[lo][k]*(1-f)+values[hi][k]*f for k in values[0]})
    return result

def interpolate(t, keys):
    times, values = zip(*keys)
    return float(np.interp(t, times, values))

def pose(action, i, count, current, baseline, series):
    t = i/max(1,count-1)
    p = dict(tilt=0., dy=0., dx=0., head=0., weapon=0., wrist=0., brass=0., tail=0., stride=0., step=0., fall=0., collapse=0.)
    # Pixels are reprojected to CA01's proportions; no source costume pixels enter the output.
    tilt = (current['headX']-current['bodyX'] - baseline['headX']+baseline['bodyX']) * .65
    p['tilt'] = float(np.clip(tilt,-12,12))
    p['dx'] = float(np.clip((current['bodyX']-baseline['bodyX'])*.38,-5,5))
    p['dy'] = float(np.clip((current['headY']-baseline['headY'])*.40,-4,4))
    if action == 'idle':
        return {k:0. for k in p}
    if action in ('walk','run'):
        motion = (current['footR']-current['footL'])-(baseline['footR']-baseline['footL'])
        vertical = current['liftL']-current['liftR']
        stride = float(np.clip(motion*.8,-7,7))
        p.update(stride=stride, step=float(np.clip(vertical*.6,-5,5)),
                 weapon=float(np.clip((current['reach']-baseline['reach'])*2.4,-15,15)),
                 brass=-stride*2, tail=-stride*.7)
        if action == 'run':
            p['tilt'] = float(np.clip(p['tilt']-5,-14,8))
            p['dy'] -= abs(stride)*.4
    elif action.startswith('attack'):
        heavy = action == 'attack3'
        # Distinct authored strokes: outward sweep, inward hook, raised anchor fall.
        keys={
            'attack': [(0,0),(.27,40),(.44,62),(.545,-62),(.70,-88),(.84,-25),(1,0)],
            'attack2': [(0,0),(.27,-60),(.44,-72),(.545,-18),(.70,10),(.84,8),(1,0)],
            'attack3': [(0,0),(.27,-70),(.36,-100),(.44,-108),(.545,-42),(.66,-58),(.80,-22),(1,0)]
        }
        angle=interpolate(t,keys[action])
        wrist_keys={
            'attack': [(0,0),(.44,0),(.545,-80),(.7,-45),(1,0)],
            'attack2': [(0,0),(.36,-115),(.545,-72),(.7,-30),(1,0)],
            'attack3': [(0,0),(.44,0),(.545,-125),(.66,-100),(.8,-35),(1,0)]
        }
        p['wrist']=interpolate(t,wrist_keys[action])
        # Extension extracted from the free motion modulates the crowbar's lunge and recoil.
        reach_range = max(1, max(v['reach'] for v in series)-min(v['reach'] for v in series))
        extension = np.clip((current['reach']-min(v['reach'] for v in series))/reach_range,0,1)
        p.update(weapon=angle, brass=-angle*.22,
                 dx=interpolate(t,[(0,0),(.38,-3),(.54,9 if heavy else 6),(.75,3),(1,0)])+float(extension)*1.5,
                 tilt=interpolate(t,[(0,0),(.4,7),(.54,-15 if heavy else -11),(.8,-4),(1,0)]),
                 dy=interpolate(t,[(0,0),(.38,-5 if heavy else 1),(.54,3),(.8,1),(1,0)]),
                 head=-p['tilt']*.3, tail=interpolate(t,[(0,0),(.4,-3),(.6,11),(.8,5),(1,0)]),
                 stride=math.sin(t*math.pi)*3)
    elif action == 'dash':
        bend = math.sin(t*math.pi)
        p.update(tilt=-30*bend,dy=8*bend,weapon=45*bend,brass=20*bend,tail=15*bend,stride=7*bend)
    elif action == 'hit':
        recoil = max(0,1-t)
        p.update(tilt=14*recoil,head=8*recoil,weapon=-18*recoil,brass=14*recoil,dy=2*recoil)
    elif action == 'death':
        # Use the source collapse timing, while retaining CA01's cloak and safe weapon silhouette.
        p.update(fall=interpolate(t,[(0,0),(.2,10),(.45,40),(.75,88),(1,88)]),collapse=min(.28,t*.4),
                 weapon=-70*min(1,t*1.5),brass=35*min(1,t*1.5),head=15*min(1,t*2))
    elif action == 'interact':
        p.update(brass=-35*math.sin(t*math.pi),head=5*math.sin(t*math.pi),weapon=5*math.sin(t*math.pi))
    return p

def render(parts, anchors, direction, action, p, return_layers=False):
    sign = -1 if direction == 'b' else 1
    torso = T(p['dx'],p['dy']) @ about(48,89,p['tilt']*sign)
    base = T(80,8)
    root = about(128,132,p['fall'],1,1-p['collapse'])
    order = ['underpaint','boot_far','boot_near','coat_tails','torso','head','weapon_arm','brass_arm']
    if direction == 'b':
        order = ['underpaint','boot_far','boot_near','weapon_arm','brass_arm','coat_tails','torso','head']
    out = Image.new('RGBA',(W,H))
    layers={}
    for name in order:
        if name == 'underpaint' and action == 'idle':
            continue
        x,y = anchors[name]
        m = torso
        if name == 'head': m = torso @ about(x,y,p['head']*sign)
        # In side view the brass arm is the visible gripping arm. Both layers
        # use its shoulder and rotation so the rod stays inside the palm.
        elif name == 'weapon_arm': m = torso @ about(x,y,-p['weapon'] if direction=='s' else p['weapon']*sign) @ T(-80,-64)
        elif name == 'brass_arm': m = torso @ about(x,y,-p['weapon'] if direction=='s' else p['brass']*sign)
        elif name == 'coat_tails': m = T(p['dx'],p['dy']/2) @ about(x,y,p['tail']*sign+p['tilt']*sign*.3)
        elif name.startswith('boot'):
            side = -1 if name == 'boot_far' else 1
            m = T(p['stride']*side,-max(0,p['step']*side)) @ about(x,y,p['stride']*side*1.3)
        inverse = np.linalg.inv(root @ base @ m)
        layer = parts[name].transform((W,H),Image.Transform.AFFINE,tuple(inverse[:2].flatten()),resample=Image.Resampling.NEAREST)
        out.alpha_composite(layer)
        layers[name]=layer
    if action == 'death' and out.getbbox():
        shift = 132-out.getbbox()[3]
        out = out.transform((W,H),Image.Transform.AFFINE,(1,0,0,0,1,-shift),resample=Image.Resampling.NEAREST)
        layers={k:v.transform((W,H),Image.Transform.AFFINE,(1,0,0,0,1,-shift),resample=Image.Resampling.NEAREST) for k,v in layers.items()}
    if direction == 's':
        out = out.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        layers={k:v.transpose(Image.Transpose.FLIP_LEFT_RIGHT) for k,v in layers.items()}
    return (out,layers) if return_layers else out

def build():
    clips, transfer, preview_frames, qa = [], [], {}, []
    native_spec=importlib.util.spec_from_file_location('ca01_native',ROOT/'gdd/design/art/tools/build_ca01_libresprite.py')
    native=importlib.util.module_from_spec(native_spec);native_spec.loader.exec_module(native)
    source = zipfile.ZipFile(ROOT / 'Vendor/FreeVisuals/hormelz_melee-character.zip')
    for direction, source_dir in [('f',8),('b',4),('s',2)]:
        parts = {f.stem[len(direction)+1:]:Image.open(f).convert('RGBA') for f in PARTS.glob(direction+'_*.png')}
        arm=parts['weapon_arm'].copy()
        folded=tidehook(arm,direction,'folded')
        deployed=tidehook(arm,direction,'deployed')
        parts['weapon_arm']=folded
        native_frames,tags=[],[]
        anchors = dict(ANCHORS[direction],head=(48,55),torso=(48,88),coat_tails=(48,89),underpaint=(48,88))
        for action, (folder,count,fps,loop) in CLIPS.items():
            entry, values = read_motion(source,folder,source_dir)
            strike = None
            if action.startswith('attack'):
                lo, hi = len(values)//5, max(len(values)//5+1, len(values)*4//5)
                strike = lo+int(np.argmax([v['reach'] for v in values[lo:hi]]))
            sampled = sample_series(values,count,strike)
            baseline = {k:float(np.mean([v[k] for v in values])) for k in values[0]}
            frames=[];start=len(native_frames)
            for i,current in enumerate(sampled):
                t=i/max(1,count-1)
                p=pose(action,i,count,current,baseline,sampled)
                # Front/back shoulders use the opposite orientation to the visible side grip.
                if direction!='s':p['weapon']*=-1;p['brass']*=-1
                state='deployed' if action in ('attack2','attack3') and .27<=t<=.81 else 'folded'
                parts['weapon_arm']=tidehook(arm,direction,state,p['wrist'] if direction=='s' else -p['wrist'])
                frame,layers=render(parts,anchors,direction,action,p,True)
                bbox=frame.getbbox();assert bbox and 0<bbox[0] and 0<bbox[1] and bbox[2]<W and bbox[3]<H,(direction,action,i,bbox)
                assert set(np.unique(np.array(frame)[:,:,3]))<={0,255}
                frames.append(frame);native_frames.append((layers,round(1000/fps)))
            tags.append((action+'_'+direction,start,len(native_frames)-1))
            qa.append(dict(clip=action+'_'+direction,count=count,alphaBinary=True,unclipped=True,uniqueFrames=len({f.tobytes() for f in frames})))
            name = action+'_'+direction
            atlas = Image.new('RGBA',(W*min(8,count),H*math.ceil(count/8)))
            for i,frame in enumerate(frames):
                atlas.alpha_composite(frame,((i%8)*W,(i//8)*H))
            path = OUT / 'CA01Motion' / (name+'.png')
            path.parent.mkdir(parents=True,exist_ok=True)
            atlas.save(path)
            clips.append(dict(name=name,resource='FreeVisuals/CA01Motion/'+name,count=count,columns=min(8,count),
                              width=W,height=H,pivotX=.5,pivotY=.175,fps=fps,loop=loop))
            transfer.append(dict(clip=name,source=entry,sourceFrames=len(values),sourceContact=strike,
                                 targetContactFrame=6 if action.startswith('attack') else None,
                                 sourceMetrics=sampled,weapon='brass_mechanical_tide_hook',art='repaired original CA01 parts + generated tide-hook views'))
            preview_frames[name] = frames
        names=['underpaint','boot_far','boot_near','coat_tails','torso','head','weapon_arm','brass_arm']
        if direction=='b':names=['underpaint','boot_far','boot_near','weapon_arm','brass_arm','coat_tails','torso','head']
        native.write_ase(ROOT/f'gdd/design/art/source/chr_hushed_ca01/ca01_tidehook_{direction}.ase',native_frames,tags,names)
    source.close()
    manifest = dict(ppu=48,clips=clips,motionSource='https://hormelz.itch.io/8-directional-melee-character',
                    artSource='gdd/design/art/source/chr_hushed_ca01/layers',weapon='brass_mechanical_tide_hook',
                    strikeFrame=6,alphaRepair='registered original reference silhouettes via LibreSprite MCP',
                    method='CC0 motion measurements; authored sweep / return hook / anchor fall; repaired CA01 affine layers and generated weapon art')
    (OUT/'ca01-motion.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
    (OUT/'motion-transfer.json').write_text(json.dumps(dict(clips=transfer),indent=2),encoding='utf-8')
    sheet = Image.new('RGB',(1024,880),(24,32,43))
    draw = ImageDraw.Draw(sheet)
    for row,name in enumerate(('idle_f','walk_f','attack_f','attack2_s','attack3_s')):
        draw.text((8,row*176+4),name+' / repaired CA01 + tide hook',fill=(216,203,171))
        frames = preview_frames[name]
        indices = [0] if len(frames)==1 else [0,len(frames)//3,len(frames)//2,len(frames)-2]
        for col,index in enumerate(indices):
            frame = frames[index]
            sheet.paste(frame,(col*256,row*176+16),frame)
    preview = ROOT/'docs/evidence/screenshots/ca01-tidehook-motion-transfer.png'
    sheet.save(preview)
    contact_sheet = Image.new('RGB',(1536,1008),(24,32,43))
    contact_draw = ImageDraw.Draw(contact_sheet)
    for attack_index,name in enumerate(('attack_s','attack2_s','attack3_s')):
        for i,frame in enumerate(preview_frames[name]):
            x,y = (i%6)*256,(attack_index*2+i//6)*168
            contact_draw.text((x+8,y+4),f'{name} / frame {i+1:02d}',fill=(216,203,171))
            contact_sheet.paste(frame,(x,y+8),frame)
    contact_sheet.save(ROOT/'docs/evidence/screenshots/ca01-tidehook-grip-frames.png')
    (ROOT/'gdd/design/art/source/chr_hushed_ca01/tidehook-qa.json').write_text(json.dumps(qa,indent=2),encoding='utf8')
    gif=[]
    for name in ('attack_s','attack2_s','attack3_s'):
        for frame in preview_frames[name]:
            bg=Image.new('RGB',(W,H),(222,221,210));bg.paste(frame,(0,0),frame);gif.append(bg.resize((W*3,H*3),Image.Resampling.NEAREST))
    gif[0].save(ROOT/'docs/evidence/screenshots/ca01-tidehook-combo.gif',save_all=True,append_images=gif[1:],duration=65,loop=0,disposal=2)
    preview_frames['attack_s'][0].save(ROOT/'Logs/ca01-motion-idle.png')
    print(json.dumps(dict(ca01Clips=len(clips),ca01Frames=sum(c['count'] for c in clips),originalCharacter=True,weapon='brass_mechanical_tide_hook')))
    return clips

if __name__ == '__main__':
    build()
