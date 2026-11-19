"""Read-only pose seam diagnostics. Author: Shen Hanyang."""
from pathlib import Path
import json
import numpy as np
from PIL import Image

ROOT = Path('E:/4122Game/4122_GroupProject')
FOLDER = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/results/run-se/attempt-1'
IMAGES = [np.array(Image.open(FOLDER / 'normalized' / f'{i:04d}.png').convert('RGBA')) for i in range(90)]

def distance(a, b):
    mask = (a[:, :, 3] > 0) | (b[:, :, 3] > 0)
    return float(np.abs(a.astype(float) - b.astype(float))[mask].mean())

results = []
for count in range(16, 21):
    for start in range(24, 69 - count):
        end = start + count - 1
        internal = [distance(IMAGES[i], IMAGES[i + 1]) for i in range(start, end)]
        results.append({'start': start, 'endInclusive': end, 'count': count,
                        'repeatPoseDistance': distance(IMAGES[start], IMAGES[end + 1]),
                        'seamStepDistance': distance(IMAGES[end], IMAGES[start]),
                        'naturalNextStepDistance': distance(IMAGES[end], IMAGES[end + 1]),
                        'internalMedian': float(np.median(internal)),
                        'internalMax': max(internal)})
print(json.dumps(sorted(results, key=lambda r: r['repeatPoseDistance'])[:12], indent=2))
print(json.dumps([r for r in results if r['start'] == 30 and r['count'] == 18], indent=2))
