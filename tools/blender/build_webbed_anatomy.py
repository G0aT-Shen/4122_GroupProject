"""Reference-led, geometry-only fish/frog juvenile sculpt.

Coordinates are authored in native sprite pixels (48 px = 1 world unit).
The visual-hull experiment is NOT used as the final surface. Anatomical masses,
limb paths, webbing, facial planes and cloth are explicitly modelled here.
"""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector,Matrix
ROOT=Path('E:/4122Game/4122_GroupProject')
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
VERSION='v7'
OUT=ROOT/f'Temp/WebbedBlender/anatomy-{VERSION}';OUT.mkdir(parents=True,exist_ok=True)
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}
PX=48.;ELEV=20
PARTS=[];DETAILS=[]

def mesh(name,verts,faces,category='skin'):
    data=bpy.data.meshes.new(name);data.from_pydata([tuple(Vector(v)/PX) for v in verts],[],faces);data.update()
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free()
    obj=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(obj)
    for p in data.polygons:p.use_smooth=True
    if category!='cut':(PARTS if category=='skin' else DETAILS).append(obj)
    return obj

def ell(name,centre,scale,category='skin',rotation=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,location=Vector(centre)/PX)
    obj=bpy.context.object;obj.name=name;obj.scale=Vector(scale)/PX
    if rotation:obj.rotation_euler=rotation
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for p in obj.data.polygons:p.use_smooth=True
    if category!='cut':(PARTS if category=='skin' else DETAILS).append(obj)
    return obj

def tube(name,points,radii,radial=16,category='skin',flatten=1.):
    pts=[Vector(p) for p in points];verts=[];faces=[]
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        ref=Vector((0,1,0)) if abs(t.y)<.9 else Vector((1,0,0));u=t.cross(ref).normalized();v=t.cross(u).normalized()
        for j in range(radial):
            a=j*math.tau/radial;verts.append(p+radii[i]*(math.cos(a)*u+flatten*math.sin(a)*v))
    for i in range(len(pts)-1):
        for j in range(radial):
            a=i*radial+j;b=i*radial+(j+1)%radial;faces.append((a,b,b+radial,a+radial))
    faces+=[tuple(reversed(range(radial))),tuple((len(pts)-1)*radial+j for j in range(radial))]
    return mesh(name,verts,faces,category)

def loft(name,rows,n=32,head_shape=False):
    """Longitudinal cross sections: y, half width, lower z, upper z.

    Cubic interpolation gives continuous forehead/back curvature instead of
    the stacked horizontal planes visible in the rejected v4 blockout.
    """
    sampled=[]
    for i in range(len(rows)-1):
        a=Vector(rows[max(0,i-1)]);b=Vector(rows[i]);c=Vector(rows[i+1]);d=Vector(rows[min(len(rows)-1,i+2)])
        for j in range(5):
            t=j/5;sampled.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
    sampled.append(Vector(rows[-1]));verts=[];faces=[]
    for y,w,lo,hi in sampled:
        w=max(.4,w);z=(lo+hi)/2;h=(hi-lo)/2
        for k in range(n):
            a=k*math.tau/n;c=math.cos(a);s=math.sin(a)
            # A mild ridge on top and a flatter broad underside.
            zz=z+h*(s if s<0 else s**1.18)
            yy=.667*y-14.3 if head_shape else y
            verts.append((w*c,yy,zz))
    for i in range(len(sampled)-1):
        for k in range(n):a=i*n+k;b=i*n+(k+1)%n;faces.append((a,b,b+n,a+n))
    faces.extend([tuple(reversed(range(n))),tuple((len(sampled)-1)*n+j for j in range(n))])
    return mesh(name,verts,faces)

def head():
    return loft('Broad_fish_skull_and_blunt_muzzle',[(14,3,64,76),(9,7,61,83),(2,11,60,88),(-7,14,58,84),(-15,15.2,55,77),(-23,14,53.5,69.5),(-30,11,53.5,64.5),(-35,7,55,61.7),(-37,2,57,60)],head_shape=True)

