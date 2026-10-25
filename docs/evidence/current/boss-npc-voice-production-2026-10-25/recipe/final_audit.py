"""Read-only production audit; writes only integration-verification.json beside this recipe."""
from collections import Counter
import hashlib
import importlib.util
import json
from pathlib import Path

EVIDENCE = Path(__file__).resolve().parents[1]
PROJECT = next(p for p in EVIDENCE.parents if (p / 'Assets').is_dir())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    data = path.read_bytes()
    return json.loads(data.decode('utf-16' if data.startswith((b'\xff\xfe', b'\xfe\xff')) else 'utf-8-sig'))


spec = importlib.util.spec_from_file_location('boss_npc', PROJECT / 'Tools/dialogue_voices/boss_npc.py')
production = importlib.util.module_from_spec(spec)
spec.loader.exec_module(production)
plan = read(EVIDENCE / 'production-plan.json')
assert production.inventory() == plan['entries'], 'Current spoken inventory changed.'
assert digest(PROJECT / production.CATALOG) == plan['source_catalog_sha256']
assert digest(PROJECT / production.APPROVAL) == plan['approval_sha256']
approval = read(PROJECT / production.APPROVAL)
for voice in approval['voices'].values():
    assert digest(PROJECT / voice['reference_dry']) == voice['reference_dry_sha256']
    assert digest(PROJECT / voice['approved_listening_file']) == voice['approved_listening_sha256']

protected = read(EVIDENCE / 'protected-originals.json')
protected_checked = []
for name, expected in protected.items():
    path = EVIDENCE / 'previous-manifest.json' if name == production.MANIFEST else PROJECT / name
    assert digest(path) == expected, 'Protected original changed: ' + name
    protected_checked.append(name)

previous = read(EVIDENCE / 'previous-manifest.json')['entries']
current = read(PROJECT / production.MANIFEST)['entries']
expected = previous + [{k: e[k] for k in ('id', 'speaker', 'text', 'resource', 'mode')} for e in plan['entries']]
assert current == expected, 'Manifest differs from exact previous + production entries.'
assert len({(e['speaker'], e['text']) for e in current}) == len(current)
assert len({e['id'] for e in current}) == len(current)
assert digest(PROJECT / production.MANIFEST) == read(EVIDENCE / 'publication.json')['manifest_sha256']

checked = []
for entry in plan['entries']:
    ident = entry['id']
    meta = read(EVIDENCE / 'metadata' / (ident + '.json'))
    asr = read(EVIDENCE / 'asr' / (ident + '.json'))
    prepared = EVIDENCE / 'prepared' / (ident + '.wav')
    published = PROJECT / 'Assets/_Project/Resources' / (entry['resource'] + '.wav')
    assert digest(prepared) == digest(published) == meta['output_sha256'] == asr['sha256'], ident
    assert digest(EVIDENCE / 'raw' / (ident + '.wav')) == meta['raw_sha256'], ident
    ref = plan['references'][entry['speaker']]
    assert meta['reference_sha256'] == ref['sha256'] == digest(PROJECT / ref['audio']), ident
    assert meta['text'] == asr['expected'] == entry['text'], ident
    assert asr['status'] == 'screen_pass' and published.with_suffix('.wav.meta').is_file(), ident
    checked.append({'id': ident, 'speaker': entry['speaker'], 'sha256': digest(published)})

windows = read(EVIDENCE / 'runtime-output-windows.json')
assert len(windows) == 4
for window in windows:
    if window['voiceSetting'] == 0:
        assert window['listenerRmsMax'] == window['sourceRmsMax'] == 0
    else:
        assert window['listenerRmsMax'] > 0 and window['lastSample'] > window['firstSample']
assert read(EVIDENCE / 'runtime-output-probe.json')['settingsRestored']
state = read(EVIDENCE / 'final-editor-state.json')
assert state['ok']
for expected in ('playing=False', 'compiling=False', 'dirty=False', 'voice=1', 'master=1',
                 'enabled=True', 'start=True', 'profile=<default>', 'listener=1', 'paused=False'):
    assert expected in state['summary'], expected
for name, count in (('unity-editmode.json', 5), ('unity-playmode.json', 20)):
    result = read(EVIDENCE / name)
    assert result['ok'] and result['data']['passed'] == count
    assert all(result['data'][key] == 0 for key in ('failed', 'skipped', 'inconclusive'))

report = {
    'status': 'passed', 'date': '2026-10-25',
    'spoken_inventory_matches_current_sources': True,
    'approved_reference_and_listening_hashes_preserved': True,
    'new_recordings': len(checked), 'speakers': dict(Counter(e['speaker'] for e in plan['entries'])),
    'previous_manifest_entries_preserved_exactly': len(previous), 'manifest_entries': len(current),
    'protected_files_checked': len(protected_checked),
    'original_manifest_checked_via_preserved_snapshot': True,
    'published_prepared_metadata_and_asr_hashes_match': True,
    'runtime_output_windows_and_zero_control_pass': True,
    'final_editor_and_settings_restored': True,
    'subjective_per_line_listening': False,
    'recordings': checked,
}
(EVIDENCE / 'integration-verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({k: v for k, v in report.items() if k != 'recordings'}, ensure_ascii=False))
