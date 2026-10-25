"""Prepare, screen and publish offline English dialogue while retaining Chinese originals."""
import argparse
from collections import Counter
import difflib
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import time
import uuid

os.environ['HF_HUB_OFFLINE'] = '1'
os.environ['TRANSFORMERS_OFFLINE'] = '1'
os.environ['HF_HUB_DISABLE_TELEMETRY'] = '1'
PROJECT = Path(__file__).resolve().parents[2]
EVIDENCE = PROJECT / 'docs/evidence/current/english-voices-2026-10-25'
PLAN = EVIDENCE / 'production-plan.json'
SOURCE = PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
DESTINATION = PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/en'
TRANSLATIONS = PROJECT / 'Assets/_Project/Resources/Localization/en_narrative.json'


def read(path): return json.loads(path.read_text(encoding='utf-8-sig'))
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    # Dot-prefixed staging files are ignored by Unity's automatic asset importer.
    temp = path.with_name('.'+path.name+'.partial')
    temp.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    temp.replace(path)


def prepare():
    old = read(PLAN)
    translations = {e['source']: e['text'] for e in read(TRANSLATIONS)['entries']}
    entries = []; missing = []
    for entry in read(SOURCE)['entries']:
        source = entry['text']
        translated = translations.get(source)
        if not translated:
            missing.append({'id': entry['id'], 'source': source})
            continue
        entries.append({**entry, 'source_text': source, 'text': translated,
                        'resource': entry['resource'] if entry['mode'] == 'nonverbal' else 'Audio/Dialogue/en/'+entry['id']})
    write(PLAN, {**old, 'entries': entries, 'pilot': False, 'source_manifest_sha256': sha(SOURCE),
                 'translation_sha256': sha(TRANSLATIONS), 'missing_translations': missing})
    print(json.dumps({'ready': len(entries), 'missing': len(missing), 'speakers': dict(Counter(e['speaker'] for e in entries))}, ensure_ascii=False))


def distance(a, b):
    row = list(range(len(b)+1))
    for i, x in enumerate(a, 1):
        nxt = [i]
        for j, y in enumerate(b, 1):
            nxt.append(min(row[j]+1, nxt[-1]+1, row[j-1]+(x != y)))
        row = nxt
    return row[-1]


def words(text):
    text = text.lower().replace('’', "'")
    # Orthographic variants and contractions are equivalent audible wording.
    contractions = {"it's": 'it is', "isn't": 'is not', "aren't": 'are not', "wasn't": 'was not',
                    "weren't": 'were not', "don't": 'do not', "doesn't": 'does not', "didn't": 'did not',
                    "can't": 'cannot', "couldn't": 'could not', "won't": 'will not', "wouldn't": 'would not',
                    "hasn't": 'has not', "haven't": 'have not', "hadn't": 'had not', "i'm": 'i am',
                    "you're": 'you are', "they're": 'they are', "we're": 'we are', "i've": 'i have',
                    "you've": 'you have', "they've": 'they have', "we've": 'we have', "i'll": 'i will',
                    "you'll": 'you will', "they'll": 'they will', "we'll": 'we will', "that's": 'that is',
                    "there's": 'there is', "what's": 'what is', "who's": 'who is', "let's": 'let us'}
    for a, b in contractions.items(): text = re.sub(r'\b'+re.escape(a)+r'\b', b, text)
    tokens = re.findall(r"[a-z0-9]+(?:'[a-z]+)?", text)
    # These are exact standard-English homophones; spelling cannot be distinguished
    # from a recording. Do not extend this to approximate names or accent assumptions.
    homophones = {'welled':'weld', 'grown':'groan', 'son':'sun', 'sons':'suns', 'knight':'night', 'knights':'nights',
                  'too':'to', 'two':'to', 'allowed':'aloud'}
    # The apostrophe in an unexpanded possessive/contraction is not audible:
    # "writing's faint" and an ASR spelling of "writings faint" sound identical.
    tokens = [token.replace("'", '') for token in tokens]
    return [homophones.get(token, token) for token in tokens]


def rescore_homophones():
    changed=[]
    for path in (EVIDENCE/'asr').glob('*.json'):
        record=read(path)
        if record.get('status') == 'screen_pass':continue
        checks=[{'model':record['model'],'recognized':record['recognized']}]
        if 'independent_recheck' in record:checks.append(record['independent_recheck'])
        checks.extend(record.get('additional_rechecks',[]))
        matches=[check for check in checks if distance(words(record['expected']),words(check['recognized']))==0]
        if not matches:continue
        record['homophone_recheck']={'policy':'Exact standard-English homophones welled/weld, grown/groan, son/sun, knight/night (including plural s), to/too/two, allowed/aloud; common contractions expanded; remaining apostrophes ignored as inaudible orthography.',
                                    'matching_hypotheses':matches,'human_listening':False}
        record['status']='screen_pass';write(path,record);changed.append(record['id'])
    print(json.dumps({'homophone_equivalent':changed}),flush=True)


