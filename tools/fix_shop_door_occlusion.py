"""Move mis-sliced doorway masonry behind actors, retaining every opaque pixel."""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops

ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48/GameplaySprites/shop_01_manifest_exchange'
EVIDENCE = ROOT / 'docs/evidence/current/local-map-sequences-2026-11-09'

def main():
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    backup = EVIDENCE / 'object_07-before.png'
    if not backup.exists():
        backup.write_bytes((FOLDER / 'object_07.png').read_bytes())
    original = Image.open(backup).convert('RGBA')
    mask = Image.new('L', original.size)
    # This polygon follows the edge of the rear counter; its left section is the
    # doorway floor and the base of the gate pillar, not part of the goods.
    ImageDraw.Draw(mask).polygon([(0,0),(130,0),(130,23),(99,38),(95,53),(79,55),(0,55)], fill=255)
    back = original.copy()
    back.putalpha(ImageChops.multiply(original.getchannel('A'), mask))
    goods = original.copy()
    goods.putalpha(ImageChops.multiply(original.getchannel('A'), ImageChops.invert(mask)))
    restored = Image.new('RGBA', original.size)
    restored.alpha_composite(back)
    restored.alpha_composite(goods)
    expected = Image.new('RGBA', original.size)
    expected.alpha_composite(original)
    assert restored.tobytes() == expected.tobytes(), 'Opaque pixel reconstruction changed'
    goods.save(FOLDER / 'object_07.png')
    back.save(FOLDER / 'doorway_backdrop.png')
    (EVIDENCE / 'doorway-split.json').write_text(json.dumps(dict(author='Shen Hanyang', movedPixels=sum(v > 0 for v in back.getchannel('A').getdata()), exactOpaqueReconstruction=True, rect=[1140,432,1446,669], backgroundOrder=-4800), indent=2), encoding='utf-8')

if __name__ == '__main__':
    main()
