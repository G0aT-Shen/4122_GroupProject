"""Candidate-only NE registration; never writes Assets. Author: Shen Hanyang."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent
BASE = OUT.parents[1]
PROJECT = BASE.parents[5]
SOURCE = BASE.parent / 'revision_2026_11_09/results/run-ne/attempt-1'
REFERENCE = BASE.parent / 'references/18-ne-user-single-magenta.png'
LEGACY = BASE / 'references/legacy-walk_b-frame-0.png'
FFMPEG = PROJECT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
SELECTED = list(range(54, 68))
HEIGHT = 116

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def key(im):
    # Matches the previously used revision key; no costume pixels are painted.
    rgb = np.array(im.convert('RGB'))
    r, g, b = [rgb[:, :, i].astype(float) for i in range(3)]
    magenta = (r > 140) & (r - g > 75) & (b - g > 30)
    border = np.median(np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]]), axis=0)
    if max(border) < 70:
        eligible = (np.max(np.abs(rgb.astype(float) - border), axis=2) < 25) | magenta
        flood = Image.fromarray(np.where(eligible, 255, 0).astype('uint8'))
        ImageDraw.floodfill(flood, (0, 0), 128)
        bg = (np.array(flood) == 128) | magenta
        method = 'border-connected-dark-plate'
    elif border[1] > border[0] + 50 and border[1] > border[2] + 30:
        bg = (g > 100) & (g - r > 50) & (g - b > 30)
        method = 'green'
    elif min(border) > 210:
        bg = np.min(rgb, axis=2) > 195
        method = 'white'
    else:
        bg = magenta
        method = 'magenta'
    alpha = np.where(bg, 0, 255).astype('uint8')
    rgb[bg] = 0
    spill = (r - g > 30) & (b - g > 8) & ~bg
    rgb[:, :, 0][spill] = np.minimum(rgb[:, :, 0][spill], rgb[:, :, 1][spill] + 12)
    green_spill = (g - r > 20) & (g - b > 15) & ~bg
    rgb[:, :, 1][green_spill] = np.minimum(rgb[:, :, 1][green_spill], np.maximum(rgb[:, :, 0][green_spill], rgb[:, :, 2][green_spill]) + 8)
    return Image.fromarray(np.dstack([rgb, alpha])), method

def place(im, scale, anchor):
    scaled = im.resize((round(im.width * scale), round(im.height * scale)), Image.Resampling.NEAREST)
    offset = (round(128 - anchor[0] * scale), round(132 - anchor[1] * scale))
    canvas = Image.new('RGBA', (256, 160))
    canvas.alpha_composite(scaled, offset)
    return canvas, offset, int(np.count_nonzero(np.asarray(scaled)[:, :, 3]))

def sheet(indices, folder, dest, columns=6):
    canvas = Image.new('RGB', (columns * 256, ((len(indices) + columns - 1) // columns) * 180), (24, 34, 43))
    draw = ImageDraw.Draw(canvas)
    for j, i in enumerate(indices):
        im = Image.open(folder / f'{i:04d}.png').convert('RGBA')
        x, y = j % columns * 256, j // columns * 180
        canvas.paste(im, (x, y + 20), im)
        draw.text((x + 8, y + 3), f'NE source {i} / fixed 116', fill='white')
    canvas.save(dest)

def detail(samples, dest):
    canvas = Image.new('RGB', (len(samples) * 400, 600), (24, 34, 43))
    draw = ImageDraw.Draw(canvas)
    for i, (label, im) in enumerate(samples):
        bbox = im.getchannel('A').getbbox()
        crop = im.crop(bbox)
        crop = crop.resize((crop.width * 4, crop.height * 4), Image.Resampling.NEAREST)
        x = i * 400 + (400 - crop.width) // 2
        canvas.paste(crop, (x, 565 - crop.height), crop)
        draw.text((i * 400 + 8, 10), label, fill='white')
        draw.text((i * 400 + 8, 30), f'4x native; bbox={bbox}', fill='white')
    canvas.save(dest)

for name in ('frames', 'normalized', 'selected', 'source-normalized-100px'):
    (OUT / name).mkdir(parents=True, exist_ok=True)
source_copy = OUT / 'source.mp4'
if not source_copy.exists():
    shutil.copy2(SOURCE / 'source.mp4', source_copy)
assert sha(source_copy) == sha(SOURCE / 'source.mp4')
subprocess.run([str(FFMPEG), '-hide_banner', '-loglevel', 'error', '-y', '-i', str(source_copy), '-start_number', '0', str(OUT / 'frames/%04d.png')], check=True)
raw = sorted((OUT / 'frames').glob('*.png'))
assert len(raw) == 90, len(raw)
old_record = json.loads((SOURCE / 'processing.json').read_text(encoding='utf-8'))
assert old_record['selectedSourceFrames'] == SELECTED
anchor_im, _ = key(Image.open(raw[0]))
bbox = anchor_im.getbbox()
scale = HEIGHT / (bbox[3] - bbox[1])
# Preserve the source's established root point; only scale changes (100 -> 116).
anchor = tuple(old_record['sourceAnchor'])
stats = []
for i, path in enumerate(raw):
    im, method = key(Image.open(path))
    canvas, offset, before = place(im, scale, anchor)
    canvas.save(OUT / 'normalized' / f'{i:04d}.png')
    after = int(np.count_nonzero(np.asarray(canvas)[:, :, 3]))
    assert before == after, (i, before, after)
    previous = SOURCE / 'normalized' / f'{i:04d}.png'
    shutil.copy2(previous, OUT / 'source-normalized-100px' / previous.name)
    stats.append({'sourceFrame': i, 'sourceBbox': im.getbbox(), 'normalizedBbox': canvas.getbbox(), 'opaquePixels': after, 'key': method, 'clippedOpaquePixels': before - after})
mapping = []
for j, i in enumerate(SELECTED):
    target = OUT / 'selected' / f'frame_{j:04d}.png'
    shutil.copy2(OUT / 'normalized' / f'{i:04d}.png', target)
    mapping.append({'candidateFrame': j, 'sourceFrame': i, 'path': str(target.relative_to(OUT)).replace('\\', '/'), 'sha256': sha(target)})
(OUT / 'preview-frames').mkdir(exist_ok=True)
for j in range(len(SELECTED)):
    sprite = Image.open(OUT / 'selected' / f'frame_{j:04d}.png').convert('RGBA')
    bg = Image.new('RGB', (256, 160), (24, 34, 43))
    bg.paste(sprite, (0, 0), sprite)
    bg.save(OUT / 'preview-frames' / f'{j:04d}.png')
subprocess.run([
    str(FFMPEG), '-hide_banner', '-loglevel', 'error', '-y',
    '-loop', '1', '-framerate', '24', '-i', str(OUT / 'preview-frames/%04d.png'),
    '-t', '8', '-vf', 'scale=768:480:flags=neighbor', '-an',
    '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-movflags', '+faststart',
    str(OUT / 'loop-preview.mp4'),
], check=True)
sheet(SELECTED, OUT / 'normalized', OUT / 'selected.png')
sheet(list(range(0, 90, 3)), OUT / 'normalized', OUT / 'overview.png')
for start in (0, 30, 60):
    sheet(list(range(start, start + 30)), OUT / 'normalized', OUT / f'contact-{start:04d}.png')
ref_im, _ = key(Image.open(REFERENCE))
rb = ref_im.getbbox()
reference_scale = HEIGHT / (rb[3] - rb[1])
ref116, _, _ = place(ref_im, reference_scale, ((rb[0] + rb[2]) / 2, rb[3] - 10))
ref116.save(OUT / 'approved-ne-reference-116.png')
detail([
    ('User-approved NE single / 116', ref116),
    ('Existing NE standing / 100', Image.open(OUT / 'source-normalized-100px/0000.png').convert('RGBA')),
    ('Candidate NE standing / 116', Image.open(OUT / 'normalized/0000.png').convert('RGBA')),
    ('True CA01 legacy back / native', Image.open(LEGACY).convert('RGBA')),
], OUT / 'identity-comparison.png')
detail([
    ('User-approved NE single / 116', ref116),
    ('Candidate NE source 54', Image.open(OUT / 'normalized/0054.png').convert('RGBA')),
    ('Candidate NE source 61', Image.open(OUT / 'normalized/0061.png').convert('RGBA')),
    ('Candidate NE source 67', Image.open(OUT / 'normalized/0067.png').convert('RGBA')),
], OUT / 'motion-detail.png')
record = {
    'author': 'Shen Hanyang', 'productionIntegrated': False,
    'source': str(SOURCE.relative_to(PROJECT)).replace('\\', '/'),
    'sourceSha256': sha(source_copy), 'sourceFrameCount': len(raw),
    'reference': str(REFERENCE.relative_to(PROJECT)).replace('\\', '/'),
    'referenceSha256': sha(REFERENCE), 'anchorFrame': 0, 'sourceBbox': bbox,
    'oldFixedScale': old_record['fixedScale'], 'fixedScale': scale,
    'sourceAnchor': anchor, 'targetStandingHeight': HEIGHT,
    'targetAnchor': [128, 132], 'frameSize': [256, 160], 'pixelsPerUnit': 48,
    'registration': 'one nearest-neighbor scale and one translation for all 90 source frames',
    'sourcePixelsRepainted': False, 'mirrored': False, 'perFrameScaleOrTranslation': False,
    'selectedSourceFrames': SELECTED, 'candidateToSourceMapping': mapping,
    'candidatePlaybackFps': 24, 'loopPreviewGenerated': True, 'loopPreviewWatched': False,
    'frames': stats,
}
(OUT / 'processing.json').write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
print(json.dumps({k: v for k, v in record.items() if k not in ('frames', 'candidateToSourceMapping')}, indent=2))
