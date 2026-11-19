"""Clean the user-supplied E attack with a fixed chroma matte and frame edit."""
from pathlib import Path
import hashlib
import json

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT = Path(__file__).resolve().parents[1]
SOURCE = PROJECT / "gdd/design/art/source/enemy_boss_pilots_2026_11_09"
REVIEW = PROJECT / "tmp/enemy-clip-review-20261113/462642748158155"
OUT = SOURCE / "cleaned_e_attack_2026_11_13"
ASSETS = PROJECT / "Assets/_Project/Resources/WebbedJuvenilePilot"
# Keep the actual fast release (38-40); shorten long windup/endpoint holds.
EDIT = [14, 16, 18, 20, 22, 24, 27, 30, 32, 34, 36, 37,
        38, 39, 40, 41, 43, 46, 50, 54, 58, 60, 62, 64, 66, 68, 70, 72]


def matte(image):
    rgb = np.asarray(image.convert("RGB")).copy()
    d = rgb.astype(np.int16)
    # Magenta hue includes the near-black purple exterior and the pale slash.
    pink = ((d[:, :, 0] - d[:, :, 1] > 4) & (d[:, :, 2] - d[:, :, 1] > 1))
    pink |= ((d[:, :, 0] + d[:, :, 2] - 2*d[:, :, 1] > 24) & (d[:, :, 0] > d[:, :, 1]))
    mask = ~pink
    mask[:250] = False
    mask[645:] = False
    mask[:, :185] = False
    mask[:, 650:] = False
    row = 250 + int(np.argmax(np.count_nonzero(mask[250:645], axis=1)))
    cols = np.flatnonzero(mask[row])
    # floodfill needs owned, writable storage; fromarray's shared view is read-only.
    connected = Image.fromarray(np.where(mask, 255, 0).astype("uint8")).copy()
    ImageDraw.floodfill(connected, (int(cols[len(cols)//2]), row), 128)
    keep = np.asarray(connected) == 128
    # Recover small disconnected outline islands only directly next to the body.
    near = np.asarray(Image.fromarray(keep.astype("uint8")*255).filter(ImageFilter.MaxFilter(3))) > 0
    keep |= mask & near
    if np.count_nonzero(keep) < 10000:
        raise ValueError("Subject extraction unexpectedly empty or incomplete")
    rgb[~keep] = 0
    return Image.fromarray(np.dstack((rgb, keep.astype("uint8")*255))).resize((256, 256), Image.Resampling.NEAREST)


def black_outline(image):
    """One native pixel around the silhouette; preserve every source body pixel."""
    image = image.convert("RGBA")
    expanded = image.getchannel("A").filter(ImageFilter.MaxFilter(3))
    outlined = Image.new("RGBA", image.size, (0, 0, 0, 0))
    outlined.putalpha(expanded)
    outlined.alpha_composite(image)
    return outlined


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "frames").mkdir(exist_ok=True)
    (ASSETS / "attack_e").mkdir(parents=True, exist_ok=True)
    frames=[]
    for i, native in enumerate(EDIT):
        frame = black_outline(matte(Image.open(REVIEW / f"frames/{native:04d}.png")))
        frame.save(OUT / f"frames/{i:03d}.png")
        frame.save(ASSETS / f"attack_e/{i:03d}.png")
        frames.append(frame)
    idle=black_outline(matte(Image.open(REVIEW / "frames/0000.png")))
    idle.save(ASSETS / "idle_e.png")
    refs=SOURCE / "three_direction_pilot/references"
    for direction in ("n", "s"):
        black_outline(Image.open(refs/f"webbed_juvenile_idle_{direction}.png")).save(ASSETS/f"idle_{direction}.png")
    # Fixed root and scale, no frame-dependent registration or fitting.
    for start in range(0, len(frames), 14):
        sheet=Image.new("RGB",(7*240,2*235),(28,40,48));draw=ImageDraw.Draw(sheet)
        for j,frame in enumerate(frames[start:start+14]):
            patch=frame.crop((50,75,220,215)).resize((238,196),Image.Resampling.NEAREST)
            x=(j%7)*240;y=(j//7)*235
            sheet.paste(patch,(x,y+32),patch)
            draw.text((x+6,y+8),f'edit {start+j:02d} / source {EDIT[start+j]:03d}',fill="white")
        sheet.save(OUT/f"contact-{start:02d}.png")
    preview=[]
    for frame in [idle]*6+frames+[idle]*10:
        bg=Image.new("RGB",(480,380),(26,39,47))
        patch=frame.crop((20,45,236,235)).resize((432,380),Image.Resampling.NEAREST)
        bg.paste(patch,(24,0),patch);preview.append(bg)
    preview[0].save(OUT/"attack-e-cleaned.gif",save_all=True,append_images=preview[1:],duration=[42 if i%3<2 else 41 for i in range(len(preview))],loop=0,disposal=2)
    config={"fps":24,"frameCount":len(EDIT),"activeStartFrame":14,"activeEndFrameExclusive":17}
    (ASSETS/"timing.json").write_text(json.dumps(config,indent=2)+"\n",encoding="utf-8")
    record={"source_sha256":hashlib.sha256((SOURCE/"reviews/2026-11-13-user-e-attack/source.mp4").read_bytes()).hexdigest(),
            "source_native_fps":24,"source_frames":EDIT,"output_fps":24,"output_duration":len(EDIT)/24,
            "canvas":[256,256],"root_top_left":[128,208],"fixed_scale":1/3,"per_frame_registration":False,
            "method":"fixed chroma matte plus body-connected foreground; no generative repaint or geometric animation",
            "outline":{"color_rgba":[0,0,0,255],"width_native_pixels":1,"method":"8-neighbour alpha dilation behind original pixels"},
            "active_source_frames":[40,41,43],"status":"cleaned_candidate_pending_visual_and_game_review"}
    (OUT/"processing.json").write_text(json.dumps(record,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(record,indent=2))


if __name__=="__main__":main()
