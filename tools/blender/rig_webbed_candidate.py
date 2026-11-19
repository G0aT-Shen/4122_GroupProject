"""Fixed-length rig, reference poses, and authored spatial motion candidate.

Uses explicit local quaternions and connected chains. No bone scale animation,
no per-frame image deformation, and no per-direction changes to model shape.
"""
import bpy,math,json,numpy as np
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
from mathutils.kdtree import KDTree
ROOT=Path('E:/4122Game/4122_GroupProject');SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
OUT=ROOT/'Temp/WebbedBlender/rig-candidate';OUT.mkdir(parents=True,exist_ok=True)
PX=48.;ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}
exec((ROOT/'tools/blender/webbed_shape.py').read_text(),globals())
SURF=ROOT/'Temp/WebbedBlender/surface-v12';data=np.load(SURF/'skin.npz');spec=json.loads((SURF/'anatomy.json').read_text())
configure_rest_shape(data)
KD=KDTree(len(data['original']))
for i,co in enumerate(data['original']):KD.insert(co,i)
KD.balance()

def p(co):
    found=KD.find_n(co,10);den=sum(1/(d*d+4) for v,i,d in found);shift=sum((Vector(data['displacement'][i])/(d*d+4) for v,i,d in found),Vector())/den
    return Vector(correct_rest_shape(Vector(co)+shift))/PX

def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def qx(deg):return Quaternion((1,0,0),math.radians(deg))
def qy(deg):return Quaternion((0,1,0),math.radians(deg))
def qz(deg):return Quaternion((0,0,1),math.radians(deg))

def bone_definitions():
    d={'root':(Vector((0,0,0)),Vector((0,0,.20)),None),'pelvis':(p((0,24,40)),p((0,20,47)),'root'),'spine':(p((0,20,47)),p((0,-4,63)),'pelvis'),'neck':(p((0,-4,63)),p((0,-14,63)),'spine'),'head':(p((0,-14,63)),p((0,-24,75)),'neck')}
    for side in ['R','L']:
        a=spec['anchors'][side];sh,el,wr,ht=[p(a[k]) for k in ['shoulder','elbow','wrist','hand']];hip,knee,ankle,foot=[p(a[k]) for k in ['hip','knee','ankle','foot']]
        d.update({f'clavicle.{side}':(d['spine'][1],sh,'spine'),f'upper_arm.{side}':(sh,el,f'clavicle.{side}'),f'forearm.{side}':(el,wr,f'upper_arm.{side}'),f'hand.{side}':(wr,ht,f'forearm.{side}'),f'thigh.{side}':(hip,knee,'pelvis'),f'shin.{side}':(knee,ankle,f'thigh.{side}'),f'foot.{side}':(ankle,foot,f'shin.{side}')})
    return d

def make_rig(model):
    definitions=bone_definitions();arm=bpy.data.armatures.new('WebbedJuvenile_Anatomical_Skeleton');rig=bpy.data.objects.new('WebbedJuvenile_Rig',arm);bpy.context.scene.collection.objects.link(rig);rig.parent=model
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig;bpy.ops.object.mode_set(mode='EDIT')
    for name,(head,tail,parent) in definitions.items():
        b=arm.edit_bones.new(name);b.head=head;b.tail=tail
        if parent:
            b.parent=arm.edit_bones[parent];b.use_connect=(head-arm.edit_bones[parent].tail).length<1e-5
    bpy.ops.object.mode_set(mode='OBJECT');rig.show_in_front=False
    for pb in rig.pose.bones:pb.rotation_mode='QUATERNION';pb.location=(0,0,0);pb.scale=(1,1,1)
    rig['motion_policy']='Connected fixed-length chains; explicit local rotations; volume preserving skin; no animated scale.'
    return rig

def seg_distance(v,a,b):
    t=max(0,min(1,(v-a).dot(b-a)/(b-a).length_squared));return (v-(a+(b-a)*t)).length

