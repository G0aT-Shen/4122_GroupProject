from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parent
comparison = Image.new("RGB", (1280, 1488), (15, 20, 25))
draw = ImageDraw.Draw(comparison)
for i, name in enumerate(("before", "after")):
    draw.text((20, i * 744 + 5), name.upper() + " / 1280 x 720 / same frozen scene", fill="white")
    comparison.paste(Image.open(root / f"{name}-full.png").convert("RGB"), (0, i * 744 + 24))
comparison.save(root / "before-after-full.png")

contact = Image.new("RGB", (1740, 2960), (15, 20, 25))
draw = ImageDraw.Draw(contact)
for row, direction in enumerate(("s", "sw", "w", "nw", "n", "ne", "e", "se")):
    for pose in range(3):
        frame = Image.open(root / f"frames/gallery-{direction}-{pose}.png").convert("RGB")
        x, y = pose * 580, row * 370
        contact.paste(frame.crop((375, 245, 955, 585)), (x, y + 30))
        draw.text((x + 10, y + 7), f"{direction.upper()} / pose {pose}", fill="white")
contact.save(root / "all-directions-contact.png")

states = ("f", "b", "s", "hurt", "hidden")
contact = Image.new("RGB", (750, 330), (15, 20, 25))
draw = ImageDraw.Draw(contact)
for i, state in enumerate(states):
    frame = Image.open(root / f"player-{state}.png").convert("RGB").crop((475, 345, 550, 490))
    contact.paste(frame.resize((150, 290), Image.Resampling.NEAREST), (i * 150, 30))
    draw.text((i * 150 + 8, 8), state, fill="white")
contact.save(root / "player-states-contact.png")
