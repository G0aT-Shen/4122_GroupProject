"""Render every authored frame, with the same camera, in skin and clay."""
import bpy,math,json,time,sys
from pathlib import Path
ROOT=Path('E:/4122Game/4122_GroupProject');OUT=ROOT/'Temp/WebbedBlender/delivery-raw';OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene;rig=bpy.data.objects['WebbedJuvenile_Rig'];model=bpy.data.objects['WebbedJuvenile_Model']
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}
jobs=[]
for d,yaw in ANGLES.items():
    jobs.append((f'idle_{d}',yaw,'ReferencePose_'+d,0))
    jobs.extend((f'walk_{d}/{f:03d}',yaw,'Walk_'+d+'_16f',f) for f in range(16))
for d in ['s','e','n','w']:
    jobs.extend((f'attack_{d}/{f:03d}',ANGLES[d],'Attack_'+d+'_28f',f) for f in range(28))
jobs.extend((f'turntable/{f:03d}',f*360/48,'ReferencePose_e',0) for f in range(48))
saved={o.name:list(o.data.materials) for o in model.children if o.type=='MESH'}
def clay(name,value):
    m=bpy.data.materials.new(name);m.diffuse_color=(value,value,value,1);m.use_nodes=True
    m.node_tree.nodes.clear();p=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled');out=m.node_tree.nodes.new('ShaderNodeOutputMaterial');m.node_tree.links.new(p.outputs[0],out.inputs['Surface'])
    p.inputs['Base Color'].default_value=(value,value,value,1);p.inputs['Roughness'].default_value=.95
    return m
skin=clay('Delivery neutral clay',.4);cloth=clay('Delivery neutral cloth',.26);eye=clay('Delivery neutral eye',.12)
scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
scene.render.image_settings.color_mode='RGBA';scene.render.image_settings.color_depth='8';scene.render.dither_intensity=0
start=time.time()
for style in (['skin'] if '--skin-only' in sys.argv else ['skin','clay']):
    scene.render.use_freestyle=(style=='skin')
    for obj in model.children:
        if obj.type!='MESH':continue
        obj.data.materials.clear()
        if style=='skin':
            for m in saved[obj.name]:obj.data.materials.append(m)
        else:
            for i in range(max(1,len(saved[obj.name]))):obj.data.materials.append(cloth if 'cloth' in obj.name.lower() else eye if 'eye' in obj.name.lower() else skin)
    for j,(name,yaw,action,f) in enumerate(jobs):
        rig.animation_data.action=bpy.data.actions[action];scene.frame_set(f+1);model.rotation_euler.z=math.radians(yaw);bpy.context.view_layer.update()
        file=OUT/style/(name+'.png');file.parent.mkdir(parents=True,exist_ok=True);scene.render.filepath=str(file);bpy.ops.render.render(write_still=True)
        (OUT/'progress.json').write_text(json.dumps(dict(style=style,index=j+1,total=len(jobs),last=name,seconds=time.time()-start)))
for obj in model.children:
    if obj.type=='MESH':
        obj.data.materials.clear()
        for m in saved[obj.name]:obj.data.materials.append(m)
rig.animation_data.action=bpy.data.actions['ReferencePose_s'];scene.frame_set(1);model.rotation_euler.z=0
(OUT/'complete.json').write_text(json.dumps(dict(styles=['skin','clay'],perStyle=len(jobs),total=len(jobs)*2,seconds=time.time()-start,blender=bpy.app.version_string,cameraElevation=12,resolution=[512,512],ppu=48,root=[128,208],noPerFrameCrop=True,skinInk=True),indent=2))
print('DELIVERY RENDER COMPLETE',len(jobs)*2)
