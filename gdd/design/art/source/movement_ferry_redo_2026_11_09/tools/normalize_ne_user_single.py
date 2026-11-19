from pathlib import Path
import numpy as np,json
from PIL import Image,ImageDraw,ImageFont
root=Path.cwd();out=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09/results/18-H-dash-ne/attempt-2';norm=out/'normalized';norm.mkdir(exist_ok=True)
keyed=[]
for path in sorted((out/'frames').glob('*.png')):
    rgb=np.array(Image.open(path).convert('RGB'));r,g,b=[rgb[:,:,k].astype(np.float32) for k in range(3)]
    bg=(r>145)&((r-g)>85)&((b-g)>30)
    a=np.where(bg,0,255).astype(np.uint8)
    rgb[bg]=0
    # Remove red spill on antialiased edge pixels, without inventing body detail.
    spill=(r-g>35)&(b-g>8)&~bg
    rgb[:,:,0][spill]=np.minimum(rgb[:,:,0][spill],np.maximum(rgb[:,:,1][spill],rgb[:,:,2][spill])+15)
    keyed.append(Image.fromarray(np.dstack((rgb,a))))
bbox=keyed[0].getbbox();scale=100/(bbox[3]-bbox[1]);anchor=((bbox[0]+bbox[2])/2,bbox[3]-10)
for i,im in enumerate(keyed):
    scaled=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160));canvas.alpha_composite(scaled,(round(128-anchor[0]*scale),round(132-anchor[1]*scale)));canvas.save(norm/f'{i:04d}.png')
selected=[24,30,35,39,43,47,51,55,59,63,67,71]
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',17);sheet=Image.new('RGB',(6*256,2*182),(19,30,35));d=ImageDraw.Draw(sheet)
for j,i in enumerate(selected):
    im=Image.open(norm/f'{i:04d}.png');x=j%6*256;y=j//6*182;d.text((x+5,y+2),f'源帧{i:02d}',font=font,fill='white');sheet.paste(im,(x,y+22),im)
ev=root/'docs/evidence/current/movement-ferry-redo-2026-11-09';sheet.save(ev/'18-ne-user-single-normalized.jpg',quality=94)
(out/'normalized-sampling.json').write_text(json.dumps({'selectedSourceFrames':selected,'scale':scale,'sourceAnchor':anchor,'targetPivot':[.5,.175],'pixelsPerUnit':48,'fixedTransform':True,'synthesizedPoses':False},ensure_ascii=False,indent=2),encoding='utf-8')
print('Normalized',len(keyed),'frames; source bbox',bbox,'fixed scale',scale)
