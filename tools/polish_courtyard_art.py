"""Build courtyard overlays from the original artwork (Pillow; no geometry changes)."""
from pathlib import Path
import json
import math
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms'
OUT = ROOT / 'Assets/_Project/Resources/Courtyard'
OUT.mkdir(parents=True, exist_ok=True)
source = Image.open(ART / 'entrance_harbor.png').convert('RGBA')
# Restore local contrast without inventing pixels or moving authored landmarks.
rgb = ImageEnhance.Contrast(source.convert('RGB')).enhance(1.10)
rgb = ImageEnhance.Color(rgb).enhance(1.06)
crisp = rgb.filter(ImageFilter.UnsharpMask(radius=1.0, percent=105, threshold=3)).convert('RGBA')
crisp.putalpha(source.getchannel('A'))
crisp.save(OUT / 'ground.png')

occluders = []
def cutout(name, polygon, foot_y, fixed=False):
    mask = Image.new('L', source.size)
    ImageDraw.Draw(mask).polygon(polygon, fill=255)
    layer = crisp.copy()
    layer.putalpha(mask)
    box = mask.getbbox()
    layer.crop(box).save(OUT / f'{name}.png')
    occluders.append(dict(asset=name, pixel=[(box[0]+box[2])/2, (box[1]+box[3])/2], footY=foot_y, fixed=fixed))

# Trace the two near walls, leaving the entrance staircase and playable floor clear.
cutout('front_west', [(145,479),(178,472),(203,492),(238,508),(270,528),(284,547),(318,560),(353,583),(395,607),(430,626),(473,651),(511,674),(549,693),(587,713),(620,734),(620,722),(644,711),(665,724),(669,758),(665,797),(646,820),(585,820),(534,788),(448,754),(377,711),(316,679),(270,659),(216,628),(173,607),(145,582)], 757, True)
cutout('front_east', [(666,750),(716,722),(759,698),(794,674),(795,584),(811,570),(831,580),(835,660),(847,655),(839,692),(807,717),(790,758),(766,789),(705,820),(654,820)], 750, True)
cutout('front_east_outer', [(917,565),(938,551),(958,565),(957,583),(994,562),(1020,546),(1022,523),(1048,502),(1081,489),(1113,469),(1120,454),(1143,442),(1165,453),(1190,461),(1190,533),(1171,568),(1135,590),(1086,618),(1043,641),(1004,670),(990,703),(964,720),(938,726),(917,714),(918,635)], 610, True)
cutout('west_cargo', [(208,442),(214,434),(254,412),(291,432),(291,473),(250,495),(209,474)], 480)
cutout('east_cargo', [(1026,476),(1069,452),(1099,470),(1100,499),(1060,521),(1027,503)], 505)
cutout('west_statue', [(502,282),(505,259),(519,253),(519,226),(513,221),(516,213),(531,213),(539,224),(540,255),(551,263),(555,279),(552,291),(530,305),(503,291)], 293)
cutout('back_gate_pier', [(934,380),(932,273),(945,247),(960,239),(980,255),(982,287),(977,411),(956,429),(930,413)], 417)

# Pixel sprites use the project palette and binary alpha. Lamps never strobe.
for frame in range(4):
    im = Image.new('RGBA', (16, 24))
    d = ImageDraw.Draw(im)
    shift = [0,1,0,-1][frame]
    d.polygon([(8+shift,2),(12,11),(11,18),(5,19),(3,13),(6,7)], fill='#E8933C')
    d.polygon([(8,9),(10,14),(9,19),(6,19),(5,15)], fill='#F2C879')
    d.rectangle((7,15,8,18), fill='#D9D2C0')
    im.save(OUT / f'flame_{frame}.png')
for frame in range(6):
    im = Image.new('RGBA', (96, 40))
    d = ImageDraw.Draw(im)
    inset = 4 + frame*3
    d.arc((inset,5,95-inset,34), 12, 145, fill='#4A6070', width=1)
    d.arc((inset+9,10,86-inset,29), 190, 335, fill='#3E6B5E', width=1)
    d.line([(25+frame,21),(41+frame,21)], fill='#C9A86A', width=1)
    im.save(OUT / f'ripple_{frame}.png')

im = Image.new('RGBA', (64,32)); d=ImageDraw.Draw(im)
d.ellipse((2,2,61,29), fill=(14,20,32,110)); im.save(OUT/'shadow.png')
im=Image.new('RGBA',(64,64)); d=ImageDraw.Draw(im)
for radius, alpha in [(30,8),(24,12),(17,18),(10,28)]:
    d.ellipse((32-radius,32-radius,32+radius,32+radius),fill=(242,200,121,alpha))
im.save(OUT/'lamp_pool.png')
im=Image.new('RGBA',(64,32));d=ImageDraw.Draw(im)
d.ellipse((3,4,60,27),outline='#C9A86A',width=2)
d.line([(24,16),(32,8),(40,16)],fill='#F2C879',width=2)
d.line([(32,8),(32,23)],fill='#F2C879',width=2)
im.save(OUT/'exit.png')
im=Image.new('RGBA',(48,48));d=ImageDraw.Draw(im)
d.polygon([(24,4),(40,24),(24,44),(8,24)],outline='#C9A86A',width=2)
d.line([(18,18),(30,18),(18,30),(30,30)],fill='#F2C879',width=2)
d.line([(18,18),(18,30)],fill='#F2C879',width=2)
im.save(OUT/'interact.png')

layout=dict(occluders=occluders,
    lamps=[[315,501],[491,630],[644,763],[812,632],[951,550],[958,363],[1118,527],[836,230],[799,259]],
    water=[[105,369],[337,136],[959,165],[1209,589],[383,777],[709,324],[798,387],[641,494],[892,498]])
# JsonUtility uses objects instead of nested primitive arrays.
layout['lamps']=[dict(x=x,y=y) for x,y in layout['lamps']]
layout['water']=[dict(x=x,y=y) for x,y in layout['water']]
(OUT/'layout.json').write_text(json.dumps(layout,indent=2),encoding='utf-8')
for name, filename, size, count in [('slash','fx_cane_slash.png',128,8),('impact','fx_impact.png',64,6),('skill','fx_brass_breaker.png',160,8)]:
    sheet=Image.open(ROOT/'Assets/_Project/Art/CombatEffects'/filename).convert('RGBA')
    # Strengthen thin authored strokes; keep the original poses and frame timing.
    for index in range(count):
        cell=sheet.crop((index*size,0,(index+1)*size,size))
        alpha=cell.getchannel('A')
        outline=alpha.filter(ImageFilter.MaxFilter(5))
        brass=alpha.filter(ImageFilter.MaxFilter(3))
        strong=Image.new('RGBA',cell.size,(14,20,32,255));strong.putalpha(outline)
        fill=Image.new('RGBA',cell.size,(242,200,121,255));fill.putalpha(brass)
        strong=Image.alpha_composite(strong,fill)
        strong=Image.alpha_composite(strong,cell)
        strong.save(OUT/f'{name}_{index}.png')
print(f'Generated courtyard overlays: {len(occluders)} occluders, 9 lamps, 9 water patches.')