def lexicon_screen():
    """Resolve uncommon-name spellings only after unprompted ASR verifies other words."""
    from faster_whisper import WhisperModel
    lexicon='Game character names: Kindled Sun; Muted Night; Devouring Maw.'
    name_tokens={'kindled','sun','suns','muted','night','nights','devouring','maw','maws'}
    model=None; results=[]
    for path in (EVIDENCE/'asr').glob('*.json'):
        record=read(path)
        if record.get('status')=='screen_pass' or record.get('limited_lexicon_recheck'):continue
        if not any(name in record['expected'] for name in ('Kindled Sun','Muted Night','Devouring Maw')):continue
        expected=words(record['expected'])
        hypotheses=[{'model':record['model'],'recognized':record['recognized']}]
        if 'independent_recheck' in record:hypotheses.append(record['independent_recheck'])
        hypotheses.extend(record.get('additional_rechecks',[]))
        accepted_hypothesis=None
        for hypothesis in hypotheses:
            valid=True; differences=False
            for tag,left,right,other_left,other_right in difflib.SequenceMatcher(a=expected,b=words(hypothesis['recognized']),autojunk=False).get_opcodes():
                if tag=='equal':continue
                differences=True
                if left!=right:
                    if any(token not in name_tokens for token in expected[left:right]):valid=False
                elif not ((left>0 and expected[left-1] in name_tokens) or (left<len(expected) and expected[left] in name_tokens)):
                    valid=False
            if valid and differences:
                accepted_hypothesis=hypothesis;break
        if accepted_hypothesis is None:continue
        audio=EVIDENCE/'prepared'/(record['id']+'.wav')
        metadata=read(EVIDENCE/'metadata'/(record['id']+'.json'))
        assert sha(audio)==metadata['output_sha256']==record['sha256']
        if model is None:
            model=WhisperModel('medium',device='cpu',compute_type='int8',cpu_threads=4,num_workers=1,
                download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models',local_files_only=True)
        segments,_=model.transcribe(str(audio),language='en',beam_size=5,temperature=0,
            condition_on_previous_text=False,vad_filter=False,initial_prompt=lexicon)
        actual=''.join(segment.text for segment in segments).strip()
        errors=distance(expected,words(actual))
        record['limited_lexicon_recheck']={'model':'Systran/faster-whisper-medium','recognized':actual,
            'word_edit_distance':errors,'text_prompt':lexicon,'whole_target_sentence_supplied':False,
            'eligibility':'At least one unprompted hypothesis matches every word outside the three deity names.',
            'unprompted_name_only_hypothesis':accepted_hypothesis,'human_listening':False}
        if errors==0:record['status']='screen_pass'
        write(path,record)
        results.append({'id':record['id'],'status':record['status'],'recognized':actual,'errors':errors})
        print(json.dumps(results[-1],ensure_ascii=False),flush=True)
    write(EVIDENCE/'limited-lexicon-summary.json',{'lexicon':lexicon,'results':results,'human_listening':False})


def screen(args):
    size = 'medium' if args.medium else 'small'
    model_name = 'sherpa-onnx-sense-voice-int8' if args.sense else 'Systran/faster-whisper-'+size
    if args.sense:
        import sherpa_onnx
        from faster_whisper.audio import decode_audio
        base = 'E:/4122Game/tmp/qwen-voice-trial/asr-models/sensevoice-int8/'
        model = sherpa_onnx.OfflineRecognizer.from_sense_voice(model=base+'model.int8.onnx',tokens=base+'tokens.txt',
                    num_threads=4,language='en',use_itn=False,provider='cpu')
    else:
        from faster_whisper import WhisperModel
        model = WhisperModel(size, device='cpu', compute_type='int8', cpu_threads=4, num_workers=1,
                             download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models', local_files_only=True)
    out = EVIDENCE/'asr'; out.mkdir(exist_ok=True)
    while True:
        plan = read(PLAN); flags = []; count = 0
        for entry in plan['entries']:
            if entry['mode'] == 'nonverbal' or (args.ids and entry['id'] not in args.ids): continue
            path = EVIDENCE/'prepared'/(entry['id']+'.wav')
            meta_path = EVIDENCE/'metadata'/(entry['id']+'.json')
            if not path.exists() or not meta_path.exists(): continue
            metadata = read(meta_path)
            if metadata['text'] != entry['text']: continue
            digest = sha(path)
            assert digest == metadata['output_sha256']
            record_path = out/(entry['id']+'.json')
            cached = read(record_path) if record_path.exists() else {}
            if cached.get('sha256') == digest and cached.get('expected') == entry['text']:
                checked_models = [cached.get('model'), cached.get('independent_recheck', {}).get('model')]
                checked_models += [check.get('model') for check in cached.get('additional_rechecks', [])]
                if cached.get('status') == 'screen_pass' or model_name in checked_models:
                    count += 1
                    if cached['status'] != 'screen_pass': flags.append(entry['id'])
                    continue
            if args.sense:
                stream = model.create_stream()
                stream.accept_waveform(16000, decode_audio(str(path),sampling_rate=16000))
                model.decode_stream(stream)
                recognized = stream.result.text.strip()
            else:
                segments, info = model.transcribe(str(path), language='en', beam_size=5, temperature=0,
                    condition_on_previous_text=False, vad_filter=False)
                recognized = ''.join(segment.text for segment in segments).strip()
            errors = distance(words(entry['text']), words(recognized))
            result = {'id': entry['id'], 'expected': entry['text'], 'recognized': recognized,
                      'word_edit_distance': errors, 'word_error_rate': round(errors/max(1,len(words(entry['text']))),4),
                      'status': 'screen_pass' if errors == 0 else 'review', 'sha256': digest,
                      'model': model_name, 'device': 'cpu/int8', 'language': 'en',
                      'text_prompt': None, 'human_listening': False}
            if (args.medium or args.sense) and cached.get('sha256') == digest:
                check = {k: result[k] for k in ('model','recognized','word_edit_distance','word_error_rate','text_prompt')}
                if 'independent_recheck' not in cached: cached['independent_recheck'] = check
                else: cached.setdefault('additional_rechecks', []).append(check)
                cached['status'] = result['status']; result = cached
            write(record_path, result)
            count += 1
            if result['status'] != 'screen_pass': flags.append(entry['id'])
            print(json.dumps({'event':'asr','id':entry['id'],'status':result['status'],'recognized':recognized,'errors':errors},ensure_ascii=False),flush=True)
        write(EVIDENCE/'asr-summary.json', {'screened':count,'review':flags,'model':size,'human_listening':False})
        if not args.watch or (EVIDENCE/'generation-complete.json').exists(): break
        time.sleep(3)
    print(json.dumps({'screened': count, 'review': flags}),flush=True)


def audio_meta(path):
    if path.exists(): return
    path.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 24000\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def publish_pilot():
    """Expose only the six screened samples and nonverbal mappings for integration checks."""
    plan = read(PLAN)
    pilot_ids = {Path(track['file']).stem for track in read(EVIDENCE/'preview.json')['tracks']}
    entries = []
    DESTINATION.mkdir(parents=True,exist_ok=True)
    for entry in plan['entries']:
        if entry['mode'] == 'nonverbal': entries.append(entry); continue
        if entry['id'] not in pilot_ids: continue
        source = EVIDENCE/'prepared'/(entry['id']+'.wav')
        metadata = read(EVIDENCE/'metadata'/(entry['id']+'.json'))
        asr = read(EVIDENCE/'asr'/(entry['id']+'.json'))
        assert sha(source) == metadata['output_sha256'] == asr['sha256']
        assert entry['text'] == metadata['text'] == asr['expected']
        assert asr['status'] == 'screen_pass'
        target = DESTINATION/source.name
        shutil.copyfile(source, target)
        audio_meta(target.with_suffix('.wav.meta'))
        entries.append(entry)
    write(DESTINATION/'manifest.json', {'version':1,'language':'en','production_state':'in_progress',
                                      'planned_mappings':len(plan['entries']),'entries':entries})
    print(json.dumps({'pilot_speech':len(pilot_ids),'published_mappings':len(entries),'production_state':'in_progress'}))


def publish(args):
    import numpy as np
    import soundfile as sf
    from scipy.signal import resample_poly
    plan = read(PLAN)
    assert not plan.get('held_speakers'), 'A rejected or unapproved speaker still needs resolution'
    assert not plan.get('missing_translations'), 'Translation inventory incomplete'
    assert len(plan['entries']) == len(read(SOURCE)['entries']), 'Manifest coverage differs'
    translations = {entry['source']: entry['text'] for entry in read(TRANSLATIONS)['entries']}
    changed = [entry['id'] for entry in plan['entries'] if translations.get(entry['source_text']) != entry['text']]
    assert not changed, 'Spoken translation changed since synthesis plan: '+str(changed)
    for rel,digest in read(EVIDENCE/'protected-originals.json').items():
        assert sha(PROJECT/rel) == digest, 'Original modified: '+rel
    records = []; mappings = []; flags = []
    for entry in plan['entries']:
        if entry['mode'] == 'nonverbal':
            mappings.append(entry); continue
        ident = entry['id']; path = EVIDENCE/'prepared'/(ident+'.wav')
        metadata = read(EVIDENCE/'metadata'/(ident+'.json'))
        asr = read(EVIDENCE/'asr'/(ident+'.json'))
        assert sha(path) == metadata['output_sha256'] == asr['sha256']
        assert sha(EVIDENCE/'raw'/(ident+'.wav')) == metadata['raw_sha256']
        assert entry['text'] == metadata['text'] == asr['expected']
        ref = plan['references'][entry['speaker']]
        assert sha(PROJECT/ref['audio']) == ref['sha256'] == metadata['reference_sha256']
        data, rate = sf.read(path, dtype='float64'); info = sf.info(path)
        peak = float(np.max(np.abs(data))); true_peak = float(np.max(np.abs(resample_poly(data,4,1))))
        assert rate == 24000 and info.channels == 1 and info.subtype == 'PCM_24'
        assert np.isfinite(data).all() and peak <= 10**(-3/20)+1e-6 and true_peak < 10**(-1/20)
        assert metadata['speaker_reference_cosine'] >= .65
        contrast = metadata.get('contrast_reference_cosine')
        assert contrast is None or metadata['speaker_reference_cosine'] > contrast, ident+' is not closer to its approved reference than the contrast character'
        if asr['status'] != 'screen_pass': flags.append(ident)
        records.append({'id':ident,'seconds':round(len(data)/rate,4),'sha256':sha(path),
                        'speaker_reference_cosine':metadata['speaker_reference_cosine'],'asr_status':asr['status']})
        mappings.append(entry)
    assert not flags or args.allow_review, 'Unresolved ASR flags: '+str(flags)
    DESTINATION.mkdir(parents=True,exist_ok=True)
    folder_meta=DESTINATION.with_suffix('.meta')
    if not folder_meta.exists(): folder_meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
    for record in records:
        target = DESTINATION/(record['id']+'.wav')
        if not target.exists() or sha(target) != record['sha256']:
            staged = target.with_name('.'+target.name+'.partial'); shutil.copyfile(EVIDENCE/'prepared'/target.name,staged);staged.replace(target)
        audio_meta(target.with_suffix('.wav.meta'))
    write(DESTINATION/'manifest.json',{'version':1,'language':'en','production_state':'complete' if not flags else 'review_pending',
                                      'planned_mappings':len(plan['entries']),'entries':mappings})
    manifest_meta=DESTINATION/'manifest.json.meta'
    if not manifest_meta.exists():manifest_meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
    write(EVIDENCE/'publication.json',{'status':'published','new_recordings':len(records),'reused_nonverbal':len(mappings)-len(records),
          'mapping_count':len(mappings),'asr_review':flags,'total_seconds':round(sum(r['seconds'] for r in records),2),'records':records,
          'subjective_review':'Cross-language voice identity and English performance not individually auditioned by a human.'})
    print(json.dumps({'published':len(records),'mappings':len(mappings),'asr_review':flags}),flush=True)


def preview():
    import numpy as np
    import soundfile as sf
    plan=read(PLAN); tracks=[]; cursor=0; waves=[]
    for speaker in plan['scope']:
        for entry in plan['entries']:
            path=EVIDENCE/'prepared'/(entry['id']+'.wav')
            if entry['speaker'] != speaker or not path.exists():continue
            audio,rate=sf.read(path,dtype='float32')
            tracks.append({'speaker':speaker,'text':entry['text'],'file':path.relative_to(PROJECT).as_posix(),'start_seconds':cursor/24000})
            waves.extend([audio,np.zeros(24000,dtype=np.float32)]);cursor+=len(audio)+24000;break
    sf.write(EVIDENCE/'six-character-english-preview.wav',np.concatenate(waves),24000,subtype='PCM_24')
    write(EVIDENCE/'preview.json',{'tracks':tracks,'human_listening':False})


if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action',choices=['prepare','asr','publish','preview','publish-pilot','rescore-homophones','lexicon'])
    parser.add_argument('--medium',action='store_true');parser.add_argument('--sense',action='store_true');parser.add_argument('--watch',action='store_true')
    parser.add_argument('--ids',nargs='+');parser.add_argument('--allow-review',action='store_true')
    args=parser.parse_args()
    if args.action=='prepare':prepare()
    elif args.action=='asr':screen(args)
    elif args.action=='preview':preview()
    elif args.action=='publish-pilot':publish_pilot()
    elif args.action=='rescore-homophones':rescore_homophones()
    elif args.action=='lexicon':lexicon_screen()
    else:publish(args)
