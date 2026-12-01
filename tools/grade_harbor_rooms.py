"""Apply the approved dock/plaza palette to authored layers and Unity's gameplay slices.

Run after replacing source art or exporting room slices. Palette swaps only accept original
swatches and preserve alpha, so rerunning on the baked assets leaves them pixel-identical.
"""
from pathlib import Path
import argparse
import json

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ART = Path(__file__).resolve().parents[1] / "Assets/_Project/Art/Environment"
PLAZA = ART / "CombatTilemap48"
DOCK = ART / "RoomExpansion48/combat_01_drydock"
DOCK_SLICES = DOCK.parent / "GameplaySprites" / DOCK.name

# Dark iron, weathered brass and stone highlights surrounding the combat lane.
DECOR = {
    "c9a86a": "98855e", "ab875a": "886f50", "8d754f": "78664a",
    "d9d2c0": "a2a4a0", "a9a899": "8b9190", "899093": "768288",
    "62717b": "536670", "735f47": "625546", "4a5140": "42483d"
}
# The dock keeps its wet, dark basin. Only the right paved fighting lane is lifted.
PAVING = {
    "394e58": "526a74", "4a6070": "657e8b", "2e3b4e": "435766",
    "62717b": "758791", "253747": "374e5b", "3e6b5e": "4b786d",
    "284c4b": "3c6260", "4a5140": "526153", "1c2637": "2b3b47"
}


def load_layout(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def mask_for_protected_pixels(folder):
    scene = np.asarray(Image.open(folder / "composite.png").convert("RGB"))
    h, w = scene.shape[:2]
    core = np.all(scene == (242, 200, 121), axis=2)
    protected = Image.fromarray(core).convert("L").filter(ImageFilter.MaxFilter(9))
    draw = ImageDraw.Draw(protected)
    if folder == PLAZA:
        for item in load_layout(folder / "manifest.json")["occluders"]:
            if item["asset"].startswith("lamp_"):
                x, y, right, bottom = item["pixelRect"]
                draw.rectangle((x,y,right-1,bottom-1),fill=255)
        # The closed/open gate sprites bind separately; protect the doorway behind them too.
        draw.rectangle((1280, 304, 1407, 495), fill=255)
    else:
        for item in load_layout(folder / "room.json")["doors"]:
            x, y = (int(c * 3) for c in item["screenEdgePx"])
            draw.rectangle((x-82,y-130,x+82,y+46),fill=255)
    return np.asarray(protected) != 0


def recolor(path, palette, allowed, changed, check):
    original = np.asarray(Image.open(path).convert("RGBA"))
    result = original.copy()
    rgb = original[:, :, :3].astype(np.uint32)
    keys = (rgb[:, :, 0] << 16) | (rgb[:, :, 1] << 8) | rgb[:, :, 2]
    visible = (original[:, :, 3] != 0) & allowed
    for before, after in palette.items():
        result[visible & (keys == int(before, 16)), :3] = tuple(bytes.fromhex(after))
    if not np.array_equal(original, result):
        changed.append(path)
        if not check:
            Image.fromarray(result).save(path)


def recompose(folder, layers, changed, check):
    result = Image.open(folder / "ground.png").convert("RGBA")
    for name in layers:
        result.alpha_composite(Image.open(folder / (name + ".png")).convert("RGBA"))
    path = folder / "composite.png"
    if result.tobytes() != Image.open(path).convert("RGBA").tobytes():
        changed.append(path)
        if not check:
            result.save(path)


def bake(check):
    changed = []
    free = ~mask_for_protected_pixels(PLAZA)
    for name in ("architecture","props","foreground","architecture_base","props_base"):
        recolor(PLAZA / (name + ".png"), DECOR, free, changed, check)
    for item in load_layout(PLAZA / "manifest.json")["occluders"]:
        x, y, right, bottom = item["pixelRect"]
        recolor(PLAZA / (item["asset"] + ".png"), DECOR, free[y:bottom,x:right], changed, check)
    recompose(PLAZA, ("surface_details","architecture","props","foreground"), changed, check)

    free = ~mask_for_protected_pixels(DOCK)
    h, w = free.shape
    paving = Image.new("1", (w,h))
    # Vertices measured on the 480 x 336 room plate. Follow the right-hand paving edges.
    ImageDraw.Draw(paving).polygon([(x*4,y*4) for x,y in
        [(207,87),(239,67),(465,164),(268,291),(198,249),(259,210),(268,203),
         (229,184),(262,165),(237,151),(267,127)]],fill=1)
    recolor(DOCK / "ground.png", PAVING, free & np.asarray(paving), changed, check)
    for name in ("architecture","props","foreground"):
        for folder in (DOCK, DOCK_SLICES):
            recolor(folder / (name + ".png"), DECOR, free, changed, check)
    for item in load_layout(DOCK_SLICES / "slices.json")["pieces"]:
        x, y, right, bottom = item["rect"]
        recolor(DOCK_SLICES / item["file"], DECOR, free[y:bottom,x:right], changed, check)
    recompose(DOCK, ("architecture","props","foreground"), changed, check)
    print(f"{len(changed)} room textures {'await baking' if check else 'updated'}")
    return changed


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    options = parser.parse_args()
    raise SystemExit(1 if bake(options.check) and options.check else 0)
