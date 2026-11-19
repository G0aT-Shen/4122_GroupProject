"""Select a complete candidate cycle; no Assets writes. Author: Shen Hanyang."""
from pathlib import Path
import json
import shutil
import hashlib
import subprocess
import numpy as np
from PIL import Image, ImageDraw

FOLDER = Path(__file__).resolve().parent
IDENTITY = FOLDER.parents[2]
PROJECT = IDENTITY.parents[5]
FFMPEG = PROJECT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
INDICES = list(range(51, 68))

def rgba(i):
    return Image.open(FOLDER / 'normalized' / f'{i:04d}.png').convert('RGBA')

def distance(i, j):
    a, b = np.array(rgba(i)), np.array(rgba(j))
    mask = (a[:, :, 3] > 0) | (b[:, :, 3] > 0)
    return float(np.abs(a.astype(float) - b.astype(float))[mask].mean())

for name in ('selected', 'preview-frames'):
    (FOLDER / name).mkdir(exist_ok=True)
mapping = []
for j, i in enumerate(INDICES):
    target = FOLDER / 'selected' / f'frame_{j:04d}.png'
    shutil.copy2(FOLDER / 'normalized' / f'{i:04d}.png', target)
    bg = Image.new('RGB', (256, 160), (24, 34, 43))
    im = rgba(i)
    bg.paste(im, (0, 0), im)
    bg.save(FOLDER / 'preview-frames' / f'{j:04d}.png')
    mapping.append({'candidateFrame': j, 'sourceFrame': i, 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})
sheet = Image.new('RGB', (1536, 540), (24, 34, 43))
draw = ImageDraw.Draw(sheet)
for j, i in enumerate(INDICES):
    im = rgba(i)
    x, y = j % 6 * 256, j // 6 * 180
    sheet.paste(im, (x, y + 20), im)
    draw.text((x + 8, y + 3), f'SE source {i}', fill='white')
sheet.save(FOLDER / 'selected.png')
seam = Image.new('RGB', (4 * 400, 600), (24, 34, 43))
draw = ImageDraw.Draw(seam)
for j, (i, label) in enumerate([(67, 'Selected last 67'), (51, 'Loop first 51'), (52, 'Loop next 52'), (68, 'Natural continuation 68')]):
    im = rgba(i)
    bb = im.getchannel('A').getbbox()
    crop = im.crop(bb).resize(((bb[2] - bb[0]) * 4, (bb[3] - bb[1]) * 4), Image.Resampling.NEAREST)
    seam.paste(crop, (j * 400 + (400 - crop.width) // 2, 565 - crop.height), crop)
    draw.text((j * 400 + 8, 10), label, fill='white')
seam.save(FOLDER / 'seam-detail.png')
subprocess.run([
    str(FFMPEG), '-hide_banner', '-loglevel', 'error', '-y', '-loop', '1', '-framerate', '24',
    '-i', str(FOLDER / 'preview-frames/%04d.png'), '-t', '8',
    '-vf', 'scale=768:480:flags=neighbor', '-an', '-c:v', 'libx264', '-pix_fmt', 'yuv420p',
    '-movflags', '+faststart', str(FOLDER / 'loop-preview.mp4'),
], check=True)
steps = [distance(i, i + 1) for i in range(51, 67)]
record = {
    'author': 'Shen Hanyang', 'productionIntegrated': False,
    'selectedSourceFrames': INDICES, 'count': len(INDICES), 'fps': 24,
    'reason': 'Stable full alternating gait cycle; 51 and natural next 68 have near-matching pose, seam 67->51 is comparable with natural 67->68.',
    'imageDifferenceMethod': 'Mean absolute RGBA difference over union of opaque pixels; diagnostic only, not perceptual acceptance.',
    'repeatPoseDistance51to68': distance(51, 68),
    'seamStepDistance67to51': distance(67, 51),
    'naturalStepDistance67to68': distance(67, 68),
    'internalMedian': float(np.median(steps)), 'internalMaximum': max(steps),
    'mapping': mapping, 'perFrameTransform': False,
    'loopPreviewGenerated': True, 'loopPreviewWatched': False,
}
(FOLDER / 'selection-review.json').write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
p = json.loads((FOLDER / 'processing.json').read_text(encoding='utf-8'))
p['selectedSourceFrames'] = INDICES
p['selectionReview'] = 'selection-review.json'
(FOLDER / 'processing.json').write_text(json.dumps(p, indent=2) + '\n', encoding='utf-8')
print(json.dumps({k: v for k, v in record.items() if k != 'mapping'}, indent=2))