def bone_weights(v,names):
    dd=[seg_distance(v,RIG.data.bones[n].head_local,RIG.data.bones[n].tail_local)*PX for n in names];m=min(dd)
    w=[math.exp(-(d-m)/3.2) for d in dd];total=sum(w);return {n:x/total for n,x in zip(names,w) if x/total>.015}

def bind_skin(obj):
    groups={n:obj.vertex_groups.new(name=n) for n in RIG.data.bones.keys()};count={};max_influences=0
    for vertex in obj.data.vertices:
        v=vertex.co;x,y,z=v*PX;ax=abs(x);side='R' if x>=0 else 'L'
        h=smooth((-y+4)/10)*smooth((z-54)/10)*smooth((21-ax)/5)
        head_part=smooth((-y+2)/10)
        spine=smooth((z-35)/25);w={'pelvis':(1-h)*(1-spine),'spine':(1-h)*spine,'neck':h*(1-head_part),'head':h*head_part}
        # Anatomical proximity avoids attaching the rear forearm surface to
        # the trunk, which otherwise leaves a stretched sheet during a swing.
        arm_names=[f'clavicle.{side}',f'upper_arm.{side}',f'forearm.{side}',f'hand.{side}']
        leg_names=[f'thigh.{side}',f'shin.{side}',f'foot.{side}']
        da=min(seg_distance(v,RIG.data.bones[n].head_local,RIG.data.bones[n].tail_local) for n in arm_names)*PX
        dl=min(seg_distance(v,RIG.data.bones[n].head_local,RIG.data.bones[n].tail_local) for n in leg_names)*PX
        arm=smooth((ax-16)/8)*smooth((18-y)/8)*smooth((dl-da+3)/7)
        if y<-12 and z<30 and ax>13:arm=1
        if arm>.001:
            names=[f'clavicle.{side}',f'upper_arm.{side}',f'forearm.{side}',f'hand.{side}'];a=bone_weights(v,names)
            if y<-16 and z<20:a={f'hand.{side}':1}
            w={k:a0*(1-arm) for k,a0 in w.items()}
            for n,ww in a.items():w[n]=w.get(n,0)+ww*arm
        leg=smooth(y/10)*smooth((49-z)/9)*smooth((ax-6)/7)*smooth((da-dl+3)/7)
        if leg>.001:
            a=bone_weights(v,[f'thigh.{side}',f'shin.{side}',f'foot.{side}'])
            if z<12:a={f'foot.{side}':1}
            w={k:a0*(1-leg) for k,a0 in w.items()}
            for n,ww in a.items():w[n]=w.get(n,0)+ww*leg
        w={k:value for k,value in sorted(w.items(),key=lambda kv:-kv[1])[:4] if value>.02};den=sum(w.values())
        max_influences=max(max_influences,len(w))
        for n,value in w.items():groups[n].add([vertex.index],value/den,'REPLACE');count[n]=count.get(n,0)+1
    mod=obj.modifiers.new('Anatomical volume-preserving skin','ARMATURE');mod.object=RIG;mod.use_deform_preserve_volume=True
    corrective=obj.modifiers.new('Smooth joint skin without changing bone lengths','CORRECTIVE_SMOOTH');corrective.factor=.65;corrective.iterations=6
    return dict(vertices=len(obj.data.vertices),maxInfluences=max_influences,groupCounts=count)

def bind_part(obj,bone):
    g=obj.vertex_groups.new(name=bone);g.add(list(range(len(obj.data.vertices))),1,'REPLACE');m=obj.modifiers.new('Skeleton deformation','ARMATURE');m.object=RIG;m.use_deform_preserve_volume=True

