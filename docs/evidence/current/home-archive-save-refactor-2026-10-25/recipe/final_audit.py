"""Read saved evidence and current files; write a final audit without changing any save."""
import hashlib
import json
from pathlib import Path
import re

EVIDENCE = Path(__file__).resolve().parents[1]
PROJECT = next(p for p in EVIDENCE.parents if (p / 'Assets').is_dir())


def read(path):
    raw = path.read_bytes()
    return json.loads(raw.decode('utf-16' if raw.startswith((b'\xff\xfe', b'\xfe\xff')) else 'utf-8-sig'))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


for name in ('unity-editmode.json', 'unity-playmode-initial.json', 'unity-playmode-repair-initial.json',
             'unity-playmode-final.json', 'final-editor-state.json', 'fresh-test-save.json'):
    path = EVIDENCE / name
    parsed = read(path)
    path.write_text(json.dumps(parsed, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

edit = read(EVIDENCE / 'unity-editmode.json')['data']
initial = read(EVIDENCE / 'unity-playmode-initial.json')['data']
repair = read(EVIDENCE / 'unity-playmode-repair-initial.json')['data']
final = read(EVIDENCE / 'unity-playmode-final.json')['data']
assert edit['passed'] == 275 and edit['failed'] == 0
assert initial['passed'] == 65 and initial['failed'] == 5
assert repair['passed'] == 4 and repair['failed'] == 2
assert final['passed'] == 7 and final['failed'] == 0
for result in (edit, initial, repair, final):
    assert result['phase'] == 'finished' and result['skipped'] == result['inconclusive'] == 0

fresh = read(EVIDENCE / 'fresh-test-save.json')
assert fresh['status'] == 'ready' and fresh['selectedForNextPlay'] and fresh['oldProgressPreserved']
assert fresh['beforeSha256'] == fresh['afterSha256']
for path, expected in zip(fresh['protectedPaths'], fresh['beforeSha256']):
    assert sha(Path(path)) == expected, 'Existing save changed: ' + path
assert all(fresh[key] == 0 for key in ('archives', 'knownGods', 'oraclePages', 'deepResidue', 'deaths', 'settledRuns'))
selected = read(Path(fresh['previousPath']).parent / 'active-save.json')
assert selected['id'] == fresh['newId']
data = read(Path(fresh['newPath']))['data']
assert not data['archives'] and not data['knownGodNames'] and not data['settledRunIds']
assert not data['unlockedTemplates'] and not data['unlockedPrayers'] and not data['bossDefeated']

state = read(EVIDENCE / 'final-editor-state.json')
assert state['ok']
for expected in ('playing=False', 'compiling=False', 'dirty=False', 'voice=1', 'master=1',
                 'enabled=True', 'start=True', 'profileOverride=<default>', 'slotRootOverride=<default>',
                 'listener=1', 'paused=False', 'activeSave=' + fresh['name']):
    assert expected in state['summary'], expected

layout = read(PROJECT / 'Assets/_Project/Resources/Home/layout.json')
assert len(layout['stations']) == 8
assert not {'surgery_chair', 'workbench'} & {s['id'] for s in layout['stations']}
manifest = PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
assert sha(manifest) == '935b79ab309a3556f96ec456891bad1ed9d8da6fb5005e7020ce5d4a2a50f41c'
new_sources = [
    'Runtime/Narrative/SaveSlotStore.cs', 'Runtime/Presentation/ArchiveCanvasView.cs',
    'Runtime/Presentation/SaveManagementController.cs', 'Tests/EditMode/SaveSlotStoreTests.cs',
    'Tests/PlayMode/HomeStreamliningPlayModeTests.cs',
]
for relative in new_sources:
    assert (PROJECT / 'Assets/_Project' / (relative + '.meta')).is_file(), relative
for name in ('archives-1024.png', 'archives-1280.png', 'saves-1024.png', 'saves-1280.png'):
    assert (EVIDENCE / name).stat().st_size > 10000
for path in (EVIDENCE / 'README.md', PROJECT / 'docs/development/home-archive-save-current-standards.md'):
    for target in re.findall(r'\]\(([^\s)]+)\)', path.read_text(encoding='utf-8-sig')):
        if '://' not in target and not target.startswith('#'):
            assert (path.parent / target.split('#')[0]).exists(), (path, target)

report = {
    'status': 'passed', 'date': '2026-10-25',
    'editmode_full_passed': 275, 'playmode_distinct_finally_passed': 71,
    'playmode_is_full_project_suite': False,
    'playmode_scope': '65 initial passes + 4 repaired passes + 2 additional passes in final fixture; its other 5 overlap initial passes.',
    'final_new_feature_fixture_passed': 7,
    'fresh_test_save_selected': fresh['name'],
    'original_save_and_backup_hashes_unchanged': True,
    'temporary_overrides_restored_and_scene_clean': True,
    'dialogue_manifest_unchanged': True,
    'screens_checked': ['1280x720', '1024x768'],
    'manual_full_playthrough': False, 'new_player_build': False,
    'new_source_sha256': {name: sha(PROJECT / 'Assets/_Project' / name) for name in new_sources},
}
(EVIDENCE / 'final-verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({key: value for key, value in report.items() if key != 'new_source_sha256'}, ensure_ascii=False))
