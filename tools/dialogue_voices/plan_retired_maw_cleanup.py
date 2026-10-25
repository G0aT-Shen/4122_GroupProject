"""Inventory explicitly retired Maw assets; deletion is handled by native PowerShell.

Preserves active audio, current Charon source material, other voices, and the small
historical plan/meta records still read by the current preparation/verification.
"""
import hashlib
import json
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
OUT = PROJECT / 'docs/evidence/current/maw-retired-cleanup-2026-10-25'
EVIDENCE = PROJECT / 'docs/evidence/current'
MODEL_TRIAL = Path('E:/4122Game/tmp/audio-sfx-trial')
CURRENT = EVIDENCE / 'maw-charon-local-2026-10-25'


def sha(path):
    h = hashlib.sha256()
    with path.open('rb') as source:
        for block in iter(lambda: source.read(2 ** 20), b''):
            h.update(block)
    return h.hexdigest()


def load(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def main():
    OUT.mkdir(parents=True, exist_ok=False)
    protected = {}
    manifest = load(PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json')
    for entry in manifest['entries']:
        audio = PROJECT / ('Assets/_Project/Resources/' + entry['resource'] + '.wav')
        for path in (audio, audio.with_suffix('.wav.meta')):
            protected[str(path.resolve())] = sha(path)
    protected[str((PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json').resolve())] = sha(PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json')
    approvals = load(PROJECT / 'tools/approved_harbor_voices.json')
    write(OUT / 'approval-before.json', approvals)
    for entry in approvals['voices'].values():
        for field in ('source_file', 'reference_dry', 'processing_metadata', 'generation_metadata', 'tts_metadata', 'spatial_metadata', 'spatial_recipe'):
            if field in entry:
                path = PROJECT / entry[field]
                protected[str(path.resolve())] = sha(path)
    # Also retain the entire current Charon source library, prepared set and delivery.
    for folder in (CURRENT / 'prepared', CURRENT / 'metadata', Path('E:/4122Game/ReferenceAudio/Hades1_Charon_2026-10-25')):
        for path in folder.rglob('*'):
            if path.is_file():
                protected[str(path.resolve())] = sha(path)
    for path in CURRENT.glob('*.zip'):
        protected[str(path.resolve())] = sha(path)
    # Shared Sun receipt is in a mixed directory beside retired Maw material.
    for path in (EVIDENCE / 'eleven-deities-production-2026-10-25/sun-received').rglob('*'):
        if path.is_file():
            protected[str(path.resolve())] = sha(path)
    for path in (EVIDENCE / 'maw-qwen-production-2026-10-25/production-plan.json', CURRENT / 'plan.json'):
        protected[str(path.resolve())] = sha(path)
    for path in (CURRENT / 'previous/maw').glob('*.meta'):
        protected[str(path.resolve())] = sha(path)
    targets = {}

    def add(path, category):
        if not path.is_file():
            return
        actual = path.resolve(strict=True)
        assert actual.is_relative_to(PROJECT.resolve()) or actual.is_relative_to(MODEL_TRIAL.resolve()), actual
        assert str(actual) not in protected, f'Protected dependency cannot be deleted: {actual}'
        targets[str(actual)] = {'path': str(actual), 'bytes': actual.stat().st_size,
                                'sha256': sha(actual), 'category': category}

    media = {'.wav', '.mp3', '.ogg', '.opus', '.flac', '.zip'}
    for sub, category in [
        ('maw-local-roar-trial-2026-10-25', 'retired local Qwen/AudioLDM auditions'),
        ('maw-qwen-production-2026-10-25', 'rejected Qwen expansion, attempts, old source backups and delivery'),
        ('maw-nonhuman-revision-2026-10-25', 'superseded revised auditions'),
        ('maw-charon-local-2026-10-25/previous/maw', 'superseded Qwen WAV rollback copies'),
        ('eleven-deities-production-2026-10-25/maw-received', 'rejected cat-like Maw source copies and edits'),
    ]:
        for path in (EVIDENCE / sub).rglob('*'):
            if path.is_file() and path.suffix.lower() in media:
                add(path, category)
    for sub in ('selected/whisper_maw.wav', 'sources/maw-original.opus'):
        add(EVIDENCE / 'deity-voice-integration-2026-10-21' / sub, 'superseded earlier Maw source')
    add(EVIDENCE / 'harbor-audio-2026-10-18/source-voices/whisper_maw.wav', 'superseded earlier Maw source')
    for name in ('trial_maw_local', 'produce_maw_local', 'revise_maw_nonhuman'):
        add(PROJECT / 'tools/dialogue_voices' / (name + '.py'), 'obsolete Maw generation entry point')
        for path in (PROJECT / 'tools/dialogue_voices/__pycache__').glob(name + '.*.pyc'):
            add(path, 'obsolete Maw generator bytecode')
    for path in MODEL_TRIAL.rglob('*'):
        if path.is_file():
            add(path, 'dedicated rejected AudioLDM trial model and dependencies')
    groups = {}
    for row in targets.values():
        group = groups.setdefault(row['category'], {'files': 0, 'bytes': 0})
        group['files'] += 1
        group['bytes'] += row['bytes']
    write(OUT / 'protected-files.json', protected)
    plan = {'authorization_quote': '我觉得效果比我自己生成的号，你删除掉废案吧',
            'project_root': str(PROJECT.resolve()), 'dedicated_trial_root': str(MODEL_TRIAL.resolve()),
            'scope': 'retired Maw audio/exports/generators and exclusive AudioLDM trial runtime',
            'targets': list(targets.values()), 'groups': groups,
            'total_files': len(targets), 'total_bytes': sum(x['bytes'] for x in targets.values()),
            'preserved_shared_runtimes': ['E:/4122Game/tmp/qwen-voice-trial'],
            'retained_small_records': 'JSON, CSV, Markdown and legacy GUID metadata; current Charon prepare/verify still depend on selected records',
            'creates_redundant_audio_backup': False}
    write(OUT / 'deletion-plan.json', plan)
    print(json.dumps({k: v for k, v in plan.items() if k != 'targets'}, ensure_ascii=False))


if __name__ == '__main__':
    main()
