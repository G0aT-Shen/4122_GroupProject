"""Stable, part-aware UVs using only material patches from the local artwork."""
import bpy,math,json
from pathlib import Path
from mathutils import Vector
ROOT=Path('E:/4122Game/4122_GroupProject');SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
OUT=ROOT/'Temp/WebbedBlender/textured-candidate';OUT.mkdir(parents=True,exist_ok=True)
PATCHES=['head','back','arm','haunch','palm','belly','cloth','gill']
PX=48;ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}

def linear(c):return ((c+.055)/1.055)**2.4 if c>.04045 else c/12.92

def material(name,color=None,atlas=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
    out=n.new('ShaderNodeOutputMaterial');em=n.new('ShaderNodeEmission');l.new(em.outputs[0],out.inputs['Surface'])
    if color:em.inputs['Color'].default_value=(*[linear(x/255) for x in color],1)
    else:
        tex=n.new('ShaderNodeTexImage');tex.image=atlas;tex.interpolation='Closest';tex.extension='EXTEND'
        coord=n.new('ShaderNodeUVMap');coord.uv_map='LocalMaterialPatches';l.new(coord.outputs['UV'],tex.inputs['Vector'])
        geo=n.new('ShaderNodeNewGeometry');dot=n.new('ShaderNodeVectorMath');dot.operation='DOT_PRODUCT';dot.inputs[1].default_value=(-.40,-.46,.79);l.new(geo.outputs['Normal'],dot.inputs[0])
        remap=n.new('ShaderNodeMath');remap.operation='MULTIPLY_ADD';remap.inputs[1].default_value=.5;remap.inputs[2].default_value=.5;l.new(dot.outputs['Value'],remap.inputs[0])
        ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.interpolation='CONSTANT'
        stops=ramp.color_ramp.elements;stops[0].position=.22;stops[0].color=(.34,.34,.34,1);stops[1].position=.76;stops[1].color=(1.05,1.05,1.05,1)
        middle=stops.new(.48);middle.color=(.60,.60,.60,1)
        upper=stops.new(.65);upper.color=(.83,.83,.83,1)
        l.new(remap.outputs[0],ramp.inputs[0]);mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
        l.new(tex.outputs['Color'],mix.inputs[1]);l.new(ramp.outputs['Color'],mix.inputs[2])
        ao=n.new('ShaderNodeAmbientOcclusion');ao.inputs['Distance'].default_value=.10
        shade=n.new('ShaderNodeMixRGB');shade.blend_type='MULTIPLY';shade.inputs[0].default_value=.6;l.new(mix.outputs[0],shade.inputs[1]);l.new(ao.outputs['Color'],shade.inputs[2]);l.new(shade.outputs[0],em.inputs['Color'])
    return m

def kind(p,normal):
    x,y,z=p;ax=abs(x)
    if ax<12 and -12<y<12 and 40<z<62 and normal.y<.35:return 'belly'
    if y<-8 and z>54 and ax<21:
        if ax>11.5 and -21<y<-5 and 56<z<69:
            band=(y+21)%3.5
            return 'gill' if band<1.8 else 'belly'
        return 'head'
    if z<23 and y<-8:return 'palm'
    if z<11 and (y<20 or ax>25):return 'palm'
    if y<5 and ax<13 and 40<z<57:return 'belly'
    if y>1 and z<46:return 'haunch'
    if ax>20 and y<13:return 'arm'
    return 'back'

def atlas_uv(obj,forced=None):
    mesh=obj.data;mesh.materials.clear();mesh.materials.append(SKIN)
    uv=mesh.uv_layers.get('LocalMaterialPatches') or mesh.uv_layers.new(name='LocalMaterialPatches')
    uv.active_render=True;mesh.uv_layers.active=uv
    for f in mesh.polygons:
        centre=f.center*PX;name=forced or kind(centre,f.normal);i=PATCHES.index(name)
        # Rest-space cubic projection gives roughly one texel per native
        # pixel. UVs deform with the surface, never switch with the camera.
        rig=bpy.data.objects['WebbedJuvenile_Rig'];side='R' if centre.x>=0 else 'L'
        def cylinder(p,bone,radius):
            b=rig.data.bones[bone];origin=b.head_local*PX;axis=(b.tail_local-b.head_local).normalized()
            ref=Vector((1,0,0)) if abs(axis.x)<.8 else Vector((0,1,0));u=axis.cross(ref).normalized();v=axis.cross(u).normalized();q=p-origin
            return (math.atan2(q.dot(u),q.dot(v))*radius,q.dot(axis))
        if name=='head' or name=='gill':coord=(lambda p:(p.x,p.y+.4*p.z)) if centre.z>67 else (lambda p:(p.y,p.z))
        elif name=='arm':
            names=[f'upper_arm.{side}',f'forearm.{side}'];bone=min(names,key=lambda n:(centre-(rig.data.bones[n].head_local+rig.data.bones[n].tail_local)*PX*.5).length)
            coord=lambda p:cylinder(p,bone,4.5)
        elif name=='haunch':coord=lambda p:cylinder(p,f'thigh.{side}',7)
        elif name=='palm':coord=lambda p:(p.x,p.y)
        elif name=='cloth':coord=lambda p:(p.x,p.z+.5*p.y)
        else:coord=lambda p:cylinder(p,'spine',15)
        uc,vc=coord(centre);u0=math.floor(uc/56)*56;v0=math.floor(vc/56)*56
        for li in f.loop_indices:
            p=mesh.vertices[mesh.loops[li].vertex_index].co*PX
            u,v=coord(p)
            # Unwrap atan2 across its seam within each tiny mesh polygon.
            if name in ['arm','haunch','back','belly']:
                radius=4.5 if name=='arm' else 7 if name=='haunch' else 15
                while u-uc>math.pi*radius:u-=math.tau*radius
                while u-uc<-math.pi*radius:u+=math.tau*radius
            u=u-u0+4;v=v-v0+4
            uv.data[li].uv=((i%4*64+u)/256,1-(i//4*64+v)/128)

def main():
    global SKIN
    atlas=bpy.data.images.load(str(SOURCE/'textures/webbed_material_atlas.png'),check_existing=True);atlas.reload();atlas.pack()
    SKIN=material('Existing pixel clusters - stable anatomical UV',atlas=atlas)
    dark=material('Original dark edge palette',(18,25,34));amber=material('Source amber iris',(183,154,92))
    model=bpy.data.objects['WebbedJuvenile_Model'];body=bpy.data.objects['WebbedJuvenile_Continuous_Anatomy']
    atlas_uv(body)
    for obj in model.children:
        if obj.type!='MESH' or obj==body:continue
        if 'eye' in obj.name.lower():
            obj.data.materials.clear();obj.data.materials.append(amber);obj.data.materials.append(dark)
            for f in obj.data.polygons:
                # Slit pupil is in the actual almond-eye geometry.
                f.material_index=1 if abs(f.center.x*PX)<.65 else 0
        elif 'brow' in obj.name.lower() or 'mouth_seam' in obj.name.lower():obj.data.materials.clear();obj.data.materials.append(dark)
        else:atlas_uv(obj,'cloth' if 'cloth' in obj.name.lower() else 'head')
    scene=bpy.context.scene;rig=bpy.data.objects['WebbedJuvenile_Rig']
    scene.render.use_freestyle=True
    fs=scene.view_layers[0].freestyle_settings;lines=fs.linesets[0] if len(fs.linesets) else fs.linesets.new('Fine silhouette and overlap ink')
    lines.select_silhouette=True;lines.select_border=True;lines.select_crease=False;lines.select_contour=True;lines.select_external_contour=True
    lines.linestyle.color=(.008,.012,.020);lines.linestyle.thickness=1.4
    scene['review_status']='Part-aware source-pixel UV texture and spatial animation candidate; user visual approval pending.'
    for d,yaw in ANGLES.items():
        rig.animation_data.action=bpy.data.actions['ReferencePose_'+d];scene.frame_set(1);model.rotation_euler.z=math.radians(yaw)
        scene.render.filepath=str(OUT/f'static_{d}.png');bpy.ops.render.render(write_still=True)
    rig.animation_data.action=bpy.data.actions['ReferencePose_s'];scene.frame_set(1);model.rotation_euler.z=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'webbed_juvenile_textured_candidate.blend'))
    (OUT/'texture-audit.json').write_text(json.dumps(dict(uvLayers=[u.name for u in body.data.uv_layers],imagePacked=atlas.packed_file is not None,patches=PATCHES,method='part-aware rest-space UV; source material patches; no whole-character projection; no generation model',approved=False),indent=2))
    print('Source-pixel UV material applied; eight candidate views rendered.')
main()
