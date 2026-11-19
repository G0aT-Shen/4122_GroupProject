"""Reuse the member C12 doctor only; preserve pixels, importer settings and provenance."""
from pathlib import Path
import hashlib
import json
import shutil
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'tmp/member-review-20261107/branch/Assets/_Project/Resources/ActionPack04/C12/doctor'
TARGET = ROOT / 'Assets/_Project/Resources/Home/DoctorAssembly'
EVIDENCE = ROOT / 'docs/evidence/current/local-map-sequences-2026-11-09/doctor'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

TARGET.mkdir(parents=True, exist_ok=True)
EVIDENCE.mkdir(parents=True, exist_ok=True)
rows = []
for index in range(121):
    name = f'doctor_{index:04d}.png'
    src, dst = SOURCE / name, TARGET / name
    with Image.open(src) as im:
        assert im.mode == 'RGBA' and im.size == (160, 192), name
        assert set(im.getchannel('A').getdata()) == {0, 255}, name
        bbox = im.getbbox()
    for extension in ('', '.meta'):
        original, copied = Path(str(src) + extension), Path(str(dst) + extension)
        if copied.exists():
            assert sha(copied) == sha(original), f'Refusing to overwrite changed asset: {copied}'
        else:
            shutil.copyfile(original, copied)
    rows.append(dict(frame=index, name=name, rgbaSha256=sha(src), metaSha256=sha(Path(str(src)+'.meta')), bounds=bbox))

sheet = Image.new('RGB', (160*7, 218*2), '#233037')
draw = ImageDraw.Draw(sheet)
for slot, index in enumerate([0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120]):
    x, y = slot % 7 * 160, slot // 7 * 218
    im = Image.open(SOURCE / f'doctor_{index:04d}.png')
    sheet.paste(im, (x, y), im)
    draw.text((x+6, y+194), f'{index:04d}', fill='#e8dfcf')
im = Image.open(ROOT / 'Assets/_Project/Resources/Home/npcs/doctor.png')
sheet.paste(im, (960, 218), im)
draw.text((966, 412), 'current static', fill='#e8dfcf')
sheet.save(EVIDENCE / 'source-contact.png')
report = dict(author='Shen Hanyang', source=str(SOURCE.relative_to(ROOT)), sourceCommit='7f65d217',
    target=str(TARGET.relative_to(ROOT)), count=len(rows), size=[160,192], pixelsPerUnit=48,
    pivotPx=[80,20], fps=30, duration=121/30, filtering='Point', alpha='binary',
    copiedWithoutPixelChanges=True, oldHeroPosesImported=False, newPaidGeneration=False,
    scope='C12 doctor gesture only. Original paired hero poses and full C12 staging are not integrated.', frames=rows)
(EVIDENCE / 'asset-manifest.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({k:v for k,v in report.items() if k!='frames'}, ensure_ascii=False))
