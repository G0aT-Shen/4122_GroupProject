"""Manual reference-led juvenile mesh/rig. Run in the dedicated Blender scene."""
import bpy,bmesh,math,json
from mathutils import Vector,Matrix
from pathlib import Path
ROOT=Path('E:/4122Game/4122_GroupProject')
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
TEXTURES=SOURCE/'textures';WORK=ROOT/'Temp/WebbedBlender'
WORK.mkdir(parents=True,exist_ok=True)
ELEV=math.radians(35);S,C=math.sin(ELEV),math.cos(ELEV)
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}

def material(name,color=None,image=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
    out=n.new('ShaderNodeOutputMaterial');em=n.new('ShaderNodeEmission');l.new(em.outputs[0],out.inputs['Surface'])
    if image:
        tex=n.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(image),check_existing=True);tex.interpolation='Closest';tex.extension='EXTEND'
        # Keep the painted colour clusters, with a small quantized geometric
        # light term rather than replacing them with flat cartoon shading.
        diffuse=n.new('ShaderNodeBsdfDiffuse');diffuse.inputs['Color'].default_value=(1,1,1,1)
        rgb=n.new('ShaderNodeShaderToRGB');l.new(diffuse.outputs[0],rgb.inputs[0])
        ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.interpolation='CONSTANT'
        stops=ramp.color_ramp.elements;stops[0].position=.10;stops[0].color=(.72,.72,.72,1);stops[1].position=.75;stops[1].color=(1,1,1,1)
        mid=stops.new(.36);mid.color=(.88,.88,.88,1)
        l.new(rgb.outputs[0],ramp.inputs[0]);mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
        l.new(tex.outputs['Color'],mix.inputs[1]);l.new(ramp.outputs['Color'],mix.inputs[2]);l.new(mix.outputs[0],em.inputs['Color'])
    else:
        # Input colours are sRGB samples from the source palette.
        col=[((x+.055)/1.055)**2.4 if x>.04045 else x/12.92 for x in color]
        em.inputs['Color'].default_value=(*col,1)
    return m

def fix_normals(mesh):
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free();mesh.update()

def projected_texture(obj):
    mesh=obj.data;mesh.materials.clear()
    for d in ANGLES:mesh.materials.append(MATS[d])
    uv=mesh.uv_layers.new(name='ExistingEightViewProjection')
    camera_dirs={d:Matrix.Rotation(-math.radians(a),3,'Z')@Vector((0,-C,S)) for d,a in ANGLES.items()}
    for face in mesh.polygons:
        d=max(ANGLES,key=lambda k:face.normal.dot(camera_dirs[k]))
        face.material_index=list(ANGLES).index(d);rot=Matrix.Rotation(math.radians(ANGLES[d]),3,'Z')
        for loop in face.loop_indices:
            p=rot@mesh.vertices[mesh.loops[loop].vertex_index].co
            x=128+48*p.x;y=208-48*(S*p.y+C*p.z)
            uv.data[loop].uv=(x/256,1-y/256)

def mesh_obj(name,verts,faces,mat=None,project=True):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update();fix_normals(mesh)
    obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj);obj.parent=MODEL
    for p in mesh.polygons:p.use_smooth=True
    if project:projected_texture(obj)
    elif mat:mesh.materials.append(mat)
    return obj

def ellipsoid(name,centre,scale,bone,mat=None,segments=24,rings=12):
    verts=[(centre[0],centre[1],centre[2]+scale[2])];faces=[]
    for r in range(1,rings):
        phi=math.pi*r/rings
        for k in range(segments):
            t=math.tau*k/segments
            verts.append((centre[0]+scale[0]*math.sin(phi)*math.cos(t),centre[1]+scale[1]*math.sin(phi)*math.sin(t),centre[2]+scale[2]*math.cos(phi)))
    bottom=len(verts);verts.append((centre[0],centre[1],centre[2]-scale[2]))
    for k in range(segments):faces.append((0,1+k,1+(k+1)%segments))
    for r in range(rings-2):
        for k in range(segments):
            a=1+r*segments+k;b=1+r*segments+(k+1)%segments;faces.append((a,b,b+segments,a+segments))
    for k in range(segments):faces.append((bottom,1+(rings-2)*segments+(k+1)%segments,1+(rings-2)*segments+k))
    obj=mesh_obj(name,verts,faces,mat,not bool(mat));bind(obj,[{bone:1}]*len(verts));return obj

