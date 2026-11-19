"""Author cutout motion from existing juvenile pixels; no model calls.

Eight native view seeds, fixed-root two-bone limbs, and the existing east
attack's timing form the source rig. Original resources are never rewritten.
"""
from pathlib import Path
import argparse, hashlib, json, math, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
import cv2
SOURCE=ROOT/'gdd/design/art/source/webbed_directional_motion_2026_11_15'
OLD=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09'
WORK=ROOT/'Temp/WebbedDirectionalMotion'
OUT=ROOT/'Assets/_Project/Resources/WebbedJuvenileMotion'
EVIDENCE=ROOT/'docs/evidence/current/webbed-directional-motion-2026-11-15'
DIRS=('s','sw','w','nw','n','ne','e','se')
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',12)

def write_json(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def outline(im):
    result=Image.new('RGBA',im.size);result.putalpha(im.getchannel('A').filter(ImageFilter.MaxFilter(3)));result.alpha_composite(im);return result

def seeds():
    original=Image.open(OLD/'originals/webbed_juvenile_eight_views.png').convert('RGBA')
    result={};provenance={}
    for i,d in enumerate(DIRS):
        col,row=i%4,i//4;x0=round(col*original.width/4);x1=round((col+1)*original.width/4);y0=row*496
        cell=np.array(original.crop((x0,y0,x1,y0+496)));mask=(cell[:,:,3]>=192).astype('uint8')
        count,labels,stats,_=cv2.connectedComponentsWithStats(mask,8)
        mask=np.isin(labels,[j for j in range(1,count) if stats[j,cv2.CC_STAT_AREA]>=12])
        cell[:,:,3]=mask*255;cell[~mask,:3]=0
        cleaned=Image.fromarray(cell);box=cleaned.getbbox();cut=cleaned.crop(box)
        cut=cut.resize((round(cut.width*.25),round(cut.height*.25)),Image.Resampling.NEAREST)
        im=Image.new('RGBA',(256,256));offset=(128-cut.width//2,208-cut.height);im.alpha_composite(cut,offset);result[d]=im
        provenance[d]={'sourceRect':[x0,y0,x1,y0+496],'sourceBbox':list(box),'fixedScale':.25,'offset':list(offset)}
    # The approved attack starts from this cleaned video pose. Retain its exact
    # body pixels for side locomotion; strip only its added pure-black outline.
    e=np.array(Image.open(ROOT/'Assets/_Project/Resources/WebbedJuvenilePilot/idle_e.png').convert('RGBA'))
    e[(e[:,:,:3]==0).all(2)]=0;result['e']=Image.fromarray(e)
    result['w']=Image.fromarray(e[:,::-1].copy())
    provenance['e']={'source':'Assets/_Project/Resources/WebbedJuvenilePilot/idle_e.png','method':'existing attack rest pose; remove added outer black pixels before re-outlining final pose'}
    provenance['w']={'source':'e','method':'same side silhouette mirrored for continuity with retained west attack'}
    return result,provenance


def length(v):return float(np.linalg.norm(v))

def solve_ik(joints,shoulder,target):
    a,b,c=np.array(joints,float);shoulder=np.array(shoulder,float);target=np.array(target,float)
    l1,l2=length(b-a),length(c-b);v=target-shoulder;distance=max(.001,length(v));u=v/distance
    distance=np.clip(distance,abs(l1-l2)+.01,l1+l2-.01);target=shoulder+u*distance
    along=(l1*l1-l2*l2+distance*distance)/(2*distance);height=math.sqrt(max(0,l1*l1-along*along))
    ab,ac=b-a,c-a;sign=-1 if ab[0]*ac[1]-ab[1]*ac[0]>0 else 1
    elbow=shoulder+u*along+np.array([-u[1],u[0]])*height*sign
    return np.array([shoulder,elbow,target])

def shoulder_arc(joints,shoulder,keys,frame):
    """Rotate the entire arm around its shoulder with a softly flexed elbow.

    Angles, rather than Cartesian wrist targets, define the swing. Keeping bone
    lengths constant makes the palm follow the shoulder's arc without the old
    folded-elbow pose abruptly snapping to the IK reach limit.
    """
    joints=np.array(joints,float);shoulder=np.array(shoulder,float)
    times=[k['frame'] for k in keys]
    turn=math.radians(float(np.interp(frame,times,[k['shoulderTurn'] for k in keys])))
    flex=math.radians(float(np.interp(frame,times,[k['elbowFlex'] for k in keys])))
    upper=joints[1]-joints[0];lower=joints[2]-joints[1]
    angle=math.atan2(upper[1],upper[0])+turn
    elbow=shoulder+length(upper)*np.array([math.cos(angle),math.sin(angle)])
    wrist=elbow+length(lower)*np.array([math.cos(angle+flex),math.sin(angle+flex)])
    return np.array([shoulder,elbow,wrist])

def bone_matrix(a,b,c,d):
    va=b-a;vb=d-c;angle=math.atan2(vb[1],vb[0])-math.atan2(va[1],va[0]);cs,sn=math.cos(angle),math.sin(angle)
    rot=np.array([[cs,-sn],[sn,cs]]);return rot,c-rot@a

def rigid_limb(layer,pivot,target,angle=0):
    cs,sn=math.cos(angle),math.sin(angle);rot=np.array([[cs,-sn],[sn,cs]])
    translation=np.array(target)-rot@np.array(pivot)
    matrix=np.column_stack([rot,translation]).astype('float32')
    return Image.fromarray(cv2.warpAffine(np.array(layer),matrix,(256,256),flags=cv2.INTER_NEAREST,borderMode=cv2.BORDER_CONSTANT))

def articulated_limb(layer,joints,destination):
    """Keep upper arm and forearm rigid, joining overlapping elbow tissue.

    A bisector through the elbow assigns each source pixel to its anatomical
    segment. The small overlap is existing elbow skin; no weighted mesh blends
    the two bone transforms, so neither segment can shear or twist.
    """
    j=np.array(joints,float);dest=np.array(destination,float);pixels=np.array(layer)
    upper=j[1]-j[0];lower=j[2]-j[1]
    tangent=upper/length(upper)+lower/length(lower);tangent/=length(tangent)
    yy,xx=np.indices((256,256));along=(xx-j[1,0])*tangent[0]+(yy-j[1,1])*tangent[1]
    result=Image.new('RGBA',(256,256))
    for k,mask in enumerate((along<=2,along>=-2)):
        part=pixels.copy();part[~mask]=0
        rot,translation=bone_matrix(j[k],j[k+1],dest[k],dest[k+1])
        warped=cv2.warpAffine(part,np.column_stack([rot,translation]).astype('float32'),(256,256),
                             flags=cv2.INTER_NEAREST,borderMode=cv2.BORDER_CONSTANT)
        result.alpha_composite(Image.fromarray(warped))
    return result

def remove_specks(image,minimum=5):
    a=np.array(image);count,labels,stats,_=cv2.connectedComponentsWithStats((a[:,:,3]>0).astype('uint8'),8)
    for i in range(1,count):
        if stats[i,cv2.CC_STAT_AREA]<minimum:a[labels==i]=0
    return Image.fromarray(a)

def deform_limb(layer,joints,destination):
    a=np.array(layer);box=layer.getbbox()
    if box is None:return layer.copy()
    sx0,sy0,sx1,sy1=box
    xs=list(range(max(0,sx0-2),min(255,sx1+2),3))+[min(255,sx1+2)]
    ys=list(range(max(0,sy0-2),min(255,sy1+2),3))+[min(255,sy1+2)]
    source=np.array([(x,y) for y in ys for x in xs],float);j=np.array(joints,float);dest=np.array(destination,float)
    matrices=[bone_matrix(j[k],j[k+1],dest[k],dest[k+1]) for k in (0,1)]
    distances=[]
    for k in (0,1):
        v=j[k+1]-j[k];t=np.clip(((source-j[k])@v)/(v@v),0,1)
        distances.append(np.linalg.norm(source-(j[k]+t[:,None]*v),axis=1))
    weights=1/(np.array(distances).T+1.5)**6;weights/=weights.sum(1)[:,None]
    target=sum((source@rot.T+translation)*weights[:,k,None] for k,(rot,translation) in enumerate(matrices))
    output=np.zeros_like(a)
    for y in range(len(ys)-1):
        for x in range(len(xs)-1):
            i=y*len(xs)+x
            for idx in ((i,i+1,i+len(xs)),(i+1,i+len(xs)+1,i+len(xs))):
                src=source[list(idx)].astype('float32');dst=target[list(idx)].astype('float32')
                bx,by,bw,bh=cv2.boundingRect(src);dx,dy,dw,dh=cv2.boundingRect(dst)
                if dx<0 or dy<0 or dx+dw>256 or dy+dh>256:raise ValueError('Limb exceeds canvas')
                patch=a[by:by+bh,bx:bx+bw]
                if not np.any(patch[:,:,3]):continue
                matrix=cv2.getAffineTransform((src-[bx,by]).astype('float32'),(dst-[dx,dy]).astype('float32'))
                warped=cv2.warpAffine(patch,matrix,(dw,dh),flags=cv2.INTER_NEAREST,borderMode=cv2.BORDER_CONSTANT)
                mask=np.zeros((dh,dw),np.uint8);cv2.fillConvexPoly(mask,np.rint(dst-[dx,dy]).astype('int32'),255)
                keep=(mask>0)&(warped[:,:,3]>0);output[dy:dy+dh,dx:dx+dw][keep]=warped[keep]
    # Nearest-neighbour mesh rasterisation can expose isolated pinholes at a
    # folded elbow/knee. Close only each limb, copying adjacent source colours;
    # never close the full creature's intentional silhouette gaps.
    alpha=(output[:,:,3]>0).astype('uint8');closed=cv2.morphologyEx(alpha,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8))
    fill=(closed>0)&(alpha==0)
    for _ in range(3):
        for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)):
            shifted=np.roll(output,(dy,dx),(0,1));m=fill&(shifted[:,:,3]>0)
            output[m]=shifted[m];fill[m]=False
    return Image.fromarray(output)


