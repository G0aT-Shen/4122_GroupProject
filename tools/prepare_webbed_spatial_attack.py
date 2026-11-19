"""Reference-guided 2.5D juvenile attack, using only existing sprite pixels.

The side video supplies phases, not a uniquely recoverable 3D motion capture.
An authored shoulder/elbow chain moves in depth, then projects to each view.
Each bone keeps its spatial length; projected lengths and near/far scales vary.
"""
from pathlib import Path
import argparse,json,math
import numpy as np
from PIL import Image,ImageDraw
import prepare_webbed_directional_motion as motion

ROOT=motion.ROOT
SOURCE=ROOT/'gdd/design/art/source/webbed_arm_reference_2026_11_15'
WORK=ROOT/'Temp/WebbedSpatialAttack'
OUT=ROOT/'docs/evidence/current/webbed-shoulder-arc-2026-11-15'
ELEVATION=math.radians(35)
S,C=math.sin(ELEVATION),math.cos(ELEVATION)

def spatial_pose(spec,d,f,reference):
    """x=anatomical outside, y=attack forward, z=up; camera at 35 degrees."""
    part=next(p for p in spec['limbs'] if p['id']==spec['attackingLimb'])
    j=np.array(part['joints'],float)
    # Depth cannot be measured from one side image. These near/far rest depths
    # place the upper arm behind the wrist, preserving the seed's frame-0 pose.
    facing=1 if d=='s' else -1
    lengths=[28.,30.]
    rest=[]
    for k in [0,1]:
        dx,dy=j[k+1]-j[k]
        depth=math.sqrt(max(1.,lengths[k]**2-dx*dx-dy*dy))*(-1 if k==0 else 1)*facing
        rest.append(np.array([dx,facing*(S*dy+C*depth),-C*dy+S*depth]))
    angles=np.degrees(np.unwrap(np.radians([r['imageUpperAngle'] for r in reference])))
    # Retarget the observed back-lift / overhead / forward-down phases. The
    # overhead pose needs an authored depth solution rather than screen rotation.
    observed=90-angles
    lift=np.interp(f,[0,3,6,8,10,11,12,13,14,19,23,27],[0,0,0,-8,-24,-30,-42,-13,0,0,0,0])
    theta=float(observed[f]+lift)
    start_theta=math.degrees(math.atan2(rest[0][1],-rest[0][2]))
    if f<=3:theta+=float(np.interp(f,[0,3],[start_theta-observed[0],0]))
    end_theta=start_theta+round((observed[-1]-start_theta)/360)*360
    if f>=23:theta+=float(np.interp(f,[23,27],[0,end_theta-observed[-1]]))
    theta=math.radians(theta)
    rest_bend=math.degrees(math.acos(float(np.clip(rest[0]@rest[1]/(lengths[0]*lengths[1]),-1,1))))
    bends=np.array([r['imageElbowBend'] for r in reference])
    bends=np.convolve(np.pad(bends,(1,1),mode='edge'),[.2,.6,.2],mode='valid')
    bend=float(np.clip(bends[f],18,88))
    if f<=3:bend+=float(np.interp(f,[0,3],[rest_bend-bends[0],0]))
    if f>=23:bend+=float(np.interp(f,[23,27],[0,rest_bend-bends[-1]]))
    # Natural lateral clearance keeps the arm outside the head at the top.
    outside=float(np.interp(f,[0,3,7,11,13,16,20,27],[rest[0][0],12,14,13,10,9,10,rest[0][0]]))
    radius=math.sqrt(lengths[0]**2-outside**2)
    upper=np.array([outside,radius*math.sin(theta),-radius*math.cos(theta)])
    # Bend around the elbow's hinge; the forearm also changes its facing as the
    # shoulder turns. Never reflect a 2D elbow or change either bone's length.
    u=upper/lengths[0]
    tangent=np.array([0,math.cos(theta),math.sin(theta)])
    lower=lengths[1]*(u*math.cos(math.radians(bend))+tangent*math.sin(math.radians(bend)))
    # Blend to the exact spatial rest orientation at either end. Spherical
    # normalization retains each spatial length during those short transitions.
    weight=float(np.interp(f,[0,3,23,27],[0,1,1,0]))
    for k,v in enumerate([upper,lower]):
        v[:]=rest[k]*(1-weight)+v*weight
        v[:]=v/np.linalg.norm(v)*lengths[k]
    points=np.array([[0,0,0],upper,upper+lower])
    shift=spec['attack'][f]['bodyShift']
    root=motion.body_point(j[0],shift)
    # Camera-space depth, positive towards camera, controls mild perspective.
    depths=facing*C*points[:,1]+S*points[:,2]
    rest_points=np.array([[0,0,0],rest[0],rest[0]+rest[1]])
    rest_depths=facing*C*rest_points[:,1]+S*rest_points[:,2]
    # Source views are illustrations, calibrated at rest rather than claiming
    # that a single inferred camera exactly explains every original seed.
    scales=1/(1-(depths-rest_depths)/230.)
    projected=np.column_stack([points[:,0],facing*S*points[:,1]-C*points[:,2]])*scales[:,None]+root
    return dict(points=points,projected=projected,depths=depths,scales=scales,
                shoulderPitch=math.degrees(theta),elbowFlex=bend,rest=rest,restDepths=rest_depths)

