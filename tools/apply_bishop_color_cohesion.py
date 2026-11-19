"""Apply the user's approved palette to all three Boss phases, using immutable backups."""
from pathlib import Path
import hashlib
import json
import shutil
import numpy as np
from PIL import Image
from preview_bishop_color_cohesion import grade

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18'
MANIFEST = SOURCE / 'application-manifest.json'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    prior = {}
    if MANIFEST.exists():
        prior = {r['asset']: r for r in json.loads(MANIFEST.read_text(encoding='utf-8'))['assets']}
    records = []
    for phase, expected in [(1, 92), (2, 63), (3, 113)]:
        folder = ROOT / f'Assets/_Project/Resources/BishopP{phase}Movement'
        paths = sorted(folder.rglob('*.png'))
        assert len(paths) == expected, (phase, len(paths))
        for path in paths:
            asset = path.relative_to(ROOT).as_posix()
            backup = SOURCE / 'originals' / path.relative_to(ROOT / 'Assets/_Project/Resources')
            backup.parent.mkdir(parents=True, exist_ok=True)
            if not backup.exists():
                shutil.copy2(path, backup)
            if asset in prior:
                assert sha(path) in [prior[asset]['original_sha256'], prior[asset]['applied_sha256']], asset
                assert sha(backup) == prior[asset]['original_sha256'], asset
            else:
                assert sha(path) == sha(backup), asset
            original = Image.open(backup).convert('RGBA')
            revised = grade(original)
            assert revised.size == (256, 256)
            assert np.array_equal(np.asarray(original)[:, :, 3], np.asarray(revised)[:, :, 3])
            meta = path.with_suffix(path.suffix + '.meta')
            meta_hash = sha(meta)
            revised.save(path)
            assert sha(meta) == meta_hash
            records.append({'phase': phase, 'asset': asset, 'backup': backup.relative_to(ROOT).as_posix(),
                            'original_sha256': sha(backup), 'applied_sha256': sha(path), 'meta_sha256': meta_hash,
                            'size': [256, 256], 'alpha_identical': True})
    manifest = {'date': '2026-11-18', 'status': 'applied_by_user_request',
                'user_requirement': '实机整体色调按小样设置，应用到Boss所有阶段；同时保留暗场衔接',
                'palette': 'Same deterministic grade as the approved P3 sample: gray-teal skin, dark purple vestments, brighter amber heart, reduced magenta spill.',
                'scope': 'All P1/P2/P3 idle and N/S/E walking PNGs; W still mirrors E. No video edits.',
                'count': len(records), 'assets': records}
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    sample = SOURCE / 'preview/p3_idle_s_gray_teal_sample.png'
    assert sha(ROOT / 'Assets/_Project/Resources/BishopP3Movement/idle_s.png') == sha(sample)
    print(f'Applied approved sample grade to {len(records)} sprites across P1/P2/P3 (including one retained legacy W idle); alpha/meta unchanged; original backups verified.')


if __name__ == '__main__':
    main()
