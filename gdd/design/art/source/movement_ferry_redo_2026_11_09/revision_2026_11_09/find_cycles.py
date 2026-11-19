"""Suggest source-loop boundaries; visually review before selection."""
from pathlib import Path
import argparse,json
import numpy as np
from PIL import Image,ImageDraw
p=argparse.ArgumentParser();p.add_argument('name');p.add_argument('--attempt',default='1');a=p.parse_args()
folder=Path(__file__).resolve().parent/'results'/a.name/f'attempt-{a.attempt}'
paths=sorted((folder/'normalized').glob('*.png'));frames=[np.array(Image.open(x).convert('RGBA')) for x in paths]
metrics=[]
for start in range(20,len(frames)-12):
 for end in range(start+12,min(start+37,len(frames))):
    aa=frames[start][80:145].astype(float);bb=frames[end][80:145].astype(float)
    mask=(aa[:,:,3]>0)|(bb[:,:,3]>0)
    if mask.sum():score=float(np.abs(aa-bb)[mask].mean());metrics.append((round(score,3),start,end))
metrics.sort()
print(json.dumps(metrics[:12]))
for k,(score,start,end) in enumerate(metrics[:3]):
    sheet=Image.new('RGB',(6*256,((end-start+5)//6)*181),(24,34,43));draw=ImageDraw.Draw(sheet)
    for j,index in enumerate(range(start,end)):
        im=Image.open(paths[index]);x=j%6*256;y=j//6*181;sheet.paste(im,(x,y+20),im);draw.text((x+4,y+3),str(index),fill='white')
    sheet.save(folder/f'cycle-{k}-{start}-{end}.jpg',quality=94)
