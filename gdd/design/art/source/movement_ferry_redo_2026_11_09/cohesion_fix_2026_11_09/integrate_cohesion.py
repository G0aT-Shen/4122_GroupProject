"""Install reviewed fixed transforms with stable GUIDs and backup proof. Shen Hanyang."""
from pathlib import Path
import hashlib,json,shutil
from PIL import Image
H=Path(__file__).resolve().parent;R=H.parents[5];RES=R/'Assets/_Project/Resources'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,data):p.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
if (H/'integration.json').exists():raise RuntimeError('Integration exists; do not overwrite the before proof or reapply transforms.')
snapshot=json.loads((H/'before-runtime/snapshot.json').read_text())
assert len(snapshot['unchangedLegacyFiles'])==76
for path,digest in snapshot['unchangedLegacyFiles'].items():
    assert sha(R/path)==digest,('Legacy changed',path)
for item in snapshot['resourceFiles']:
    assert sha(RES/item['path'])==item['sha256'],('Runtime changed after backup',item['path'])
candidate=json.loads((H/'candidate-manifest.json').read_text());assert len(candidate['clips'])==40
movies={p.relative_to(R).as_posix():sha(p) for p in (RES/'MovementFerry/Movies').rglob('*') if p.is_file()};assert movies
changes=[]
for resource,spec in candidate['clips'].items():
    source=H/'candidates'/resource;dest=RES/resource;dest.mkdir(parents=True,exist_ok=True)
    names=[f'frame_{i:04d}.png' for i in range(spec['count'])]
    for name in names:
        im=Image.open(source/name);assert im.mode=='RGBA' and im.size==(256,160) and im.getbbox(),(resource,name)
    # Only obsolete owned frame files are removed, with original bytes/metas already in before-runtime.
    for old in sorted(dest.glob('frame_*.png')):
        if old.name not in names:
            assert (H/'before-runtime'/resource/old.name).exists(),old
            old.unlink();meta=Path(str(old)+'.meta')
            if meta.exists():meta.unlink()
    for name in names:shutil.copy2(source/name,dest/name)
    changes.append(dict(resource=resource,frames=[dict(name=n,sha256=sha(dest/n)) for n in names],transform=spec))
movement=json.loads((H/'before-runtime/MovementFerry/movement-manifest.json').read_text())
for resource,spec in candidate['clips'].items():
    if not resource.startswith('MovementFerry/'):continue
    action,direction=resource.split('/')[1].split('_');clip=next((c for c in movement['clips'] if c['action']==action and c['direction']==direction),None)
    if clip is None:clip=dict(action=action,direction=direction,resource=resource);movement['clips'].append(clip)
    clip.update(source=spec['source'],count=spec['count'],fps=spec['fps'],loop=action=='run')
movement['cohesionRecord']='gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09/integration.json'
write(RES/'MovementFerry/movement-manifest.json',movement)
ap=json.loads((H/'before-runtime/ActionPack04/manifest.json').read_text());ap['cohesionRecord']=movement['cohesionRecord'];ap['note']+=' 2026-11-09: fixed whole-clip 116/128 scale and fixed per-clip material colour matching to legacy CA01; original frame order and event markers preserved.';write(RES/'ActionPack04/manifest.json',ap)
retained=0
for item in snapshot['resourceFiles']:
    if item['path'].endswith('.meta') and (RES/item['path']).exists():assert sha(RES/item['path'])==item['sha256'],item['path'];retained+=1
for path,value in movies.items():assert sha(R/path)==value,path
write(H/'integration.json',dict(author='Shen Hanyang',status='integrated_pending_runtime_verification',userApproved=False,changes=changes,preservedMovies=movies,preservedExistingMetas=retained,legacySnapshot=snapshot['unchangedLegacyFiles'],sourceReplacement='NE run/dash generated again from legacy-derived textured reference; NW run newly generated; other movement/AP source frame order retained.'))
print(dict(clips=len(changes),movementClips=len(movement['clips']),existingMetasPreserved=retained,frames=sum(len(c['frames']) for c in changes)))
