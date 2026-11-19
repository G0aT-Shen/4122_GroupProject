"""Non-destructive P3 palette study; no production asset writes or model calls."""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18/preview'
EVIDENCE = ROOT / 'docs/evidence/current/bishop-color-cohesion-2026-11-18'


def grade(image):
    source = np.array(image.convert('RGBA'))
    rgb = source[:, :, :3].astype(np.float32) / 255
    r, g, b = rgb.transpose(2, 0, 1)
    high, low = rgb.max(2), rgb.min(2)
    saturation = (high - low) / np.maximum(high, 1e-6)
    skin = ((g >= r * .99) & (b >= r * .98)) | (saturation < .12)
    warm = (r > b * 1.18) & (g > b * 1.04) & (r > g * 1.05) & (saturation > .3)
    robe = (b >= r * .9) & (r >= g * 1.06) & ~warm & ~skin
    result = rgb * 1.055
    result[skin] = rgb[skin] * np.array([.98, 1.17, 1.16])
    luminance = rgb @ np.array([.2126, .7152, .0722])
    softened = rgb * .88 + luminance[:, :, None] * .12
    result[robe] = softened[robe] * np.array([1.08, 1.07, 1.10])
    result[warm] = rgb[warm] * np.array([1.18, 1.13, 1.02])
    # Suppress highly saturated magenta spill without changing the silhouette/alpha.
    spill = (saturation > .68) & (r > g * 1.8) & (b > g * 1.8) & (r / np.maximum(b, 1e-6) > .8)
    result[spill] = (rgb[spill] * .25 + luminance[spill, None] * .75) * np.array([.94, 1.01, 1.05])
    output = source.copy()
    output[:, :, :3] = np.rint(np.clip(result, 0, 1) * 255).astype(np.uint8)
    output[source[:, :, 3] == 0, :3] = source[source[:, :, 3] == 0, :3]
    assert np.array_equal(source[:, :, 3], output[:, :, 3])
    return Image.fromarray(output)


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    path = ROOT / 'Assets/_Project/Resources/BishopP3Movement/idle_s.png'
    backup = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18/originals/BishopP3Movement/idle_s.png'
    if backup.exists():
        path = backup
    before_hash = hashlib.sha256(path.read_bytes()).hexdigest()
    original = Image.open(path).convert('RGBA')
    revised = grade(original)
    revised.save(DEST / 'p3_idle_s_gray_teal_sample.png')
    bg = Image.open(ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48/boss_01_drowned_cathedral/composite.png').convert('RGB')
    bg = bg.crop((864, 520, 1632, 952)).resize((1536, 864), Image.Resampling.NEAREST)
    panels = []
    for sprite in [original, revised]:
        frame = bg.copy()
        sprite = sprite.resize((512, 512), Image.Resampling.NEAREST)
        frame.paste(sprite, (512, 196), sprite)
        panels.append(frame.crop((450, 150, 1086, 786)).resize((512, 512), Image.Resampling.NEAREST))
    reference = Image.open(ROOT / 'tmp/bishop-phase-transitions-20261118/p2_to_p3/0108.png').convert('RGB')
    reference = reference.crop((375, 125, 905, 655)).resize((512, 512), Image.Resampling.NEAREST)
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 23)
    small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 18)
    board = Image.new('RGB', (1560, 620), '#17222c')
    draw = ImageDraw.Draw(board)
    draw.text((14, 10), 'P3 色调小样：同一正面待机与背景；仅改颜色，未替换游戏资源', font=font, fill='white')
    for column, (image, label) in enumerate(zip([reference, *panels], ['过场定型画面（原视频）', '当前战斗配色', '小样：灰青皮肤／暗紫祭袍'])):
        x = 8 + column * 520
        draw.text((x + 5, 51), label, font=small, fill='white')
        board.paste(image, (x, 84))
    draw.text((14, 598), '放大比较：轮廓、像素、透明度保持；调色不能修复生成视频的姿态与体型差异。', font=small, fill='#c8d1d6')
    board.save(EVIDENCE / 'p3-palette-comparison.jpg', quality=95)
    assert before_hash == hashlib.sha256(path.read_bytes()).hexdigest()
    manifest = {
        'date': '2026-11-18', 'status': 'palette_preview_only',
        'source': str(path.relative_to(ROOT)), 'source_sha256': before_hash,
        'sample': str((DEST / 'p3_idle_s_gray_teal_sample.png').relative_to(ROOT)),
        'target': 'gray-teal skin; dark purple vestments; brighter amber heart; reduce magenta spill',
        'size': list(revised.size), 'alpha_identical': True, 'production_source_unchanged': True,
        'provenance': 'Deterministic numpy/Pillow color edit of current user-video sprite; no generated pixels or pose edits.',
        'not_verified': 'Not imported, animated or reviewed in Unity; aesthetic choice pending user feedback.'
    }
    (DEST / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(manifest, ensure_ascii=False))


if __name__ == '__main__':
    main()
