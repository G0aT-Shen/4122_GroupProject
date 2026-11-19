"""Select reviewed dash candidates; never writes Assets. Author: Shen Hanyang."""
from pathlib import Path
import hashlib
import json
import shutil
from PIL import Image, ImageDraw

PROJECT = Path(__file__).resolve().parents[5]
IDENTITY = PROJECT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09'
CHOICES = {
    'dash-se': [24, 25, 26, 27, 30, 36, 48, 60, 68, 72, 76, 82],
    'dash-nw': [21, 22, 24, 27, 30, 36, 48, 60, 70, 72, 74, 82],
}


def background(size, colour):
    return Image.new('RGB', size, colour)


for action, indices in CHOICES.items():
    folder = IDENTITY / 'results' / action / 'attempt-1'
    folder.relative_to(IDENTITY / 'results')
    processing = json.loads((folder / 'processing.json').read_text(encoding='utf-8'))
    selected = folder / 'selected'
    selected.mkdir(exist_ok=True)
    mapping = []
    sheet = background((1536, 360), (24, 34, 43))
    draw = ImageDraw.Draw(sheet)
    detail = background((3072, 1080), (24, 34, 43))
    detail_draw = ImageDraw.Draw(detail)
    for j, i in enumerate(indices):
        source = folder / 'normalized' / f'{i:04d}.png'
        im = Image.open(source).convert('RGBA')
        assert im.size == (256, 160)
        target = selected / f'frame_{j:04d}.png'
        shutil.copy2(source, target)
        x, y = j % 6 * 256, j // 6 * 180
        sheet.paste(im, (x, y + 20), im)
        draw.text((x + 8, y + 3), f'{action.upper()} source {i}', fill='white')
        bb = im.getchannel('A').getbbox()
        crop = im.crop(bb).resize(((bb[2] - bb[0]) * 4, (bb[3] - bb[1]) * 4), Image.Resampling.NEAREST)
        dx, dy = j % 6 * 512, j // 6 * 540
        detail.paste(crop, (dx + (512 - crop.width) // 2, dy + 520 - crop.height), crop)
        detail_draw.text((dx + 8, dy + 8), f'{action.upper()} source {i} / 4x', fill='white')
        info = next(f for f in processing['frames'] if f['sourceFrame'] == i)
        assert info['discardedPixels'] == 0
        mapping.append({
            'candidateFrame': j, 'sourceFrame': i,
            'sha256': hashlib.sha256(target.read_bytes()).hexdigest(),
            'normalizedBbox': list(bb), 'discardedPixels': info['discardedPixels'],
        })
    sheet.save(folder / 'selected.png')
    detail.save(folder / 'selected-detail.png')
    record = {
        'author': 'Shen Hanyang', 'productionIntegrated': False,
        'selectedSourceFrames': indices, 'count': 12,
        'intendedDurationSeconds': 0.21,
        'intendedRetimedFps': 12 / 0.21,
        'perFrameTransform': False, 'sourceFilesChanged': False,
        'sourceSha256': processing['sourceSha256'],
        'reason': 'Retain one standing boundary, lowering transition, held dash pose and recovery; reduce duplicate standing samples.',
        'validation': {
            'staticReview': 'All 90 native-scale normalized frames, raw main pose 30, corresponding standing reference; selected 12 at native and 4x.',
            'candidateFramesSameAsNormalized': True,
            'selectedFramesClippedPixels': 0,
            'continuousPlaybackObserved': False,
            'unityRuntimeObserved': False,
        },
        'mapping': mapping,
    }
    (folder / 'selection-review.json').write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
    processing['selectedSourceFrames'] = indices
    processing['selectionReview'] = 'selection-review.json'
    (folder / 'processing.json').write_text(json.dumps(processing, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({'action': action, 'selectedSourceFrames': indices, 'count': len(mapping), 'selectedClippedPixels': 0}))
