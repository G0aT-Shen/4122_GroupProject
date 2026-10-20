"""Read-only checks of the entrance sample source, OpenRaster and Unity preview.

Development credit: Shen Hanyang. Requires Pillow; does not start Unity or rewrite assets.
"""
from io import BytesIO
from pathlib import Path
import hashlib
import json
import re
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/entrance_ppu48_sample'
LAYERS = ('ground', 'architecture', 'props', 'foreground')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def load_image(path):
    with Image.open(path) as image:
        return image.convert('RGBA')


def same_pixels(first, second):
    return first.size == second.size and first.tobytes() == second.tobytes()


def check():
    manifest = json.loads((SOURCE / 'provenance.json').read_text(encoding='utf-8'))
    for relative, expected in manifest['sha256'].items():
        path = SOURCE / relative
        require(path.is_file(), f'Missing delivered source: {path}')
        require(hashlib.sha256(path.read_bytes()).hexdigest() == expected,
                f'Source changed; review and update provenance: {path}')

    palette = set(re.findall(r'#[0-9A-Fa-f]{6}',
                            (SOURCE / 'PALETTE.md').read_text(encoding='utf-8')))
    palette = {tuple(bytes.fromhex(value[1:])) for value in palette}
    require(len(palette) == 22, 'PALETTE.md must record the 22 sample colors')
    images = {}
    preview = ROOT / manifest['unityPreviewDirectory']
    plate = ROOT / manifest['registeredPlateDirectory']
    box = tuple(manifest['cropPixelRect'])
    for name in (*LAYERS, 'composite', 'palette'):
        path = SOURCE / f'{name}.png'
        image = load_image(path)
        pixels = [color for _, color in image.getcolors(image.width * image.height)]
        require({pixel[3] for pixel in pixels} <= {0, 255}, f'Partial alpha: {path}')
        colors = {pixel[:3] for pixel in pixels if pixel[3]}
        require(colors <= palette, f'Unexpected palette color: {path}')
        if name == 'palette':
            require(colors == palette, 'palette.png and PALETTE.md colors differ')
        else:
            require(image.size == (192, 192), f'Incorrect sample size: {path}')
            require(same_pixels(image, load_image(plate / f'{name}.png').crop(box)),
                    f'Sample no longer matches registered entrance crop: {path}')
        images[name] = image
        copy = preview / f'{name}.png'
        require(copy.is_file() and path.read_bytes() == copy.read_bytes(),
                f'Unity preview differs from source: {copy}')
        meta = copy.with_suffix('.png.meta').read_text(encoding='utf-8')
        for setting in ('enableMipMap: 0', 'filterMode: 0', 'spriteMode: 1',
                        'spritePixelsToUnits: 48', 'wrapU: 1', 'wrapV: 1',
                        'wrapW: 1', 'nPOTScale: 0', 'maxTextureSize: 4096'):
            require(setting in meta, f'Missing import setting {setting}: {copy}')
        require(re.findall(r'textureCompression: (\d+)', meta)
                and set(re.findall(r'textureCompression: (\d+)', meta)) == {'0'},
                f'Compression must be disabled on every declared platform: {copy}')

    merged = images['ground'].copy()
    for name in LAYERS[1:]:
        merged = Image.alpha_composite(merged, images[name])
    require(same_pixels(merged, images['composite']), 'PNG layers do not match composite')
    with ZipFile(SOURCE / 'entrance_ppu48_sample.ora') as archive:
        require(archive.read('mimetype') == b'image/openraster', 'Incorrect ORA mimetype')
        stack = ET.fromstring(archive.read('stack.xml'))
        require((stack.get('w'), stack.get('h')) == ('192', '192'), 'Incorrect ORA canvas')
        layers = stack.findall('./stack/layer')
        require([layer.get('name') for layer in layers] == list(reversed(LAYERS)),
                'ORA layer names/order differ from PNG stack')
        for layer in layers:
            name = layer.get('name')
            require(float(layer.get('opacity', '1')) == 1
                    and layer.get('visibility', 'visible') == 'visible'
                    and int(layer.get('x', '0')) == int(layer.get('y', '0')) == 0
                    and layer.get('composite-op', 'svg:src-over') == 'svg:src-over',
                    f'Unexpected ORA layer transform/blend state: {name}')
            image = load_image(BytesIO(archive.read(layer.get('src'))))
            require(same_pixels(image, images[name]), f'ORA layer differs from PNG: {name}')
        require(same_pixels(load_image(BytesIO(archive.read('mergedimage.png'))), merged),
                'ORA mergedimage differs from PNG composite')

    return {'ok': True, 'canvasPixels': [192, 192], 'layers': list(LAYERS),
            'paletteColors': 22, 'binaryAlpha': True, 'oraMatchesPng': True,
            'registeredCropMatches': True, 'unityPreviewCopies': 6,
            'unityMetaSettingsMatch': True, 'sourceHashesChecked': len(manifest['sha256']),
            'visualCells': [4, 4], 'originalLogicalGridAcceptance': 'not claimed',
            'unityActualImport': 'requires editor verification',
            'artAcceptance': 'requires human review'}


if __name__ == '__main__':
    try:
        result = check()
    except (ValueError, OSError, KeyError, ET.ParseError) as error:
        print(json.dumps({'ok': False, 'error': str(error)}, ensure_ascii=False, indent=2))
        sys.exit(1)
    print(json.dumps(result, ensure_ascii=False, indent=2))
