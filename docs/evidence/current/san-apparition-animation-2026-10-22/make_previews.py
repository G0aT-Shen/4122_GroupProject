"""Crop actual Unity GameView frames; preserve sampled gameplay timing in GIFs."""
from pathlib import Path
import csv
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent


def runtime_preview(prefix, output, pixels_per_unit):
    rows = list(csv.DictReader((ROOT / f"{prefix}-samples.tsv").open(), delimiter="\t"))
    # These two staged room cameras remain at (0,0), with fixed orthographic framing.
    xs = [640 + float(row["x"]) * pixels_per_unit for row in rows]
    ys = [360 - float(row["y"]) * pixels_per_unit for row in rows]
    bounds = (int(min(xs) - 120), int(min(ys) - 3.4 * pixels_per_unit - 35),
              int(max(xs) + 120), int(max(ys) + 45))
    frames = [Image.open(ROOT / f"frames/{prefix}-{int(row['frame']):03}.png").convert("RGB").crop(bounds)
              for row in rows]
    frames = [frame.resize((frame.width * 2, frame.height * 2), Image.Resampling.NEAREST) for frame in frames]
    durations = [max(20, round((float(rows[i + 1]["time"]) - float(rows[i]["time"])) * 100) * 10)
                 for i in range(len(rows) - 1)]
    durations.append(durations[-1])
    palette = frames[0].quantize(colors=256)
    gif_frames = [frame.quantize(palette=palette, dither=Image.Dither.NONE) for frame in frames]
    gif_frames[0].save(ROOT / f"{output}-runtime.gif", save_all=True, append_images=gif_frames[1:],
                       duration=durations, loop=0, optimize=True)
    contact = Image.new("RGB", (frames[0].width * 2, (frames[0].height + 30) * 2), (20, 22, 26))
    draw = ImageDraw.Draw(contact)
    for i, state in enumerate(["Approach", "Windup", "Strike", "Recover"]):
        matching = [row for row in rows if row["state"] == state]
        row = matching[len(matching) // 3]
        x, y = (i % 2) * frames[0].width, (i // 2) * (frames[0].height + 30)
        contact.paste(frames[int(row["frame"])], (x, y + 30))
        draw.text((x + 10, y + 7), f"{state} / frame {row['frame']} / progress {row['progress']}", fill="white")
    contact.save(ROOT / f"{output}-action-contact.png")


def gallery():
    contact = Image.new("RGB", (1740, 1480), (20, 22, 26))
    draw = ImageDraw.Draw(contact)
    for row, direction in enumerate(["s", "se", "e", "w"]):
        for pose in range(3):
            frame = Image.open(ROOT / f"frames/gallery-{direction}-{pose}.png").convert("RGB")
            frame = frame.crop((375, 245, 955, 585))
            x, y = pose * 580, row * 370
            contact.paste(frame, (x, y + 30))
            draw.text((x + 10, y + 7), f"{direction.upper()} / pose {pose}", fill="white")
    contact.save(ROOT / "rig-front-diagonal-contact.png")


if __name__ == "__main__":
    runtime_preview("ghost", "drowned-ghost", 32)
    runtime_preview("witness", "witness", 720 / 29.25)
    gallery()