def hand(side,sgn):
    # Flattened palm, four splayed fingers and recessed elastic webbing.
    centre=Vector((sgn*29,-29,20));ell('Palm.'+side,centre,(6.8,7,3.8))
    bases=[];tips=[]
    for k,(x,y,z) in enumerate([(-9,-7,15.5),(-2,-13,13.5),(6,-11,14),(13,-3,16)]):
        base=centre+Vector((sgn*(x*.40),-2,0));tip=Vector((sgn*(29+x),-29+y,z));mid=base.lerp(tip,.55)+Vector((0,0,1.2))
        tube(f'Finger_{k}.{side}',[base,mid,tip],[2.2,1.9,1.15],radial=10)
        ell(f'Finger_tip_{k}.{side}',tip,(1.2,1.4,1.0))
        bases.append(base);tips.append(tip)
    for k in range(3):
        # The V edge lies behind the fingertips; it does not fill the fan solid.
        a=bases[k];b=bases[k+1];c=b.lerp(tips[k+1],.78);e=a.lerp(tips[k],.76);middle=(c+e)/2+Vector((0,1.5,0))
        vv=[a,b,c,middle,e];verts=[v+Vector((0,0,1.15)) for v in vv]+[v-Vector((0,0,1.15)) for v in vv]
        faces=[(0,1,2,3,4),(9,8,7,6,5)]+[(j,(j+1)%5,(j+1)%5+5,j+5) for j in range(5)]
        mesh(f'Interdigital_web_{k}.{side}',verts,faces)

def foot(side,sgn):
    ell('Foot_pad.'+side,(sgn*18,24,10),(7.5,8,3.7))
    bases=[];tips=[]
    for k,(x,y) in enumerate([(10,17),(18,12),(27,16),(30,25)]):
        base=Vector((sgn*(18+(x-18)*.30),22,10));tip=Vector((sgn*x,y,8.5));bases.append(base);tips.append(tip)
        tube(f'Toe_{k}.{side}',[base,base.lerp(tip,.6)+Vector((0,0,.5)),tip],[2.2,1.65,.9],radial=10)
    for k in range(3):
        vv=[bases[k],bases[k+1],bases[k+1].lerp(tips[k+1],.85),bases[k].lerp(tips[k],.85)]
        verts=[p+Vector((0,0,1.2)) for p in vv]+[p-Vector((0,0,1.2)) for p in vv]
        mesh(f'Toe_web_{k}.{side}',verts,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])

def cloth():
    verts=[];faces=[]
    # Separate tapered strips with uneven triangular tears and side openings.
    count=10;irregular=[1,-1.5,2,-2,1.3,-1,2.2,-.5,1.6,-2.3]
    for j in range(count):
        a=-math.pi/2+j*math.tau/count;half=math.pi/count*1.03;start=len(verts)
        for row in range(2):
            for k,aa in enumerate([a-half,a,a+half]):
                rx=15.3+row*1.0;ry=17.3+row*.8
                if k==1:rx+=row*.7;ry+=row*.7
                y=24+ry*math.sin(aa)
                z=(40.5+.36*(y-24)) if row==0 else (32.5+.15*(y-24))
                verts.append((rx*math.cos(aa),y,z))
        tipa=a+(.07 if j%2 else -.09);y=24+18.6*math.sin(tipa)
        z=22.3+9*abs(math.cos(a))**.8+irregular[j]
        verts.append((17*math.cos(tipa),y,z))
        faces += [(start,start+1,start+4,start+3),(start+1,start+2,start+5,start+4),(start+3,start+4,start+6),(start+4,start+5,start+6)]
    obj=mesh('Separate_ragged_hip_cloth',verts,faces,'cloth')
    solid=obj.modifiers.new('Thin fabric thickness','SOLIDIFY');solid.thickness=.004
    return obj