def bind(obj,weights):
    for group in set(k for w in weights for k in w):obj.vertex_groups.new(name=group)
    for i,w in enumerate(weights):
        for group,value in w.items():
            if value>1e-6:obj.vertex_groups[group].add([i],value,'REPLACE')
    mod=obj.modifiers.new('Volume-preserving skeletal deformation','ARMATURE');mod.object=RIG;mod.use_deform_preserve_volume=True
    obj['authored_skinning']='Explicit joint loops and weights, dual-quaternion preserve volume; inspect extreme poses.'

def tube(name,points,radii,bones,radial=12):
    pts=[Vector(p) for p in points];centres=[];weights=[];rs=[]
    for seg in range(len(pts)-1):
        for t in [0,.25,.5,.75]:
            centres.append(pts[seg].lerp(pts[seg+1],t));rs.append(radii[seg]*(1-t)+radii[seg+1]*t)
            if len(bones)==1:w={bones[0]:1}
            elif seg==0:
                f=max(0,(t-.65)/.70);w={bones[0]:1-f,bones[1]:f}
            else:
                f=min(1,(t+.35)/.70);w={bones[0]:1-f,bones[1]:f}
            weights.append(w)
    centres.append(pts[-1]);rs.append(radii[-1]);weights.append({bones[-1]:1})
    verts=[];faces=[];vw=[]
    for i,p in enumerate(centres):
        tangent=(centres[min(i+1,len(centres)-1)]-centres[max(0,i-1)]).normalized()
        axis=Vector((0,1,0)) if abs(tangent.y)<.8 else Vector((1,0,0));u=tangent.cross(axis).normalized();v=tangent.cross(u).normalized()
        for k in range(radial):
            q=p+rs[i]*(math.cos(k*math.tau/radial)*u+math.sin(k*math.tau/radial)*v);verts.append(tuple(q));vw.append(weights[i])
    for r in range(len(centres)-1):
        for k in range(radial):a=r*radial+k;b=r*radial+(k+1)%radial;faces.append((a,b,b+radial,a+radial))
    faces.append(tuple(reversed(range(radial))));faces.append(tuple((len(centres)-1)*radial+k for k in range(radial)))
    obj=mesh_obj(name,verts,faces);bind(obj,vw);return obj

def line(name,points,radius,bone,mat):
    curve=bpy.data.curves.new(name,'CURVE');curve.dimensions='3D';curve.resolution_u=2;curve.bevel_depth=radius;curve.bevel_resolution=1
    spline=curve.splines.new('POLY');spline.points.add(len(points)-1)
    for p,co in zip(spline.points,points):p.co=(*co,1)
    obj=bpy.data.objects.new(name,curve);bpy.context.scene.collection.objects.link(obj);obj.parent=MODEL;obj.data.materials.append(mat)
    bpy.context.view_layer.objects.active=obj;obj.select_set(True);bpy.ops.object.convert(target='MESH');obj.select_set(False)
    bind(obj,[{bone:1}]*len(obj.data.vertices));return obj

def bones():
    data=bpy.data.armatures.new('Webbed skeleton');rig=bpy.data.objects.new('WebbedJuvenile_Rig',data);bpy.context.scene.collection.objects.link(rig);rig.parent=MODEL
    bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
    definitions={'root':((0,0,0),(0,0,.25),None),'pelvis':((0,.12,.70),(0,.08,1.0),'root'),'spine':((0,.08,1.0),(0,0,1.48),'pelvis'),'head':((0,0,1.48),(0,-.2,1.87),'spine')}
    for side,sign in [('R',1),('L',-1)]:
        sh=(sign*.43,-.02,1.48);el=(sign*.67,.10,.97);wr=(sign*.64,-.20,.55);hand=(sign*.64,-.36,.31)
        definitions.update({f'upper_arm.{side}':(sh,el,'spine'),f'forearm.{side}':(el,wr,f'upper_arm.{side}'),f'hand.{side}':(wr,hand,f'forearm.{side}'),
            f'thigh.{side}':((sign*.29,.16,.83),(sign*.49,-.20,.49),'pelvis'),f'shin.{side}':((sign*.49,-.20,.49),(sign*.43,.08,.16),f'thigh.{side}'),f'foot.{side}':((sign*.43,.08,.16),(sign*.46,-.25,.08),f'shin.{side}')})
    for name,(head,tail,parent) in definitions.items():
        b=data.edit_bones.new(name);b.head=head;b.tail=tail
        if parent:b.parent=data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(False);rig.show_in_front=True
    rig['joint_policy']='Shoulder circumduction, one-way elbow flex, wrist roll; fixed spatial bone lengths.'
    return rig

