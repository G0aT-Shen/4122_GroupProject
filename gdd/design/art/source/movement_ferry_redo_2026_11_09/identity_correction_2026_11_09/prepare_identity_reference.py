"""Extract the real legacy protagonist without redrawing it. Shen Hanyang."""
from pathlib import Path
import hashlib
import json
import re
from PIL import Image

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[5]
OUT = HERE / "references"
OUT.mkdir(parents=True, exist_ok=True)

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

records = []
for name in ("walk_f", "walk_s", "walk_b", "run_f", "dash_f"):
    source = PROJECT / "Assets/_Project/Resources/CA01VideoTrial" / f"{name}.png"
    meta = Path(str(source) + ".meta")
    text = meta.read_text(encoding="utf-8")
    match = re.search(
        r"- serializedVersion: 2\s+name: (\S+)\s+rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)", text
    )
    if not match:
        raise ValueError(f"No actual sprite rect found in {meta}")
    sprite, x, y, w, h = match.groups()
    x, y, w, h = map(int, (x, y, w, h))
    sheet = Image.open(source).convert("RGBA")
    frame = sheet.crop((x, sheet.height-y-h, x+w, sheet.height-y))
    out = OUT / f"legacy-{name}-frame-0.png"
    frame.save(out)
    bbox = frame.getbbox()
    record = {"source": source.relative_to(PROJECT).as_posix(), "sourceSha256": sha(source),
              "metaSha256": sha(meta), "sprite": sprite, "unityRect": [x,y,w,h],
              "frame": out.relative_to(HERE).as_posix(), "frameSha256": sha(out),
              "alphaBbox": list(bbox), "height": bbox[3]-bbox[1],
              "edit": "Exact sprite extraction; no redraw, mirror, retouch or rescale"}
    if name == "walk_f":
        piece = frame.crop(bbox)
        piece = piece.resize((piece.width*4,piece.height*4), Image.Resampling.NEAREST)
        plate = Image.new("RGB", (768,768), "white")
        plate.paste(piece, ((768-piece.width)//2, 650-piece.height), piece)
        ref = OUT / "legacy-hero-front-4x-white.png"
        plate.save(ref)
        record["generationReference"] = ref.relative_to(HERE).as_posix()
        record["referenceSha256"] = sha(ref)
        record["referenceEdit"] = "Alpha crop, exact nearest-neighbor 4x, white 768x768 plate; no character edits"
    records.append(record)

(HERE / "identity-source.json").write_text(json.dumps({
    "author": "Shen Hanyang", "identityAuthority": "Legacy CA01VideoTrial protagonist selected by user's comparison",
    "supersedesIdentityAuthority": "ActionPack04/interact_* must not serve as the identity source for this correction",
    "referenceForSW": "references/legacy-hero-front-4x-white.png", "frames": records,
    "targetStandingHeightPx": 116, "runtimeFrame": [256,160], "pivotFromBottom": [128,28], "pixelsPerUnit": 48,
    "status": "source_prepared_direction_sample_not_yet_accepted"
}, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
print(json.dumps({"framesExtracted":len(records), "reference":str(ref), "sha256":sha(ref)}))
