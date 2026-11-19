"""Decode and normalize existing pilot videos; never downloads or generates media."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import subprocess

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT = Path(__file__).resolve().parents[1]
SOURCE = PROJECT / "gdd/design/art/source/enemy_boss_pilots_2026_11_09"
FFMPEG = PROJECT / "tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe"


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("video", type=Path)
    parser.add_argument("--id", default="webbed_juvenile_attack_se")
    args = parser.parse_args()
    if not args.id.replace("_", "").isalnum():
        raise ValueError("Expected a simple clip identifier")
    original = SOURCE / "videos" / (args.id + ".mp4")
    original.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(args.video, original)
    output = SOURCE / "processing" / args.id
    raw = output / "decoded"
    normalized = output / "normalized"
    raw.mkdir(parents=True, exist_ok=True)
    normalized.mkdir(parents=True, exist_ok=True)
    subprocess.run([str(FFMPEG), "-hide_banner", "-loglevel", "error", "-y", "-i", str(original), "-an", "-start_number", "0", str(raw / "%04d.png")], check=True)
    stats = []
    frames = []
    for p in sorted(raw.glob("*.png")):
        rgb = np.array(Image.open(p).convert("RGB"))
        d = rgb.astype(np.int16)
        background = ((d[:, :, 0] - d[:, :, 1]) > 60) & ((d[:, :, 2] - d[:, :, 1]) > 45)
        alpha = np.where(background, 0, 255).astype("uint8")
        row = int(np.argmax(np.count_nonzero(alpha, axis=1)))
        cols = np.flatnonzero(alpha[row])
        if not len(cols):
            raise ValueError("No foreground in " + str(p))
        connected = Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3))
        ImageDraw.floodfill(connected, (int(cols[len(cols)//2]), row), 128)
        alpha[np.array(connected) != 128] = 0
        rgb[alpha == 0] = 0
        rgba = Image.fromarray(np.dstack((rgb, alpha)))
        if rgba.size != (768, 768):
            raise ValueError("Unexpected source dimensions")
        rgba = rgba.resize((256, 256), Image.Resampling.NEAREST)
        rgba.save(normalized / p.name)
        frames.append(rgba)
        stats.append({"frame": int(p.stem), "bbox": rgba.getbbox(), "opaque": int(np.count_nonzero(np.array(rgba)[:, :, 3]))})
    for start in range(0, len(frames), 30):
        sheet = Image.new("RGB", (6 * 256, 5 * 220), (22, 30, 40))
        draw = ImageDraw.Draw(sheet)
        for j, i in enumerate(range(start, min(start+30, len(frames)))):
            # Display the fixed work canvas cropped only for the contact-sheet layout.
            x, y = (j % 6) * 256, (j // 6) * 220
            patch = frames[i].crop((0, 64, 256, 256))
            sheet.paste(patch, (x, y+24), patch)
            draw.text((x+8, y+5), f"{args.id} {i:02d}", fill="white")
        sheet.save(output / f"contact-{start:04d}.png")
    record = {
        "id": args.id, "source_sha256": hashlib.sha256(original.read_bytes()).hexdigest(),
        "source_recovery": "Copied existing local browser download; full FFmpeg decode verified. Browser download completion was not confirmed.",
        "native_frame_count": len(frames), "native_fps": 24, "native_duration": len(frames)/24,
        "source_size": [768, 768], "canvas": [256, 256], "root_top_left": [128, 208],
        "fixed_scale": 1/3, "per_frame_registration": False,
        "alpha": "binary magenta color key, connected foreground", "frames": stats,
        "animation_approved": False, "runtime_integrated": False,
    }
    (output / "processing.json").write_text(json.dumps(record, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k:v for k,v in record.items() if k != "frames"}, ensure_ascii=False))


if __name__ == "__main__":
    main()