def solve_pose(world_delta=None,root_offset=None):
    world_delta=world_delta or {};root_offset=root_offset or Vector();matrices={};deltas={};basis={}
    for b in RIG.data.bones:
        parent=b.parent;inherited=deltas[parent.name] if parent else Quaternion();delta=world_delta.get(b.name,inherited);deltas[b.name]=delta
        rest=b.matrix_local;restq=rest.to_quaternion();want=delta@restq
        if parent:
            rel=parent.matrix_local.inverted()@rest;parentq=matrices[parent.name].to_quaternion();local=rel.to_quaternion().inverted()@parentq.inverted()@want
            mat=matrices[parent.name]@rel@local.to_matrix().to_4x4()
        else:
            local=restq.inverted()@want;mat=rest@local.to_matrix().to_4x4();mat.translation+=root_offset
        basis[b.name]=local;matrices[b.name]=mat
    return basis,matrices

def apply_pose(basis,root_offset=None,frame=None):
    for name,q in basis.items():
        pb=RIG.pose.bones[name];pb.rotation_quaternion=q
        pb.location=(RIG.data.bones['root'].matrix_local.to_quaternion().inverted()@(root_offset or Vector())) if name=='root' else (0,0,0)
        pb.scale=(1,1,1)
        if frame is not None:
            pb.keyframe_insert(data_path='rotation_quaternion',frame=frame)
            if name=='root':pb.keyframe_insert(data_path='location',frame=frame)

def ik_delta(a,target,pole,upper,lower):
    b1=RIG.data.bones[upper];b2=RIG.data.bones[lower];l1=b1.length;l2=b2.length;direction=target-a;length=max(abs(l1-l2)+1e-4,min(direction.length,l1+l2-1e-4));direction.normalize()
    bend=pole-a-direction*((pole-a).dot(direction))
    if bend.length<1e-5:bend=Vector((1,0,0))
    bend.normalize();c=max(-1,min(1,(l1*l1+length*length-l2*l2)/(2*l1*length)));joint=a+direction*(l1*c)+bend*(l1*math.sqrt(max(0,1-c*c)))
    # Data Bone.vector is relative to the parent bone; IK points are in
    # armature space. Use head_local/tail_local for the reference directions.
    v1=b1.tail_local-b1.head_local;v2=b2.tail_local-b2.head_local
    return v1.normalized().rotation_difference((joint-a).normalized()),v2.normalized().rotation_difference((target-joint).normalized())

def reference_pose(d):
    yaw=abs(ANGLES[d]);neck=65 if yaw==0 else 45 if yaw==180 else 0 if yaw==90 else 35 if yaw==45 else 25
    pitch=35 if yaw==0 else 18 if yaw==45 else 0
    wd={'neck':qx(-neck),'head':qx(pitch)}
    back=(1-math.cos(math.radians(yaw)))/2
    for side in ['R','L']:
        up=f'upper_arm.{side}';lo=f'forearm.{side}';wr=RIG.data.bones[lo].tail_local.copy()+Vector((0,7*back/PX,0));sh=RIG.data.bones[up].head_local;pole=RIG.data.bones[up].tail_local
        q1,q2=ik_delta(sh,wr,pole,up,lo);wd[up]=q1;wd[lo]=q2;wd[f'hand.{side}']=Quaternion()
    return wd

def new_action(name,poses):
    RIG.animation_data_create();RIG.animation_data.action=None
    previous={};target_checks=[]
    for f,pose in enumerate(poses):
        wd,offset=pose[:2];basis=solve_pose(wd,offset)[0]
        for n,q in basis.items():
            if n in previous and q.dot(previous[n])<0:q.negate()
            previous[n]=q.copy()
        apply_pose(basis,offset,f+1);bpy.context.scene.frame_set(f+1);bpy.context.view_layer.update()
        for bone,target in pose[2].items() if len(pose)>2 else []:
            target_checks.append(dict(frame=f,bone=bone,errorPixels=(RIG.pose.bones[bone].tail-target).length*PX))
    act=RIG.animation_data.action;act.name=name;act.use_fake_user=True
    ENDPOINT_CHECKS[name]=target_checks
    return act

