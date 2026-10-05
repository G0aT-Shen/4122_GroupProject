"""Normalize the image-generated tide-hook views after LibreSprite alpha cleanup.

Only deterministic crop, nearest resampling and palette normalization happen here.
The generated art and the LibreSprite native source remain available for manual edits.
"""
from pathlib import Path
import json
import numpy as np
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'gdd/design/art/source/weapon_tidehook'

def build():
    image=Image.open(SOURCE/'weapon_sheet.png').convert('RGBA')
    assert image.size==(1536,1024)
    assert set(np.unique(np.array(image)[:,:,3]))=={0,255}
    results={}
    for row,state in enumerate(('folded','deployed')):
        for col,direction in enumerate(('f','b','s')):
            cell=image.crop((col*512,row*512,(col+1)*512,(row+1)*512))
            bbox=cell.getbbox();assert bbox
            cut=cell.crop(bbox)
            scale=80/cut.height
            resized=cut.resize((round(cut.width*scale),80),Image.Resampling.NEAREST)
            # Align the straight shaft, rather than the asymmetrical hook's bounding box.
            alpha=np.array(resized)[:,:,3]
            yy,xx=np.where(alpha[36:47]>0)
            shaft=int(round(float(np.median(xx))))
            normalized=Image.new('RGBA',(64,96))
            normalized.alpha_composite(resized,(32-shaft,8))
            normalized.save(SOURCE/f'{state}_{direction}.png')
            results[f'{state}_{direction}']=dict(nativeBBox=bbox,canvas=[64,96],shaftX=32,grip=[32,64],height=80)
    # One shared palette, with a dedicated brass highlight and no dithering.
    files=[SOURCE/(key+'.png') for key in results]
    colors=np.concatenate([np.array(Image.open(f))[:,:,:3][np.array(Image.open(f))[:,:,3]>0] for f in files])
    palette=Image.fromarray(colors.reshape(1,-1,3)).quantize(colors=32,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
    for f in files:
        im=Image.open(f).convert('RGBA')
        rgb=im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA');rgb.putalpha(im.getchannel('A'))
        a=np.array(rgb);a[a[:,:,3]==0]=0;Image.fromarray(a).save(f)
    (SOURCE/'manifest.json').write_text(json.dumps(dict(weapon='brass_mechanical_tide_hook',source='generated/weapon_sheet.png',alphaCleanup='LibreSprite native alpha >=180; resulting alpha 0/255',views=results),indent=2),encoding='utf8')
    preview=Image.new('RGB',(768,820),(222,221,210));draw=ImageDraw.Draw(preview)
    for i,f in enumerate(files):
        im=Image.open(f).resize((256,384),Image.Resampling.NEAREST)
        x=(i%3)*256;y=(i//3)*410
        draw.text((x+8,y+6),f.stem,fill=(37,44,49));preview.paste(im,(x,y+24),im)
    preview.save(SOURCE/'weapon_review.png')
    print(json.dumps(dict(weaponViews=6,palette=32,canvas=[64,96],grip=[32,64])))

if __name__=='__main__':build()
