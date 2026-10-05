"""Normalize a generated decal family and place it on an independent non-colliding tile layer."""
from pathlib import Path
import json
import sys
from PIL import Image
sys.dont_write_bytecode = True
from prepare_combat_tilemap import limited

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/combat_tilemap48'
ART = ROOT / 'Assets/_Project/Art/Environment/CombatTilemap48'
NAMES = ['stone_crack', 'salt_trail', 'wet_patch', 'tide_dial',
         'soaked_ledger', 'rotten_boards', 'rust_grate', 'pool_kelp']
WIDTHS = [144, 168, 176, 216, 84, 144, 132, 132]
# Explicit art direction, not random scatter. Positions use native tile centers.
PLACES = [
    ('stone_crack', 13, 16), ('stone_crack', 25, 16), ('stone_crack', 14, 10),
    ('stone_crack', 29, 13), ('stone_crack', 23, 9),
    ('salt_trail', 17, 18), ('salt_trail', 10, 14), ('salt_trail', 29, 14),
    ('wet_patch', 12, 14), ('wet_patch', 24, 10), ('wet_patch', 24, 17),
    ('tide_dial', 19, 14), ('soaked_ledger', 12, 15), ('rotten_boards', 26, 11),
    ('rust_grate', 22, 14), ('rust_grate', 27, 16),
    ('pool_kelp', 16, 14), ('pool_kelp', 21, 13)
]

def main():
    atlas = Image.open(SOURCE / 'generated/surface_decals.png').convert('RGBA')
    target = ART / 'Decals'
    target.mkdir(parents=True, exist_ok=True)
    frames = {}
    specs = []
    for index, (name, width) in enumerate(zip(NAMES, WIDTHS)):
        col, row = index % 4, index // 4
        cell = (round(col * atlas.width / 4), round(row * atlas.height / 2),
                round((col + 1) * atlas.width / 4), round((row + 1) * atlas.height / 2))
        image = limited(atlas.crop(cell))
        bbox = image.getchannel('A').getbbox()
        assert bbox, name
        image = image.crop(bbox)
        # Floor decals must follow the room's 2:1 plane; the generator's ellipses are too upright.
        height = 2 * round(width / 4)
        image = image.resize((width, height), Image.Resampling.NEAREST)
        image.save(target / (name + '.png'))
        frames[name] = image
        specs.append({'asset': name, 'sourceRect': list(cell), 'alphaCrop': list(bbox),
                      'sizePx': [width, height], 'collider': 'None'})
    details = Image.new('RGBA', (1920, 1344))
    stamps = []
    for name, x, y in PLACES:
        image = frames[name]
        center = [int((x + .5) * 48), int(1344 - (y + .5) * 48)]
        origin = (center[0] - image.width // 2, center[1] - image.height // 2)
        details.alpha_composite(image, origin)
        stamps.append({'asset': name, 'cell': [x, y], 'centerPx': center})
    details.save(ART / 'surface_details.png')
    manifest_path = ART / 'manifest.json'
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    manifest['surfaceStamps'] = stamps
    manifest['surfaceDetails'] = {'source': 'built-in image_gen transparent atlas',
        'families': specs, 'sortOrder': -80, 'pixelsPerUnit': 48,
        'collision': 'None', 'userCorrection': '有点太素了',
        'direction': 'grouped wear and submerged tide gauge; quiet movement lanes; no random scatter'}
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
    composite = Image.open(ART / 'ground.png').convert('RGBA')
    composite = Image.alpha_composite(composite, details)
    for name in ['architecture', 'props', 'foreground']:
        composite = Image.alpha_composite(composite, Image.open(ART / (name + '.png')).convert('RGBA'))
    composite.save(ART / 'composite.png')
    print(json.dumps({'families': len(specs), 'stamps': len(stamps), 'sizes': {n: im.size for n, im in frames.items()}}))

if __name__ == '__main__':
    main()
