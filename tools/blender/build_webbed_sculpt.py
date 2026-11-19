"""Eight-silhouette blockout for a geometry-only modelling review.

No textures, animation, or generated asset service. The starting volume is a
deterministic visual hull. Its interior anatomy still needs authored cleanup.
"""
import bpy,bmesh,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector
ROOT=Path('E:/4122Game/4122_GroupProject')
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
OUT=ROOT/'Temp/WebbedBlender/anatomy-v5';OUT.mkdir(parents=True,exist_ok=True)
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}
ELEV=20

def main():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    a=np.load(ROOT/f'Temp/WebbedBlender/silhouette-study/hull-{ELEV}-smooth.npz')
    occ=a['occupancy'];axes=[a['xs'],a['ys'],a['zs']];step=float(a['step'])
    verts=[];faces=[]
    for axis in range(3):
        for sign in [-1,1]:
            neighbour=np.roll(occ,-sign,axis=axis)
            sl=[slice(None)]*3;sl[axis]=-1 if sign==1 else 0;neighbour[tuple(sl)]=False
            indices=np.argwhere(occ&~neighbour)
            others=[x for x in range(3) if x!=axis]
            for idx in indices:
                start=len(verts);base=np.array([axes[k][idx[k]] for k in range(3)])
                for p,q in [(-1,-1),(1,-1),(1,1),(-1,1)]:
                    v=base.copy();v[axis]+=sign*step/2;v[others[0]]+=p*step/2;v[others[1]]+=q*step/2;verts.append(tuple(v/48))
                faces.append(tuple(range(start,start+4)))
    mesh=bpy.data.meshes.new('Eight_view_reference_hull');mesh.from_pydata(verts,[],faces);mesh.update()
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.001)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    obj=bpy.data.objects.new('WebbedJuvenile_Geometry_Blockout',mesh);bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    smooth=obj.modifiers.new('Only remove voxel stair steps','SMOOTH');smooth.factor=.7;smooth.iterations=15
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    for p in mesh.polygons:p.use_smooth=True
    mat=bpy.data.materials.new('Neutral_clay_no_texture');mat.diffuse_color=(.48,.48,.48,1);mat.use_nodes=True
    bsdf=mat.node_tree.nodes.get('Principled BSDF');bsdf.inputs['Base Color'].default_value=(.48,.48,.48,1);bsdf.inputs['Roughness'].default_value=.9
    mesh.materials.append(mat);obj['status']='Geometry study only. Visual hull does not solve anatomical concavities or rig topology.'
    scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
    scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.dither_intensity=0
    scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.world.color=(.2,.2,.2)
    elev=math.radians(ELEV);s,c=math.sin(elev),math.cos(elev)
    target=Vector((0,0,(80/48)/c));cam_data=bpy.data.cameras.new('Geometry_review_orthographic');cam=bpy.data.objects.new(cam_data.name,cam_data);scene.collection.objects.link(cam)
    cam.location=target+Vector((0,-c*10,s*10));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam_data.type='ORTHO';cam_data.ortho_scale=256/48;scene.camera=cam
    for name,loc,energy,size in [('Key',(-3,-4,7),450,5),('Fill',(3,-2,4),180,5),('Rim',(0,4,5),240,4)]:
        light_data=bpy.data.lights.new(name,'AREA');light_data.energy=energy;light_data.size=size;light=bpy.data.objects.new(name,light_data);scene.collection.objects.link(light);light.location=loc;light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
    # Open the dedicated modelling scene without exposing the failed v1 rig.
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.overlay.show_relationship_lines=False;space.overlay.show_extras=False
            space.region_3d.view_distance=4.6;space.region_3d.view_location=(0,0,1)
    scene['review_status']='eight-view silhouette blockout; no texture and no animation; not accepted'
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'webbed_juvenile_geometry_v5.blend'))
    (OUT/'build.json').write_text(json.dumps(dict(method='deterministic eight-silhouette visual hull, light smoothing',vertices=len(mesh.vertices),faces=len(mesh.polygons),elevation=ELEV,texture=False,accepted=False),indent=2))
    for d,yaw in ANGLES.items():
        obj.rotation_euler.z=math.radians(yaw);scene.render.filepath=str(OUT/f'clay_{d}.png');bpy.ops.render.render(write_still=True)
    obj.rotation_euler.z=0;bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'webbed_juvenile_geometry_v5.blend'))
    print('Geometry-only eight-view study saved and rendered; not accepted.')
main()
