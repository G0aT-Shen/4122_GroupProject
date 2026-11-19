"""Snapshot only resources involved in the user's new cohesion feedback."""
from pathlib import Path
import hashlib,json,shutil
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[5];RES=ROOT/'Assets/_Project/Resources';OUT=HERE/'before-runtime'
if OUT.exists(): raise RuntimeError('Cohesion snapshot already exists; do not overwrite.')
files=[]
for family in ('MovementFerry','ActionPack04'):
    manifest=RES/family/('movement-manifest.json' if family=='MovementFerry' else 'manifest.json')
    files.extend([manifest,Path(str(manifest)+'.meta')])
    for spec in json.loads(manifest.read_text(encoding='utf-8-sig'))['clips']:
        files.extend(sorted((RES/spec['resource']).glob('*.png*')))
legacy=RES/'CA01VideoTrial'
preserved={str(f.relative_to(ROOT)).replace('\\','/'):hashlib.sha256(f.read_bytes()).hexdigest() for f in legacy.rglob('*') if f.is_file()}
entries=[]
for source in files:
    if not source.exists():continue
    rel=source.relative_to(RES);dest=OUT/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,dest)
    entries.append(dict(path=rel.as_posix(),sha256=hashlib.sha256(source.read_bytes()).hexdigest(),bytes=source.stat().st_size))
record=dict(author='Shen Hanyang',resourceFiles=entries,unchangedLegacyFiles=preserved)
(OUT/'snapshot.json').write_text(json.dumps(record,indent=2)+'\n')
print(json.dumps(dict(files=len(entries),bytes=sum(e['bytes'] for e in entries),preservedLegacyFiles=len(preserved))))
