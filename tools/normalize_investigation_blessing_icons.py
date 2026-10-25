"""Normalize generated icon canvases without repainting the artwork."""
import json, shutil
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/investigation_blessing_icons_2026_10_24'
OUTPUT = SOURCE / 'icons'

def main():
    manifest = json.loads((SOURCE / 'manifest.json').read_text(encoding='utf-8'))
    names = {}
    for item in json.loads((ROOT / 'Assets/_Project/Resources/Narrative/catalog.json').read_text(encoding='utf-8-sig'))['archives']:
        names[item['id']] = item['title']
    for item in json.loads((ROOT / 'Assets/_Project/Resources/Week3Blessings.json').read_text(encoding='utf-8-sig'))['blessings']:
        names[item['id']] = item['name']
    names.update(deity_sun='燧日 · 神徽', deity_night='缄夜 · 神徽', deity_maw='噬渊 · 神徽')
    records = []
    for item in manifest['assets']:
        if not item.get('source'): continue
        item['name'] = names.get(item['id'], item['id'])
        original = Path(item['source'])
        saved = SOURCE / 'originals' / (item['id'] + '.png')
        saved.parent.mkdir(parents=True, exist_ok=True)
        if original.resolve() != saved.resolve(): shutil.copy2(original, saved)
        im = Image.open(saved).convert('RGBA')
        alpha = im.getchannel('A')
        bounds = alpha.point(lambda a: 255 if a > 12 else 0).getbbox()
        if not bounds or alpha.getextrema()[0] != 0: raise ValueError(f'Unusable alpha: {original}')
        icon = im.crop(bounds)
        icon.thumbnail((436, 436), Image.Resampling.LANCZOS)
        canvas = Image.new('RGBA', (512,512))
        canvas.alpha_composite(icon, ((512-icon.width)//2, (512-icon.height)//2))
        dest = OUTPUT / item['category'] / (item['id'] + '.png')
        dest.parent.mkdir(parents=True, exist_ok=True)
        canvas.save(dest)
        item['original'] = str(saved.relative_to(ROOT)).replace('\\','/')
        item['output'] = str(dest.relative_to(ROOT)).replace('\\','/')
        records.append({'id':item['id'], 'size':list(canvas.size), 'source_size':list(im.size), 'alpha_extrema':list(alpha.getextrema()), 'bounds':list(bounds)})
    qa = {'count':len(records), 'assets':records}
    (SOURCE / 'raster-qa.json').write_text(json.dumps(qa,ensure_ascii=False,indent=2),encoding='utf-8')
    (SOURCE / 'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    preview(manifest)
    mechanism = SOURCE / 'mechanism-manifest.json'
    if mechanism.exists():
        assembly = json.loads(mechanism.read_text(encoding='utf-8'))
        original = SOURCE / 'originals/mechanism-parts.png'
        shutil.copy2(assembly['source'], original)
        sheet = Image.open(original).convert('RGBA')
        for i, name in enumerate(['frame','door','plate','weight','pin','chain']):
            w,h = sheet.width//3,sheet.height//2
            part = sheet.crop(((i%3)*w,(i//3)*h,(i%3+1)*w,(i//3+1)*h))
            bounds = part.getchannel('A').point(lambda a:255 if a>12 else 0).getbbox()
            if not bounds: raise ValueError('Missing mechanism part ' + name)
            part = part.crop(bounds)
            part.thumbnail((436,436),Image.Resampling.LANCZOS)
            dest = OUTPUT / 'mechanism' / (name+'.png')
            dest.parent.mkdir(parents=True,exist_ok=True)
            part.save(dest)
    print(json.dumps({'count':len(records),'preview':str(SOURCE / 'contact-sheet.png')}))

def preview(manifest):
    items = sorted([a for a in manifest['assets'] if a.get('output')], key=lambda a: ({'clues':0,'deities':1,'blessings':2}.get(a['category'],3),a['id']))
    cellw, cellh, columns = 210, 188, 7
    sheet = Image.new('RGB',(cellw*columns, cellh*((len(items)+columns-1)//columns)), '#101925')
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)
    for n,item in enumerate(items):
        x,y=(n%columns)*cellw,(n//columns)*cellh
        icon=Image.open(ROOT / item['output']).convert('RGBA')
        thumb=icon.resize((114,114),Image.Resampling.LANCZOS)
        sheet.paste(thumb,(x+14,y+8),thumb)
        small=icon.resize((54,54),Image.Resampling.LANCZOS)
        sheet.paste(small,(x+142,y+43),small)
        draw.text((x+10,y+126),item.get('name',item['id']),font=font,fill='#e0d6c0')
        draw.text((x+10,y+151),item['id'],fill='#8596a5')
    sheet.save(SOURCE / 'contact-sheet.png')

if __name__=='__main__': main()
