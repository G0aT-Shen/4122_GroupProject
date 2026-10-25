"""Stage human-readable protagonist revisions without changing live text or existing voice files."""
from copy import deepcopy
import hashlib
import json
from pathlib import Path
import shutil
from prepare import PROJECT,EVIDENCE,build

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path,data):path.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def main():
    root=EVIDENCE.parent;root.mkdir(parents=True,exist_ok=True)
    source=PROJECT/'Assets/_Project/Resources/Narrative/catalog.json'
    before=root/'catalog-before.json'
    if before.exists():assert sha(source)==sha(before),'Live dialogue changed since this revision began.'
    else:shutil.copyfile(source,before)
    catalog=json.loads(source.read_text(encoding='utf-8-sig'));original=deepcopy(catalog)
    revisions=json.loads(Path(__file__).with_name('protagonist-clarity-20261024.json').read_text(encoding='utf-8'))
    changes=[]
    def replace(line,new,location):
        assert line.get('speaker') in ('player','奈特·沃德')
        assert isinstance(new,str) and new.strip() and len(new)<=40
        if line['text']!=new:changes.append({'location':location,'before':line['text'],'after':new})
        line['text']=new
    expected={e['id'] for e in catalog['lines'] if e.get('speaker')=='奈特·沃德'}
    assert set(revisions['lines'])==expected
    for e in catalog['lines']:
        if e['id'] in revisions['lines']:replace(e,revisions['lines'][e['id']],'lines/'+e['id'])
    assert set(revisions['godConversations'])=={e['id'] for e in catalog['godConversations']}
    for conv in catalog['godConversations']:
        players=[(i,e) for i,e in enumerate(conv['lines']) if e.get('speaker')=='player'];assert len(players)==1
        i,line=players[0];replace(line,revisions['godConversations'][conv['id']],f'godConversations/{conv["id"]}/lines/{i}')
    for conv in catalog['blessingAcquisitionConversations']:
        for variant,new in revisions['blessingAcquisitionConversations'][conv['id']].items():
            players=[(i,e) for i,e in enumerate(conv[variant]) if e.get('speaker')=='player'];assert len(players)==1
            i,line=players[0];replace(line,new,f'blessingAcquisitionConversations/{conv["id"]}/{variant}/{i}')
    # Every structural field, condition and non-player text must remain byte-equivalent as JSON values.
    stripped=deepcopy(catalog)
    for group in ('lines','godConversations','blessingAcquisitionConversations'):
        if group=='lines':
            for old,new in zip(original[group],stripped[group]):
                if old.get('speaker')=='奈特·沃德':new['text']=old['text']
        else:
            for old,new in zip(original[group],stripped[group]):
                for key,value in old.items():
                    if isinstance(value,list):
                        for i,line in enumerate(value):
                            if isinstance(line,dict) and line.get('speaker')=='player':new[key][i]['text']=line['text']
    assert stripped==original,'A field besides protagonist spoken text changed.'
    staged=root/'catalog-revised.json';write(staged,catalog);write(root/'text-changes.json',changes)
    plan=build(staged)
    oldroot=PROJECT/'docs/evidence/current/dialogue-voice-expansion-2026-10-24'
    reused=[]
    for e in plan['entries']:
        if 'existing_resource' in e:continue
        meta=oldroot/'metadata'/(e['id']+'.json')
        if not meta.exists():continue
        record=json.loads(meta.read_text(encoding='utf-8'))
        assert record['speaker']==e['speaker'] and record['text']==e['text']
        assert record['reference_sha256']==plan['references'][e['speaker']]['sha256']
        for folder in ('raw','prepared','metadata','asr'):
            (EVIDENCE/folder).mkdir(parents=True,exist_ok=True)
            name=e['id']+('.wav' if folder in ('raw','prepared') else '.json')
            source_file=oldroot/folder/name;target=EVIDENCE/folder/name
            if not target.exists():shutil.copyfile(source_file,target)
        target_meta=EVIDENCE/'metadata'/meta.name
        copied=json.loads(target_meta.read_text(encoding='utf-8'));copied['reused_from_previous_production']=str(oldroot.relative_to(PROJECT))
        write(target_meta,copied);reused.append(e['id'])
    write(root/'revision-plan.json',{'changed_locations':len(changes),'changed_unique_texts':len({c['after'] for c in changes}),'reused_recordings':len(reused),'planned_new_recordings':len(plan['entries'])-len(reused)-sum('existing_resource' in e for e in plan['entries']),'source_before_sha256':sha(before),'staged_sha256':sha(staged),'scope':'Only protagonist spoken text; conditions, IDs, archives and other speakers unchanged.'})
    md=['# 主角对白清晰化改稿','', '主角使用自然、明确的人类口吻，说明已知发现、疑问和行动目的；未确认的事保持推测，不提前获知后续物证。','', '| 位置 | 原句 | 新句 |','|---|---|---|']
    for c in changes:md.append('| '+c['location']+' | '+c['before'].replace('|','／')+' | '+c['after'].replace('|','／')+' |')
    (root/'dialogue-comparison.md').write_text('\n'.join(md)+'\n',encoding='utf-8')
    print(json.dumps({'changed_locations':len(changes),'reused':len(reused),'new':len(plan['entries'])-len(reused)-1},ensure_ascii=False))

if __name__=='__main__':main()
