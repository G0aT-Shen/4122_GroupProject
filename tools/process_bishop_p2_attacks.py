"""Inspect and prepare the user's P2 attack/VFX videos. No archive output."""
from pathlib import Path
import argparse
import concurrent.futures
import hashlib
import json
import re
import shutil
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_p2_attacks_2026_11_19'
EVIDENCE = ROOT / 'docs/evidence/current/bishop-p2-attacks-2026-11-19'
SCRATCH = ROOT / 'tmp/bishop-p2-attacks-20261119'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 17)
INSTALLED = ROOT / 'Assets/_Project/Resources/BishopP2Attacks'
BODY_SPECS = {
    'sweep_double': {'video': '5220', 'shift': 0, 'ranges': {
        'n': (14, 22, 53), 's': (103, 110, 139), 'e': (185, 196, 214)}},
    'tentacle_cast': {'video': '9598', 'shift': 112, 'ranges': {
        'n': (10, 34, 47, 73), 's': (84, 112, 128, 153), 'e': (166, 198, 214, 240)}},
    'tide_call': {'video': '6473', 'shift': 112, 'ranges': {
        'n': (8, 21, 44, 66), 's': (83, 103, 119, 143), 'e': (164, 179, 200, 230)}},
    'bell_chant': {'video': '9552', 'shift': 0, 'ranges': {
        'n': (4, 24, 34, 66), 's': (85, 111, 122, 153), 'e': (168, 190, 202, 233)}},
}


