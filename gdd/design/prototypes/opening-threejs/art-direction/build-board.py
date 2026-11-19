"""Compose source references without altering their style or colour."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parent
W, H = 1600, 1080
BG, CARD, FG, MUTED, GOLD = '#11191d', '#1b262c', '#eee9dc', '#b2c0c3', '#d8b579'
canvas = Image.new('RGB', (W, H), BG)
draw = ImageDraw.Draw(canvas)

def font(size, bold=False):
    return ImageFont.truetype('C:/Windows/Fonts/' + ('arialbd.ttf' if bold else 'arial.ttf'), size)

def line(text, xy, size=22, fill=FG, bold=False):
    draw.text(xy, text, font=font(size, bold), fill=fill)

def paragraph(text, xy, width, size=21, fill=MUTED, leading=29):
    x, y = xy
    words, row = text.split(), ''
    for word in words:
        test = (row + ' ' + word).strip()
        if draw.textlength(test, font=font(size)) > width and row:
            line(row, (x, y), size, fill)
            y += leading
            row = word
        else:
            row = test
    if row:
        line(row, (x, y), size, fill)
    return y + leading

def picture(path, box):
    img = Image.open(path).convert('RGBA')
    img.thumbnail((box[2] - box[0], box[3] - box[1]), Image.Resampling.LANCZOS)
    x = box[0] + (box[2] - box[0] - img.width) // 2
    y = box[1] + (box[3] - box[1] - img.height) // 2
    canvas.paste(img, (x, y), img)

line('PROLOGUE / ART-DIRECTION OPTIONS', (42, 27), 38, bold=True)
line('Historical references + existing game art. No final style approved.', (44, 82), 23, MUTED)

cards = [
    ('A', 'FILM REALISM', 'a-thomson-street-life-1877.jpg',
     'John Thomson / The Water-Cart, 1877',
     'Physical surfaces and natural faces. The period photo is a material reference; sepia is optional.'),
    ('B', 'PAINTED ILLUSTRATION', 'b-grimshaw-boar-lane.jpg',
     'J. A. Grimshaw / Boar Lane, Leeds',
     'Credible space and light, selective painted edges. Closest fit to the current character art.'),
    ('C', 'VICTORIAN ENGRAVING', 'c-dore-over-london-by-rail-1872.jpg',
     'Gustave Dore / Over London - by Rail, 1872',
     'Bold silhouettes and ink hatching. Strong period character; a major shift in colour and texture.')
]
for i, (tag, title, filename, credit, desc) in enumerate(cards):
    x, y, cw = 42 + i * 512, 132, 492
    draw.rounded_rectangle((x, y, x + cw, 652), radius=8, fill=CARD,
                           outline=GOLD if tag == 'B' else '#34444c', width=2)
    line(tag, (x + 17, y + 14), 26, GOLD, True)
    line(title, (x + 54, y + 18), 22, FG, True)
    picture(ROOT / 'references' / filename, (x + 12, 194, x + cw - 12, 506))
    line(credit, (x + 17, 521), 17, MUTED)
    paragraph(desc, (x + 17, 556), cw - 34, size=21, leading=27)

draw.rounded_rectangle((42, 678, 1558, 1015), radius=8, fill=CARD)
picture(ROOT.parent / 'assets' / 'nate-ward.png', (57, 690, 267, 1003))
line('EXISTING NATE WARD', (289, 698), 22, GOLD, True)
paragraph('Drawn contours, stylised face, blue-grey cloth and worn brass. Keep the established identity and mechanical LEFT arm.',
          (289, 740), 380, size=22, leading=30)
line('RECOMMENDED CANDIDATE: B', (729, 698), 25, GOLD, True)
paragraph('Cold slate blue and charcoal. Small amber lights. Clear focal edges; softer distant detail. Grounded perspective with visible painting decisions.',
          (729, 745), 790, size=23, leading=32)
paragraph('Next visual test: one finished Shot 01 still at 1280 x 720, then a motion test after the still is accepted.',
          (729, 893), 790, size=22, fill=FG, leading=31)
line('Reference media differ in composition. These are not generated Shot 01 variants. Sources: references.json',
     (44, 1039), 19, MUTED)
canvas.save(ROOT / 'style-reference-board.jpg', quality=94, subsampling=0)
print(f'Created {W} x {H} reference board')
