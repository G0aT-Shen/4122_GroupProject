from pathlib import Path
from PIL import Image
import base64
import json
import re

OUT = Path(__file__).resolve().parent
FRAGMENT = Path(r'C:\Users\Lenovo\.codex\visualizations\2026\10\20\01a15803-8e4f-7201-8913-c92cbf15737a\maw-blessing-canvas.html')
source = FRAGMENT.read_text(encoding='utf-8')

def replace_once(old, new):
    global source
    if new and new in source:
        return
    if old in source:
        source = source.replace(old, new, 1)
    elif new not in source:
        raise RuntimeError('Missing source segment: ' + old[:80])

replace_once("if(mode==='dialogue')height=mobile?780:760;", "if(mode==='gallery'){let ph=Math.min((width<600?width-48:(width-72)/3)*1.5,610);height=width<600?94+3*(ph+160):ph+270;}if(mode==='dialogue')height=mobile?780:760;")
replace_once("text('深 渊 之 神',bx,by-69", "box(bx,by-90,Math.min(bw,240),90,'#101722',P.line);text('深 渊 之 神',bx+18,by-69")
replace_once("text(known?'噬渊':'？？？',bx,by-42", "text(known?'噬渊':'？？？',bx+18,by-42")
replace_once("mobile?11:12,P.dim", "12,P.dim")
replace_once("if(mode==='dialogue')known=false;", "")
replace_once("e.key==='Enter'&&!e.target.closest('button')", "e.key==='Enter'&&(!e.target.closest('button')||e.target.dataset.hit?.startsWith('card'))")
replace_once("['dialogue','choice','closed','accepted'].includes(s.mode)", "['gallery','dialogue','choice','closed','accepted'].includes(s.mode)")
replace_once("portraitLoaded:!!portrait,plateLoaded:!!plate", "portraitLoaded:!!portrait,sunLoaded:!!sunPortrait,nightLoaded:!!nightPortrait,plateLoaded:!!plate")
replace_once("canvas.setAttribute('aria-label',mode==='choice'?", "canvas.setAttribute('aria-label',mode==='gallery'?'雾港三神立绘：燧日以光遮面、缄夜以布遮面、噬渊以暗遮面。':mode==='choice'?")
replace_once("94+i*(ph+134)", "94+i*(ph+160)")
replace_once("box(bx,by-90", "box(mobile?bx:bx+Math.min(150,Math.max(0,bw-240)),by-90")
replace_once("text('深 渊 之 神',bx+18", "text('深 渊 之 神',bx+(mobile?18:Math.min(150,Math.max(0,bw-240))+18)")
replace_once("text(known?'噬渊':'？？？',bx+18", "text(known?'噬渊':'？？？',bx+(mobile?18:Math.min(150,Math.max(0,bw-240))+18)")
replace_once("y+2,11,P.gold", "y+2,12,P.gold")
replace_once("y+15,11,P.gold", "y+15,12,P.gold")
replace_once("y+80,11,P.dim", "y+80,12,P.dim")
replace_once("cx,782,11,P.dim", "cx,782,12,P.dim")
replace_once("width-margin,782,11,P.dim", "width-margin,782,12,P.dim")

manifest = []
for short, filename, name in [
    ('sun', 'sun-portrait-v1.png', '燧日'),
    ('night', 'night-portrait-v2.png', '缄夜'),
    ('maw', 'maw-portrait-v2.png', '噬渊'),
]:
    original = Image.open(OUT / filename)
    preview = original.copy()
    preview.thumbnail((640, 960))
    preview.save(OUT / (short + '-preview.webp'), quality=90, method=6)
    manifest.append({'deity': name, 'original': filename, 'dimensions': list(original.size),
        'mode': original.mode, 'alpha_range': original.getextrema()[-1] if original.mode == 'RGBA' else None,
        'prompt': short + '-prompt.txt', 'generation': 'built-in image_gen',
        'status': 'user approved 2026-10-20' if short == 'night' else 'art review candidate',
        'revision_prompt': 'night-feminine-edit-prompt.txt' if short == 'night' else 'maw-transparency-edit-prompt.txt' if short == 'maw' else None})
    if short != 'maw':
        marker = '__' + short.upper() + '_DATA__'
        new_line = " load('" + marker + "',im=>" + short + 'Portrait=im);'
        if new_line not in source and ('im=>' + short + 'Portrait=im)') not in source:
            source = source.replace(' if(globalThis.Tweak){', new_line + '\n if(globalThis.Tweak){')
        data = 'data:image/webp;base64,' + base64.b64encode((OUT / (short + '-preview.webp')).read_bytes()).decode()
        source = source.replace(marker, data)
        source = re.sub(r" load\('data:image/webp;base64,[^']+',im=>" + short + r"Portrait=im\);", " load('" + data + "',im=>" + short + 'Portrait=im);', source)

FRAGMENT.write_text(source, encoding='utf-8')
(OUT / 'canvas-source.html').write_text(source, encoding='utf-8')
(OUT / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({'fragment_bytes': FRAGMENT.stat().st_size, 'assets': manifest}, ensure_ascii=False))
