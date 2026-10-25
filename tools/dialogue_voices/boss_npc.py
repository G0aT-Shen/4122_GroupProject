"""Inventory and publish approved bishop/doctor/ferryman recordings without replacing existing voices."""
from collections import Counter
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import uuid

PROJECT = Path(__file__).resolve().parents[2]
EVIDENCE = PROJECT / 'docs/evidence/current/boss-npc-voice-production-2026-10-25'
APPROVAL = PROJECT / 'docs/evidence/current/boss-npc-voice-trial-2026-10-25/approval.json'
NPC_SOURCE = 'Assets/_Project/Runtime/Presentation/HomeFacilityController.NpcConversation.cs'
CATALOG = 'Assets/_Project/Resources/Narrative/catalog.json'
MANIFEST = 'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
SPEAKERS = {'bishop': '潮蚀主教', 'doctor': '骸', 'ferryman': '鸦'}


def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path, data):
    temp = path.with_suffix(path.suffix + '.partial')
    temp.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    temp.replace(path)


def inventory():
    records = {}
    def add(key, text, location):
        speaker = SPEAKERS[key]
        ident = key + '_' + hashlib.sha256((speaker+'\n'+text).encode('utf-8')).hexdigest()[:16]
        if ident not in records:
            records[ident] = {'id': ident, 'speaker': speaker, 'text': text,
                             'resource': 'Audio/Dialogue/'+ident, 'mode': 'speech', 'locations': []}
        records[ident]['locations'].append(location)
    catalog = json.loads((PROJECT/CATALOG).read_text(encoding='utf-8-sig'))
    for line in catalog['lines']:
        if line.get('speaker') == SPEAKERS['bishop']:
            add('bishop', line['text'], 'lines/'+line['id'])
    source = (PROJECT/NPC_SOURCE).read_text(encoding='utf-8-sig')
    body = source.split('private string NpcDialogue(bool doctor)', 1)[1].split('private void ContinueNpc()', 1)[0]
    fragments = re.findall(r'"([^"\n]+)"', body)
    # The source's two stage ternaries, then doctor branches, then ferryman branches.
    expected = [
        '铜屑卡在指缝里。先把手摊开。', '岸上那根铜管不响了。雾还在。',
        '验视纸放远些。你一直攥着它。', '这一趟，船上少了一个等着回来的人。',
        '袖口全是盐。脉还稳着。', '眼底全是血丝。脉倒很稳。', '肉还是热的。铁已经凉了。',
        '水退了。底下好像还有钟声。', '缆绳绷得紧。船头倒一直朝雾里晃。', '绳还系着。雾里像有人等你。',
    ]
    assert fragments == expected, 'NPC spoken inventory changed; review branch ownership before producing audio.'
    roles = ['doctor','ferryman','doctor','ferryman','doctor','doctor','doctor','ferryman','ferryman','ferryman']
    for i, (key, text) in enumerate(zip(roles, fragments)):
        add(key, text, NPC_SOURCE+'#NpcDialogue/'+str(i))
    return list(records.values())


def prepare():
    EVIDENCE.mkdir(exist_ok=True, parents=True)
    target = EVIDENCE/'production-plan.json'
    assert not target.exists(), 'Plan already exists; retain the approved reference and production history.'
    approval = json.loads(APPROVAL.read_text(encoding='utf-8'))
    assert approval['user_statement'] == 'bba'
    refs = {}
    for key, speaker in SPEAKERS.items():
        voice = approval['voices'][key]
        assert sha(PROJECT/voice['reference_dry']) == voice['reference_dry_sha256']
        assert sha(PROJECT/voice['approved_listening_file']) == voice['approved_listening_sha256']
        refs[speaker] = {'audio': voice['reference_dry'], 'text': voice['reference_text'],
                         'sha256': voice['reference_dry_sha256'], 'approval': str(APPROVAL.relative_to(PROJECT)).replace('\\','/'),
                         'take': voice['approved_take']}
    entries = inventory()
    plan = {'version': 1, 'scope': list(SPEAKERS.values()), 'references': refs, 'entries': entries,
            'source_catalog_sha256': sha(PROJECT/CATALOG), 'source_npc_sha256': sha(PROJECT/NPC_SOURCE),
            'approval_sha256': sha(APPROVAL), 'authorization': '给他们的台词都配音然后接入吧',
            'excluded': 'UI labels, archive documents, facility descriptions and other speakers are not newly voiced.'}
    existing = json.loads((PROJECT/MANIFEST).read_text(encoding='utf-8'))
    protected = {MANIFEST: sha(PROJECT/MANIFEST)}
    for entry in existing['entries']:
        path = 'Assets/_Project/Resources/'+entry['resource']+'.wav'
        protected[path] = sha(PROJECT/path)
    for path in (PROJECT/'Assets/_Project/Resources/Audio/Harbor').glob('whisper_*.wav'):
        protected[path.relative_to(PROJECT).as_posix()] = sha(path)
    for ref in refs.values(): protected[ref['audio']] = ref['sha256']
    write(EVIDENCE/'protected-originals.json', protected)
    shutil.copyfile(PROJECT/MANIFEST, EVIDENCE/'previous-manifest.json')
    write(target, plan)
    print(json.dumps({'speakers': dict(Counter(e['speaker'] for e in entries)), 'unique': len(entries),
                      'locations': sum(len(e['locations']) for e in entries)}, ensure_ascii=False))


