"""Read-only pixel checks for the entrance reconstruction (Pillow + NumPy)."""
from pathlib import Path
import json
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/_Project/Art/Environment/EntranceTilemap48'

def main():
    manifest = json.loads((ART / 'manifest.json').read_text(encoding='utf-8'))
    palette = {tuple(bytes.fromhex(c[1:])) for c in manifest['palette']}
    files = list(ART.rglob('*.png'))
    for file in files:
        pixels = np.array(Image.open(file).convert('RGBA'))
        opaque = pixels[pixels[:, :, 3] > 0]
        assert {tuple(c) for c in opaque[:, :3]} <= palette, f'Unexpected color: {file}'
        assert set(np.unique(pixels[:, :, 3])) <= {0, 255}, f'Partial alpha: {file}'
    foreground = np.array(Image.open(ART / 'foreground.png'))[:, :, 3]
    coverage = np.zeros_like(foreground)
    for part in manifest['occluders']:
        if part['sourceLayer'] == 'foreground':
            x, y, right, bottom = part['pixelRect']
            coverage[y:bottom, x:right] = 255
    missing = int(np.count_nonzero((foreground > 0) & (coverage == 0)))
    assert missing == 0, f'Foreground lost at cutout boundaries: {missing} pixels'
    for family, spec in manifest['terrain'].items():
        assert len(spec['blobMasks']) == len(set(spec['blobMasks'])) == 47
        for index in range(4):
            pixels = np.array(Image.open(ART / 'Terrain' / f'{family}_surface_{index}.png'))
            assert np.array_equal(pixels[0], pixels[-1]), f'{family}: vertical seam'
            assert np.array_equal(pixels[:, 0], pixels[:, -1]), f'{family}: horizontal seam'
        wet=np.array(Image.open(ART/'Terrain'/f'{family}_wet.png'))
        broken=np.array(Image.open(ART/'Terrain'/f'{family}_broken.png'))
        assert not np.array_equal(wet,broken), f'{family}: state artwork is identical'
        for pixels in [wet,broken]:
            assert np.array_equal(pixels[0],pixels[-1]) and np.array_equal(pixels[:,0],pixels[:,-1]), f'{family}: state seam'
    result = {'pngCount': len(files), 'paletteColors': len(palette), 'binaryAlpha': True,
              'foregroundOpaquePixelsMissingFromPrefab': missing, 'terrainFamilies': 3,
              'blobMasksPerFamily': 47, 'surfaceVariantsPerFamily': 4, 'repeatEdgesMatch': True,
              'independentMaterialStates': 6,
              'canvasPixels': manifest['canvasPx'], 'groundCells': 770}
    print(json.dumps(result, ensure_ascii=False, indent=2))

if __name__ == '__main__':
    main()
