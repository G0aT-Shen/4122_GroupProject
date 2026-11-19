from pathlib import Path
import sys,json,hashlib
import numpy as np
from PIL import Image,ImageDraw,ImageFont
root=Path.cwd();out=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09/results/18-H-dash-ne/attempt-2';ev=root/'docs/evidence/current/movement-ferry-redo-2026-11-09'
sys.path.insert(0,str(root/'tmp/movement-ferry-review-20261108/deps'))
import imageio_ffmpeg
reader=imageio_ffmpeg.read_frames(str(out/'source.mp4'),pix_fmt='rgb24');meta=next(reader);w,h=meta['size'];frames=[]
(out/'frames').mkdir(exist_ok=True)
for i,raw in enumerate(reader):
    im=Image.fromarray(np.frombuffer(raw,np.uint8).reshape(h,w,3));frames.append(im);im.save(out/'frames'/f'{i:04d}.png')
indices=np.linspace(0,len(frames)-1,30,dtype=int)
sheet=Image.new('RGB',(6*256,5*278),(18,29,34));d=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
for j,idx in enumerate(indices):
    x=j%6*256;y=j//6*278;d.text((x+5,y+2),f'{idx:02d} / {idx/meta["fps"]:.2f}s',font=font,fill='white');sheet.paste(frames[idx].resize((256,256),Image.Resampling.NEAREST),(x,y+22))
sheet.save(ev/'18-ne-user-single-sheet.jpg',quality=94)
analysis_path=out/'analysis.json'
record=json.loads(analysis_path.read_text(encoding='utf-8')) if analysis_path.exists() else {}
record.update({'metadata':meta,'framesDecoded':len(frames),'sourceUrl':'https://video-product.cdn.minimax.io/h3-768p/2026/11/08/style1/461232157364528-1-d7e8667aa9dc5ad3_aigc.mp4','downloadNote':'Browser UI download attempts timed out. Source copied from observed public video-element URL for local production analysis; no hidden API or credentials used.','sourceSha256':hashlib.sha256((out/'source.mp4').read_bytes()).hexdigest()})
record.setdefault('runtimeIntegrated',False);record.setdefault('userApproved',False);record.setdefault('review','pending')
analysis_path.write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(meta,'decoded',len(frames))
