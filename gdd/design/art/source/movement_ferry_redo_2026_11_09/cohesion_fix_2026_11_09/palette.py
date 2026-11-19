"""One temporally fixed material colour transform per clip. Shen Hanyang."""
import numpy as np
from PIL import Image
Y=np.array([.2126,.7152,.0722])
def material_pixels(images, kind):
    values=[]
    for im in images:
        a=np.array(im);v=a[:,:,:3].astype(float);l=v@Y;ch=v.max(2)-v.min(2)
        if kind=='cloth': m=(a[:,:,3]>128)&(v[:,:,2]>=v[:,:,0]-3)&(ch<52)&(l>18)&(l<160)
        else: m=(a[:,:,3]>128)&(v[:,:,0]>v[:,:,2]+2)&(v[:,:,0]>v[:,:,1]+.5)&(l>25)&(l<205)
        values.append(v[m])
    return np.concatenate(values)
def fit(images, targets):
    spec={}
    for kind in ('cloth','warm'):
        src=material_pixels(images,kind);dst=material_pixels(targets,kind)
        q=np.array([.02,.1,.25,.5,.75,.9,.98])
        sl=src@Y;dl=dst@Y;sq=np.quantile(sl,q);dq=np.quantile(dl,q)
        # Robust, bounded RGB corrections conditioned on luminance. Fixed across every frame.
        delta=[]
        for i in range(len(q)):
            s=src[np.abs(sl-sq[i])<=max(4,sq[i]*.07)];d=dst[np.abs(dl-dq[i])<=max(4,dq[i]*.07)]
            correction=np.median(d,axis=0)-np.median(s,axis=0)
            delta.append(np.clip(correction,-20,25).tolist())
        spec[kind]=dict(luma=[0]+sq.tolist()+[255],rgbDelta=[[0,0,0]]+delta+[[0,0,0]])
    return spec
def apply(im,spec):
    a=np.array(im);v=a[:,:,:3].astype(float);l=v@Y
    # Smooth material blending avoids hard classification seams and leaves skin/metal distinct.
    cool=np.clip((v[:,:,2]-v[:,:,0]+3)/10,0,1)
    warm=1-cool
    result=v.copy()
    for kind,weight in [('cloth',cool),('warm',warm)]:
        sp=spec[kind];delta=np.stack([np.interp(l,sp['luma'],np.array(sp['rgbDelta'])[:,c]) for c in range(3)],axis=2)
        result+=delta*weight[:,:,None]
    a[:,:,:3]=np.clip(np.rint(result),0,255).astype('uint8');a[a[:,:,3]==0,:3]=0
    return Image.fromarray(a)
