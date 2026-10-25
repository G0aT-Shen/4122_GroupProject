"""Prepare and locally integrate installed Hades Charon audio for Maw dialogue."""
import argparse
from collections import Counter
import csv
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import zipfile

import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

PROJECT = Path(__file__).resolve().parents[2]
SOURCE = Path('E:/4122Game/ReferenceAudio/Hades1_Charon_2026-10-25')
OUT = PROJECT / 'docs/evidence/current/maw-charon-local-2026-10-25'
MANIFEST = PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
HARBOR = PROJECT / 'Assets/_Project/Resources/Audio/Harbor/manifest.json'
APPROVALS = PROJECT / 'tools/approved_harbor_voices.json'
QUOTE = '要不直接去哈迪斯1的本地文件里给卡戎的配音扒出来用了'
DEFAULT_CUE = 'Charon_0016'


def load(path):
    return json.loads(path.read_text(encoding='utf-8'))


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def db(x):
    return 20 * math.log10(max(float(x), 1e-12))


def audio_path(resource):
    p = PROJECT / ('Assets/_Project/Resources/' + resource + '.wav')
    assert p.resolve().is_relative_to((PROJECT / 'Assets/_Project/Resources/Audio').resolve())
    return p


def prepare():
    assert not (OUT / 'plan.json').exists(), 'A completed plan already exists; preserve it.'
    OUT.mkdir(parents=True, exist_ok=True)
    for folder in ('prepared', 'metadata', 'previous', 'previous/maw'):
        (OUT / folder).mkdir(exist_ok=True)
    inventory = load(SOURCE / 'inventory.json')
    originals = load(SOURCE / 'extraction.json')
    script = Path('D:/steam/steamapps/common/Hades/Content/Scripts/NPCData.lua').read_text(encoding='utf-8')
    dialogue_cues = set(re.findall(r'/VO/(Charon_\d+)', script))
    dialogue_cues = {n for n in dialogue_cues if not 28 <= int(n.split('_')[1]) <= 35}
    assert len(originals) == 111 and len(dialogue_cues) == 44
    ready = {}
    for entry in originals:
        source = Path(entry['file'])
        assert sha(source) == entry['sha256']
        raw, rate = sf.read(source)
        assert rate == entry['sample_rate'] and rate in (24000, 32000) and raw.ndim == 1 and np.isfinite(raw).all()
        n = round(rate * .02)
        envelope = np.sqrt(np.mean(np.pad(raw, (0, (-len(raw)) % n)).reshape(-1, n) ** 2, axis=1))
        active = np.repeat(envelope > max(envelope.max() * .025, .0001), n)[:len(raw)]
        rms = float(np.sqrt(np.mean(raw[active] ** 2)))
        peak = float(np.abs(resample_poly(raw, 4, 1)).max())
        gain = min(10 ** (-22 / 20) / rms, 10 ** (-3.1 / 20) / peak)
        output = OUT / 'prepared' / (entry['name'] + '.wav')
        sf.write(output, raw * gain, rate, subtype='PCM_24')
        reread, actual_rate = sf.read(output)
        tp = db(np.abs(resample_poly(reread, 4, 1)).max())
        assert actual_rate == rate and len(reread) == len(raw) and tp < -3
        assert np.max(np.abs(reread - raw * gain)) <= 2 ** -23 + 1e-12
        record = {**entry, 'original_file': str(source), 'original_sha256': entry['sha256'],
                  'file': str(output), 'sha256': sha(output), 'gain_db': db(gain),
                  'true_peak_dbfs_4x': tp, 'active_rms_dbfs': db(rms * gain),
                  'original_peak_dbfs': db(np.abs(raw).max()),
                  'active_duration_seconds': int(active.sum()) / rate,
                  'dialogue_candidate': entry['name'] in dialogue_cues,
                  'processing': 'constant gain and PCM24 export only; native rate, full original timing; no trim, pitch, stretch, repeated segments or effects',
                  'rights': 'Third-party Hades 1 / Supergiant Games recording; no redistribution license recorded',
                  'published_to_game': False}
        write(OUT / 'metadata' / (entry['name'] + '.json'), record)
        ready[entry['name']] = record
    old_plan = load(PROJECT / 'docs/evidence/current/maw-qwen-production-2026-10-25/production-plan.json')
    narrative = PROJECT / 'Assets/_Project/Resources/Narrative/catalog.json'
    assert sha(narrative) == old_plan['source_catalog_sha256']
    current = load(MANIFEST)
    maw = {e['text']: e for e in current['entries'] if e['speaker'] == '噬渊'}
    assert set(maw) == {e['text'] for e in old_plan['entries']} and len(maw) == 79
    pools = {
        'short': [36, 37, 113, 114, 116, 120, 12, 17, 19, 22, 106, 112],
        'question': [13, 14, 15, 18, 40],
        'long': [109, 110, 27, 107],
        'steady': [20, 23, 25, 26, 13, 18],
        'solemn': [36, 37, 22, 19],
        'firm': [16, 40, 25, 26],
    }
    counts = Counter()
    mapped, previous_cue = [], None
    for old in old_plan['entries']:
        family = old['performance']
        if family == 'approved_A':
            cue = DEFAULT_CUE
        else:
            pool = pools[family]
            cue = f'Charon_{pool[counts[family] % len(pool)]:04d}'
            counts[family] += 1
            if cue == previous_cue:
                cue = f'Charon_{pool[counts[family] % len(pool)]:04d}'
                counts[family] += 1
        assert cue in dialogue_cues and ready[cue]['duration_seconds'] >= 2.9
        previous_cue = cue
        mapped.append({**maw[old['text']], 'number': old['number'], 'locations': old['locations'],
                       'intent': old['intent'], 'performance': 'opening' if family == 'approved_A' else family,
                       'source_cue': cue, 'duration_seconds': ready[cue]['duration_seconds'],
                       'sha256': ready[cue]['sha256'], 'mode': 'nonverbal'})
    snapshot = {}
    for file in (MANIFEST, HARBOR, APPROVALS):
        shutil.copyfile(file, OUT / 'previous' / ('dialogue-manifest.json' if file == MANIFEST else 'harbor-manifest.json' if file == HARBOR else 'approved-voices.json'))
        snapshot[file.relative_to(PROJECT).as_posix()] = sha(file)
    protected = {}
    for entry in current['entries']:
        p = audio_path(entry['resource'])
        if entry['speaker'] == '噬渊':
            for file in (p, p.with_suffix('.wav.meta')):
                shutil.copyfile(file, OUT / 'previous/maw' / file.name)
                snapshot[file.relative_to(PROJECT).as_posix()] = sha(file)
        else:
            for file in (p, p.with_suffix('.wav.meta')):
                protected[file.relative_to(PROJECT).as_posix()] = sha(file)
    write(OUT / 'previous/snapshot.json', snapshot)
    write(OUT / 'previous/protected.json', protected)
    plan = {'user_quote': QUOTE, 'scope': 'local game integration; no build, upload or public release',
            'rights': 'Third-party Hades 1 recordings; ownership and redistribution rights not transferred by extraction',
            'source_inventory': inventory, 'source_catalog_sha256': sha(narrative),
            'default_cue': DEFAULT_CUE, 'all_extracted': 111, 'dialogue_candidates': 44,
            'distinct_selected_cues': len({e['source_cue'] for e in mapped}),
            'selection_basis': 'source script identifies dialogue rather than hurt/combat cues; prefer full 2.976–5.948 second takes, do not infer exact emotion from length',
            'entries': mapped, 'listened_by_assistant': False}
    write(OUT / 'plan.json', plan)
    with (OUT / '噬渊对白对应表.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.writer(stream)
        writer.writerow(['序号', '字幕含义（不口述）', '原卡戎编号', '完整时长', '资源路径', 'SHA256'])
        writer.writerows([e['number'], e['text'], e['source_cue'], e['duration_seconds'], e['resource'], e['sha256']] for e in mapped)
    write(OUT / 'preparation.json', {'status': 'passed', 'normalized': len(ready),
          'source_floats_over_0dbfs': sum(e['original_peak_dbfs'] > 0 for e in ready.values()),
          'maximum_true_peak_dbfs': max(e['true_peak_dbfs_4x'] for e in ready.values()),
          'all_constant_gain_reconstructions_within_PCM24_quantization': True,
          'selected': len(mapped), 'distinct_cues': plan['distinct_selected_cues']})
    print(json.dumps({'prepared': 111, 'mappings': len(mapped), 'distinct_cues': plan['distinct_selected_cues'],
                      'default_sha256': ready[DEFAULT_CUE]['sha256']}, ensure_ascii=False))


def publish():
    plan = load(OUT / 'plan.json')
    assert sha(PROJECT / 'Assets/_Project/Resources/Narrative/catalog.json') == plan['source_catalog_sha256']
    snapshot = load(OUT / 'previous/snapshot.json')
    protected = load(OUT / 'previous/protected.json')
    for relative, expected in {**snapshot, **protected}.items():
        assert sha(PROJECT / relative) == expected, f'File changed since snapshot: {relative}'
    for entry in plan['entries']:
        source = OUT / 'prepared' / (entry['source_cue'] + '.wav')
        assert sha(source) == entry['sha256']
        destination = audio_path(entry['resource'])
        staged = destination.with_suffix('.wav.partial')
        shutil.copyfile(source, staged)
        staged.replace(destination)
        importer = destination.with_suffix('.wav.meta')
        importer.write_text(re.sub(r'sampleRateOverride: \d+', 'sampleRateOverride: 32000', importer.read_text(encoding='utf-8')), encoding='utf-8')
    default = load(OUT / 'metadata' / (DEFAULT_CUE + '.json'))
    approval = {
        'approved_on': '2026-10-25', 'decision_quote': QUOTE, 'integration_authorization': QUOTE,
        'approval_quote': QUOTE, 'approval_scope': 'User requests using local Hades 1 Charon source; per-cue performance matches not individually auditioned',
        'source_file': (OUT / 'prepared' / (DEFAULT_CUE + '.wav')).relative_to(PROJECT).as_posix(),
        'sha256': default['sha256'], 'sample_rate': 32000, 'channels': 1,
        'transcript': '呃啊啊啊啊啊', 'transcript_type': 'subtitle_only_nonverbal',
        'source_voice': 'Hades 1 / Charon / local extracted ' + DEFAULT_CUE,
        'source_cue': DEFAULT_CUE, 'processing_metadata': (OUT / 'metadata' / (DEFAULT_CUE + '.json')).relative_to(PROJECT).as_posix(),
        'reference_dry': default['original_file'], 'reference_dry_sha256': default['original_sha256'],
        'vocalization': 'Original nonverbal Charon recording; Chinese text is subtitle meaning only',
        'license': 'Proprietary Hades 1 / Supergiant Games audio; no redistribution license recorded',
        'usage_scope': 'local prototype; no public release performed',
        'future_dialogue_mode': 'nonverbal_vocalizations_with_chinese_subtitles', 'spoken_language': None,
        'superseded_approval_snapshot': (OUT / 'previous/approved-voices.json').relative_to(PROJECT).as_posix(),
        'production_plan': (OUT / 'plan.json').relative_to(PROJECT).as_posix(),
    }
    approvals = load(APPROVALS)
    approvals['voices']['whisper_maw'] = approval
    write(APPROVALS, approvals)
    harbor = load(HARBOR)
    a, rate = sf.read(OUT / 'prepared' / (DEFAULT_CUE + '.wav'))
    harbor['date'] = '2026-10-25'
    harbor['provenance']['voices'] = 'Maw: locally extracted Hades 1 Charon original nonverbal recordings. Sun: existing ElevenLabs voice. Night: existing local Qwen A.'
    harbor['provenance']['license_note'] = 'Maw is proprietary Hades 1 / Supergiant Games audio used locally at user request; no redistribution license recorded. Sun/Night retain their existing provenance.'
    harbor['clips']['whisper_maw.wav'] = {'duration_seconds': len(a) / rate, 'sample_rate': rate, 'channels': 1,
        'encoding': 'PCM signed 24-bit', 'peak_dbfs': db(np.abs(a).max()), 'rms_dbfs': db(np.sqrt(np.mean(a*a))),
        'max_abs_dc': float(abs(np.mean(a))), 'clipped_samples': int((abs(a) >= 1).sum()), 'sha256': default['sha256'],
        'category': 'voice', 'transcript': approval['transcript'], 'source_voice': approval['source_voice'],
        'approved_source': approval, 'vocalization': approval['vocalization']}
    write(HARBOR, harbor)
    verify()


def verify():
    plan = load(OUT / 'plan.json')
    current = load(MANIFEST)
    old = load(OUT / 'previous/dialogue-manifest.json')
    assert current == old  # All IDs, text, aliases and resource paths preserved.
    for relative, expected in load(OUT / 'previous/protected.json').items():
        assert sha(PROJECT / relative) == expected, relative
    for entry in plan['entries']:
        path = audio_path(entry['resource'])
        assert sha(path) == entry['sha256'], entry['id']
        a, rate = sf.read(path)
        assert rate == 32000 and a.ndim == 1 and np.isfinite(a).all()
        assert len(a) / rate >= 2.9 and db(np.abs(resample_poly(a, 4, 1)).max()) < -3
        current_meta = path.with_suffix('.wav.meta').read_text(encoding='utf-8')
        old_meta = (OUT / 'previous/maw' / path.with_suffix('.wav.meta').name).read_text(encoding='utf-8')
        assert re.search(r'^guid: (.+)$', current_meta, re.M).group(1) == re.search(r'^guid: (.+)$', old_meta, re.M).group(1)
    old_approval, new_approval = load(OUT / 'previous/approved-voices.json'), load(APPROVALS)
    for speaker in ('whisper_sun', 'whisper_night'):
        assert old_approval['voices'][speaker] == new_approval['voices'][speaker]
    report = {'status': 'integrated_locally', 'mappings': len(plan['entries']),
              'distinct_cues': plan['distinct_selected_cues'], 'other_mappings_preserved': len(current['entries']) - len(plan['entries']),
              'all_resource_paths_and_guids_preserved': True, 'other_audio_and_metadata_hashes_preserved': True,
              'native_sample_rate': 32000, 'channels': 1,
              'duration_min': min(e['duration_seconds'] for e in plan['entries']),
              'duration_max': max(e['duration_seconds'] for e in plan['entries']),
              'default_cue': DEFAULT_CUE, 'default_sha256': new_approval['voices']['whisper_maw']['sha256'],
              'source_bank_sha256': plan['source_inventory']['source_bank_sha256'],
              'listened_by_assistant': False, 'public_release_performed': False}
    write(OUT / 'publication.json', report)
    print(json.dumps(report, ensure_ascii=False))


def deliver():
    plan = load(OUT / 'plan.json')
    publication = load(OUT / 'publication.json')
    assert publication['status'] == 'integrated_locally'
    uses = {}
    for entry in plan['entries']:
        uses.setdefault(entry['source_cue'], []).append(entry['id'])
    for cue, ids in uses.items():
        path = OUT / 'metadata' / (cue + '.json')
        metadata = load(path)
        metadata['published_to_game'] = True
        metadata['integration_scope'] = 'local prototype only; no public release performed'
        metadata['mapped_dialogue_ids'] = ids
        write(path, metadata)
    bundle = OUT / '噬渊_卡戎原声_79处对白.zip'
    expected = {}
    with zipfile.ZipFile(bundle, 'w', compression=zipfile.ZIP_DEFLATED) as z:
        for entry in plan['entries']:
            path = audio_path(entry['resource'])
            assert sha(path) == entry['sha256']
            name = f"WAV/{entry['number']:03d}_{entry['id']}.wav"
            z.write(path, name)
            expected[name] = entry['sha256']
        z.write(OUT / '噬渊对白对应表.csv', '噬渊对白对应表.csv')
        z.writestr('来源与用途.txt',
            '从用户本机已安装Hades1提取的卡戎原声；来源/权利方为Supergiant Games。\n'
            '26段原录音复用于79处噬渊字幕；每处一条，非79种独立表演。\n'
            '原生32kHz单声道，仅恒定增益和PCM24导出，没有变调、拉伸或拼接。\n'
            '用于当前本地原型验证；提取不授予再分发权。本任务未执行构建、上传或公开发布。\n')
    with zipfile.ZipFile(bundle) as z:
        assert z.testzip() is None
        for name, digest in expected.items():
            assert hashlib.sha256(z.read(name)).hexdigest() == digest
    write(OUT / 'delivery.json', {'zip': str(bundle), 'sha256': sha(bundle), 'wav_count': 79,
          'distinct_source_recordings': len(uses), 'zip_crc': 'passed',
          'every_packaged_WAV_matches_installed_resource': True,
          'original_library': str(SOURCE), 'source_recordings': 111})
    print(json.dumps({'zip': str(bundle), 'wav_count': 79, 'source_recordings': 111}, ensure_ascii=False))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['prepare', 'publish', 'verify', 'deliver'])
    globals()[parser.parse_args().action]()