def head_mesh():
    rows=[(.30,.15,1.81,.15),(.19,.30,1.84,.24),(.02,.40,1.82,.28),(-.17,.38,1.75,.24),(-.34,.31,1.66,.17),(-.51,.23,1.59,.08),(-.65,.10,1.57,.035)]
    verts=[];faces=[];n=24
    for y,width,z,height in rows:
        for k in range(n):
            t=math.tau*k/n;verts.append((width*math.cos(t),y,z+height*math.sin(t)))
    for r in range(len(rows)-1):
        for k in range(n):a=r*n+k;b=r*n+(k+1)%n;faces.append((a,b,b+n,a+n))
    faces+=[tuple(reversed(range(n))),tuple((len(rows)-1)*n+k for k in range(n))]
    obj=mesh_obj('Head_muzzle_forehead',verts,faces);bind(obj,[{'head':1}]*len(verts))

def hands(side,sign):
    wrist=Vector((sign*.64,-.20,.55));axis=Vector((0,-.16,-.24)).normalized();wide=Vector((1,0,0));normal=axis.cross(wide).normalized()
    # Palm and webbing use an actual volume, with four separately modelled digits.
    centre=wrist+axis*.13;ellipsoid('Palm.'+side,centre,(.115,.10,.15),'hand.'+side)
    bases=[];tips=[]
    for k,(x,length) in enumerate([(-.13,.19),(-.045,.27),(.045,.25),(.13,.17)]):
        base=centre+wide*x+axis*.06;tip=base+axis*length+wide*x*.4
        tube(f'Digit{k}.{side}',[base,base.lerp(tip,.55)+normal*.025,tip],[.038,.029,.009],['hand.'+side],radial=8)
        bases.append(base);tips.append(tip)
    verts=[];faces=[]
    for k in range(3):
        pts=[bases[k],bases[k+1],bases[k+1].lerp(tips[k+1],.55),bases[k].lerp(tips[k],.58)]
        start=len(verts);verts += [tuple(p+normal*.012) for p in pts]+[tuple(p-normal*.012) for p in pts]
        faces += [(start,start+1,start+2,start+3),(start+7,start+6,start+5,start+4),(start,start+4,start+5,start+1),(start+1,start+5,start+6,start+2),(start+2,start+6,start+7,start+3),(start+3,start+7,start+4,start)]
    obj=mesh_obj('Finger_webbing.'+side,verts,faces);bind(obj,[{'hand.'+side:1}]*len(verts))

def foot(side,sign):
    centre=Vector((sign*.43,-.03,.11));ellipsoid('Foot_palm.'+side,centre,(.16,.23,.085),'foot.'+side)
    bases=[];tips=[]
    for k,(x,l) in enumerate([(-.16,.18),(-.05,.29),(.07,.27),(.17,.14)]):
        base=centre+Vector((x,-.10,0));tip=base+Vector((x*.35,-l,-.045));bases.append(base);tips.append(tip)
        tube(f'Toe{k}.{side}',[base,tip],[.044,.012],['foot.'+side],radial=8)
    verts=[];faces=[]
    for k in range(3):
        pts=[bases[k],bases[k+1],bases[k+1].lerp(tips[k+1],.8),bases[k].lerp(tips[k],.8)]
        i=len(verts);verts += [tuple(p+Vector((0,0,.018))) for p in pts]+[tuple(p-Vector((0,0,.018))) for p in pts]
        faces += [(i,i+1,i+2,i+3),(i+7,i+6,i+5,i+4),(i,i+4,i+5,i+1),(i+1,i+5,i+6,i+2),(i+2,i+6,i+7,i+3),(i+3,i+7,i+4,i)]
    obj=mesh_obj('Toe_webbing.'+side,verts,faces);bind(obj,[{'foot.'+side:1}]*len(verts))

