"""Render reference bones, retargeted arm bones, and an anatomical review."""
import json,math,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import prepare_webbed_directional_motion as motion
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'docs/evidence/current/webbed-shoulder-arc-2026-11-15'
SOURCE=ROOT/'gdd/design/art/source/webbed_arm_reference_2026_11_15'
WORK=ROOT/'Temp/WebbedArcAttack'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)

def points(d,f,rig):
    part=next(p for p in rig['limbs'] if p['id']==rig['attackingLimb']);keys=rig['attack'];times=[k['frame'] for k in keys]
    shift=[float(np.interp(f,times,[k['bodyShift'][c] for k in keys])) for c in (0,1)]
    root=motion.body_point(part['joints'][0],shift);j=motion.shoulder_arc(part['joints'],root,keys,f)
    return part,j

def paint_bones(im,j):
    im=im.copy();draw=ImageDraw.Draw(im);draw.line([tuple(p) for p in j],fill='#fff069',width=1)
    for p,color in zip(j,['#ffae48','#fff069','#50e0d6']):
        x,y=p;draw.ellipse((x-1.5,y-1.5,x+1.5,y+1.5),fill=color)
    return im

def tile(board,im,x,y,label,bones=None):
    if bones is not None:im=paint_bones(im,bones)
    cut=im.crop((48,64,224,232)).resize((264,252),Image.Resampling.NEAREST)
    board.paste(cut,(x,y+28),cut if cut.mode=='RGBA' else None);ImageDraw.Draw(board).text((x+8,y+5),label,font=FONT,fill='white')

def main():
    OUT.mkdir(parents=True,exist_ok=True);rigs=json.loads((motion.SOURCE/'rig.json').read_text());ref=json.loads((SOURCE/'annotated-motion.json').read_text())['edited28']
    records={};stats={};frames=[];comparisons=[]
    for d in ['s','n']:
        records[d]=[];bad=[];errors=[]
        for f in range(28):
            part,j=points(d,f,rigs[d]);orig=np.array(part['joints'],float)
            errors.append(float(np.max(np.abs(np.linalg.norm(np.diff(j,axis=0),axis=1)-np.linalg.norm(np.diff(orig,axis=0),axis=1)))))
            im=Image.open(motion.WORK/'candidate'/('attack_'+d)/f'{f:03d}.png');a=np.array(im)
            count,labels,components,_=motion.cv2.connectedComponentsWithStats((a[:,:,3]>0).astype('uint8'),8)
            if count>2:bad.append(f)
            records[d].append(dict(frame=f,shoulder=j[0].tolist(),elbow=j[1].tolist(),wrist=j[2].tolist(),shoulderTurn=rigs[d]['attack'][f]['shoulderTurn'],elbowFlex=rigs[d]['attack'][f]['elbowFlex']))
        stats[d]=dict(frameCount=28,maxBoneLengthError=max(errors),separatedFrames=bad,minElbowFlex=min(x['elbowFlex'] for x in records[d]),maxElbowFlex=max(x['elbowFlex'] for x in records[d]))
    for f in [0]*6+list(range(28))+[27]*10:
        board=Image.new('RGB',(792,288),'#26333e');compare=Image.new('RGB',(528,576),'#26333e')
        reference=Image.open(ROOT/'Assets/_Project/Resources/WebbedJuvenilePilot/attack_e'/f'{f:03d}.png').convert('RGBA')
        tile(board,reference,0,0,'参考E · 肩/肘/腕',np.array([ref[f]['east'][k] for k in ['shoulder','elbow','wrist']]))
        for k,d in enumerate(['s','n']):
            im=Image.open(motion.WORK/'candidate'/('attack_'+d)/f'{f:03d}.png').convert('RGBA');_,j=points(d,f,rigs[d])
            tile(board,im,264*(k+1),0,('南' if d=='s' else '北')+' · 参考适配',j)
            old=Image.open(WORK/'before'/('attack_'+d)/f'{f:03d}.png').convert('RGBA')
            tile(compare,old,0,k*288,('南' if d=='s' else '北')+' · 修前')
            tile(compare,im,264,k*288,('南' if d=='s' else '北')+' · 肩部圆弧修正')
        frames.append(board);comparisons.append(compare)
    for sequence,name in [(frames,'reference-guided.gif'),(comparisons,'before-after.gif')]:
        sequence[0].save(OUT/name,save_all=True,append_images=sequence[1:],duration=42,loop=0,disposal=2)
    frames[6+12].save(OUT/'reference-guided.png');comparisons[6+10].save(OUT/'before-after.png')
    (SOURCE/'retargeted-bones.json').write_text(json.dumps(dict(method='reference-guided view adaptation, shoulder FK and rigid upper/forearm pieces; fixed bone lengths',stats=stats,frames=records),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (OUT/'arm-rig-audit.json').write_text(json.dumps(stats,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(stats))

if __name__=='__main__':main()
