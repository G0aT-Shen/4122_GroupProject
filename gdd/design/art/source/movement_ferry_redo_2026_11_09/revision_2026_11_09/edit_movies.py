"""Reproducible cuts from immutable before-runtime sources. Shen Hanyang."""
from pathlib import Path
import hashlib,json,re,subprocess
import numpy as np
from PIL import Image,ImageDraw

root=Path.cwd();rev=Path(__file__).resolve().parent;src=rev/'before-runtime/Movies';out=rev/'movie-edit'
runtime=root/'Assets/_Project/Resources/MovementFerry/Movies'
ff=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
cuts={
 'c01_home_rise':(1.70,3.75,.85,.18,0),
 'c02_investigate':(.75,2.75,.85,.08,.08),
 'c03_board':(.12,3.80,1.0,.08,.18),
 'c04_sit':(.50,2.60,.95,.10,0),
 'c05_depart':(.24,4.80,1.05,.08,.20),
 'c06_arrive':(.7,3.5,1.0,.12,0),
 't02_room_tide':(.45,3.3,2.85/.7,0,0),
}
def run(args):subprocess.run([str(ff),'-hide_banner','-loglevel','error','-y',*args],check=True)
def encode(source,dest,filters):
    run(['-i',str(source),'-vf',filters,'-an','-c:v','libx264','-preset','medium','-crf','17','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-color_range','tv','-movflags','+faststart',str(dest)])
report=[]
for name,(start,end,speed,fadein,fadeout) in cuts.items():
    duration=(end-start)/speed;folder=out/name;folder.mkdir(exist_ok=True)
    filters=f'trim=start={start}:end={end},setpts=(PTS-STARTPTS)/{speed},fps=24,setsar=1'
    if fadein:filters+=f',fade=t=in:st=0:d={fadein}'
    # Finish black before the final CFR sample, including rounding down at fps=24.
    if fadeout:filters+=f',fade=t=out:st={max(0,duration-fadeout-2/24)}:d={fadeout}'
    encode(src/f'{name}.mp4',folder/'edited.mp4',filters)
    report.append(dict(id=name,sourceRange=[start,end],speed=speed,fadeIn=fadein,fadeOut=fadeout,filters=filters))
# Retain the death and closure only. The original generated home is a different
# texture/layout, so reveal the same C01 home used by the following rise.
name='c10_death_home';folder=out/name;folder.mkdir(exist_ok=True)
graph='[0:v]trim=start=0:end=1.55,setpts=PTS-STARTPTS,fps=24,scale=1280:720,setsar=1,fade=t=out:st=1.3:d=0.2[a];color=c=black:s=1280x720:r=24:d=0.20[b];[1:v]setpts=PTS-STARTPTS,scale=1280:720,setsar=1[c];[a][b][c]concat=n=3:v=1:a=0[v]'
run(['-i',str(src/f'{name}.mp4'),'-i',str(out/'c01_home_rise/edited.mp4'),'-filter_complex',graph,'-map','[v]','-an','-c:v','libx264','-preset','medium','-crf','17','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-color_range','tv','-movflags','+faststart',str(folder/'edited.mp4')])
report.append(dict(id=name,sourceRange=[0,1.55],concat=['death closure','0.20s full black','edited c01 home and rise'],coverSeconds=[1.30,1.50,1.75],filters=graph))
before=json.loads((out/'before-summary.json').read_text())
for item in report:
    name=item['id'];dest=out/name/'edited.mp4'
    probe=subprocess.run([str(ff),'-hide_banner','-i',str(dest)],capture_output=True).stderr.decode(errors='replace')
    data=subprocess.run([str(ff),'-hide_banner','-loglevel','error','-i',str(dest),'-vf','scale=320:180','-f','rawvideo','-pix_fmt','rgb24','-'],capture_output=True,check=True).stdout
    frames=np.frombuffer(data,dtype=np.uint8).reshape((-1,180,320,3));duration=len(frames)/24
    sheet=Image.new('RGB',(1920,808),(20,27,34));draw=ImageDraw.Draw(sheet)
    for j,index in enumerate(np.linspace(0,len(frames)-1,24).round().astype(int)):
        x=j%6*320;y=j//6*202;sheet.paste(Image.fromarray(frames[index]),(x,y+22));draw.text((x+4,y+3),f'{name} {index/24:.2f}s',fill='white')
    sheet.save(out/name/'after-contact.jpg',quality=94)
    item.update(beforeSeconds=next(x['seconds'] for x in before if x['id']==name),afterSeconds=duration,frameCount=len(frames),fps=24,
        sourceSha256=hashlib.sha256((src/f'{name}.mp4').read_bytes()).hexdigest(),outputSha256=hashlib.sha256(dest.read_bytes()).hexdigest())
    import shutil
    shutil.copy2(dest,runtime/f'{name}.mp4')
(out/'edit-decisions.json').write_text(json.dumps({'author':'Shen Hanyang','source':'before-runtime/Movies (immutable backup)','clips':report},indent=2)+'\n',encoding='utf-8')
print(json.dumps([{k:v for k,v in x.items() if k in ['id','beforeSeconds','afterSeconds','frameCount']} for x in report],indent=2))