def attack_poses(d='e'):
    keys=[0,2,4,7,9,11,12,13,14,16,19,22,25,27];ang=[0,14,52,90,125,165,205,250,310,315,320,343,355,360];flex=[0,5,15,18,9,-15,-30,-48,-53,-50,-40,-10,0,0]
    up=RIG.data.bones['upper_arm.R'];lo=RIG.data.bones['forearm.R'];hinge=(up.tail_local-up.head_local).cross(lo.tail_local-lo.head_local).normalized();poses=[];base=reference_pose(d)
    for f in range(28):
        a=float(np.interp(f,keys,ang));b=float(np.interp(f,keys,flex));lean=float(np.interp(f,[0,7,11,14,18,23,27],[0,-3,-2,11,8,2,0]));chest=qx(lean)
        add=float(np.interp(f,[0,4,11,14,18,24,27],[0,5,18,23,15,3,0]))
        arc=chest@qx(a)@qy(add)
        upper=arc@base['upper_arm.R'];fore=arc@Quaternion(hinge,math.radians(b))@base['forearm.R'];wrist=float(np.interp(f,[0,7,11,14,19,27],[0,-18,-8,15,8,0]))
        wd={**base,'spine':chest,'neck':chest@base['neck'],'head':chest@base['head']@qx(-lean*.4),'upper_arm.R':upper,'forearm.R':fore,'hand.R':arc@Quaternion(hinge,math.radians(b))@qx(wrist)@qy(float(np.interp(f,[0,10,14,20,27],[0,-15,18,8,0])))}
        # The other palm braces the torso with a fixed floor target.
        _,m=solve_pose(wd);bone=RIG.data.bones['upper_arm.L'];sh=m['clavicle.L']@RIG.data.bones['clavicle.L'].matrix_local.inverted()@bone.head_local
        target=RIG.data.bones['forearm.L'].tail_local;pole=RIG.data.bones['upper_arm.L'].tail_local
        q1,q2=ik_delta(sh,target,pole,'upper_arm.L','forearm.L');wd['upper_arm.L']=q1;wd['forearm.L']=q2;wd['hand.L']=Quaternion()
        poses.append((wd,Vector(),{'forearm.L':target}))
    return poses

def walk_poses(d):
    poses=[];base=reference_pose(d)
    def contact(t,lift):
        t=t%1
        return (-8.4+33.6*t,0.) if t<.5 else (8.4-16.8*smooth((t-.5)*2),lift*math.sin((t-.5)*math.tau))
    for f in range(16):
        phase=f/16*math.tau;offset=Vector((0,0,(.8+.8*math.cos(phase*2))/PX));wd={**base,'pelvis':qz(2*math.sin(phase)),'spine':qx(1.8*math.sin(phase*2))@qz(-1.5*math.sin(phase))}
        _,m=solve_pose(wd,offset);targets={}
        for side,s in [('R',1),('L',-1)]:
            t=f/16+(0 if s==1 else .5);stride,lift=contact(t,4.5)
            up=f'thigh.{side}';lo=f'shin.{side}';hip=m['pelvis']@RIG.data.bones['pelvis'].matrix_local.inverted()@RIG.data.bones[up].head_local
            target=RIG.data.bones[lo].tail_local+Vector((0,stride/PX,lift/PX));pole=RIG.data.bones[up].tail_local+Vector((s*.03,0,0));q1,q2=ik_delta(hip,target,pole,up,lo);wd[up]=q1;wd[lo]=q2;wd[f'foot.{side}']=Quaternion();targets[lo]=target
            stride,lift=contact(t+.5,3.5)
            up=f'upper_arm.{side}';lo=f'forearm.{side}';sh=m[f'clavicle.{side}']@RIG.data.bones[f'clavicle.{side}'].matrix_local.inverted()@RIG.data.bones[up].head_local
            back=(1-math.cos(math.radians(abs(ANGLES[d]))))/2
            target=RIG.data.bones[lo].tail_local+Vector((0,(stride+7*back)/PX,lift/PX));pole=RIG.data.bones[up].tail_local;qr,ql=ik_delta(sh,target,pole,up,lo);wd[up]=qr;wd[lo]=ql;wd[f'hand.{side}']=Quaternion();targets[lo]=target
        poses.append((wd,offset,targets))
    return poses