def publish():
    import math
    import numpy as np
    import soundfile as sf
    from scipy.signal import resample_poly
    plan = json.loads((EVIDENCE/'production-plan.json').read_text(encoding='utf-8'))
    assert inventory() == plan['entries'], 'Current dialogue differs from production plan.'
    assert sha(APPROVAL) == plan['approval_sha256']
    protected = json.loads((EVIDENCE/'protected-originals.json').read_text(encoding='utf-8'))
    for path, digest in protected.items(): assert sha(PROJECT/path) == digest, 'Protected asset changed: '+path
    results = []
    destination = PROJECT/'Assets/_Project/Resources/Audio/Dialogue'
    previous = json.loads((EVIDENCE/'previous-manifest.json').read_text(encoding='utf-8'))
    combined = list(previous['entries'])
    keys = {(e['speaker'],e['text']) for e in combined}
    for entry in plan['entries']:
        ident = entry['id']
        path = EVIDENCE/'prepared'/(ident+'.wav')
        meta = json.loads((EVIDENCE/'metadata'/(ident+'.json')).read_text(encoding='utf-8'))
        asr = json.loads((EVIDENCE/'asr'/(ident+'.json')).read_text(encoding='utf-8'))
        assert sha(path) == meta['output_sha256'] == asr['sha256'], ident
        assert sha(EVIDENCE/'raw'/(ident+'.wav')) == meta['raw_sha256'], ident
        ref = plan['references'][entry['speaker']]
        assert meta['reference_sha256'] == ref['sha256'] == sha(PROJECT/ref['audio']), ident
        assert meta['text'] == entry['text'] and asr['expected'] == entry['text'], ident
        assert asr['status'] == 'screen_pass', ident+' needs speech review'
        audio, rate = sf.read(path, dtype='float64'); info = sf.info(path)
        peak = float(np.abs(audio).max()); true_peak = float(np.abs(resample_poly(audio,4,1)).max())
        assert rate == 24000 and info.channels == 1 and info.subtype == 'PCM_24', ident
        assert np.isfinite(audio).all() and peak <= 10**(-3/20)+1e-6 and true_peak < 10**(-1/20), ident
        assert meta['speaker_reference_cosine'] >= .65, ident+' voice identity flag'
        assert (entry['speaker'],entry['text']) not in keys, ident+' duplicate speaker/text'
        keys.add((entry['speaker'],entry['text']))
        combined.append({key: entry[key] for key in ('id','speaker','text','resource','mode')})
        results.append({'id': ident, 'speaker': entry['speaker'], 'duration_seconds': round(len(audio)/rate,4),
                        'peak_dbfs': round(20*math.log10(peak),3), 'estimated_true_peak_dbfs_4x': round(20*math.log10(true_peak),3),
                        'speaker_reference_cosine': meta['speaker_reference_cosine'], 'sha256': sha(path), 'asr_status': asr['status']})
    write(EVIDENCE/'technical-verification.json', {'status': 'passed', 'entries': len(results), 'results': results})
    for entry in plan['entries']:
        target = destination/(entry['id']+'.wav')
        source = EVIDENCE/'prepared'/target.name
        if target.exists():
            assert sha(target) == sha(source), 'Do not overwrite a different published recording: '+target.name
        else:
            staged = target.with_suffix('.wav.partial')
            shutil.copyfile(source, staged)
            staged.replace(target)
        metadata = target.with_suffix('.wav.meta')
        if not metadata.exists():
            metadata.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 24000\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
    write(PROJECT/MANIFEST, {'version': 1, 'entries': combined})
    summary = {'status': 'published', 'new_recordings': len(results), 'existing_mappings_preserved': len(previous['entries']),
               'manifest_entries': len(combined), 'speakers': dict(Counter(e['speaker'] for e in plan['entries'])),
               'total_new_seconds': round(sum(e['duration_seconds'] for e in results),2), 'manifest_sha256': sha(PROJECT/MANIFEST)}
    write(EVIDENCE/'publication.json', summary)
    print(json.dumps(summary, ensure_ascii=False))


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('action', choices=['prepare','publish'])
    args = p.parse_args()
    {'prepare': prepare, 'publish': publish}[args.action]()
