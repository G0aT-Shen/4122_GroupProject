"""Draw the current English letter as a controlled prop reference."""
from pathlib import Path
import random
from PIL import Image, ImageDraw, ImageFont

out = Path(__file__).resolve().parent
root = out.parents[1]
paper = Image.new('RGB', (1024, 1400), '#c9bb98')
d = ImageDraw.Draw(paper)
rng = random.Random(4404)
for _ in range(42000):
    x, y = rng.randrange(1024), rng.randrange(1400)
    value = rng.randrange(170, 211)
    d.point((x, y), fill=(value + 12, value, value - 26))
for y in range(230, 1300, 60):
    d.line((100, y, 924, y), fill='#b1a17e', width=1)
d.line((512, 0, 507, 1400), fill='#b4a480', width=2)
d.line((514, 0, 510, 1400), fill='#e4d7b4', width=1)

def text(value, x, baseline, size, color='#3b382c'):
    font = ImageFont.truetype(str(root / 'assets/fonts/MarckScript-Regular.ttf'), size)
    d.text((x, baseline), value, font=font, fill=color, anchor='ls')

text('Private Correspondence', 110, 115, 32, '#73634b')
text('Nate, my son,', 110, 250, 64)
lines = [
    'I enclose your old investigator’s papers.',
    'My name is still listed as your instructor.',
    '',
    'I am going to Mist Harbor to find',
    'the missing sailors. Their names were',
    'removed from the ledger. No one will talk.',
    '',
    'Check the original records first.',
    'Verify even what I tell you.',
]
for i, value in enumerate(lines):
    text(value, 110, 355 + i * 76, 40)
text('Elias Ward', 555, 1215, 64)
text('E. Ward', 670, 1290, 42, '#49402e')
paper.save(out / '02-letter-reference.png')
print('Created letter reference:', paper.size)
