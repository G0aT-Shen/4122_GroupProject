"""Prepare exact Sun speech and nonverbal Maw cues for ElevenLabs UI production."""
import hashlib
import json
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
OUT = PROJECT / 'docs/evidence/current/eleven-deities-production-2026-10-25'

def main():
    source = PROJECT / 'Assets/_Project/Resources/Narrative/catalog.json'
    catalog = json.loads(source.read_text(encoding='utf-8-sig'))
    records = {}
    for group in ('godConversations', 'blessingAcquisitionConversations'):
        for conv in catalog[group]:
            if conv['god'] not in ('KindledSun', 'DevouringMaw'):
                continue
            role = 'sun' if conv['god'] == 'KindledSun' else 'maw'
            for variant, lines in conv.items():
                if not isinstance(lines, list):
                    continue
                for i, line in enumerate(lines):
                    if not isinstance(line, dict) or line.get('speaker') != 'god':
                        continue
                    text = line['text']
                    key = (role, text)
                    if key not in records:
                        ident = role + '_' + hashlib.sha256((role+'\n'+text).encode()).hexdigest()[:16]
                        records[key] = {'id': ident, 'role': role, 'text': text,
                                        'mode': 'speech' if role == 'sun' else 'nonverbal',
                                        'locations': [], 'context': lines}
                        if line.get('voiceResource'):
                            records[key]['existing_resource'] = line['voiceResource']
                    records[key]['locations'].append(f'{group}/{conv["id"]}/{variant}/{i}')
    entries = list(records.values())
    for role in ('sun', 'maw'):
        index = 0
        for entry in entries:
            if entry['role'] != role:
                continue
            index += 1
            entry['number'] = index
            locs = ' '.join(entry['locations'])
            if role == 'sun':
                # Keep the established voice. Tags guide intent without a recitation prompt.
                if 'fatherDeathLines' in locs or any(t in entry['text'] for t in ('死讯', '死人', '不会回来', '冷下去')):
                    intent, tag = '沉静严肃，承认事实，不怜悯说教', '[serious]'
                elif '?' in entry['text'] or '？' in entry['text']:
                    intent, tag = '从容探问，关注眼前的人，轻微疑问起伏', '[curious]'
                elif 'sealedLines' in locs:
                    intent, tag = '平静笃定，对选择作出克制回应', '[calm]'
                else:
                    intent, tag = '自然近讲，从容而有力量，正常口语节奏', '[calm]'
                entry['performance'] = intent
                entry['synthesis_text'] = tag + ' ' + entry['text'].replace('祂', '他')
            else:
                entry['performance'] = '慢速、干燥粗粝、巨大而有意识的非人低吟；绝无可辨语言'
                entry['synthesis_text'] = None
    OUT.mkdir(parents=True, exist_ok=True)
    plan = {'date_local': '2026-10-25', 'source_catalog_sha256': hashlib.sha256(source.read_bytes()).hexdigest(),
            'sun_voice_id': 'vo6aaYLyhvdV8HxILC8S', 'sun_model': 'Eleven v4',
            'sun_settings': {'stability': .5, 'similarity': .75, 'language': 'Chinese', 'effects': []},
            'user_direction': '每个台词只要一条，明天我一起下载，你注意下语气',
            'delivery': 'Generate in ElevenLabs; user downloads later. No Unity publication in this task.',
            'selected_take_policy': 'One selected take per cue; retain take 1 if the UI automatically creates two. No manual alternative generation.',
            'entries': entries}
    (OUT/'production-plan.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    for role in ('sun', 'maw'):
        subset = [e for e in entries if e['role'] == role]
        print(role, 'unique', len(subset), 'new', sum('existing_resource' not in e for e in subset))
    print(json.dumps([{'n':e['number'],'id':e['id'],'input':e['synthesis_text']} for e in entries if e['role']=='sun' and 'existing_resource' not in e], ensure_ascii=False))

if __name__ == '__main__': main()
