from PIL import Image,ImageDraw
from pathlib import Path
import numpy as np
root=Path('E:/4122Game/4122_GroupProject')
shot=Image.open('C:/Users/Lenovo/AppData/Local/Temp/codex-clipboard-026aa7c2-0e85-45fd-9ea0-f2f6e1eb8632.png').convert('RGB')
reference=Image.open(root/'docs/evidence/current/local-map-sequences-2026-11-09/doctor/frames/frame_0050.jpg').convert('RGB')
try:
    import cv2
except ImportError:
    def box_sum(im,h,w):
        a=np.pad(im,((1,0),(1,0))).cumsum(0).cumsum(1)
        return a[h:,w:]-a[:-h,w:]-a[h:,:-w]+a[:-h,:-w]
    full=np.array(reference.convert('L'),dtype=float)
    best=(-1,None)
    for scale in np.arange(.85,1.151,.01):
        patch=shot.crop((0,34,108,142)).convert('L')
        patch=patch.resize((round(108*scale),round(108*scale)))
        p=np.array(patch,dtype=float);p-=p.mean();h,w=p.shape
        shape=(full.shape[0]+h-1,full.shape[1]+w-1)
        corr=np.fft.irfft2(np.fft.rfft2(full,shape)*np.fft.rfft2(p[::-1,::-1],shape),shape)[h-1:full.shape[0],w-1:full.shape[1]]
        var=box_sum(full*full,h,w)-box_sum(full,h,w)**2/(h*w)
        score=corr/np.sqrt(np.maximum(var,1)*np.sum(p*p))
        y,x=np.unravel_index(score.argmax(),score.shape)
        if score[y,x]>best[0]:best=(float(score[y,x]),dict(scale=float(scale),x=int(x),y=int(y)))
    print(best)
    a=best[1];foot=(a['x']+132*a['scale'],a['y']+(112-34)*a['scale'])
    # Reference capture: orthographic full-home camera, center(0,0), halfheight11.4667.
    unit=678/(2*11.4666667)
    pixel=(768+(foot[0]-1517/2)/unit*48,512+(foot[1]-678/2)/unit*48)
    print(dict(referenceFoot=foot,homePixel=pixel))
else:
    # The fixed wall/chair patch excludes the player, doctor gesture and label.
    patch=np.array(shot.crop((0,34,108,142)))
    scores=[]
    for scale in np.arange(.8,1.201,.01):
        p=cv2.resize(patch,None,fx=float(scale),fy=float(scale))
        scores.append((cv2.minMaxLoc(cv2.matchTemplate(np.array(reference),p,cv2.TM_CCOEFF_NORMED)),float(scale)))
    best=max(scores,key=lambda s:s[0][1]);print(best)
shot.resize((1164,546),Image.Resampling.NEAREST).save(root/'Temp/CSharpConsole/AgentScratch/ground-guide-user-3x.png')
