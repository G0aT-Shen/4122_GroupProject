"""Render the same rig from fixed native sprite cameras; no per-frame recrop."""
import bpy,math,json,sys
from pathlib import Path
ROOT=Path('E:/4122Game/4122_GroupProject');OUT=ROOT/'Temp/WebbedBlender/v1/raw';OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene;model=bpy.data.objects['WebbedJuvenile_Model']
scene.render.image_settings.color_depth='8';scene.render.dither_intensity=0
full='--full' in sys.argv
jobs=[('static_s',0,0),('static_e',90,0),('static_n',180,0)]
jobs += [(f'attack_{d}/{f:03d}',yaw,f) for d,yaw in [('s',0),('e',90)] for f in (range(28) if full else [7,11,12,13,14,16,22,27])]
for name,yaw,frame in jobs:
    scene.frame_set(frame+1);model.rotation_euler.z=math.radians(yaw);bpy.context.view_layer.update()
    target=OUT/(name+'.png');target.parent.mkdir(parents=True,exist_ok=True);scene.render.filepath=str(target)
    bpy.ops.render.render(write_still=True)
    (OUT.parent/'progress.json').write_text(json.dumps(dict(last=name,jobs=len(jobs))),encoding='utf-8')
(OUT.parent/'complete.json').write_text(json.dumps(dict(rendered=len(jobs),full=full,blender=bpy.app.version_string,resolution=[256,256],ppu=48,rootTopLeft=[128,208],engine=scene.render.engine)),encoding='utf-8')
