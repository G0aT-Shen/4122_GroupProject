"""Create a deterministic English prop-layout reference, not AI artwork."""
from pathlib import Path
import random
from PIL import Image, ImageDraw, ImageFont

out = Path(__file__).resolve().parent
root = out.parents[1]
w, h = 1024, 1400
paper = Image.new('RGB', (w, h))
d = ImageDraw.Draw(paper)
for y in range(h):
    edge = abs(y - h * .46) / h
    col = tuple(int(v - edge * 30) for v in (222, 208, 174))
    d.line((0, y, w, y), fill=col)
rng = random.Random(3103)
for _ in range(20000):
    x, y = rng.randrange(w), rng.randrange(h)
    v = rng.randint(165, 218)
    d.point((x, y), fill=(v + 12, v, max(0, v - 26)))
d.rectangle((55, 55, 969, 1345), outline='#78674e', width=3)
d.rectangle((67, 67, 957, 1333), outline='#a39170', width=1)
d.line((510, 75, 507, 1325), fill='#c3b28d', width=2)
d.line((513, 75, 510, 1325), fill='#e5d8b7', width=1)

def printed(size): return ImageFont.truetype('C:/Windows/Fonts/georgia.ttf', size)
def pen(size): return ImageFont.truetype(str(root / 'assets/fonts/MarckScript-Regular.ttf'), size)
def centred(text, y, font):
    length = d.textlength(text, font=font)
    d.text(((w - length) / 2, y), text, font=font, fill='#3e3a2f')

centred("Investigator's Register", 107, printed(40))
centred('Certificate of Apprenticeship', 182, printed(43))
d.text((115, 337), 'Trainee', font=printed(31), fill='#69604c')
d.text((115, 394), 'Nathaniel Elias Ward', font=pen(64), fill='#39372e')
d.line((115, 516, 905, 516), fill='#9b8b6a', width=2)
d.text((115, 572), 'Instructor', font=printed(31), fill='#69604c')
d.text((115, 637), 'Elias Ward', font=pen(70), fill='#39372e')
d.text((115, 786), 'Training completed: field documentation', font=pen(38), fill='#57513f')
d.text((115, 888), 'Evidence, testimony and deductions', font=pen(44), fill='#474336')
d.text((115, 953), 'must be recorded separately.', font=pen(44), fill='#474336')

# One thin, intact registry seal crosses the two name fields.
stamp = Image.new('RGBA', paper.size)
s = ImageDraw.Draw(stamp)
s.ellipse((210, 357, 590, 737), outline=(127, 53, 44, 125), width=4)
s.ellipse((219, 366, 581, 728), outline=(127, 53, 44, 100), width=2)
s.text((355, 492), 'W', font=printed(88), fill=(127, 53, 44, 115))
paper = Image.alpha_composite(paper.convert('RGBA'), stamp).convert('RGB')
d = ImageDraw.Draw(paper)
for bx in (145, 540):
    d.rounded_rectangle((bx, 1114, bx + 275, 1204), radius=14, outline='#b3a483', width=2)
    for i in range(6):
        yy = 1127 + i * 12
        d.line((bx + 35, yy, bx + 240, yy + rng.randint(-3, 3)), fill='#baad8d', width=1)
paper.save(out / '02-document-reference.png')
print('Created document reference:', paper.size)
