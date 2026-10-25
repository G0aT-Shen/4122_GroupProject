"""Commit validated text/voice together and retain obsolete runtime takes outside Resources."""
import hashlib
import json
from pathlib import Path
import shutil
from prepare import PROJECT,EVIDENCE

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path,value):path.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def main():
    root=EVIDENCE.parent
    revision=json.loads((root/'revision-plan.json').read_text(encoding='utf-8'))
    publication=json.loads((EVIDENCE/'publication.json').read_text(encoding='utf-8'))
    old_catalog=root/'catalog-before.json';new_catalog=root/'catalog-revised.json'
    new_manifest=EVIDENCE/'manifest-revised.json'
    live_catalog=PROJECT/'Assets/_Project/Resources/Narrative/catalog.json'
    live_manifest=PROJECT/'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
    assert sha(old_catalog)==revision['source_before_sha256']
    assert sha(new_catalog)==revision['staged_sha256']
    assert sha(new_manifest)==publication['manifest_sha256']
    assert sha(live_catalog) in (sha(old_catalog),sha(new_catalog)),'Live text changed outside this revision.'
    before_manifest=root/'manifest-before.json'
    if not before_manifest.exists():shutil.copyfile(live_manifest,before_manifest)
    assert sha(live_manifest) in (sha(before_manifest),sha(new_manifest)),'Live voice mapping changed outside this revision.'
    old=json.loads(before_manifest.read_text(encoding='utf-8'));new=json.loads(new_manifest.read_text(encoding='utf-8'))
    resources=PROJECT/'Assets/_Project/Resources'
    active={e['resource'] for e in new['entries']}
    for entry in new['entries']:assert (resources/(entry['resource']+'.wav')).is_file(),entry['id']
    night=json.loads((root/'protected-night-dialogue.json').read_text(encoding='utf-8'))
    night_checks={key:sha(resources/(key+'.wav'))==value for key,value in night.items()};assert all(night_checks.values())
    originals=json.loads((EVIDENCE/'protected-original-voices.json').read_text(encoding='utf-8'))
    original_checks={name:sha(resources/('Audio/Harbor/'+name+'.wav'))==value for name,value in originals.items()};assert all(original_checks.values())
    old_evidence=PROJECT/'docs/evidence/current/dialogue-voice-expansion-2026-10-24'
    archive=root/'retired-runtime-recordings';archive.mkdir(exist_ok=True)
    runtime_root=(resources/'Audio/Dialogue').resolve()
    retire=[]
    for entry in old['entries']:
        if entry['speaker']!='奈特·沃德' or entry['resource'] in active:continue
        path=(resources/(entry['resource']+'.wav')).resolve()
        assert path.is_relative_to(runtime_root) and path.parent==runtime_root
        if path.exists():
            previous=json.loads((old_evidence/'metadata'/(entry['id']+'.json')).read_text(encoding='utf-8'))
            assert sha(path)==previous['output_sha256'],'An old recording was edited: '+entry['id']
            retire.append(path)
    # Resources and all validation are ready before either live JSON is replaced.
    for src,dst in ((new_catalog,live_catalog),(new_manifest,live_manifest)):
        temp=dst.with_suffix(dst.suffix+'.partial');shutil.copyfile(src,temp);temp.replace(dst)
    for path in retire:
        for source in (path,path.with_suffix('.wav.meta')):
            if not source.exists():continue
            target=(archive/source.name).resolve();assert target.is_relative_to(archive.resolve())
            if target.exists():assert sha(target)==sha(source);source.unlink()
            else:shutil.move(str(source),str(target))
    publication['status']='published';write(EVIDENCE/'publication.json',publication)
    result={'status':'committed','new_catalog_sha256':sha(live_catalog),'new_manifest_sha256':sha(live_manifest),'retired_runtime_recordings':len(retire),'existing_night_unchanged':all(night_checks.values()),'existing_deity_originals_unchanged':all(original_checks.values()),'night_checks':night_checks,'original_checks':original_checks}
    write(root/'commit-verification.json',result)
    print(json.dumps({k:v for k,v in result.items() if k not in ('night_checks','original_checks')},indent=2))

if __name__=='__main__':main()
