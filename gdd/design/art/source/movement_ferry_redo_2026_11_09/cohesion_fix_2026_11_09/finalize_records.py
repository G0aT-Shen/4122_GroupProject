"""Record verified installation without assigning user art approval. Shen Hanyang."""
from pathlib import Path
import json,hashlib
H=Path(__file__).resolve().parent;R=H.parents[5];E=R/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
audit=read(E/'delivery-audit.json');assert audit['technicalStatus']=='passed' and not audit['fullMaterialCohesionComplete']
for filename in ['integration.json','candidate-manifest.json']:
    p=H/filename;d=read(p);d.update(status='runtime_verified_with_known_material_gaps',userApproved=False,fullMaterialCohesionComplete=False,verification=(E/'delivery-audit.json').relative_to(R).as_posix());write(p,d)
candidate=read(H/'candidate-manifest.json')
selected={'run-ne/attempt-2':'run_ne','dash-ne/attempt-3':'dash_ne','run-nw/attempt-1':'run_nw'}
for folder,name in selected.items():
    p=H/'results'/folder;spec=candidate['clips']['MovementFerry/'+name]
    proc=read(p/'processing.json');proc.update(selectedSourceFrames=spec['sourceFrames'],productionIntegrated=True,fps=spec['fps'],userApproved=False);write(p/'processing.json',proc)
    generation=read(p/'generation.json');generation.update(status='integrated_runtime_verified_pending_user_visual_review',productionIntegrated=True,userApproved=False,integratedResource='MovementFerry/'+name);write(p/'generation.json',generation)
for folder in ['run-ne/attempt-1','dash-ne/attempt-1']:
    p=H/'results'/folder/'generation.json';d=read(p);d.update(status='not_selected_reference_direction_too_close_to_straight_back',productionIntegrated=False,userApproved=False);write(p,d)
p=H.parent/'manifest.json';d=read(p);d['status']='runtime_verified_with_known_material_gaps';d['cohesionFix']['verification']=audit;write(p,d)
record=dict(author='Shen Hanyang',selectedNewClips=selected,technicalStatus=audit['technicalStatus'],fullMaterialCohesionComplete=False,userApproved=False,report=(R/'docs/development/movement-cohesion-fix-2026-11-09.md').relative_to(R).as_posix(),runtimeReview='docs/evidence/current/movement-cohesion-fix-2026-11-09/review.html',gitCommitOrPushPerformed=False)
write(H/'delivery.json',record);print(record)
