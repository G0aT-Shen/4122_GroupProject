"""Package generated home artwork and normalize standalone NPC sprites.

No content synthesis or background removal: original image_gen alpha is retained
in sources; exports only crop, nearest-resize, palette-map and threshold alpha.
Development record: Shen Hanyang, 2026-10-20.
"""
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/home_2026_10_20'
EXPORT = SOURCE / 'exports'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def export_character(name):
    path = SOURCE / (name + '-source.png')
    source = Image.open(path).convert('RGBA')
    alpha = source.getchannel('A')
    bounds = alpha.point(lambda a: 255 if a >= 128 else 0).getbbox()
    if not bounds:
        raise ValueError('Missing character alpha: ' + name)
    character = source.crop(bounds)
    height = 152
    width = round(character.width * height / character.height)
    character = character.resize((width, height), Image.Resampling.NEAREST)
    palette_colors = json.loads((ROOT / 'Assets/_Project/Art/Environment/CombatTilemap48/manifest.json').read_text(encoding='utf-8-sig'))['palette']
    palette = Image.new('P', (1, 1))
    colors = [tuple(bytes.fromhex(c[1:])) for c in palette_colors]
    palette.putpalette([v for c in colors for v in c] + list(colors[0]) * (256 - len(colors)))
    rgb = character.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGB')
    normalized = rgb.convert('RGBA')
    normalized.putalpha(character.getchannel('A').point(lambda a: 255 if a >= 128 else 0))
    canvas = Image.new('RGBA', (160, 192))
    canvas.alpha_composite(normalized, ((160 - width) // 2, 20))
    filename = name + '-idle-sw.png'
    output = EXPORT / filename
    canvas.save(output)
    pixels = np.array(canvas)
    opaque = pixels[:, :, 3] > 0
    color_count = len(np.unique(pixels[opaque, :3], axis=0))
    alpha_values = sorted(np.unique(pixels[:, :, 3]).tolist())
    assert alpha_values == [0, 255]
    assert color_count <= len(colors)
    assert not opaque[0].any() and not opaque[-1].any()
    assert not opaque[:, 0].any() and not opaque[:, -1].any()
    return dict(id=name, source=path.name, sourceSize=list(source.size), sourceCrop=list(bounds),
                file='exports/' + filename, canvasPx=[160, 192], pixelsPerUnit=48,
                pivotPx=[80, 20], colorCount=color_count, alphaValues=alpha_values,
                facing='southwest', pose='single static idle', sha256=digest(output),
                status='sprite-export-awaiting-game-scale-and-user-review')


def main():
    EXPORT.mkdir(parents=True, exist_ok=True)
    entries = [export_character(name) for name in ('plague-doctor', 'skeleton-ferryman')]
    # Inspect exported sprite silhouettes against a neutral display surface.
    preview = Image.new('RGBA', (640, 384), '#2E3B4E')
    for i, entry in enumerate(entries):
        sprite = Image.open(SOURCE / entry['file']).resize((320, 384), Image.Resampling.NEAREST)
        preview.alpha_composite(sprite, (i * 320, 0))
    preview.convert('RGB').save(EXPORT / 'npc-scale-preview.png')
    plate = Image.open(SOURCE / 'home-square-furnished.png')
    report = dict(author='Shen Hanyang', date='2026-10-20', tool='built-in image_gen',
                  environment=dict(file='home-square-furnished.png', canvasPx=list(plate.size),
                                   sha256=digest(SOURCE / 'home-square-furnished.png'),
                                   status='generated-environment-reference-not-runtime-layered-art',
                                   includesNpc=False, view='2:1 isometric oblique top-down',
                                   constraints=['one large square', 'three enlarged separated rooms',
                                                'furniture follows supplied early reference']),
                  npcs=entries, limitations=['No animation or direction sheet generated.',
                                            'Not integrated into Unity runtime.',
                                            'No in-game occlusion, collision, camera or interaction validation.',
                                            'NPC sprites need user visual review at game scale.'])
    (SOURCE / 'manifest.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
