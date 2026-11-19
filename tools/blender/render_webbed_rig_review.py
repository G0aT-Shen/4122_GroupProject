"""Native-camera clay motion checks, before texture or Unity integration."""
import bpy,math,json
from pathlib import Path
ROOT=Path('E:/4122Game/4122_GroupProject');OUT=ROOT/'Temp/WebbedBlender/rig-motion';OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene;rig=bpy.data.objects['WebbedJuvenile_Rig'];model=bpy.data.objects['WebbedJuvenile_Model']
jobs=[('attack_'+d,yaw,'Attack_Shoulder_Arc_28f',f) for d,yaw in [('s',0),('e',90)] for f in [0,4,7,11,12,13,14,16,19,23,27]]
jobs += [('walk_'+d,yaw,'Walk_'+d+'_16f',f) for d,yaw in [('s',0),('e',90)] for f in [0,2,4,6,8,10,12,14]]
for d,yaw,action,frame in jobs:
    rig.animation_data.action=bpy.data.actions[action];scene.frame_set(frame+1);model.rotation_euler.z=math.radians(yaw);scene.render.filepath=str(OUT/d/f'{frame:03d}.png');Path(scene.render.filepath).parent.mkdir(parents=True,exist_ok=True);bpy.ops.render.render(write_still=True)
model.rotation_euler.z=0;rig.animation_data.action=bpy.data.actions['ReferencePose_s'];scene.frame_set(1)
(OUT/'complete.json').write_text(json.dumps(dict(rendered=len(jobs),texture=False,views=['s','e'],stage='clay motion review')))
print('Clay motion review rendered:',len(jobs))
