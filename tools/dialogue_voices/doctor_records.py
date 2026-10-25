"""Screen and append the evidence-backed doctor exchange, preserving every existing recording."""
import hashlib
import json
import os
from pathlib import Path
import sys

from prepare import PROJECT, EVIDENCE


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, data):
    staged = path.with_suffix(path.suffix + '.partial')
    staged.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    staged.replace(path)


def main():
    action = sys.argv[1]
    if action == 'asr':
        import verify_boss_npc
        verify_boss_npc.EVIDENCE = EVIDENCE
        sys.argv = [sys.argv[0], *sys.argv[2:]]
        verify_boss_npc.main()
        return
    if action != 'publish':
        raise ValueError('Expected asr or publish')
    source = PROJECT / 'Assets/_Project/Resources/Narrative/doctor_records.json'
    plan = json.loads((EVIDENCE / 'production-plan.json').read_text(encoding='utf-8'))
    assert sha(source) == plan['doctor_source_sha256'] == plan['source_catalog_sha256']
    wanted = [(line['speaker'], line['text']) for conversation in json.loads(source.read_text(encoding='utf-8'))['conversations'] for line in conversation['lines']]
    assert wanted == [(e['speaker'], e['text']) for e in plan['entries']]
    protected = json.loads((EVIDENCE / 'protected-recordings.json').read_text(encoding='utf-8'))
    for resource, digest in protected.items():
        assert sha(PROJECT / ('Assets/_Project/Resources/' + resource + '.wav')) == digest, resource
    for reference in plan['references'].values():
        assert sha(PROJECT / reference['audio']) == reference['sha256']
    import publish
    staged = EVIDENCE / 'new-mappings.json'
    sys.argv = [sys.argv[0], '--catalog', str(source), '--stage-manifest', str(staged)]
    publish.main()
    previous = json.loads((EVIDENCE / 'previous-manifest.json').read_text(encoding='utf-8'))
    additions = json.loads(staged.read_text(encoding='utf-8'))['entries']
    target = PROJECT / 'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
    current = json.loads(target.read_text(encoding='utf-8'))
    combined = previous['entries'] + additions
    assert current['entries'] in (previous['entries'], combined), 'Manifest changed independently'
    assert len({(e['speaker'], e['text']) for e in combined}) == len(combined)
    write(target, {'version': 1, 'entries': combined})
    write(EVIDENCE / 'integration-verification.json', {
        'existing_mappings_preserved': len(previous['entries']),
        'protected_recordings_unchanged': len(protected),
        'new_recordings': len(additions), 'manifest_entries': len(combined),
        'manifest_sha256': sha(target), 'doctor_source_sha256': sha(source),
        'status': 'passed', 'human_listening': False})
    print(json.dumps({'published': len(additions), 'total': len(combined)}))


if __name__ == '__main__':
    main()
