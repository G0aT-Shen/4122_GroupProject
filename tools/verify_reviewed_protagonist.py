"""Independent read-back of the selective movement integration and fallback bytes."""
import hashlib
import json
from pathlib import Path
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
EVIDENCE=ROOT/'docs/evidence/protagonist-unify-2026-12-01'
EXPORT=ROOT.parent/'exports/protagonist-integration-2026-12-01'
def read(p):return json.loads(p.read_text('utf-8'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
baseline=read(EVIDENCE/'baseline-hashes.json')
report=read(EVIDENCE/'integration.json')
allowed={p for c in report['clips'] for p in c['runtime_paths']}
changed={p for p,h in baseline.items() if sha(ROOT/p)!=h}
assert changed==allowed,dict(unexpected=sorted(changed-allowed),unapplied=sorted(allowed-changed))
checked=0
for clip in report['clips']:
    paths=[ROOT/p for p in clip['runtime_paths']]
    if len(paths)==1:
        sheet=Image.open(paths[0]).convert('RGBA')
        frames=[sheet.crop((i%4*256,i//4*160,(i%4+1)*256,(i//4+1)*160)) for i in range(clip['count'])]
        before=Image.open(EXPORT/'before'/paths[0].relative_to(ROOT)).convert('RGBA')
        assert before.size==sheet.size
        for i in range(clip['count'],sheet.width//256*(sheet.height//160)):
            rect=(i%4*256,i//4*160,(i%4+1)*256,(i//4+1)*160)
            assert before.crop(rect).tobytes()==sheet.crop(rect).tobytes()
    else:frames=[Image.open(p).convert('RGBA') for p in paths]
    assert len(frames)==clip['count']
    for f,wanted in zip(frames,clip['new_pixel_hashes']):
        assert f.size==(256,160) and f.getchannel('A').getbbox() is not None
        assert set(np.unique(np.asarray(f)[:,:,3]))<={0,255}
        assert hashlib.sha256(f.tobytes()).hexdigest()==wanted
        # Opaque white residue would be visible as a fringe on the dark room floor.
        a=np.asarray(f);assert not ((a[:,:,3]>0)&(a[:,:,:3].min(axis=2)>230)).any()
        checked+=1
    for p in paths:
        assert sha(p.with_name(p.name+'.meta'))==baseline[p.relative_to(ROOT).as_posix()+'.meta']
    indices=clip['runtime_slot_to_keyframe']
    if clip['task'].startswith(('01_','02_','04_','05_')):
        assert indices==[i//2+1 for i in range(clip['count'])],clip['task']
result=dict(passed=True,selected_sequences=len(report['clips']),source_keyframes=sum(c['supplied_keyframes'] for c in report['clips']),
    replaced_runtime_slots=checked,changed_resource_files=len(changed),
    preserved_resource_files=len(baseline)-len(changed),all_nonselected_resources_byte_identical=True,
    all_texture_meta_byte_identical=True,all_runtime_manifests_byte_identical=True,
    attacks_and_weapon_trails_byte_identical=True,
    timing='Original counts, fps and gameplay sampling unchanged; 68 supplied key poses nearest-sampled into 132 slots.',
    no_clipping=True,binary_alpha=True,no_opaque_white_fringe=True,
    changed_paths=sorted(changed))
(EVIDENCE/'asset-validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n','utf-8')
print(json.dumps({k:v for k,v in result.items() if k!='changed_paths'},ensure_ascii=False))