def body_point(point,shift,bob=0):
    p=np.array(point,float);weight=np.clip((190-p[1])/55,0,1)
    return p+np.array(shift)*weight+np.array([0,-bob])

def deform_body(image,shift,bob):
    yy,xx=np.indices((256,256),dtype='float32');source_y=yy+bob
    for _ in range(3):source_y=yy+bob-shift[1]*np.clip((190-source_y)/55,0,1)
    source_x=xx-shift[0]*np.clip((190-source_y)/55,0,1)
    return Image.fromarray(cv2.remap(np.array(image),source_x.astype('float32'),source_y.astype('float32'),cv2.INTER_NEAREST,borderMode=cv2.BORDER_CONSTANT))


class Rig:
    def __init__(self,image,spec):
        self.spec=spec;self.parts=[];base=np.array(image)
        for part in spec['limbs']:
            mask=Image.new('L',(256,256));ImageDraw.Draw(mask).polygon([tuple(p) for p in part['polygon']],fill=255)
            if 'Leg' in part['id']:
                rgb=np.array(image)[:,:,:3].astype('int16');skin=(rgb[:,:,1]>rgb[:,:,0]+3)&(rgb[:,:,1]>=rgb[:,:,2]-3)
                skin=cv2.dilate(skin.astype('uint8'),np.ones((3,3),np.uint8))>0
                mask=Image.fromarray(((np.array(mask)>0)&skin).astype('uint8')*255)
            pixels=np.array(image);pixels[np.array(mask)==0]=0;self.parts.append((part,Image.fromarray(pixels)))
            base[np.array(mask)>0]=0
        # Polygon edges and the skin selector can leave a fingertip or a narrow
        # calf rim outside its cutout. Move those source pixels with their limb,
        # rather than retaining a second stationary fragment in the torso layer.
        # Only small detached source components adjacent to a limb qualify;
        # the main torso, skirt and deliberately unrigged far arm stay intact.
        count,labels,stats,_=cv2.connectedComponentsWithStats((base[:,:,3]>0).astype('uint8'),8)
        distances=[cv2.distanceTransform((np.array(layer)[:,:,3]==0).astype('uint8'),cv2.DIST_L2,5)
                   for _,layer in self.parts]
        for i in range(1,count):
            if stats[i,cv2.CC_STAT_AREA]>128:continue
            component=labels==i
            nearest=min(range(len(self.parts)),key=lambda k:float(distances[k][component].mean()))
            if float(distances[nearest][component].min())>2.5:continue
            part,layer=self.parts[nearest]
            if stats[i,cv2.CC_STAT_TOP]<part['joints'][0][1]+8:continue
            pixels=np.array(layer);pixels[component]=base[component]
            self.parts[nearest]=(part,Image.fromarray(pixels));base[component]=0
        # Original shoulder/hip pixels cover the cut joint while its limb rotates.
        original=np.array(image);attack_base=base.copy()
        for part in spec['limbs']:
            mask=Image.new('L',(256,256));draw=ImageDraw.Draw(mask);x,y=part['joints'][0]
            draw.ellipse((x-5,y-5,x+5,y+5),fill=255);m=np.array(mask)>0;base[m]=original[m]
            if part['id']==spec.get('attackingLimb'):
                yy,xx=np.indices((256,256));v=np.array(part['joints'][1])-part['joints'][0]
                m&=((xx-x)*v[0]+(yy-y)*v[1])<=0
            attack_base[m]=original[m]
        self.body=remove_specks(Image.fromarray(base),12)
        self.attack_body=remove_specks(Image.fromarray(attack_base),12)

    def pose(self,phase=None,attack_frame=None):
        shift=[0,0];bob=0
        if phase is not None:bob=.7*(1-math.cos(phase*2))
        if attack_frame is not None:
            keys=self.spec['attack'];times=[k['frame'] for k in keys]
            shift=[float(np.interp(attack_frame,times,[k['bodyShift'][c] for k in keys])) for c in (0,1)]
        layers=[]
        for part,layer in self.parts:
            joints=np.array(part['joints'],float);root=body_point(joints[0],shift,bob);end=joints[2].copy()
            if phase is not None:
                angle=phase+part.get('phase',0)*math.pi
                delta=math.sin(angle)*part.get('stride',6)
                vector=np.array(self.spec['forward'],float);vector/=max(.001,length(vector))
                offset=vector*delta*.45;offset[1]-=max(0,math.cos(angle))*part.get('lift',3)*.6
                tangent=np.array([-(joints[2]-joints[0])[1],(joints[2]-joints[0])[0]])
                turn_sign=1 if float(vector@tangent)>=0 else -1
                turn=math.sin(angle)*math.radians(10 if 'Leg' in part['id'] else 7)*turn_sign
                # Cutout gait preserves the exact palm/foot silhouette. Modest
                # shoulder/hip travel is hidden by the retained joint cap.
                layers.append((part.get('depth',0),rigid_limb(layer,joints[0],root+offset,turn)))
                continue
            if attack_frame is not None and part['id']==self.spec.get('attackingLimb'):
                if self.spec.get('attackModel')=='shoulder-arc':
                    destination=shoulder_arc(joints,root,keys,attack_frame)
                    limb=articulated_limb(layer,joints,destination)
                else:
                    end=np.array([np.interp(attack_frame,times,[k['wrist'][c] for k in keys]) for c in (0,1)])
                    destination=solve_ik(joints,root,end)
                    limb=deform_limb(layer,joints,destination)
            else:limb=rigid_limb(layer,joints[0],root)
            layers.append((part.get('depth',0),limb))
        result=Image.new('RGBA',(256,256))
        for depth,layer in layers:
            if depth<=0:result.alpha_composite(layer)
        body=self.attack_body if attack_frame is not None and self.spec.get('attackModel')=='shoulder-arc' else self.body
        result.alpha_composite(deform_body(body,shift,bob))
        for depth,layer in layers:
            if depth>0:result.alpha_composite(layer)
        return outline(remove_specks(result))