def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def sheet(frames, indices, path, title, crop=None, size=240, columns=5, times=None):
    output = Image.new('RGB', (columns * size, ((len(indices) + columns - 1) // columns) * (size + 28) + 32), '#17222c')
    draw = ImageDraw.Draw(output)
    draw.text((8, 5), title, font=FONT, fill='white')
    for k, index in enumerate(indices):
        image = Image.open(frames[index]).convert('RGBA')
        if crop:
            image = image.crop(crop)
        image.thumbnail((size, size), Image.Resampling.NEAREST)
        x, y = k % columns * size, k // columns * (size + 28) + 32
        output.paste(image, (x + (size - image.width) // 2, y + 25), image)
        seconds = times[index] if times is not None else index / 24
        draw.text((x + 6, y + 2), f'{index:03d} / {seconds:.3f}s', font=FONT, fill='#ead6a1')
    output.save(path)


def inspect_one(identifier):
    matches = list(Path('C:/Users/Lenovo/Desktop').glob(f'jimeng-2026-11-19-{identifier}-*.mp4'))
    assert len(matches) == 1
    original = matches[0]
    target = SOURCE / f'videos/user_{identifier}.mp4'
    target.parent.mkdir(parents=True, exist_ok=True)
    digest = hashlib.sha256(original.read_bytes()).hexdigest()
    if target.exists():
        assert hashlib.sha256(target.read_bytes()).hexdigest() == digest
    else:
        shutil.copy2(original, target)
    folder = SCRATCH / identifier / 'raw'
    folder.mkdir(parents=True, exist_ok=True)
    result = subprocess.run([str(FFMPEG), '-hide_banner', '-y', '-threads', '2', '-i', str(target),
                             '-an', '-vf', 'showinfo', '-fps_mode', 'passthrough', '-threads', '2',
                             '-start_number', '0', str(folder / '%04d.png')], capture_output=True)
    log = result.stderr.decode('utf-8', errors='replace')
    assert result.returncode == 0, log[-4000:]
    (EVIDENCE / f'{identifier}-decode.txt').write_text(log, encoding='utf-8')
    match = re.search(r'Video:.*?, (\d+)x(\d+).*?, (\d+(?:\.\d+)?) fps', log)
    assert match
    frames = sorted(folder.glob('*.png'))
    timestamps = [float(value) for value in re.findall(r'\bn:\s*\d+\s+pts:.*?pts_time:([\d.]+)', log)]
    assert len(timestamps) == len(frames)
    sheet(frames, list(range(0, len(frames), 12)), EVIDENCE / f'{identifier}-overview.jpg', f'{identifier} | {len(frames)} frames')
    return {'id': identifier, 'original_path': str(original), 'stored_path': str(target.relative_to(ROOT)),
            'sha256': digest, 'bytes': target.stat().st_size, 'size': [int(match[1]), int(match[2])],
            'fps': float(match[3]), 'decoded_frames': len(frames), 'frame_pts_seconds': timestamps,
            'audio_in_source': 'Audio:' in log, 'full_decode_passed': True}


def inspect():
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        records = list(pool.map(inspect_one, ['5220', '6473', '9552', '9598']))
    write_json(SOURCE / 'p2-video-ingest.json', records)
    for record in records:
        print(json.dumps({k: v for k, v in record.items() if k not in ['frame_pts_seconds', 'original_path']}, ensure_ascii=False))


def clean(path):
    rgb = np.array(Image.open(path).convert('RGB'))
    wide = rgb.astype(np.int16)
    background = ((wide[:, :, 0] > 135) & (wide[:, :, 2] > 130) &
                  (wide[:, :, 0] - wide[:, :, 1] > 75) & (wide[:, :, 2] - wide[:, :, 1] > 75))
    alpha = np.where(background, 0, 255).astype(np.uint8)
    pink = (alpha > 0) & (wide[:, :, 0] - wide[:, :, 1] > 55) & (wide[:, :, 2] - wide[:, :, 1] > 55)
    rgb[pink, 0] = np.minimum(wide[pink, 0], wide[pink, 1] + 40)
    rgb[pink, 2] = np.minimum(wide[pink, 2], wide[pink, 1] + 50)
    rgb[alpha == 0] = 0
    return np.dstack((rgb, alpha))


def body(path, attack, shift):
    data = clean(path)
    if attack == 'tentacle_cast':
        data[:, 550:, 3] = 0
    elif attack == 'bell_chant':
        data[:360, 606:, 3] = 0
        data[:320, :325, 3] = 0
        rgb = data[:, :, :3].astype(np.int16)
        ring = (rgb[:, :, 2] >= rgb[:, :, 0] + 12) & (rgb[:, :, 1] >= rgb[:, :, 0] + 5)
        ring[365:] = False
        data[ring, 3] = 0
        index = int(path.stem)
        reference_indices = (4, 12) if index < 80 else (85, 100) if index < 160 else (168, 180)
        reference_mask = np.maximum.reduce([clean(path.parent / f'{i:04d}.png')[:, :, 3] for i in reference_indices])
        head_mask = np.array(Image.fromarray(reference_mask).filter(ImageFilter.MaxFilter(7)))
        data[:365, :, 3][head_mask[:365] == 0] = 0
    elif attack == 'tide_call':
        # The generated staff touches the pool. Separate its blue water pixels from
        # brown bone rather than cutting off the staff at a rectangular boundary.
        rgb = data[:, :, :3].astype(np.int16)
        water = (rgb[:, :, 2] >= rgb[:, :, 1] + 2) & (rgb[:, :, 1] >= rgb[:, :, 0])
        water[:610] = False
        water[:, :510] = False
        data[water, 3] = 0
        mask = Image.fromarray(data[:, :, 3]).copy()
        ys, xs = np.nonzero(data[420:620, 220:380, 3])
        assert len(xs)
        nearest = np.argmin((xs + 220 - 270) ** 2 + (ys + 420 - 500) ** 2)
        ImageDraw.floodfill(mask, (int(xs[nearest] + 220), int(ys[nearest] + 420)), 128)
        data[np.array(mask) != 128, 3] = 0
    data[data[:, :, 3] == 0, :3] = 0
    small = Image.fromarray(data).resize((512, 512), Image.Resampling.NEAREST)
    result = Image.new('RGBA', (512, 512))
    result.paste(small, (shift, 0))
    return result


def sample(first, last, count):
    return np.rint(np.linspace(first, last, count)).astype(int).tolist()


def save_clip(key, images, indices, parts, attack=None, direction=None, pivot=None):
    processed = SOURCE / 'processed' / key
    target = INSTALLED / key
    processed.mkdir(parents=True, exist_ok=True)
    target.mkdir(parents=True, exist_ok=True)
    bounds = []
    for i, image in enumerate(images):
        bbox = image.getbbox()
        if attack:
            assert bbox and np.count_nonzero(np.array(image)[:, :, 3]) > 8000, (key, i, bbox)
        if bbox:
            assert bbox[0] > 0 and bbox[1] > 0 and bbox[2] < image.width and bbox[3] < image.height, (key, i, bbox)
        bounds.append(list(bbox) if bbox else None)
        path = processed / f'frame_{i:03d}.png'
        image.save(path)
        shutil.copy2(path, target / path.name)
    record = {'key': key, 'attack': attack, 'direction': direction, 'frameCount': len(images),
              'canvas': list(images[0].size), 'pivot': pivot, 'parts': parts,
              'widthPixels': max((b[2] - b[0] for b in bounds if b), default=1)}
    write_json(processed / 'source-map.json', {'indices': indices, 'alpha_bounds': bounds, 'runtime': record})
    paths = sorted(processed.glob('frame_*.png'))
    times, offset = [], 0
    for part in parts:
        times += [offset + i * part['duration'] / part['frames'] for i in range(part['frames'])]
        offset += part['duration']
    sheet(paths, list(range(len(paths))), EVIDENCE / f'{key}-processed.jpg', key, size=160, times=times)
    return record


def process():
    metadata = {'pixelsPerUnit': 96, 'bodyRootTopLeft': [256, 364], 'clips': [], 'effects': []}
    for attack, spec in BODY_SPECS.items():
        raw = sorted((SCRATCH / spec['video'] / 'raw').glob('*.png'))
        for direction, ranges in spec['ranges'].items():
            idle = Image.new('RGBA', (512, 512))
            idle.paste(Image.open(ROOT / f'Assets/_Project/Resources/BishopP2Movement/idle_{direction}.png').convert('RGBA'), (128, 128))
            if attack == 'sweep_double':
                first, start, end = ranges
                swing = sample(start, end - 1, 8)
                indices = ([None] + sample(first, start - 1, 7) + swing + [swing[-1]] +
                           list(reversed(swing)) + sample(start - 1, first, 12) + [None])
                parts = [{'frames': 8, 'duration': .65}, {'frames': 8, 'duration': .24},
                         {'frames': 1, 'duration': .4}, {'frames': 8, 'duration': .24}, {'frames': 13, 'duration': 1.0}]
            else:
                first, start, end, last = ranges
                windup = .9 if attack == 'tentacle_cast' else 1.1 if attack == 'tide_call' else 1.2
                active = .38 if attack == 'tentacle_cast' else .35 if attack == 'tide_call' else .12
                recovery = .7 if attack == 'tentacle_cast' else 1.0
                counts = [round(windup * 12) + 1, max(2, round(active * 16)), round(recovery * 12) + 1]
                indices = ([None] + sample(first, start - 1, counts[0] - 1) + sample(start, end - 1, counts[1]) +
                           sample(end, last - 1, counts[2] - 1) + [None])
                parts = [{'frames': counts[0], 'duration': windup}, {'frames': counts[1], 'duration': active},
                         {'frames': counts[2], 'duration': recovery}]
            images = [idle.copy() if index is None else body(raw[index], attack, spec['shift']) for index in indices]
            metadata['clips'].append(save_clip(f'{attack}_{direction}', images, indices, parts, attack, direction, [.5, 148 / 512]))
    fx_specs = [
        ('tentacle', '9598', (580, 100, 840, 740), (720, 680), (256, 384), (128, 336),
         [(4, 30, 12, .9), (31, 46, 5, .2), (47, 57, 4, .18), (58, 74, 10, .6)]),
        ('tide', '6473', (510, 610, 930, 750), (710, 680), (512, 256), (256, 128),
         [(15, 43, 9, .4), (46, 50, 2, 1.0), (52, 68, 8, .4)]),
        ('bell', '9552', (602, 185, 920, 322), (730, 270), (512, 256), (256, 128),
         [(21, 42, 12, .65), (43, 65, 10, .45)]),
    ]
    for key, video, crop, anchor, canvas, root, stages in fx_specs:
        raw = sorted((SCRATCH / video / 'raw').glob('*.png'))
        images, indices, parts = [], [], []
        for first, last, count, duration in stages:
            parts.append({'frames': count, 'duration': duration})
            for index in sample(first, last, count):
                data = clean(raw[index])
                data = data[crop[1]:crop[3], crop[0]:crop[2]].copy()
                if key == 'tide':
                    rgb = data[:, :, :3].astype(np.int16)
                    blue = (rgb[:, :, 2] >= rgb[:, :, 1] + 2) & (rgb[:, :, 1] >= rgb[:, :, 0])
                    data[~blue, 3] = 0
                image = Image.fromarray(data).resize((round(data.shape[1] * 512 / 960), round(data.shape[0] * 512 / 960)), Image.Resampling.NEAREST)
                output = Image.new('RGBA', canvas)
                output.paste(image, (round(root[0] + (crop[0] - anchor[0]) * 512 / 960),
                                     round(root[1] + (crop[1] - anchor[1]) * 512 / 960)))
                images.append(output)
                indices.append(index)
        metadata['effects'].append(save_clip(f'fx_{key}', images, indices, parts,
                                             pivot=[root[0] / canvas[0], (canvas[1] - root[1]) / canvas[1]]))
    write_json(SOURCE / 'processed/clips.json', metadata)
    INSTALLED.mkdir(parents=True, exist_ok=True)
    shutil.copy2(SOURCE / 'processed/clips.json', INSTALLED / 'clips.json')
    write_json(SOURCE / 'p2-processing-manifest.json', {
        'status': 'processed_for_unity_import', 'mapping': {k: v['video'] for k, v in BODY_SPECS.items()},
        'body_scale': '960 to 512, fixed mother canvas; spell body translated +112px on X only.',
        'double_sweep': 'Original clip contains one swing; reverse the same complete trajectory for the return after a .4s hold.',
        'effects': 'One N-authored effect per skill, independently cropped; stray S bell duplicates removed from body.',
        'limitations': ['Bell source body motion is subtle and lacks a pronounced staff knock.',
                        'Tide source lowers the staff and briefly connects it to water; water and brown staff separated by spatial/color mask.',
                        'Original generated costume and anatomy drift is retained.'],
    })
    print(json.dumps({'body_clips': len(metadata['clips']), 'effect_clips': len(metadata['effects']),
                      'pngs': sum(x['frameCount'] for x in metadata['clips'] + metadata['effects'])}))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser()
    parser.add_argument('stage', choices=['inspect', 'process'])
    args = parser.parse_args()
    inspect() if args.stage == 'inspect' else process()