def warp_piece(pixels,src_a,src_b,dst_a,dst_b,width_scale):
    """Project a textured limb piece, shortening along its bone, keeping volume."""
    v=src_b-src_a;u=v/np.linalg.norm(v);n=np.array([-u[1],u[0]])
    w=dst_b-dst_a;size=max(.1,np.linalg.norm(w));d=w/size;perp=np.array([-d[1],d[0]])
    matrix=np.outer(w/np.linalg.norm(v),u)+np.outer(perp*width_scale,n)
    translation=dst_a-matrix@src_a
    return Image.fromarray(motion.cv2.warpAffine(pixels,np.column_stack([matrix,translation]).astype('float32'),(256,256),flags=motion.cv2.INTER_NEAREST,borderMode=motion.cv2.BORDER_CONSTANT))

def project_hand(pixels,j,state):
    """Project the palm's two spatial axes, including a modest forearm roll."""
    source_axis=j[2]-j[1];source_axis/=np.linalg.norm(source_axis)
    source_width=np.array([-source_axis[1],source_axis[0]])
    axis=(state['points'][2]-state['points'][1])/30.
    width=np.array([1.,0,0]);width-=axis*(width@axis);width/=np.linalg.norm(width)
    # Use the seed's transverse handedness. The palm tilts with its bone rather
    # than always billboarding perpendicular to the screen's forearm segment.
    width*=1 if source_width[0]>=0 else -1
    normal=np.cross(axis,width)
    roll=math.radians(state['palmRoll'])
    width=width*math.cos(roll)+normal*math.sin(roll)
    anchor=state['points'][2]
    def project(p):
        depth=state['facing']*C*p[1]+S*p[2]
        scale=1/(1-(depth-state['restDepths'][2])/230.)
        return np.array([p[0],state['facing']*S*p[1]-C*p[2]])*scale+state['root']
    origin=project(anchor);long_axis=(project(anchor+axis*12)-origin)/12
    cross_axis=(project(anchor+width*8)-origin)/8
    # A tiny thickness prevents a palm plane from disappearing at edge-on.
    if abs(np.cross(long_axis,cross_axis))<.16:
        n=np.array([-cross_axis[1],cross_axis[0]]);n/=np.linalg.norm(n)
        sign=1 if np.cross(n,cross_axis)*np.cross(long_axis,cross_axis)>=0 else -1
        long_axis+=n*.18*sign
    matrix=np.outer(long_axis,source_axis)+np.outer(cross_axis,source_width)
    translation=origin-matrix@j[2]
    return Image.fromarray(motion.cv2.warpAffine(pixels,np.column_stack([matrix,translation]).astype('float32'),(256,256),flags=motion.cv2.INTER_NEAREST,borderMode=motion.cv2.BORDER_CONSTANT))