def cloth():
    n=20;verts=[];faces=[]
    for r in range(3):
        for k in range(n):
            t=math.tau*k/n;z=[.89,.70,.49][r]
            if r==2:z-=.13*(.5+.5*math.sin(k*2.7))
            verts.append(([.33,.38,.40][r]*math.cos(t),.12+[.25,.30,.32][r]*math.sin(t),z))
    for r in range(2):
        for k in range(n):a=r*n+k;b=r*n+(k+1)%n;faces.append((a,b,b+n,a+n))
    obj=mesh_obj('Ragged_loincloth',verts,faces);bind(obj,[{'pelvis':1}]*len(verts))
    solid=obj.modifiers.new('Cloth thickness','SOLIDIFY');solid.thickness=.012

def animate():
    # All poses have 3D depth, with a fixed-length shoulder/elbow chain. The
    # phase structure follows the annotated side reference, authored in space.
    key_f=[0,2,4,7,9,11,12,13,14,16,19,22,25,27]
    pitch=[-13,-28,-78,-104,-130,-166,-205,-254,-305,-310,-310,-338,-359,-373]
    flex=[53,61,72,67,54,43,36,25,18,18,24,52,64,53]
    def lerp(f,values):
        for k in range(len(key_f)-1):
            if f<=key_f[k+1]:t=(f-key_f[k])/(key_f[k+1]-key_f[k]);return values[k]*(1-t)+values[k+1]*t
        return values[-1]
    # Keep the original crouched bind pose at the clip ends, avoiding a turn
    # through a full extra revolution during recovery.
    for f in range(28):
        bpy.context.scene.frame_set(f+1)
        for pb in RIG.pose.bones:pb.matrix_basis.identity()
        lean=math.radians(float(__import__('numpy').interp(f,[0,7,11,14,17,23,27],[0,-3,-2,11,9,3,0])))
        RIG.pose.bones['spine'].rotation_mode='XYZ';RIG.pose.bones['spine'].rotation_euler.x=lean
        bpy.context.view_layer.update()
        sh=RIG.pose.bones['upper_arm.R'].head.copy()
        rest_u=RIG.data.bones['upper_arm.R'].tail_local-RIG.data.bones['upper_arm.R'].head_local
        rest_l=RIG.data.bones['forearm.R'].tail_local-RIG.data.bones['forearm.R'].head_local
        a=math.radians(lerp(f,pitch));b=math.radians(lerp(f,flex));outside=.24
        length=rest_u.length;rad=math.sqrt(length*length-outside*outside)
        upper=Vector((outside,-rad*math.sin(a),-rad*math.cos(a)))
        u=upper.normalized();tangent=Vector((0,-math.cos(a),math.sin(a)))
        lower=rest_l.length*(u*math.cos(b)+tangent*math.sin(b))
        # Exact bind orientation fades in only over the first/last two samples.
        w=float(__import__('numpy').interp(f,[0,2,25,27],[0,1,1,0]))
        upper=(rest_u*(1-w)+upper*w).normalized()*rest_u.length
        lower=(rest_l*(1-w)+lower*w).normalized()*rest_l.length
        points=[sh,sh+upper,sh+upper+lower]
        for k,name in enumerate(['upper_arm.R','forearm.R']):
            pb=RIG.pose.bones[name];direction=(points[k+1]-points[k]).normalized()
            rot=RIG.data.bones[name].vector.normalized().rotation_difference(direction)
            mat=rot.to_matrix().to_4x4()@RIG.data.bones[name].matrix_local
            mat.translation=points[k];pb.matrix=mat;bpy.context.view_layer.update()
        hand=RIG.pose.bones['hand.R'];hand.rotation_mode='XYZ';hand.rotation_euler.y=math.radians(float(__import__('numpy').interp(f,[0,7,12,14,20,27],[0,-20,15,8,12,0])))
        for name in ['spine','upper_arm.R','forearm.R','hand.R']:
            pb=RIG.pose.bones[name];pb.keyframe_insert(data_path='location',frame=f+1);pb.keyframe_insert(data_path='rotation_quaternion' if pb.rotation_mode=='QUATERNION' else 'rotation_euler',frame=f+1);pb.keyframe_insert(data_path='scale',frame=f+1)
    RIG.animation_data.action.name='Reference_Overhead_Attack_28f'
    bpy.context.scene.frame_set(1)

