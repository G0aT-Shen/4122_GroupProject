"""Normalize Sunburst hallucinations without network access or generation calls.

Turnaround sheets are exactly four columns by two rows in this source order::

    s   sw  w   nw
    n   ne  e   se

Every source cell is independently cropped, then receives ONE shared scale for
the entire family. No pose is mirrored, rotated or substituted. The contact
sheet and QA report are review evidence, not a claim that generated poses are
anatomically correct or that all requested directions were actually drawn.
"""
from pathlib import Path
import argparse
import hashlib
import json
import uuid
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "gdd/design/art/source/san_visions_2026_10_20"
DEST = ROOT / "Assets/_Project/Resources/SanVisions"
DIRECTIONS = ("s", "sw", "w", "nw", "n", "ne", "e", "se")
CANVAS = (512, 768)
FOOT = (256, 752)
FIT = (480, 736)
SOURCE_ALPHA_FLOOR = 3


def relative(path):
    try:
        return str(path.resolve().relative_to(ROOT)).replace("\\", "/")
    except ValueError:
        return str(path.resolve())


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def turnaround_source(name, source_dir):
    candidates = (source_dir / f"{name}_turnaround_sunburst_source.png",
                  source_dir / f"{name}_sunburst_turnaround.png")
    return next((path for path in candidates if path.exists()), candidates[0])


def has_source_cutout_alpha(image):
    """Prefer a real cutout channel over RGB matte extraction.

    Sunburst sheets can store gray RGB under transparent pixels. Their alpha
    is authoritative, including dark interiors which a black matte would erase.
    """
    histogram = image.getchannel("A").histogram()
    count = image.width * image.height
    return sum(histogram[:SOURCE_ALPHA_FLOOR + 1]) > count * 0.01 and sum(histogram[32:]) > count * 0.01


def preserve_source_alpha(cell):
    output = cell.convert("RGBA")
    output.putdata([(r, g, b, a) if a > SOURCE_ALPHA_FLOOR else (0, 0, 0, 0)
                    for r, g, b, a in output.getdata()])
    return output


