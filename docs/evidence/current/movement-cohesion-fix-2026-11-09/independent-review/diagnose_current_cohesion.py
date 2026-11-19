"""Read-only sprite diagnosis; writes new review evidence only. Shen Hanyang."""
from pathlib import Path
import hashlib
import json
from PIL import Image, ImageDraw
import numpy as np

ROOT = Path('E:/4122Game/4122_GroupProject')
OUT = Path(__file__).resolve().parent
REF = ROOT / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/references'
RUNTIME = ROOT / 'Assets/_Project/Resources/MovementFerry'


def tile(label, path, scale=3, cell=(512, 480)):
    im = Image.open(path).convert('RGBA')
    bb = im.getchannel('A').getbbox()
    crop = im.crop(bb)
    crop = crop.resize((crop.width * scale, crop.height * scale), Image.Resampling.NEAREST)
    bg = Image.new('RGB', cell, (31, 41, 49))
    bg.paste(crop, ((cell[0] - crop.width) // 2, cell[1] - 18 - crop.height), crop)
    draw = ImageDraw.Draw(bg)
    draw.text((8, 8), label, fill='white')
    draw.text((8, 26), f'{scale}x native, bbox={bb}, h={bb[3]-bb[1]}', fill='white')
    return bg


old = [(f'Legacy walk {d}', REF / f'legacy-walk_{d}-frame-0.png') for d in ['f', 's', 'b']]
groups = {
    'standing-and-run-native-3x.png': old + [
        ('Current dash_ne f0', RUNTIME/'dash_ne/frame_0000.png'),
        ('Current run_ne f0', RUNTIME/'run_ne/frame_0000.png'),
        ('Current run_se f0', RUNTIME/'run_se/frame_0000.png'),
        ('Current run_sw f0', RUNTIME/'run_sw/frame_0000.png'),
        ('Current dash_nw f0', RUNTIME/'dash_nw/frame_0000.png'),
    ],
    'dash-endpoints-and-main-native-3x.png': [
        ('Legacy dash front f0', REF/'legacy-dash_f-frame-0.png'),
        ('Current dash_se f0', RUNTIME/'dash_se/frame_0000.png'),
        ('Current dash_sw f11', RUNTIME/'dash_sw/frame_0011.png'),
        ('Current dash_nw f0', RUNTIME/'dash_nw/frame_0000.png'),
        ('Current dash_ne f6', RUNTIME/'dash_ne/frame_0006.png'),
        ('Current dash_se f6', RUNTIME/'dash_se/frame_0006.png'),
        ('Current dash_sw f6', RUNTIME/'dash_sw/frame_0006.png'),
        ('Current dash_nw f6', RUNTIME/'dash_nw/frame_0006.png'),
    ],
}
for name, samples in groups.items():
    sheet = Image.new('RGB', (2048, 960), (31, 41, 49))
    for j, (label, path) in enumerate(samples):
        sheet.paste(tile(label, path), (j % 4 * 512, j // 4 * 480))
    sheet.save(OUT/name)

report = {'author':'Shen Hanyang', 'formalAssetsModified': False, 'nwRunPresent': (RUNTIME/'run_nw').exists(), 'files':{}}
samples = [(p.stem, p) for p in REF.glob('legacy-*-frame-0.png')]
for clip in ['run_ne','dash_ne','run_se','dash_se','run_sw','dash_sw','dash_nw']:
    samples += [(clip+'/'+p.stem,p) for p in sorted((RUNTIME/clip).glob('frame_*.png'))]
for label,p in samples:
    a=np.array(Image.open(p).convert('RGBA'));mask=a[:,:,3]>0; y,x=np.where(mask)
    report['files'][label]={'path':p.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'bbox':[int(x.min()),int(y.min()),int(x.max()+1),int(y.max()+1)],'opaquePixels':int(mask.sum())}
(OUT/'current-baseline-measurements.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'evidence':list(groups),'filesMeasured':len(samples),'nwRunPresent':report['nwRunPresent']}))
