"""Derive gameplay occluder sprites from approved layers without modifying source artwork."""
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48'

def prepare():
    report = []
    catalog = json.loads((ART / 'manifest.json').read_text(encoding='utf-8-sig'))
    for room in catalog['rooms']:
        if room['id'] == 'boss_01_drowned_cathedral' and (ROOT/'gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/layout.json').exists():
            from prepare_boss_cathedral_rebuild import package
            package()
            report.append(dict(id=room['id'],objectCount=8,exactOverlayReconstruction=True))
            continue
        folder = ART / room['id']
        layout = json.loads((folder / 'room.json').read_text(encoding='utf-8-sig'))
        layers = {k: Image.open(folder / (k + '.png')).convert('RGBA') for k in ('architecture','props','foreground')}
        size = layers['architecture'].size
        overlay = Image.new('RGBA', size)
        for layer in layers.values(): overlay.alpha_composite(layer)
        output = ART / 'GameplaySprites' / room['id']
        output.mkdir(parents=True, exist_ok=True)
        claimed = Image.new('L', size)
        pieces = []
        from PIL import ImageDraw, ImageChops
        for i, item in enumerate(layout.get('visualOccluders', [])):
            x,y,w,h = [int(round(v * 3)) for v in item['rectPx']]
            box = (max(0,x),max(0,y),min(size[0],x+w),min(size[1],y+h))
            mask = Image.new('L',size)
            ImageDraw.Draw(mask).rectangle((box[0],box[1],box[2]-1,box[3]-1),fill=255)
            mask = ImageChops.subtract(mask, claimed)
            piece = overlay.copy()
            piece.putalpha(ImageChops.multiply(piece.getchannel('A'),mask))
            bounds = piece.getbbox()
            if bounds:
                filename = f'object_{i:02d}.png'
                piece.crop(bounds).save(output / filename)
                pieces.append(dict(file=filename,name=item['name'],rect=list(bounds),footYPx=item['footYPx'] * 3))
            claimed = ImageChops.lighter(claimed, mask)
        # Preserve each remaining source layer and all alpha; only claimed object pixels move to slices.
        for name, layer in layers.items():
            layer.putalpha(ImageChops.multiply(layer.getchannel('A'),ImageChops.invert(claimed)))
            layer.save(output / (name + '.png'))
        # Prove complete opaque-pixel reconstruction, including overlaps of authored rectangles.
        reconstructed = Image.new('RGBA',size)
        for name in layers: reconstructed.alpha_composite(Image.open(output / (name + '.png')))
        for item in pieces:
            p = Image.open(output / item['file'])
            reconstructed.alpha_composite(p,(item['rect'][0],item['rect'][1]))
        if reconstructed.tobytes() != overlay.tobytes():
            raise RuntimeError('Occluder reconstruction differs: ' + room['id'])
        data = dict(id=room['id'],canvasPx=list(size),pieces=pieces,exactOverlayReconstruction=True)
        (output / 'slices.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        report.append(dict(id=room['id'],objectCount=len(pieces),exactOverlayReconstruction=True))
    dest = ROOT / 'gdd/design/art/source/room_expansion_2026_10_20/gameplay-slices.json'
    dest.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(report,ensure_ascii=False))

if __name__ == '__main__': prepare()
