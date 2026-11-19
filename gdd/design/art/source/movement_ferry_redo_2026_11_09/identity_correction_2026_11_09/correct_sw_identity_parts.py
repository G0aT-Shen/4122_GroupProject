"""Restore real legacy prop and compact mechanical hand in the SW trial. Shen Hanyang.

Only a standing reference is edited here. No generated animation or runtime asset is changed.
All inserted character/weapon pixels come from the actual legacy sprite, without mirroring.
"""
from pathlib import Path
import hashlib,json
from PIL import Image,ImageDraw,ImageFont

here=Path(__file__).resolve().parent
root=here.parents[5]
folder=here/'results/direction-sw/attempt-3'
legacy=Image.open(here/'references/legacy-walk_f-frame-0.png').convert('RGBA')
candidate=Image.open(folder/'standing-sprite.png').convert('RGBA')
fixed=candidate.copy()

# Keep the existing natural hand as a foreground layer over the restored rigid prop.
grip=candidate.crop((85,81,101,92))
clear=Image.new('L',fixed.size)
draw=ImageDraw.Draw(clear)
draw.polygon([(75,36),(94,36),(94,58),(98,80),(96,82),(90,82),(85,71),(75,70)],fill=255)
draw.rectangle((88,92,99,119),fill=255)
fixed.paste((0,0,0,0),(0,0),clear)
prop=Image.new('RGBA',legacy.size)
for rectangle in ((90,34,105,63),(98,63,103,104),(95,103,105,117)):
    prop.paste(legacy.crop(rectangle),rectangle[:2])
# Original natural hand is excluded from the prop mask, retaining the new grip pose.
prop.paste((0,0,0,0),(90,83,106,95))
# The lower source rectangle also touches a separate coat-edge pixel; only the
# connected staff silhouette belongs in this layer.
prop.paste((0,0,0,0),(103,104,105,117))
fixed.alpha_composite(prop,(-10,-3))
fixed.alpha_composite(grip,(85,81))

# Cover the opened fingers with pixels from the adjacent same-coat area, then insert
# the real old forearm/cuff/fist. This keeps the compact hand design rather than a claw.
coat=fixed.crop((114,90,133,107))
fixed.paste(coat,(129,93))
forearm=legacy.crop((140,82,154,110))
fixed.alpha_composite(forearm,(136,80))
fixed.save(folder/'standing-sprite-corrected.png')

box=fixed.getbbox()
piece=fixed.crop(box)
piece=piece.resize((piece.width*4,piece.height*4),Image.Resampling.NEAREST)
plate=Image.new('RGB',(768,768),'white')
plate.paste(piece,((768-piece.width)//2,650-piece.height),piece)
plate.save(folder/'video-reference-corrected-white.png')
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',20)
compare=Image.new('RGB',(1050,410),(24,34,43));d=ImageDraw.Draw(compare)
for i,(label,sprite) in enumerate((('真正旧主角',legacy),('GPT原始定帧',candidate),('原像素修正手和杖',fixed))):
    crop=sprite.crop(sprite.getbbox())
    crop=crop.resize((round(crop.width*232/crop.height),232),Image.Resampling.NEAREST)
    compare.paste(crop,(i*350+(350-crop.width)//2,80),crop)
    d.text((i*350+10,15),label,font=font,fill='white')
ev=root/'docs/evidence/current/movement-identity-correction-2026-11-09'
compare.save(ev/'direction-sw-attempt-3-local-correction.png')
record={'author':'Shen Hanyang','sourceLegacy':'references/legacy-walk_f-frame-0.png',
        'legacySha256':hashlib.sha256((here/'references/legacy-walk_f-frame-0.png').read_bytes()).hexdigest(),
        'method':'Deterministic local pixel transfer; no mirror or character redraw',
        'propSourceRectangles':[[90,34,105,63],[98,63,103,104],[95,103,105,117]],'propTranslation':[-10,-3],
        'preservedGrip':[85,81,101,92],
        'coatFillSource':[114,90,133,107],'coatFillDestination':[129,93],
        'forearmSource':[140,82,154,110],'forearmDestination':[136,80],
        'standingFrameSha256':hashlib.sha256((folder/'standing-sprite-corrected.png').read_bytes()).hexdigest(),
        'referenceSha256':hashlib.sha256((folder/'video-reference-corrected-white.png').read_bytes()).hexdigest(),
        'status':'local_correction_pending_visual_review','productionIntegrated':False}
(folder/'local-correction.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(record))
