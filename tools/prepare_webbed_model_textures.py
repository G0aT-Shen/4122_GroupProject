"""Projectable texture sources extracted from the existing eight-view artwork."""
import hashlib,json,sys
from pathlib import Path
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
import cv2
OUT=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15/textures'
SRC=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09/originals/webbed_juvenile_eight_views.png'
def main():
    OUT.mkdir(parents=True,exist_ok=True);im=Image.open(SRC).convert('RGBA');info={}
    for i,d in enumerate(['s','sw','w','nw','n','ne','e','se']):
        x0=round(i%4*im.width/4);x1=round((i%4+1)*im.width/4);y0=i//4*496
        a=np.array(im.crop((x0,y0,x1,y0+496)));alpha=(a[:,:,3]>=192).astype('uint8')
        n,labels,stats,_=cv2.connectedComponentsWithStats(alpha,8)
        mask=np.isin(labels,[k for k in range(1,n) if stats[k,4]>=12]);a[:,:,3]=mask*255
        seed=Image.fromarray(a);box=seed.getbbox();cut=seed.crop(box);cut=cut.resize((round(cut.width*.25),round(cut.height*.25)),Image.Resampling.NEAREST)
        target=Image.new('RGBA',(256,256));target.alpha_composite(cut,(128-cut.width//2,208-cut.height));target.save(OUT/f'reference_{d}.png')
        a=np.array(target);valid=cv2.erode((a[:,:,3]>0).astype('uint8'),np.ones((3,3),np.uint8))>0
        valid&=a[:,:,:3].mean(2)>22
        dist,labels=cv2.distanceTransformWithLabels((~valid).astype('uint8'),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
        colors=a[valid,:3];filled=a.copy();filled[~valid,:3]=colors[np.maximum(0,labels[~valid]-1)];filled[:,:,3]=255
        Image.fromarray(filled).save(OUT/f'projected_{d}.png')
        info[d]={'seedBBox':list(target.getbbox()),'sourceCell':[x0,y0,x1,y0+496]}
    (OUT/'provenance.json').write_text(json.dumps(dict(source=SRC.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(SRC.read_bytes()).hexdigest(),scale=.25,root=[128,208],method='existing source pixels with nearest interior extrapolation outside silhouette for UV projection; no generated textures',views=info),indent=2)+'\n',encoding='utf-8')
    print('Prepared eight source-pixel textures for manual 3D mesh projection.')
if __name__=='__main__':main()