def projected_arm(layer,joints,state):
    """Separate forearm/palm to avoid crushing the claw with a short forearm."""
    j=np.array(joints,float);p=state['projected'];pixels=np.array(layer)
    yy,xx=np.indices((256,256));xy=np.stack([xx,yy],axis=-1)
    a=j[1]-j[0];b=j[2]-j[1]
    bisector=a/np.linalg.norm(a)+b/np.linalg.norm(b);bisector/=np.linalg.norm(bisector)
    split=(xy-j[1])@bisector
    wrist=(xy-j[2])@(b/np.linalg.norm(b))
    masks=[split<=2,(split>=-2)&(wrist<=2),wrist>=-2]
    result=[]
    # Each piece has independent depth: limbs behind the head are genuinely
    # composited behind the body, while the near palm can cover the chest.
    for k,mask in enumerate(masks):
        part=pixels.copy();part[~mask]=0
        if k<2:
            near_scale=float(np.mean(state['scales'][k:k+2]))
            im=warp_piece(part,j[k],j[k+1],p[k],p[k+1],near_scale)
            depth=float(np.mean(state['depths'][k:k+2]))
        else:
            direction=(state['points'][2]-state['points'][1])/30.
            tip=state['points'][2]+direction*12
            facing=state['facing'];depth=facing*C*tip[1]+S*tip[2];scale=1/(1-(depth-state['restDepths'][2])/230.)
            im=project_hand(part,j,state)
        result.append((depth,im))
    return result

def make_frame(rig,spec,d,f,reference):
    state=spatial_pose(spec,d,f,reference);state['facing']=1 if d=='s' else -1
    shift=spec['attack'][f]['bodyShift'];state['root']=motion.body_point(next(p for p in spec['limbs'] if p['id']==spec['attackingLimb'])['joints'][0],shift)
    state['palmRoll']=float(np.interp(f,[0,3,7,11,13,14,18,23,27],[0,-12,-28,-12,24,12,12,6,0]))
    layers=[]
    for part,layer in rig.parts:
        if part['id']==spec['attackingLimb']:
            layers+=projected_arm(layer,part['joints'],state)
        else:
            root=motion.body_point(part['joints'][0],shift)
            layers.append((1 if part.get('depth',0)>0 else -1,motion.rigid_limb(layer,part['joints'][0],root)))
    result=Image.new('RGBA',(256,256))
    layers.append((0,motion.deform_body(rig.attack_body,shift,0)))
    for depth,im in sorted(layers,key=lambda x:x[0]):result.alpha_composite(im)
    return motion.outline(motion.remove_specks(result)),state

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--directions',nargs='+',choices=['s','n'],default=['s']);args=parser.parse_args()
    specs=json.loads((motion.SOURCE/'rig.json').read_text());ref=json.loads((SOURCE/'annotated-motion.json').read_text())['edited28'];seeds,_=motion.seeds()
    WORK.mkdir(parents=True,exist_ok=True);records={}
    for d in args.directions:
        rig=motion.Rig(seeds[d],specs[d]);frames=[];rows=[]
        path=WORK/('attack_'+d);path.mkdir(parents=True,exist_ok=True)
        for f in range(28):
            im,state=make_frame(rig,specs[d],d,f,ref);im.save(path/f'{f:03d}.png');frames.append(im)
            rows.append({k:v.tolist() if isinstance(v,np.ndarray) else v for k,v in state.items() if k!='rest'})
        motion.preview(frames,WORK/('attack_'+d),'空间挥击 '+d)
        records[d]=rows
    (WORK/'spatial-bones.json').write_text(json.dumps(records,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'directions':args.directions,'frames':28,'installed':False}))

if __name__=='__main__':main()
