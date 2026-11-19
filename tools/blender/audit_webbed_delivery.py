"""Measure actual Blender poses and the final sculpt; visual QA is separate."""
import bpy,bmesh,json,math,numpy as np
from pathlib import Path
ROOT=Path('E:/4122Game/4122_GroupProject');OUT=ROOT/'Temp/WebbedBlender/delivery-audit';OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene;rig=bpy.data.objects['WebbedJuvenile_Rig'];body=bpy.data.objects['WebbedJuvenile_Continuous_Anatomy'];model=bpy.data.objects['WebbedJuvenile_Model']
saved=(rig.animation_data.action,scene.frame_current,model.rotation_euler.z)
bm=bmesh.new();bm.from_mesh(body.data)
topology=dict(vertices=len(bm.verts),edges=len(bm.edges),faces=len(bm.faces),nonManifoldEdges=sum(not e.is_manifold for e in bm.edges),boundaryEdges=sum(e.is_boundary for e in bm.edges),volume=bm.calc_volume(signed=True))
bm.free();rows=[]
for action in bpy.data.actions:
    if not action.name.startswith(('Walk_','Attack_')) or 'Shoulder' in action.name:continue
    rig.animation_data.action=action
    for f in range(1,17 if action.name.startswith('Walk_') else 29):
        scene.frame_set(f);bpy.context.view_layer.update();gaps=[];lengths=[]
        for b in rig.pose.bones:
            lengths.append(abs((b.tail-b.head).length-rig.data.bones[b.name].length)*48)
            if b.bone.use_connect:gaps.append((b.head-b.parent.tail).length*48)
        u=rig.pose.bones['upper_arm.R'];l=rig.pose.bones['forearm.R'];angle=(u.tail-u.head).angle(l.tail-l.head)*180/math.pi
        evaluated=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=evaluated.to_mesh();me.calc_loop_triangles()
        v=np.empty(len(me.vertices)*3,dtype=np.float64);me.vertices.foreach_get('co',v);v=v.reshape(-1,3)
        t=np.empty(len(me.loop_triangles)*3,dtype=np.int32);me.loop_triangles.foreach_get('vertices',t);t=t.reshape(-1,3)
        volume=float(np.einsum('ij,ij->i',v[t[:,0]],np.cross(v[t[:,1]],v[t[:,2]])).sum()/6)
        evaluated.to_mesh_clear()
        rows.append(dict(action=action.name,frame=f-1,maxBoneLengthErrorPixels=max(lengths),maxConnectedGapPixels=max(gaps),rightElbowAngle=angle,skinVolume=volume,scaleAnimated=any((b.scale-__import__('mathutils').Vector((1,1,1))).length>1e-5 for b in rig.pose.bones)))
rig.animation_data.action=saved[0];scene.frame_set(saved[1]);model.rotation_euler.z=saved[2]
result=dict(topology=topology,poses=len(rows),maxBoneLengthErrorPixels=max(r['maxBoneLengthErrorPixels'] for r in rows),maxConnectedGapPixels=max(r['maxConnectedGapPixels'] for r in rows),scaleAnimated=any(r['scaleAnimated'] for r in rows),elbowAngleRange=[min(r['rightElbowAngle'] for r in rows),max(r['rightElbowAngle'] for r in rows)],skinVolumeRange=[min(r['skinVolume'] for r in rows),max(r['skinVolume'] for r in rows)],warning='Numerical checks do not establish lack of self-intersection, visual likeness, ergonomics, or art approval.',records=rows)
(OUT/'geometry-motion-audit.json').write_text(json.dumps(result,indent=2));print(json.dumps({k:v for k,v in result.items() if k!='records'}))
