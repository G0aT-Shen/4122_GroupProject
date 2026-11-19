"""Project actual 3D bone endpoints for an optional x-ray review overlay."""
import bpy,math,json
from pathlib import Path
from bpy_extras.object_utils import world_to_camera_view
ROOT=Path('E:/4122Game/4122_GroupProject');OUT=ROOT/'Temp/WebbedBlender/delivery-audit'
s=bpy.context.scene;r=bpy.data.objects['WebbedJuvenile_Rig'];m=bpy.data.objects['WebbedJuvenile_Model'];saved=(r.animation_data.action,s.frame_current,m.rotation_euler.z)
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45};result={}
for kind,dirs,count in [('attack',['s','e','n','w'],28),('walk',list(ANGLES),16)]:
    for d in dirs:
        r.animation_data.action=bpy.data.actions[('Attack_' if kind=='attack' else 'Walk_')+d+('_28f' if kind=='attack' else '_16f')];m.rotation_euler.z=math.radians(ANGLES[d]);rows=[]
        for f in range(count):
            s.frame_set(f+1);bpy.context.view_layer.update();row={}
            for b in r.pose.bones:
                pts=[]
                for p in [b.head,b.tail]:
                    q=world_to_camera_view(s,s.camera,r.matrix_world@p);pts.extend([round(q.x*256,3),round((1-q.y)*256,3)])
                row[b.name]=pts
            rows.append(row)
        result[kind+'_'+d]=rows
r.animation_data.action=saved[0];s.frame_set(saved[1]);m.rotation_euler.z=saved[2]
(OUT/'projected-bones.json').write_text(json.dumps(result,separators=(',',':')))
print('Projected actual bone endpoints for',sum(len(v) for v in result.values()),'poses; overlay is x-ray, not a visibility test.')