def clay(name,value):
    m=bpy.data.materials.new(name);m.diffuse_color=(value,value,value,1);m.use_nodes=True
    bsdf=m.node_tree.nodes.get('Principled BSDF');bsdf.inputs['Base Color'].default_value=(value,value,value,1);bsdf.inputs['Roughness'].default_value=.85
    return m

def difference(obj,cut):
    bpy.context.view_layer.objects.active=obj;mod=obj.modifiers.new('Sculpted facial recess','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cut
    bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cut,do_unlink=True)

def main():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    head()
    # Forward-sloping torso and shoulder girdle, with almost no visible neck.
    loft('Continuous_hunched_torso',[(38,7,42,51),(32,12,36,57),(23,15,33,62),(12,17,37,69),(1,18.5,42,74),(-6,17,48,74),(-12,12,54,69)])
    for side,sgn in [('R',1),('L',-1)]:
        # Four-limb crouch: upper arms descend outward, forearms reach forward.
        ell('Scapula_deltoid.'+side,(sgn*18,-5,63),(6.3,7.5,8))
        tube('Upper_arm.'+side,[(sgn*18,-7,64.5),(sgn*25,-6,55),(sgn*33,-4,42)],[5.6,5.7,5.0])
        ell('Elbow_continuity.'+side,(sgn*33,-4,42),(5,5,5))
        tube('Long_forearm.'+side,[(sgn*33,-4,42),(sgn*32.5,-10,36),(sgn*30.5,-19,29),(sgn*28.5,-26,26)],[5,5.6,4.4,3.4])
        tube('Wrist_to_palm.'+side,[(sgn*28.5,-26,26),(sgn*29,-29,20)],[3.4,4.5])
        hand(side,sgn)
        # Bulky outward thigh; tibia folds BACK toward the low ankle.
        tube('Frog_haunch.'+side,[(sgn*11,24,45),(sgn*16,19,39),(sgn*20,11,30)],[7.5,9.2,7.0])
        tube('Folded_calf.'+side,[(sgn*20,11,30),(sgn*20,22,22),(sgn*18,29,15)],[5.8,4.8,3.3])
        foot(side,sgn)
    # Fuse skin only. This removes ball-and-tube seams before any future rigging.
    bpy.ops.object.select_all(action='DESELECT')
    for obj in PARTS:obj.select_set(True)
    bpy.context.view_layer.objects.active=PARTS[0];bpy.ops.object.join();body=bpy.context.object;body.name='WebbedJuvenile_Anatomy_Skin'
    body.data.remesh_voxel_size=.012;body.data.remesh_voxel_adaptivity=0;bpy.ops.object.voxel_remesh()
    smooth=body.modifiers.new('Sculpt joint transitions','SMOOTH');smooth.factor=.65;smooth.iterations=5;bpy.ops.object.modifier_apply(modifier=smooth.name)
    for p in body.data.polygons:p.use_smooth=True
    skin_mat=clay('Neutral skin clay - NO textures',.40);body.data.materials.clear();body.data.materials.append(skin_mat)
    # Anatomical facial details remain geometry, not painted identity cues.
    eye_mat=clay('Neutral recessed eye clay',.20)
    for side,sgn in [('R',1),('L',-1)]:
        cut=ell('Eye_socket_cutter.'+side,(sgn*11.8,-31.4,61.8),(4.5,3.5,2.8),'cut',rotation=(0,-sgn*math.radians(25),sgn*math.radians(25)))
        difference(body,cut)
        eye=ell('Small_recessed_eye.'+side,(sgn*12,-31.6,61.5),(3.5,2.2,1.5),'detail',rotation=(0,-sgn*math.radians(25),sgn*math.radians(25)));eye.data.materials.append(eye_mat)
        tube('Heavy_brow.'+side,[(sgn*7,-32.3,61.8),(sgn*11,-31.6,64),(sgn*15,-29.6,65.1)],[1,1.3,1],category='detail')
        for k in range(3):
            y=-17.6-k*2.6
            cut=ell(f'Gill_slit_cutter_{k}.{side}',(sgn*14.8,y,63),(.9,1,4),'cut',rotation=(math.radians(-18),0,0))
            difference(body,cut)
    # Incised lip across a blunt broad muzzle, not a protruding beak.
    tube('Lower_lip',[(-10,-34.3,55.2),(-6,-36.6,55.4),(0,-35,54.5),(6,-36.6,55.4),(10,-34.3,55.2)],[.65,.7,.65,.7,.65],category='detail')
    rag=cloth();rag.data.materials.append(clay('Neutral cloth clay - NO textures',.31))
    for o in DETAILS:
        if o.name in bpy.data.objects and o.type=='MESH' and not o.data.materials:o.data.materials.append(skin_mat)
    model=bpy.data.objects.new('WebbedJuvenile_Geometry_Review',None);bpy.context.scene.collection.objects.link(model)
    for obj in [body]+[x for x in DETAILS if x.name in bpy.data.objects]:obj.parent=model
    # Reference planes are viewport-only and do not affect render silhouettes.
    refs=bpy.data.collections.new('Existing eight views - viewport references');bpy.context.scene.collection.children.link(refs)
    refs.hide_render=True;refs.hide_viewport=True
    for d,angle in ANGLES.items():
        ref=bpy.data.objects.new('Reference_'+d,None);ref.empty_display_type='IMAGE';ref.data=bpy.data.images.load(str(SOURCE/f'textures/reference_{d}.png'),check_existing=True);ref.empty_display_size=256/48;ref['yaw']=angle;refs.objects.link(ref)
    scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
    scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.dither_intensity=0
    scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.world.color=(.14,.14,.14)
    s,c=math.sin(math.radians(ELEV)),math.cos(math.radians(ELEV));target=Vector((0,0,(80/48)/c))
    cam_data=bpy.data.cameras.new('Fixed_eight_view_camera');cam=bpy.data.objects.new(cam_data.name,cam_data);scene.collection.objects.link(cam);cam.location=target+Vector((0,-c*10,s*10));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam_data.type='ORTHO';cam_data.ortho_scale=256/48;scene.camera=cam
    for name,loc,energy,size in [('Key',(-3,-4,7),400,4),('Fill',(3,-2,4),130,5),('Rim',(0,4,5),190,4)]:
        ld=bpy.data.lights.new(name,'AREA');ld.energy=energy;ld.size=size;o=bpy.data.objects.new(name,ld);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type=='VIEW_3D':
            area.spaces.active.overlay.show_extras=False;area.spaces.active.overlay.show_relationship_lines=False
            r=area.spaces.active.region_3d;r.view_distance=4.8;r.view_location=(0,0,.95);r.view_rotation=cam.rotation_euler.to_quaternion();r.view_perspective='ORTHO'
    bpy.ops.object.select_all(action='DESELECT');body.select_set(True);bpy.context.view_layer.objects.active=body
    scene['review_status']='Geometry only; eight-direction visual review pending; no textures and no animation.'
    scene['user_requirement']='先把模型建对，挨个对比八向图，再贴图'
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/f'webbed_juvenile_geometry_{VERSION}.blend'))
    for d,yaw in ANGLES.items():
        model.rotation_euler.z=math.radians(yaw);scene.render.filepath=str(OUT/f'clay_{d}.png');bpy.ops.render.render(write_still=True)
    model.rotation_euler.z=0;bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/f'webbed_juvenile_geometry_{VERSION}.blend'))
    stats=dict(stage='geometry only, visual review pending',cameraElevation=ELEV,vertices=len(body.data.vertices),triangles=sum(len(p.vertices)-2 for p in body.data.polygons),textures=False,rig=False,model= str(SOURCE/f'webbed_juvenile_geometry_{VERSION}.blend'))
    (OUT/'build.json').write_text(json.dumps(stats,indent=2));print(json.dumps(stats))
main()
