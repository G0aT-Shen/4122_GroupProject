"""Deterministic silhouette blockout from the eight existing drawings.

This is a visual hull, not an anatomical reconstruction. It is retained as a
reference for manual sculpting, and is never treated as a production rig.
"""
from pathlib import Path
import json,sys,math
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
import cv2
OUT=ROOT/'Temp/WebbedBlender/silhouette-study';OUT.mkdir(parents=True,exist_ok=True)
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15/textures'
ANGLES={'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}

def main():
    masks={d:np.array(Image.open(SOURCE/f'reference_{d}.png'))[:,:,3]>128 for d in ANGLES}
    sdfs={d:cv2.distanceTransform(m.astype('uint8'),cv2.DIST_L2,5)-cv2.distanceTransform((~m).astype('uint8'),cv2.DIST_L2,5) for d,m in masks.items()}
    step=.75;xs=np.arange(-50,51,step);ys=np.arange(-52,53,step);zs=np.arange(-20,109,step)
    X,Y,Z=np.meshgrid(xs,ys,zs,indexing='ij');flat=np.stack([X.ravel(),Y.ravel(),Z.ravel()],1)
    records=[]
    for elev in ([float(sys.argv[1])] if len(sys.argv)>1 else [0,10,20,25,30,35]):
        s,c=math.sin(math.radians(elev)),math.cos(math.radians(elev));distance=np.full(len(flat),100.,np.float32)
        for d,deg in ANGLES.items():
            a=math.radians(deg);u=128+flat[:,0]*math.cos(a)-flat[:,1]*math.sin(a)
            v=208-s*(flat[:,0]*math.sin(a)+flat[:,1]*math.cos(a))-c*flat[:,2]
            sample=cv2.remap(sdfs[d],u.astype('float32').reshape(-1,1),v.astype('float32').reshape(-1,1),cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=-100).ravel() if len(u)<32767 else None
            # remap dimensions are limited to signed short; direct interpolation
            # is equivalent here and keeps the high-resolution voxel grid.
            ix=np.floor(u).astype(int);iy=np.floor(v).astype(int);tx=u-ix;ty=v-iy
            ix=np.clip(ix,0,254);iy=np.clip(iy,0,254);im=sdfs[d]
            sample=im[iy,ix]*(1-tx)*(1-ty)+im[iy,ix+1]*tx*(1-ty)+im[iy+1,ix]*(1-tx)*ty+im[iy+1,ix+1]*tx*ty
            distance=np.minimum(distance,sample)
        occ=(distance>=-1.75).reshape(X.shape)
        tag=f'{elev:g}'
        np.savez_compressed(OUT/f'hull-{tag}.npz',occupancy=occ,xs=xs,ys=ys,zs=zs,step=step)
        # Evaluate the blockout itself against ALL eight source silhouettes.
        points=flat[occ.ravel()];scores={};can=Image.new('RGB',(8*128,128),'#26333e')
        for j,(d,deg) in enumerate(ANGLES.items()):
            a=math.radians(deg);u=np.rint(128+points[:,0]*math.cos(a)-points[:,1]*math.sin(a)).astype(int)
            v=np.rint(208-s*(points[:,0]*math.sin(a)+points[:,1]*math.cos(a))-c*points[:,2]).astype(int)
            pred=np.zeros((256,256),np.uint8);valid=(u>=0)&(u<256)&(v>=0)&(v<256);pred[v[valid],u[valid]]=1
            pred=cv2.morphologyEx(pred,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8))>0
            ref=masks[d];scores[d]=float((pred&ref).sum()/(pred|ref).sum())
            img=np.zeros((256,256,3),np.uint8);img[:]=[38,51,62];img[ref]=[82,146,128];img[pred]=[172,166,151];img[ref&pred]=[190,210,204]
            can.paste(Image.fromarray(img).crop((64,96,192,224)),(j*128,0))
        can.save(OUT/f'compare-{tag}.png');records.append(dict(elevation=elev,meanIoU=sum(scores.values())/8,views=scores,occupied=int(occ.sum())))
    (OUT/'scores.json').write_text(json.dumps(records,indent=2)+'\n');print(json.dumps(records,indent=2))
if __name__=='__main__':main()
