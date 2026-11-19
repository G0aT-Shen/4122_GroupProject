"""Copy local material patches from existing art into a stable UV atlas.

No full-character projection, generated image, or per-frame image warping.
"""
from pathlib import Path
import json,hashlib
import numpy as np
from PIL import Image,ImageFilter
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15/textures'
PATCHES={
 'head':('s',(121,132,135,147)),
 'back':('n',(112,144,124,160)),
 'arm':('s',(94,171,99,181)),
 'haunch':('e',(104,168,113,179)),
 'palm':('s',(98,191,107,197)),
 'belly':('s',(125,164,130,168)),
 'cloth':('n',(120,171,136,184)),
 'gill':('e',(143,153,149,157)),
}
BASES={'head':(83,111,103),'back':(69,96,101),'arm':(70,98,95),'haunch':(79,107,109),'palm':(140,139,130),'belly':(147,142,127),'cloth':(43,52,75),'gill':(130,119,112)}
def main():
    atlas=Image.new('RGBA',(256,128));records={}
    for i,(name,(d,box)) in enumerate(PATCHES.items()):
        source=Image.open(OUT/f'reference_{d}.png').convert('RGBA');a=np.array(source.crop(box));valid=(a[:,:,3]>0)&(a[:,:,:3].mean(2)>(18 if name=='cloth' else 45))
        ys,xs=np.where(valid)
        for y,x in zip(*np.where(~valid)):
            near=np.argmin((ys-y)**2+(xs-x)**2);a[y,x]=a[ys[near],xs[near]]
        # Remove broad baked lighting while keeping the actual 1-3 pixel
        # material clusters. The 3D light handles surface form.
        low=np.array(Image.fromarray(a).filter(ImageFilter.GaussianBlur(2.0))).astype(float)
        mean=a[:,:,:3].mean((0,1));base=np.array(BASES[name])
        a[:,:,:3]=np.clip(base+(a[:,:,:3].astype(float)-low[:,:,:3])*.55+(low[:,:,:3]-mean)*.35,0,255).astype('uint8')
        a[:,:,3]=255;patch=Image.fromarray(a);tile=Image.new('RGBA',(64,64))
        for yy in range(0,64,patch.height):
            for xx in range(0,64,patch.width):
                q=patch.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if (xx//patch.width)%2 else patch
                if (yy//patch.height)%2:q=q.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
                tile.paste(q,(xx,yy))
        at=(i%4*64,i//4*64);atlas.paste(tile,at)
        records[name]=dict(reference=d,crop=list(box),atlasBox=[*at,at[0]+64,at[1]+64],meanRGB=np.array(tile)[:,:,:3].mean((0,1)).tolist())
    atlas.save(OUT/'webbed_material_atlas.png')
    (OUT/'atlas-provenance.json').write_text(json.dumps(dict(method='Existing material patches, nearest valid-pixel fill, source-palette value calibration, reduced microcontrast and mirrored repetition; no full-character projection or generative model',paletteRoleBases=BASES,texelScale='approximately one source pixel per native world pixel',patches=records,atlasSHA256=hashlib.sha256((OUT/'webbed_material_atlas.png').read_bytes()).hexdigest()),indent=2)+'\n')
    print(records)
if __name__=='__main__':main()
