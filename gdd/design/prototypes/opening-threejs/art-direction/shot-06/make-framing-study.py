"""Make a planning overlay from the existing portrait; no generated artwork or animation."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

out = Path(__file__).resolve().parent
root = out.parents[1]
portrait = Image.open(root / 'assets/nate-ward.png').convert('RGBA')
frame = Image.new('RGBA', (1280, 720), '#101b20')
crop = portrait.crop((140, 280, 960, 980))
scale = 650 / crop.height
crop = crop.resize((round(crop.width * scale), 650), Image.Resampling.LANCZOS)
frame.alpha_composite(crop, (260, 38))
d = ImageDraw.Draw(frame)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
small = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 15)
amber = '#d1ac6b'
d.rectangle((24, 20, 1256, 700), outline='#54615c', width=1)
d.text((42, 37), 'SHOT 06 / FRAMING STUDY', font=font, fill=amber)
d.text((42, 66), 'Existing portrait crop', font=small, fill='#a7b2b2')
d.text((42, 88), 'Planned motion, not an animated sample', font=small, fill='#a7b2b2')

def point(x, y):
    return (round(260 + (x - 140) * scale), round(38 + (y - 280) * scale))

wrist = point(714, 778)
fingers = point(708, 850)
d.ellipse((wrist[0]-25,wrist[1]-18,wrist[0]+25,wrist[1]+18), outline=amber, width=2)
d.line(((1090, 420), (1020, 420), (wrist[0]+28,wrist[1])), fill=amber, width=2)
d.text((1030, 365), 'WRIST', font=font, fill=amber)
d.text((1030, 390), 'Small turn', font=small, fill='#d8d8cc')
d.line(((1090, 571), (1020, 571), (fingers[0]+23,fingers[1])), fill=amber, width=2)
d.text((1030, 518), 'FINGERS', font=font, fill=amber)
d.text((1030, 543), 'Gentle curl', font=small, fill='#d8d8cc')
d.text((42, 664), '16:9 / 720p / 8 seconds planned', font=small, fill='#a7b2b2')
frame.convert('RGB').save(out / 'framing-study.png')
print('Saved framing study:', frame.size)
