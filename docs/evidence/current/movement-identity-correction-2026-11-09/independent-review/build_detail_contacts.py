from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path('E:/4122Game/4122_GroupProject')
OUT = Path(__file__).parent
REF = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/references'
ASSETS = ROOT / 'Assets/_Project/Resources/MovementFerry'

def make(name, samples):
    canvas = Image.new('RGB', (1600, 600), (25, 36, 44))
    draw = ImageDraw.Draw(canvas)
    for i, (label, path) in enumerate(samples):
        im = Image.open(path).convert('RGBA')
        bbox = im.getchannel('A').getbbox()
        crop = im.crop(bbox)
        crop = crop.resize((crop.width * 4, crop.height * 4), Image.Resampling.NEAREST)
        x = i * 400 + (400 - crop.width) // 2
        y = 65 + (500 - crop.height)
        canvas.paste(crop, (x, y), crop)
        draw.text((i * 400 + 10, 10), label, fill='white')
        draw.text((i * 400 + 10, 30), f'4x native, bbox {bbox}', fill='white')
    canvas.save(OUT / name)

for action in ['run_ne', 'dash_nw']:
    files = sorted((ASSETS / action).glob('frame_*.png'))
    idx = [0, len(files) // 2, len(files) - 1]
    samples = [('True legacy back', REF / 'legacy-walk_b-frame-0.png')]
    samples += [(f'{action} exported {i}', files[i]) for i in idx]
    make(action + '-detail.png', samples)

for a, b in [('run_se', 'dash_se'), ('run_sw', 'dash_sw')]:
    make(a + '-and-' + b + '-detail.png', [
        ('True legacy front', REF / 'legacy-walk_f-frame-0.png'),
        ('True legacy side', REF / 'legacy-walk_s-frame-0.png'),
        (a + ' exported 0', ASSETS / a / 'frame_0000.png'),
        (b + ' exported 0', ASSETS / b / 'frame_0000.png'),
    ])

SW = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/results/run-sw/attempt-1/normalized'
make('new-sw-run-detail.png', [
    ('True legacy run front', REF / 'legacy-run_f-frame-0.png'),
    ('New SW source frame 30', SW / '0030.png'),
    ('New SW source frame 36', SW / '0036.png'),
    ('New SW source frame 44', SW / '0044.png'),
])

DASH = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/results/dash-sw/attempt-1/normalized'
make('new-sw-dash-detail.png', [
    ('True legacy dash front', REF / 'legacy-dash_f-frame-0.png'),
    ('New SW dash source frame 36', DASH / '0036.png'),
    ('New SW dash source frame 39', DASH / '0039.png'),
    ('New SW dash source frame 64', DASH / '0064.png'),
])

NW = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/results/direction-nw/attempt-1/standing-sprite.png'
make('new-nw-direction-detail.png', [
    ('True legacy back', REF / 'legacy-walk_b-frame-0.png'),
    ('True legacy front', REF / 'legacy-walk_f-frame-0.png'),
    ('True legacy right side', REF / 'legacy-walk_s-frame-0.png'),
    ('New NW direction attempt 1', NW),
])
