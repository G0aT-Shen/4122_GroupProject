"""Inventory all spoken protagonist/night lines without changing narrative content."""
from collections import Counter
import argparse
import hashlib
import json
import os
from pathlib import Path

PROJECT=Path(__file__).resolve().parents[2]
EVIDENCE=Path(os.environ.get('WHISPER_DIALOGUE_EVIDENCE',str(PROJECT/'docs/evidence/current/dialogue-voice-expansion-2026-10-24')))

def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()

def build(source=None):
    source=Path(source) if source else PROJECT/'Assets/_Project/Resources/Narrative/catalog.json'
    catalog=json.loads(source.read_text(encoding='utf-8-sig'))
    records={}
    def add(speaker,text,location):
        if speaker not in ('奈特·沃德','缄夜') or not text.strip():return
        key=speaker+'\n'+text
        slug='nate' if speaker=='奈特·沃德' else 'night'
        ident=slug+'_'+hashlib.sha256(key.encode('utf-8')).hexdigest()[:16]
        if ident not in records:
            records[ident]={'id':ident,'speaker':speaker,'text':text,'resource':'Audio/Dialogue/'+ident,
                            'mode':'speech','locations':[]}
        records[ident]['locations'].append(location)
    for line in catalog['lines']:add(line.get('speaker'),line['text'],'lines/'+line['id'])
    for group in ('godConversations','blessingAcquisitionConversations'):
        for conv in catalog[group]:
            for variant,lines in conv.items():
                if not isinstance(lines,list):continue
                for i,line in enumerate(lines):
                    if not isinstance(line,dict) or 'text' not in line:continue
                    who='奈特·沃德' if line.get('speaker')=='player' else '缄夜' if line.get('speaker')=='god' and conv['god']=='MutedNight' else ''
                    add(who,line['text'],f'{group}/{conv["id"]}/{variant}/{i}')
    refs={
        '奈特·沃德':{'audio':'docs/evidence/current/protagonist-voice-trial-2026-10-24/qwen-v1/nate-a-raw.wav',
                   'text':'是他的笔迹。最后一页，停在钟楼下。字在你座前。写字的人呢？听见，不算答应。',
                   'approval':'docs/evidence/current/protagonist-voice-trial-2026-10-24/approval.json'},
        '缄夜':{'audio':'docs/evidence/current/deity-voice-integration-2026-10-21/sources/night-original-dry.wav',
                'text':'别出声，它在听。',
                'approval':'tools/approved_harbor_voices.json'}
    }
    for ref in refs.values():ref['sha256']=digest(PROJECT/ref['audio'])
    for entry in records.values():
        if entry['speaker']=='缄夜' and entry['text'].rstrip('。！？!?')==refs['缄夜']['text'].rstrip('。！？!?'):
            entry['existing_resource']='Audio/Harbor/whisper_night'
            entry['existing_sha256']=digest(PROJECT/'Assets/_Project/Resources/Audio/Harbor/whisper_night.wav')
    plan={'version':1,'scope':['奈特·沃德','缄夜'],'source_catalog_sha256':digest(source),
          'references':refs,'entries':list(records.values()),
          'excluded':'Archive documents and UI labels are reading material, not spoken dialogue. Other speakers retain approved existing audio.'}
    EVIDENCE.mkdir(parents=True,exist_ok=True)
    (EVIDENCE/'production-plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'unique':dict(Counter(e['speaker'] for e in records.values())),
                      'locations':sum(len(e['locations']) for e in records.values()),
                      'new_recordings':sum('existing_resource' not in e for e in records.values())},ensure_ascii=False))
    return plan

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--catalog',type=Path)
    build(parser.parse_args().catalog)