def checker_composite(image, square=24):
    background = Image.new("RGBA", image.size)
    draw = ImageDraw.Draw(background)
    for y in range(0, image.height, square):
        for x in range(0, image.width, square):
            value = 66 if (x // square + y // square) % 2 == 0 else 93
            draw.rectangle((x, y, x + square - 1, y + square - 1), fill=(value, value, value, 255))
    background.alpha_composite(image)
    return background.convert("RGB")


def extract_black_matte(cell):
    """Remove the near-black matte with the existing 5..24 soft transition.

    Unmatte edge RGB so soft alpha does not carry a black fringe onto a bright
    floor. An existing source alpha channel is respected, if present.
    """
    rgba = cell.convert("RGBA")
    r, g, b, source_alpha = rgba.split()
    value = ImageChops.lighter(ImageChops.lighter(r, g), b)
    matte_alpha = value.point(lambda p: 0 if p <= 5 else min(255, (p - 5) * 255 // 19))
    alpha = ImageChops.multiply(matte_alpha, source_alpha)
    pixels = []
    for (red, green, blue, _), matte, opacity in zip(rgba.getdata(), matte_alpha.getdata(), alpha.getdata()):
        if opacity == 0:
            pixels.append((0, 0, 0, 0))
        else:
            pixels.append((min(255, round(red * 255 / matte)), min(255, round(green * 255 / matte)),
                           min(255, round(blue * 255 / matte)), opacity))
    output = Image.new("RGBA", cell.size)
    output.putdata(pixels)
    return output


def mask_bbox(alpha, minimum=1):
    return alpha.point(lambda value: 255 if value >= minimum else 0).getbbox()


def alpha_stats(alpha):
    histogram = alpha.histogram()
    return dict(extrema=list(alpha.getextrema()), transparent_pixels=histogram[0],
                fully_opaque_pixels=histogram[255], soft_pixels=sum(histogram[1:255]),
                nonzero_bbox=mask_bbox(alpha), substantial_bbox=mask_bbox(alpha, 32))


def boundary_contacts(box, size, margin=2):
    if box is None:
        return []
    return [side for side, touches in zip(("left", "top", "right", "bottom"),
            (box[0] < margin, box[1] < margin, box[2] > size[0] - margin, box[3] > size[1] - margin)) if touches]


def write_sprite_meta(path):
    """Declare the same raster import policy as current SanVisions assets.

    Keep an existing Unity GUID on reruns. New GUIDs are stable by asset name.
    """
    target = path.with_suffix(path.suffix + ".meta")
    if target.exists():
        return
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "whisper/san-visions/" + path.name).hex
    sprite_id = uuid.uuid5(uuid.NAMESPACE_URL, "whisper/san-visions/sprite/" + path.name).hex
    target.write_text(f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 1024
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: 0.5, y: 0.020833333}}
  spritePixelsToUnits: 256
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 1024
    textureFormat: -1
    textureCompression: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: {sprite_id}
    internalID: 0
    secondaryTextures: []
    nameFileIdTable: {{}}
  userData: SanVision turnaround; shared family scale; foot anchor 256,752
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def contact_sheet(name, outputs, path):
    cell_w, cell_h = 272, 426
    sheet = Image.new("RGB", (cell_w * 4, cell_h * 2), (20, 27, 32))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default()
    for index, (direction, output) in enumerate(outputs):
        x, y = (index % 4) * cell_w, (index // 4) * cell_h
        checker = Image.new("RGBA", (256, 384))
        checks = ImageDraw.Draw(checker)
        for cy in range(0, 384, 16):
            for cx in range(0, 256, 16):
                value = 66 if (cx // 16 + cy // 16) % 2 == 0 else 93
                checks.rectangle((cx, cy, cx + 15, cy + 15), fill=(value, value, value, 255))
        checker.alpha_composite(output.resize((256, 384), Image.Resampling.LANCZOS))
        sheet.paste(checker.convert("RGB"), (x + 8, y + 24))
        draw.text((x + 10, y + 7), f"{name} / {direction}", font=font, fill=(236, 220, 180))
        baseline = y + 24 + FOOT[1] // 2
        draw.line((x + 8, baseline, x + 264, baseline), fill=(91, 192, 149), width=1)
        draw.line((x + 136, baseline - 4, x + 136, baseline + 4), fill=(249, 206, 100), width=1)
    sheet.save(path)


def normalize_turnaround(name, source_dir=SOURCE, dest_dir=DEST, report_dir=None, create_meta=True):
    source = turnaround_source(name, source_dir)
    report_dir = report_dir or source_dir
    dest_dir.mkdir(parents=True, exist_ok=True)
    report_dir.mkdir(parents=True, exist_ok=True)
    original = Image.open(source).convert("RGBA")
    source_cutout_alpha = has_source_cutout_alpha(original)
    extractor = preserve_source_alpha if source_cutout_alpha else extract_black_matte
    frames, reports, warnings = [], [], []
    grid = checker_composite(extractor(original))
    grid_draw = ImageDraw.Draw(grid)
    for index, direction in enumerate(DIRECTIONS):
        column, row = index % 4, index // 4
        box = (column * original.width // 4, row * original.height // 2,
               (column + 1) * original.width // 4, (row + 1) * original.height // 2)
        cell = extractor(original.crop(box))
        alpha = cell.getchannel("A")
        bbox = alpha.getbbox()
        if bbox is None:
            raise ValueError(f"Empty {direction} cell in {source}")
        substantial = mask_bbox(alpha, 32)
        touched = boundary_contacts(substantial, cell.size)
        if touched:
            warnings.append(f"{direction}: visible shape reaches source-cell {', '.join(touched)} border; inspect clipping or grid contamination")
        frames.append(cell.crop(bbox))
        reports.append(dict(direction=direction, grid_index=index, source_cell=list(box), source_cell_dimensions=list(cell.size),
                            source_alpha=alpha_stats(alpha), source_border_contacts=touched,
                            soft_border_contacts=boundary_contacts(bbox, cell.size), crop_bbox=list(bbox)))
        grid_draw.rectangle((box[0], box[1], box[2] - 1, box[3] - 1), outline=(230, 180, 80), width=2)
        grid_draw.text((box[0] + 8, box[1] + 8), direction, fill=(255, 225, 155), font=ImageFont.load_default())

    scale = min(FIT[0] / max(frame.width for frame in frames), FIT[1] / max(frame.height for frame in frames))
    outputs = []
    for direction, crop, report in zip(DIRECTIONS, frames, reports):
        size = (max(1, round(crop.width * scale)), max(1, round(crop.height * scale)))
        resized = crop.resize(size, Image.Resampling.LANCZOS)
        origin = (FOOT[0] - size[0] // 2, FOOT[1] - size[1])
        output = Image.new("RGBA", CANVAS)
        output.alpha_composite(resized, origin)
        path = dest_dir / f"{name}_{direction}.png"
        output.save(path)
        if create_meta:
            write_sprite_meta(path)
        stats = alpha_stats(output.getchannel("A"))
        output_contacts = boundary_contacts(stats["nonzero_bbox"], CANVAS, margin=1)
        if output_contacts:
            warnings.append(f"{direction}: normalized image touches output boundary: {output_contacts}")
        report.update(output=relative(path), output_sha256=sha256(path), dimensions=list(output.size),
                      scaled_size=list(size), placement=list(origin), foot_anchor=list(FOOT),
                      shared_scale=scale, output_alpha=stats, output_border_contacts=output_contacts,
                      mirrored=False, rotated=False)
        outputs.append((direction, output))
    hashes = [report["output_sha256"] for report in reports]
    duplicates = [[DIRECTIONS[i], DIRECTIONS[j]] for i in range(8) for j in range(i + 1, 8) if hashes[i] == hashes[j]]
    if duplicates:
        warnings.append(f"Identical directional outputs require visual review: {duplicates}")
    contact = report_dir / f"{name}_turnaround_contactsheet.png"
    annotated = report_dir / f"{name}_turnaround_source_grid.png"
    contact_sheet(name, outputs, contact)
    grid.save(annotated)
    result = dict(name=name, source=relative(source), source_sha256=sha256(source),
                  source_dimensions=list(original.size), grid=[4, 2], direction_order=list(DIRECTIONS),
                  alpha_mode="preserved_source_cutout" if source_cutout_alpha else "black_matte_extraction",
                  source_alpha_cleanup_threshold=SOURCE_ALPHA_FLOOR if source_cutout_alpha else None,
                  original_alpha=alpha_stats(original.getchannel("A")),
                  output_dimensions=list(CANVAS), shared_scale=scale, foot_anchor=list(FOOT),
                  importer=dict(pixels_per_unit=256, filter="bilinear", mipmaps=False, compression="none",
                                pivot=[0.5, 16 / 768]),
                  contactsheet=relative(contact), annotated_source_grid=relative(annotated),
                  outputs_unique=not duplicates, warnings=warnings,
                  technical_checks_pass=not warnings, visual_direction_review="pending", frames=reports)
    (report_dir / f"{name}_turnaround_qa.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    return result


def normalize(name):
    source = SOURCE / f"{name}_sunburst_source.png"
    rgb = Image.open(source).convert("RGB")
    # Black matte extraction retains interior shapes and soft organic edges.
    r, g, b = rgb.split()
    value = ImageChops.lighter(ImageChops.lighter(r, g), b)
    alpha = value.point(lambda p: 0 if p <= 5 else min(255, (p - 5) * 255 // 19))
    rgba = rgb.convert("RGBA")
    rgba.putalpha(alpha)
    box = alpha.getbbox()
    if box is None:
        raise ValueError("Empty generated image: " + str(source))
    rgba = rgba.crop(box)
    rgba = ImageOps.contain(rgba, (480, 736), Image.Resampling.LANCZOS)
    output = Image.new("RGBA", (512, 768))
    output.alpha_composite(rgba, ((512 - rgba.width) // 2, 752 - rgba.height))
    DEST.mkdir(parents=True, exist_ok=True)
    path = DEST / f"{name}.png"
    output.save(path)
    a = output.getchannel("A")
    return dict(name=name, source=str(source.relative_to(ROOT)), output=str(path.relative_to(ROOT)),
                dimensions=list(output.size), alpha_extrema=a.getextrema(),
                opaque_bbox=a.getbbox(), source_sha256=hashlib.sha256(source.read_bytes()).hexdigest())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--families", nargs="+", default=["drowned_ghost", "impossible_witness"])
    parser.add_argument("--source-dir", type=Path, default=SOURCE)
    parser.add_argument("--dest-dir", type=Path, default=DEST)
    parser.add_argument("--report-dir", type=Path)
    parser.add_argument("--turnarounds-only", action="store_true", help="Leave previously approved single-view images untouched.")
    parser.add_argument("--strict", action="store_true", help="Return failure after saving review reports if any source-cell border or duplicate check fails.")
    parser.add_argument("--no-meta", action="store_true", help="Skip Unity metadata, useful for temporary pipeline checks.")
    args = parser.parse_args()
    if not args.turnarounds_only:
        results = [normalize(name) for name in args.families if (SOURCE / f"{name}_sunburst_source.png").exists()]
        SOURCE.mkdir(parents=True, exist_ok=True)
        (SOURCE / "raster_qa.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    results = [normalize_turnaround(name, args.source_dir, args.dest_dir, args.report_dir, not args.no_meta)
               for name in args.families if turnaround_source(name, args.source_dir).exists()]
    report_dir = args.report_dir or args.source_dir
    report_dir.mkdir(parents=True, exist_ok=True)
    (report_dir / "turnaround_qa.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps([dict(name=result["name"], shared_scale=result["shared_scale"],
                           technical_checks_pass=result["technical_checks_pass"], warnings=result["warnings"],
                           contactsheet=result["contactsheet"]) for result in results], indent=2))
    if args.strict and any(not result["technical_checks_pass"] for result in results):
        raise SystemExit(2)
