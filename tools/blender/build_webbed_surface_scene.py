"""Build the editable continuous-surface sculpt and eight clay review views."""
from pathlib import Path
import bpy,numpy as np,math,json
from mathutils import Vector
ROOT=Path('E:/4122Game/4122_GroupProject')
# Reuse explicitly authored modelling helpers, without running the old scene.
code=(ROOT/'tools/blender/build_webbed_anatomy.py').read_text(encoding='utf-8')
exec(code.rsplit('\nmain()',1)[0],globals())
VERSION='v19';SURFACE_VERSION='v12';ELEV=12;OUT=ROOT/f'Temp/WebbedBlender/anatomy-{VERSION}';OUT.mkdir(parents=True,exist_ok=True)
exec((ROOT/'tools/blender/webbed_shape.py').read_text(),globals())

def transform_points(points,data):
    from mathutils.kdtree import KDTree
    if 'original' not in data:return [tuple(p) for p in points]
    kd=KDTree(len(data['original']))
    for i,p in enumerate(data['original']):kd.insert(p,i)
    kd.balance();out=[]
    for p in points:
        near=kd.find_n(p,10);den=sum(1/(d*d+4) for co,i,d in near);shift=sum((Vector(data['displacement'][i])/(d*d+4) for co,i,d in near),Vector())/den
        out.append(correct_rest_shape(Vector(p)+shift))
    return out

def run():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    data=np.load(ROOT/f'Temp/WebbedBlender/surface-{SURFACE_VERSION}/skin.npz')
    configure_rest_shape(data)
    body=mesh('WebbedJuvenile_Continuous_Anatomy',[correct_rest_shape(v) for v in data['vertices']],data['faces'])
    bpy.context.view_layer.objects.active=body;body.select_set(True)
    # Fitting is a sculpt operation; rebuild its surface before adding details.
    # The final closed mesh is audited after this operation, not inferred from
    # changes of triangle normals relative to the initial template.
    body.data.remesh_voxel_size=.012;body.data.remesh_voxel_adaptivity=0;bpy.ops.object.voxel_remesh()
    smooth=body.modifiers.new('Remove subpixel fitting ripples','SMOOTH');smooth.factor=.5;smooth.iterations=3;bpy.ops.object.modifier_apply(modifier=smooth.name)
    bm=bmesh.new();bm.from_mesh(body.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    bm.to_mesh(body.data);bm.free()
    def p(point):return transform_points([point],data)[0]
    skin=clay('Neutral clay - no textures',.40);body.data.materials.append(skin)
    eyes=clay('Neutral recessed eyes - no texture',.18)
    for side,sgn in [('R',1),('L',-1)]:
        cut=ell('Eye_recess_cutter.'+side,p((sgn*12.3,-26,65.3)),(4.5,4,2.9),'cut',rotation=(0,-sgn*math.radians(22),sgn*math.radians(25)));difference(body,cut)
        eye=ell('Recessed_almond_eye.'+side,p((sgn*12.5,-26.2,65.1)),(3.4,2.8,1.4),'detail',rotation=(0,-sgn*math.radians(22),sgn*math.radians(25)));eye.data.materials.append(eyes)
        tube('Slanted_brow.'+side,transform_points([(sgn*8,-28,66),(sgn*12,-26.6,68),(sgn*15,-23,68.8)],data),[.8,1.1,.7],category='detail')
        for j in range(3):
            y=-9-j*3.5
            cut=ell(f'Gill_recess_{j}.{side}',p((sgn*14,y,65)),(.9,.65,3.7),'cut',rotation=(math.radians(-16),0,0));difference(body,cut)
    # A closed short seam. A recessed boolean channel produced repeated
    # tiny contour edges resembling teeth after low-resolution ink rendering.
    mouth=tube('Closed_mouth_seam',transform_points([(-6,-36,58.4),(0,-38.2,58.2),(6,-36,58.4)],data),[.26,.30,.26],category='detail')
    mouth.data.materials.append(clay('Neutral closed mouth seam',.13))
    rag=cloth();rag.data.materials.append(clay('Neutral cloth clay - no texture',.29))
    coords=transform_points([v.co*PX for v in rag.data.vertices],data)
    for v,co in zip(rag.data.vertices,coords):v.co=Vector(co)/PX
    for obj in DETAILS:
        if obj.type=='MESH' and not obj.data.materials:obj.data.materials.append(skin)
    model=bpy.data.objects.new('WebbedJuvenile_Model',None);bpy.context.scene.collection.objects.link(model)
    for obj in [body]+DETAILS:obj.parent=model
    scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
    scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.dither_intensity=0
    scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.world.color=(.14,.14,.14)
    s,c=math.sin(math.radians(ELEV)),math.cos(math.radians(ELEV));target=Vector((0,0,(80/48)/c))
    cam_data=bpy.data.cameras.new('Fixed_orthographic_review');cam=bpy.data.objects.new(cam_data.name,cam_data);scene.collection.objects.link(cam);cam.location=target+Vector((0,-c*10,s*10));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam_data.type='ORTHO';cam_data.ortho_scale=256/48;scene.camera=cam
    for name,loc,energy,size in [('Key',(-3,-4,7),400,4),('Fill',(3,-2,4),150,5),('Rim',(0,4,5),190,4),('Low_front_fill',(0,-5,1),100,5)]:
        ld=bpy.data.lights.new(name,'AREA');ld.energy=energy;ld.size=size;o=bpy.data.objects.new(name,ld);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type=='VIEW_3D':
            area.spaces.active.overlay.show_extras=False;area.spaces.active.overlay.show_relationship_lines=False
            r=area.spaces.active.region_3d;r.view_distance=4.6;r.view_location=(0,0,.95);r.view_rotation=cam.rotation_euler.to_quaternion();r.view_perspective='ORTHO'
    bpy.ops.object.select_all(action='DESELECT');body.select_set(True);bpy.context.view_layer.objects.active=body
    scene['review_status']='geometry only; independent visual review pending; no texture or animation'
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/f'webbed_juvenile_geometry_{VERSION}.blend'))
    for d,yaw in ANGLES.items():
        model.rotation_euler.z=math.radians(yaw);scene.render.filepath=str(OUT/f'clay_{d}.png');bpy.ops.render.render(write_still=True)
    model.rotation_euler.z=0;bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/f'webbed_juvenile_geometry_{VERSION}.blend'))
    (OUT/'build.json').write_text(json.dumps(dict(version=VERSION,vertices=len(body.data.vertices),triangles=len(body.data.polygons),cameraElevation=ELEV,texture=False,rig=False,accepted=False),indent=2))
    print('Continuous anatomical surface built and eight clay views rendered. Review pending.')
run()
