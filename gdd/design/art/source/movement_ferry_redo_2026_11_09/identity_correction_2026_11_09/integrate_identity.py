"""Install only six reviewed replacements, preserving GUIDs and reversible backups. Shen Hanyang."""
from pathlib import Path
import hashlib,json,shutil
from PIL import Image
here=Path(__file__).resolve().parent;root=here.parents[5]
runtime=root/'Assets/_Project/Resources/MovementFerry';manifest_path=runtime/'movement-manifest.json'
backup=here/'before-runtime'
if backup.exists():raise RuntimeError('Backup exists: do not repeat integration; review the recorded result first.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def fingerprint(folder):return {p.relative_to(root).as_posix():sha(p) for p in sorted(folder.rglob('*')) if p.is_file()}
manifest=json.loads(manifest_path.read_text())
names=['run-ne','run-se','dash-se','run-sw','dash-sw','dash-nw']
sources={name:here/'results'/name/'attempt-1' for name in names};sources['run-ne']=here/'results/run-ne-repair'
plans=[]
for name,folder in sources.items():
 proc=json.loads((folder/'processing.json').read_text());selected=proc['selectedSourceFrames']
 assert len(selected)>=2,(name,selected)
 for i in selected:
  p=folder/'normalized'/f'{i:04d}.png';im=Image.open(p)
  assert im.size==(256,160) and im.mode=='RGBA' and im.getbbox(),p
 plans.append((name,folder,proc,selected))
preserved={'dashNe':fingerprint(runtime/'dash_ne'),
 'legacy':{p.relative_to(root).as_posix():sha(p) for p in (root/'Assets/_Project/Resources/CA01VideoTrial').rglob('*') if p.is_file()},
 'movies':fingerprint(runtime/'Movies')}
assert preserved['movies'],'Movie preservation proof must cover real files'
backup.mkdir();shutil.copy2(manifest_path,backup/manifest_path.name)
for name in names:shutil.copytree(runtime/name.replace('-','_'),backup/name.replace('-','_'))
write(backup/'preserved-fingerprints.json',preserved)
changes=[]
for name,folder,proc,selected in plans:
 action,direction=name.split('-');target=runtime/(action+'_'+direction)
 expected={f'frame_{j:04d}.png' for j in range(len(selected))}
 for extra in list(target.glob('*.png')):
  if extra.name not in expected:
   dest=backup/'removed-extra-frames'/target.name;dest.mkdir(parents=True,exist_ok=True)
   shutil.move(str(extra),dest/extra.name)
   meta=Path(str(extra)+'.meta')
   if meta.exists():shutil.move(str(meta),dest/meta.name)
 mapping=[]
 for j,i in enumerate(selected):
  p=folder/'normalized'/f'{i:04d}.png';dest=target/f'frame_{j:04d}.png';shutil.copy2(p,dest)
  mapping.append(dict(runtimeFrame=j,sourceFrame=i,sha256=sha(dest)))
 spec=next(c for c in manifest['clips'] if c['action']==action and c['direction']==direction)
 spec.update(source=folder.relative_to(root).as_posix(),count=len(selected),fps=24 if action=='run' else len(selected)/.21,loop=action=='run')
 proc['productionIntegrated']=True;proc['runtimeMapping']=mapping;write(folder/'processing.json',proc)
 if (folder/'generation.json').exists():
  gen=json.loads((folder/'generation.json').read_text());gen['productionIntegrated']=True;gen['status']='integrated_pending_gameview_verification';write(folder/'generation.json',gen)
 changes.append(dict(name=name,source=spec['source'],count=len(selected),fps=spec['fps'],duration=len(selected)/spec['fps'],mapping=mapping))
write(manifest_path,manifest)
assert fingerprint(runtime/'dash_ne')==preserved['dashNe']
assert {p:sha(root/p) for p in preserved['legacy']}==preserved['legacy']
assert fingerprint(runtime/'Movies')==preserved['movies']
record=dict(author='Shen Hanyang',status='integrated_pending_gameview_verification',userApproved=False,changes=changes,
 backup=backup.relative_to(root).as_posix(),preservedChecks=['dash_ne bytes and metas','all CA01VideoTrial bytes and metas','MovementFerry/Movies bytes and metas'],
 targetFrameSize=[256,160],ppu=48,pivot=[128,28],perFrameTransform=False)
write(here/'integration.json',record)
ledger=json.loads((here/'generation-log.json').read_text());ledger.update(status=record['status'],runtimeAssetsChanged=True)
for r in ledger['attempts']:
 if r.get('kind')=='animation':r.update(productionIntegrated=True,status=record['status'])
write(here/'generation-log.json',ledger)
print(json.dumps({k:v for k,v in record.items() if k!='changes'}))