def preview(frames,path,label):
    path.parent.mkdir(parents=True,exist_ok=True)
    n=len(frames);board=Image.new('RGB',(7*192,math.ceil(n/7)*190),'#26333e');draw=ImageDraw.Draw(board)
    for i,im in enumerate(frames):
        x,y=i%7*192,i//7*190;crop=im.crop((48,80,224,240));board.paste(crop,(x+8,y+25),crop);draw.text((x+6,y+4),f'{label} [{i}]',font=FONT,fill='white')
    board.save(path.with_suffix('.png'))
    gif=[]
    for im in frames:
        bg=Image.new('RGB',(176,160),'#26333e');crop=im.crop((48,80,224,240));bg.paste(crop,(0,0),crop);gif.append(bg.resize((528,480),Image.Resampling.NEAREST))
    gif[0].save(path.with_suffix('.gif'),save_all=True,append_images=gif[1:],duration=[42]*n,disposal=2,loop=0)

def seed_board(images):
    WORK.mkdir(parents=True,exist_ok=True)
    sheet=Image.new('RGB',(4*440,2*450),'#26333e');draw=ImageDraw.Draw(sheet)
    for i,d in enumerate(DIRS):
        im=images[d];patch=im.crop((72,112,184,224)).resize((440,440),Image.Resampling.NEAREST)
        x,y=i%4*440,i//4*450;sheet.paste(patch,(x,y),patch);draw.text((x+4,y+2),d,font=FONT,fill='white')
        for j in range(80,184,10):
            xx=x+(j-72)*440/112;draw.line((xx,y,xx,y+440),fill='#3c565b');draw.text((xx+1,y+18),str(j),font=FONT,fill='white')
        for j in range(120,224,10):
            yy=y+(j-112)*440/112;draw.line((x,yy,x+440,yy),fill='#3c565b');draw.text((x+1,yy+1),str(j),font=FONT,fill='white')
    sheet.save(WORK/'seed-grids.png')
    for d,im in images.items():im.save(WORK/(d+'-seed.png'))
    write_json(WORK/'seed-provenance.json',seeds()[1])

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--seeds',action='store_true');parser.add_argument('--directions',nargs='+',choices=DIRS,default=['n']);parser.add_argument('--install',action='store_true');parser.add_argument('--attacks-only',action='store_true');args=parser.parse_args()
    images,provenance=seeds()
    if args.seeds:seed_board(images);return
    specs=json.loads((SOURCE/'rig.json').read_text(encoding='utf-8'))
    clips=[];records={}
    for d in args.directions:
        rig=Rig(images[d],specs[d])
        if not args.attacks_only:
            walk=[rig.pose(phase=i/16*math.tau) for i in range(16)]
            preview(walk,WORK/('walk_'+d),'walk_'+d)
            target=(OUT if args.install else WORK/'candidate')/('walk_'+d);target.mkdir(parents=True,exist_ok=True)
            for i,im in enumerate(walk):im.save(target/f'{i:03d}.png')
            clips.append(dict(action='walk',direction=d,resource=f'WebbedJuvenileMotion/walk_{d}',count=16,fps=24))
            records['walk_'+d]={'method':'layered source-pixel cutout gait; alternating fore/hind support; fixed body/root/colour','phaseSamples':16,'source':provenance[d]}
        if 'attack' in specs[d]:
            attack=[rig.pose(attack_frame=i) for i in range(28)];preview(attack,WORK/('attack_'+d),'attack_'+d)
            target=(OUT if args.install else WORK/'candidate')/('attack_'+d);target.mkdir(parents=True,exist_ok=True)
            for i,im in enumerate(attack):im.save(target/f'{i:03d}.png')
            clips.append(dict(action='attack',direction=d,resource=f'WebbedJuvenileMotion/attack_{d}',count=28,fps=24))
            method='shoulder-centred forward-kinematic arc with controlled elbow flex' if specs[d].get('attackModel')=='shoulder-arc' else 'two-bone single-claw articulation'
            records['attack_'+d]={'method':'source-pixel '+method+'; existing E timing; no model generation','source':provenance[d]}
        if args.install:
            if not args.attacks_only:outline(images[d]).save(OUT/f'idle_{d}.png')
            EVIDENCE.mkdir(parents=True,exist_ok=True)
            for action in ([] if args.attacks_only else ['walk'])+(['attack'] if 'attack' in specs[d] else []):
                for ext in ('.png','.gif'):
                    import shutil
                    shutil.copy2(WORK/(action+'_'+d+ext),EVIDENCE/(action+'_'+d+ext))
    if args.install:
        assert set(args.directions)==({'n','s'} if args.attacks_only else set(DIRS)),'Install the complete requested direction family together.'
        if args.attacks_only:
            preserved=json.loads((SOURCE/'integration.json').read_text(encoding='utf-8'))
            preserved['newClips'].update(records);preserved['rigSha256']=hashlib.sha256((SOURCE/'rig.json').read_bytes()).hexdigest()
            preserved['attackMotion']='shoulder-centred arc; constant bone lengths; modest elbow flex; 28 frames and original hit window retained'
            write_json(SOURCE/'integration.json',preserved)
            return
        write_json(OUT/'manifest.json',dict(version=1,clips=clips,strideWorldUnits=.7))
        original=OLD/'originals/webbed_juvenile_eight_views.png'
        write_json(SOURCE/'integration.json',dict(method='Existing local pixels only. No image/video model calls, purchases, or downloads.',source=str(original.relative_to(ROOT)).replace('\\','/'),sourceSha256=hashlib.sha256(original.read_bytes()).hexdigest(),frameSize=[256,256],rootTopLeft=[128,208],ppu=48,outlineNativePixels=1,originalEastAttackPreserved=True,westAttack='retained mirrored east',newClips=records,rigSha256=hashlib.sha256((SOURCE/'rig.json').read_bytes()).hexdigest()))

if __name__=='__main__':main()
