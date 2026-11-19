from pathlib import Path
import argparse, json, subprocess, hashlib
import numpy as np
from PIL import Image, ImageDraw

p=argparse.ArgumentParser();p.add_argument('folders',nargs='+');args=p.parse_args()
root=Path.cwd();ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
for folder in args.folders:
    out=root/folder; source=out/'source.mp4'; frames=out/'frames';frames.mkdir(exist_ok=True)
    subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',str(source),'-start_number','0',str(frames/'%04d.png')],check=True)
    paths=sorted(frames.glob('*.png')); indices=np.linspace(0,len(paths)-1,18).round().astype(int)
    sheet=Image.new('RGB',(6*320,3*202),(19,28,36));draw=ImageDraw.Draw(sheet)
    for j,i in enumerate(indices):
        image=Image.open(paths[i]).convert('RGB');image.thumbnail((320,180))
        x=j%6*320;y=j//6*202;sheet.paste(image,(x,y+20));draw.text((x+5,y+3),f'{out.parent.name} native {i}',fill='white')
    sheet.save(out/'review.jpg',quality=95)
    report={'nativeFrames':len(paths),'size':Image.open(paths[0]).size,'sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'fullDecode':True}
    (out/'decode.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    print(folder,report)