def audit(action):
    RIG.animation_data.action=action;records=[]
    for f in range(1,29):
        bpy.context.scene.frame_set(f);bpy.context.view_layer.update();gaps=[];errs=[]
        for b in RIG.pose.bones:
            errs.append(abs((b.tail-b.head).length-RIG.data.bones[b.name].length))
            if RIG.data.bones[b.name].use_connect:gaps.append((b.head-b.parent.tail).length)
        records.append(dict(frame=f,maxBoneLengthError=max(errs),maxConnectedJointGap=max(gaps),scalesAnimated=any((Vector(b.scale)-Vector((1,1,1))).length>1e-5 for b in RIG.pose.bones)))
    return records

def main():
    global RIG,ENDPOINT_CHECKS
    ENDPOINT_CHECKS={}
    model=bpy.data.objects['WebbedJuvenile_Model'];body=bpy.data.objects['WebbedJuvenile_Continuous_Anatomy']
    if 'WebbedJuvenile_Rig' in bpy.data.objects:bpy.data.objects.remove(bpy.data.objects['WebbedJuvenile_Rig'],do_unlink=True)
    for obj in model.children:
        if obj.type=='MESH':
            for mod in list(obj.modifiers):
                if mod.type in ['ARMATURE','CORRECTIVE_SMOOTH']:obj.modifiers.remove(mod)
            obj.vertex_groups.clear()
    for act in list(bpy.data.actions):
        if act.name.startswith(('ReferencePose_','Walk_','Attack_')):bpy.data.actions.remove(act)
    RIG=make_rig(model)
    stats=bind_skin(body)
    for obj in model.children:
        if obj.type!='MESH' or obj==body:continue
        bind_part(obj,'pelvis' if 'cloth' in obj.name.lower() else 'head')
    reference={d:new_action('ReferencePose_'+d,[(reference_pose(d),Vector())]) for d in ANGLES}
    attack=new_action('Attack_Shoulder_Arc_28f',attack_poses('e'))
    attacks={d:new_action('Attack_'+d+'_28f',attack_poses(d)) for d in ['s','e','n','w']}
    walks={d:new_action('Walk_'+d+'_16f',walk_poses(d)) for d in ANGLES}
    checks=audit(attack);(OUT/'rig-audit.json').write_text(json.dumps(dict(weighting=stats,bones=len(RIG.data.bones),attack=checks,endpointChecks=ENDPOINT_CHECKS,sourceReference='authored from the existing E reference; W is the same spatial animation viewed from the other side; not mocap'),indent=2))
    scene=bpy.context.scene;scene.render.fps=24;scene.frame_start=1;scene.frame_end=28
    for d,yaw in ANGLES.items():
        RIG.animation_data.action=reference[d];scene.frame_set(1);model.rotation_euler.z=math.radians(yaw);scene.render.filepath=str(OUT/f'clay_{d}.png');bpy.ops.render.render(write_still=True)
    RIG.animation_data.action=reference['s'];scene.frame_set(1);model.rotation_euler.z=0
    scene['review_status']='Rig and reference poses authored; clay visual review and skin deformation review pending; no textures.'
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'webbed_juvenile_rig_candidate.blend'))
    print(json.dumps(dict(bones=len(RIG.data.bones),actions=len(bpy.data.actions),vertices=stats['vertices'],lengthError=max(r['maxBoneLengthError'] for r in checks),jointGap=max(r['maxConnectedJointGap'] for r in checks),scaleAnimated=any(r['scalesAnimated'] for r in checks))))
main()