def setup_render():
    scene=bpy.context.scene
    # Blender 5.2 reports this exact current engine through the live MCP read.
    scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=256;scene.render.resolution_y=256;scene.render.resolution_percentage=100
    scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
    scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.view_settings.exposure=0;scene.view_settings.gamma=1
    scene.render.fps=24;scene.frame_start=1;scene.frame_end=28
    scene.world.color=(.12,.12,.12)
    cam_data=bpy.data.cameras.new('Sprite_orthographic');cam=bpy.data.objects.new('Sprite_orthographic',cam_data);scene.collection.objects.link(cam)
    target=Vector((0,0,(80/48)/C));cam.location=target+Vector((0,-C*10,S*10));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam_data.type='ORTHO';cam_data.ortho_scale=256/48;scene.camera=cam
    light_data=bpy.data.lights.new('Fixed_upper_left','AREA');light=bpy.data.objects.new('Fixed_upper_left',light_data);scene.collection.objects.link(light)
    light.location=(-3,-4,7);light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler();light_data.energy=500;light_data.shape='DISK';light_data.size=4

def main():
    global MODEL,RIG,MATS
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    MODEL=bpy.data.objects.new('WebbedJuvenile_Model',None);bpy.context.scene.collection.objects.link(MODEL)
    MATS={d:material('Source_pixels_'+d,image=TEXTURES/f'projected_{d}.png') for d in ANGLES}
    gold=material('Source_eye_gold',(.76,.56,.25));black=material('Deep_ink',(.045,.058,.070));gill=material('Gills_muted_russet',(.24,.16,.15))
    RIG=bones()
    ellipsoid('Torso',(0,.08,1.18),(.39,.26,.48),'spine');ellipsoid('Hips',(0,.14,.83),(.34,.26,.22),'pelvis');ellipsoid('Neck',(0,-.04,1.49),(.23,.18,.20),'head')
    head_mesh()
    for side,sign in [('R',1),('L',-1)]:
        sh=(sign*.43,-.02,1.48);el=(sign*.67,.10,.97);wr=(sign*.64,-.20,.55)
        ellipsoid('Shoulder.'+side,sh,(.14,.14,.15),'spine')
        tube('Arm_continuous_skin.'+side,[sh,el,wr],[.125,.092,.065],[f'upper_arm.{side}',f'forearm.{side}'])
        hands(side,sign)
        tube('Leg_continuous_skin.'+side,[(sign*.29,.16,.83),(sign*.49,-.20,.49),(sign*.43,.08,.16)],[.20,.155,.075],[f'thigh.{side}',f'shin.{side}'])
        foot(side,sign)
        ellipsoid('Eye.'+side,(sign*.295,-.365,1.765),(.052,.050,.037),'head',gold,16,8)
        ellipsoid('Pupil.'+side,(sign*.313,-.401,1.765),(.019,.013,.029),'head',black,12,8)
        line('Brow.'+side,[(sign*.22,-.40,1.80),(sign*.30,-.39,1.82),(sign*.35,-.31,1.80)],.027,'head',black)
        for k in range(3):
            y=-.05+k*.067
            line(f'Gill{k}.{side}',[(sign*.362,y,1.72),(sign*.375,y+.03,1.60),(sign*.34,y+.07,1.51)],.012,'head',gill)
        for k in range(5):
            ellipsoid(f'Dorsal_scale{k}.{side}',(sign*(.12+.055*(k%2)),.12+k*.04,1.98-k*.075),(.06,.065,.04),'head',segments=12,rings=6)
    line('Mouth',[(-.24,-.50,1.57),(-.12,-.615,1.545),(0,-.66,1.54),(.12,-.615,1.545),(.24,-.50,1.57)],.013,'head',black)
    cloth();animate();setup_render()
    for image in bpy.data.images:
        if image.source=='FILE':image.pack()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'webbed_juvenile_v1.blend'))
    stats={'blender':bpy.app.version_string,'objects':len(bpy.context.scene.objects),'meshes':sum(o.type=='MESH' for o in bpy.context.scene.objects),'vertices':sum(len(o.data.vertices) for o in bpy.context.scene.objects if o.type=='MESH'),'bones':len(RIG.data.bones),'frames':28,'source':'existing eight-view artwork, manual geometry and explicit weights','status':'first prototype, requires visual review, not installed'}
    (WORK/'build-result.json').write_text(json.dumps(stats,indent=2)+'\n',encoding='utf-8');print(json.dumps(stats))

main()
