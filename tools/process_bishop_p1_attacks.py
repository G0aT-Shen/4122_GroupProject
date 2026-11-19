"""Inspect and prepare user P1 attack videos. Developer record: Shen Hanyang."""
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
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_p1_attacks_2026_11_19'
EVIDENCE = ROOT / 'docs/evidence/current/bishop-p1-attacks-2026-11-19'
SCRATCH = ROOT / 'tmp/bishop-p1-attacks-20261119'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 17)
# Source ranges and active intervals are from visual inspection, not prompt times.
ATTACKS = {
    'sweep': {'video': '4341', 'windup': .65, 'active': .18, 'recovery': .75,
              'segments': {'n': (26, 38, 47, 65), 's': (99, 113, 125, 145), 'e': (183, 198, 209, 230)}},
    'thrust': {'video': '7074', 'windup': .55, 'active': .14, 'recovery': .65,
               'segments': {'n': (17, 33, 42, 65), 's': (95, 110, 122, 143), 'e': (185, 197, 211, 230)}},
    'brine_cast': {'video': '9419', 'windup': .8, 'active': .12, 'recovery': .7,
                   'segments': {'n': (8, 42, 49, 85), 's': (99, 126, 134, 169), 'e': (184, 199, 207, 239)}},
}


def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def contact(frames, indices, path, title, region=None, columns=5, size=240, times=None):
    output = Image.new('RGB', (columns * size, ((len(indices) + columns - 1) // columns) * (size + 28) + 32), '#17222c')
    draw = ImageDraw.Draw(output)
    draw.text((8, 5), title, font=FONT, fill='white')
    for k, index in enumerate(indices):
        image = Image.open(frames[index]).convert('RGBA')
        if region:
            image = image.crop(region)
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
    contact(frames, list(range(0, len(frames), 12)), EVIDENCE / f'{identifier}-overview.png', f'{identifier} | {len(frames)} frames')
    return {'id': identifier, 'original_path': str(original), 'stored_path': str(target.relative_to(ROOT)),
            'sha256': digest, 'bytes': target.stat().st_size, 'size': [int(match[1]), int(match[2])],
            'fps': float(match[3]), 'decoded_frames': len(frames), 'frame_pts_seconds': timestamps,
            'audio_in_source': 'Audio:' in log, 'full_decode_passed': True}


def inspect():
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
        records = list(pool.map(inspect_one, ['4341', '7074', '9419']))
    write_json(SOURCE / 'video-ingest.json', records)
    for record in records:
        print(json.dumps({k: v for k, v in record.items() if k not in ['frame_pts_seconds', 'original_path']}, ensure_ascii=False))


def clean_frame(path, trim_thrust_tracer=False):
    rgb = np.array(Image.open(path).convert('RGB'))
    wide = rgb.astype(np.int16)
    background = ((wide[:, :, 0] > 135) & (wide[:, :, 2] > 130) &
                  (wide[:, :, 0] - wide[:, :, 1] > 75) & (wide[:, :, 2] - wide[:, :, 1] > 75))
    alpha = np.where(background, 0, 255).astype(np.uint8)
    if trim_thrust_tracer:
        # The E thrust briefly invents a light tracer reaching the source edge.
        # This fixed exterior strip contains no body or physical staff in the clip.
        alpha[:, 800:] = 0
    pink = (alpha > 0) & (wide[:, :, 0] - wide[:, :, 1] > 55) & (wide[:, :, 2] - wide[:, :, 1] > 55)
    rgb[pink, 0] = np.minimum(wide[pink, 0], wide[pink, 1] + 40)
    rgb[pink, 2] = np.minimum(wide[pink, 2], wide[pink, 1] + 50)
    # Generation introduced saturated green hands despite the gray-teal reference.
    # Only those green pixels are brought back into the approved skin family.
    green = (alpha > 0) & (wide[:, :, 1] > wide[:, :, 0] * 1.5) & (wide[:, :, 1] > wide[:, :, 2] * 1.2)
    light = wide @ np.array([.2126, .7152, .0722])
    rgb[green] = np.clip(light[green, None] * np.array([.77, 1.04, 1.08]), 0, 255).astype(np.uint8)
    rgb[alpha == 0] = 0
    # Keep the full mother canvas: thrust and sweep extend outside the idle crop.
    return Image.fromarray(np.dstack((rgb, alpha))).resize((512, 512), Image.Resampling.NEAREST)


def sampled(first, last, count):
    return np.rint(np.linspace(first, last - 1, count)).astype(int).tolist()


def process():
    processed = SOURCE / 'processed'
    installed = ROOT / 'Assets/_Project/Resources/BishopP1Attacks'
    metadata = {'canvas': [512, 512], 'rootTopLeft': [256, 364], 'pixelsPerUnit': 96,
                'samplingFps': 12, 'clips': []}
    for attack, spec in ATTACKS.items():
        counts = [max(2, round(spec[stage] * 12)) for stage in ['windup', 'active', 'recovery']]
        for direction, (first, active_first, active_last, last) in spec['segments'].items():
            frames = sorted((SCRATCH / spec['video'] / 'raw').glob('*.png'))
            indices = ([None] + sampled(first, active_first, counts[0] - 1) +
                       [min(active_last - 1, int(active_first + (k + .5) * (active_last - active_first) / counts[1])) for k in range(counts[1])] +
                       sampled(active_last, last, counts[2] - 1) + [None])
            seed = Image.new('RGBA', (512, 512))
            seed.paste(Image.open(ROOT / f'Assets/_Project/Resources/BishopP1Movement/idle_{direction}.png').convert('RGBA'), (128, 128))
            folder = processed / f'{attack}_{direction}'
            target = installed / folder.name
            folder.mkdir(parents=True, exist_ok=True)
            target.mkdir(parents=True, exist_ok=True)
            output_frames = []
            bounds = []
            for index, source_index in enumerate(indices):
                image = seed.copy() if source_index is None else clean_frame(frames[source_index], attack == 'thrust' and direction == 'e')
                box = image.getbbox()
                assert box and min(box[:2]) > 0 and max(box[2:]) < 512, (attack, direction, source_index, box)
                bounds.append(list(box))
                path = folder / f'frame_{index:03d}.png'
                image.save(path)
                shutil.copy2(path, target / path.name)
                output_frames.append(path)
            record = {'attack': attack, 'direction': direction, 'frameCount': len(indices),
                      'windupFrames': counts[0], 'activeFrames': counts[1], 'recoveryFrames': counts[2],
                      'windup': spec['windup'], 'active': spec['active'], 'recovery': spec['recovery']}
            metadata['clips'].append(record)
            write_json(folder / 'source-map.json', {'video': spec['video'], 'indices': indices, 'alpha_bounds': bounds,
                                                    'source_active_interval': [active_first, active_last],
                                                    'runtime': record, 'green_spill_corrected': True,
                                                    'source_generated_sweep_arc_retained': attack == 'sweep'})
            times = ([k * spec['windup'] / counts[0] for k in range(counts[0])] +
                     [spec['windup'] + k * spec['active'] / counts[1] for k in range(counts[1])] +
                     [spec['windup'] + spec['active'] + k * spec['recovery'] / counts[2] for k in range(counts[2])])
            contact(output_frames, list(range(len(indices))), EVIDENCE / f'{attack}-{direction}-processed.png',
                    f'{attack} / {direction.upper()} | fixed root; event-based retiming', region=(96, 0, 416, 400), size=200, times=times)
            print(f'{attack}/{direction}: {len(indices)} frames; stages {counts}; source [{first},{last})')
    write_json(processed / 'clips.json', metadata)
    shutil.copy2(processed / 'clips.json', installed / 'clips.json')
    write_json(SOURCE / 'attack-processing-manifest.json', {
        'date': '2026-11-19', 'status': 'processed_and_copied_for_import_not_yet_gameplay_verified',
        'canvas': metadata['canvas'], 'rootTopLeft': metadata['rootTopLeft'], 'pixelsPerUnit': 96,
        'scale': 'Same 960-to-512 scale and root as movement; full canvas prevents extended staff clipping.',
        'retiming': '12 samples per second within windup/active/recovery; exact current idle at both ends.',
        'mapping': {key: value['video'] for key, value in ATTACKS.items()}, 'clips': metadata['clips'],
        'source_limitations': ['Sweep N includes a side-turning torso during the authored arc.',
                               'Generated gray sweep arc and occasional thrust sparks are retained.',
                               'Original generated anatomy and prop detail changes are not redrawn.']})


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser()
    parser.add_argument('stage', choices=['inspect', 'process'])
    args = parser.parse_args()
    inspect() if args.stage == 'inspect' else process()
