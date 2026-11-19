"""Replace invented cravat/waistcoat with actual legacy torso pixels. Shen Hanyang."""
from pathlib import Path
import hashlib,json
from PIL import Image,ImageDraw,ImageFont
here=Path(__file__).resolve().parent;root=here.parents[5]
folder=here/'results/direction-se/attempt-2'
original=Image.open(here/'references/legacy-walk_f-frame-0.png').convert('RGBA')
candidate=Image.open(folder/'standing-sprite.png').convert('RGBA');fixed=candidate.copy()
source=(119,64,132,101);destination=(139,58)
piece=original.crop(source).resize((10,41),Image.Resampling.NEAREST)
layer=Image.new('RGBA',fixed.size);layer.alpha_composite(piece,destination)
mask=Image.new('L',fixed.size);ImageDraw.Draw(mask).polygon([(140,58),(146,58),(148,64),(148,98),(139,98),(139,64)],fill=255)
fixed.paste(layer,(0,0),mask)
fixed.save(folder/'standing-sprite-corrected.png')
box=fixed.getbbox();piece=fixed.crop(box).resize(((box[2]-box[0])*4,(box[3]-box[1])*4),Image.Resampling.NEAREST)
plate=Image.new('RGB',(768,768),'white');plate.paste(piece,((768-piece.width)//2,650-piece.height),piece);plate.save(folder/'video-reference-corrected-white.png')
comparison=Image.new('RGB',(1050,410),(24,34,43));draw=ImageDraw.Draw(comparison);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',20)
for i,(name,im) in enumerate([('真正旧主角',original),('右下生成原图',candidate),('原围巾和内搭局部修回',fixed)]):
    crop=im.crop(im.getbbox());crop=crop.resize((round(crop.width*232/crop.height),232),Image.Resampling.NEAREST)
    comparison.paste(crop,(350*i+(350-crop.width)//2,80),crop);draw.text((350*i+10,15),name,font=font,fill='white')
comparison.save(root/'docs/evidence/current/movement-identity-correction-2026-11-09/direction-se-attempt-2-local-correction.png')
record={'author':'Shen Hanyang','source':'references/legacy-walk_f-frame-0.png','sourceRectangle':source,'destination':destination,'nearestResampledSize':[10,41],'maskPolygon':[(140,58),(146,58),(148,64),(148,98),(139,98),(139,64)],'method':'Localized actual legacy scarf and horizontal dark torso pixels; no mirror, no full-character redraw','productionIntegrated':False,'referenceSha256':hashlib.sha256((folder/'video-reference-corrected-white.png').read_bytes()).hexdigest()}
(folder/'local-correction.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(json.dumps(record))
