"""Conservative fixed colour-bin LUT experiment; no per-frame geometric masks.

Author: Shen Hanyang. This helper only reads input pixels; its caller chooses
where to save. The LUT is learned once from manually reviewed standing ROIs.
Cloth-overlapping bins are protected. Colour-only mapping cannot guarantee
semantic identity when metal and cloth share the same RGB bin.
"""
import numpy as np
from PIL import Image

Y=np.array([.2126,.7152,.0722])
BIN=8


def ids(rgb):
    q=rgb.astype(np.int32)//BIN
    return q[...,0]*1024+q[...,1]*32+q[...,2]


def pixels(images,rects):
    result=[]
    for im in images:
        a=np.array(im)
        for x0,y0,x1,y1 in rects:
            p=a[y0:y1,x0:x1]
            result.append(p[:,:,:3][p[:,:,3]>128])
    return np.concatenate(result).astype(float) if result else np.empty((0,3),float)


def make_lut(images,metal_rects,cloth_rects,target,target_rects):
    metal=pixels(images,metal_rects);cloth=pixels(images,cloth_rects)
    # Include only near-gray neutral/warm metal samples; dark outlines stay intact.
    ml=metal@Y;mc=metal.max(1)-metal.min(1)
    m=(ml>48)&(ml<195)&(mc<65)&(metal[:,0]>=metal[:,2]+1)&(metal[:,0]>=metal[:,1]-2)
    metal=metal[m]
    targetp=pixels([target],target_rects);tl=targetp@Y
    tm=(targetp[:,0]>targetp[:,2]+12)&(targetp[:,0]>targetp[:,1]+2)&(tl>35)&(tl<205)
    targetp=targetp[tm];tl=targetp@Y
    metalids=ids(metal);clothids=ids(cloth)
    allbins,counts=np.unique(metalids,return_counts=True)
    protected=set(clothids.tolist());eligible=[int(k) for k,c in zip(allbins,counts) if c>=2 and int(k) not in protected]
    overlap=np.isin(metalids,np.array(list(protected)))
    entries=[]
    for k in eligible:
        p=metal[metalids==k];src=np.median(p,axis=0);l=float(src@Y)
        nearby=targetp[np.abs(tl-l)<max(12,l*.12)]
        if len(nearby)<3:nearby=targetp
        dst=np.median(nearby,axis=0)
        # Match aged brass chroma while retaining each source pixel's brightness.
        delta=((dst-float(dst@Y))-(src-l))*.8
        delta=np.clip(delta,-22,16)
        delta-=float(delta@Y)
        # Bins that would become cooler offer no useful metal repair.
        if delta[0]-delta[2]<4:continue
        entries.append({'bin':k,'rgbDelta':delta.tolist(),'standingSamples':int(len(p)),'sourceMedian':src.tolist(),'targetMedian':dst.tolist()})
    return {'author':'Shen Hanyang','version':1,'binSize':BIN,'fixedForEntireClip':True,
        'perFrameGeometryMask':False,'metalROIs':[list(r) for r in metal_rects],
        'clothProtectedROIs':[list(r) for r in cloth_rects],
        'targetROIs':[list(r) for r in target_rects],
        'metalEligibleSamplePixels':int(len(metal)),
        'metalSamplesOverlappingClothBins':int(overlap.sum()),
        'metalSampleClothOverlapFraction':float(overlap.mean()) if len(overlap) else None,
        'eligibleBinCountBeforeTargetCheck':len(eligible),'mappedBinCount':len(entries),
        'entries':entries,
        'limits':'Only selected near-neutral metal colour bins absent from standing cloth ROIs are recoloured. No semantic mask is applied during animation. Unseen cloth colours can still share these bins; all changed pixels need review.'}


def apply_lut(image,spec):
    a=np.array(image.convert('RGBA'));v=a[:,:,:3].astype(float)
    lookup=np.zeros((32768,3),float)
    for e in spec['entries']:lookup[e['bin']]=e['rgbDelta']
    mapped=v+lookup[ids(a[:,:,:3])]
    a[:,:,:3]=np.clip(np.rint(mapped),0,255).astype('uint8')
    a[a[:,:,3]==0,:3]=0
    return Image.fromarray(a)
