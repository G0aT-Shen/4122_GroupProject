from pathlib import Path
import csv, json, subprocess
from PIL import Image, ImageDraw, ImageFont

root=Path('E:/4122Game/4122_GroupProject')
out=root/'docs/evidence/current/local-map-sequences-2026-11-09/doctor'
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
rows=list(csv.DictReader((out/'capture.csv').open(encoding='utf-8-sig')))
active=[r for r in rows if r['playing']=='True']
specs=json.loads((out/'unity-import-audit.json').read_text(encoding='utf-8-sig'))
assert len(specs)==121
assert all(s['width']==160 and s['height']==192 and s['ppu']==48 and abs(s['pivot'][1]-20)<0.0001 and s['filter']=='Point' and not s['mip'] and s['compression']=='Uncompressed' and s['wrap']=='Clamp' for s in specs)
assert active and all(r['clinic']=='False' and r['conversation']=='False' and r['menu']=='True' and r['controls']=='False' and r['voice']=='False' and r['timeScale']=='0.0' for r in active)
assert len({(r['doctorX'],r['doctorY'],r['doctorScale']) for r in rows})==1
assert len({(r['playerX'],r['playerY']) for r in active})==1
assert len({r['cameraSize'] for r in rows})==1
audit=dict(frameCount=len(rows),seconds=float(rows[-1]['realtime']),activeFrames=len(active),uniqueDoctorFrames=len({r['sprite'] for r in active}),
    activeClinicFrames=sum(r['clinic']=='True' for r in active),activeVoiceFrames=sum(r['voice']=='True' for r in active),
    activeControlsFrames=sum(r['controls']=='True' for r in active),positionAndScaleStable=True,cameraStable=True,
    sourceAudio='No audio recorded. New animation adds no voice.', phases={})
for phase in dict.fromkeys(r['phase'] for r in rows):
    a=[r for r in rows if r['phase']==phase]
    audit['phases'][phase]=dict(count=len(a),firstTime=float(a[0]['realtime']),lastTime=float(a[-1]['realtime']),playingFrames=sum(r['playing']=='True' for r in a),residue=a[-1]['residue'],level=a[-1]['level'],equipped=a[-1]['equipped'])
(out/'runtime-audit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf-8')

font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',22)
small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',17)
sheet=Image.new('RGB',(1440,900),'#101b22');draw=ImageDraw.Draw(sheet)
phases=[('doctor_greeting','原有对白'),('craft_animation','地图内医生校准'),('clinic_restored','自动返回改造页'),('controls_restored','关闭后恢复控制')]
for i,(phase,label) in enumerate(phases):
    samples=[r for r in rows if r['phase']==phase];r=samples[len(samples)//2]
    im=Image.open(out/f"frames/frame_{int(r['frame']):04d}.jpg")
    x=(i%2)*720;y=(i//2)*360
    im.thumbnail((704,315));sheet.paste(im,(x+8,y+37));draw.text((x+12,y+6),label,font=font,fill='#dcc28c')
r=active[len(active)//3];im=Image.open(out/f"frames/frame_{int(r['frame']):04d}.jpg")
im.save(out/'map-frame.jpg')
crop=im.crop((485,130,680,290)).resize((390,320),Image.Resampling.NEAREST)
sheet.paste(crop.resize((195,160),Image.Resampling.NEAREST),(20,735))
draw.text((235,760),'121 帧原素材 · 原比例／脚点 · 主角与相机保持当前表现',font=font,fill='#dcc28c')
draw.text((235,805),'实机画面；下方仅为同帧局部放大。预览视频未录制声音。',font=small,fill='#b5c5c0')
sheet.save(out/'runtime-contact.jpg',quality=93)
crop.save(out/'doctor-detail.png')
def run(args):
    subprocess.run([str(ffmpeg),'-y','-hide_banner','-loglevel','error']+args,check=True)
run(['-framerate','15','-i',str(out/'frames/frame_%04d.jpg'),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-c:v','libx264','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',str(out/'doctor-runtime.mp4')])
first=next(i for i,r in enumerate(rows) if r['phase']=='craft_animation')
last=max(i for i,r in enumerate(rows) if r['phase']=='craft_animation')
run(['-ss',str(first/15),'-i',str(out/'doctor-runtime.mp4'),'-t',str((last-first+1)/15),'-vf','crop=230:180:470:125,scale=920:720:flags=neighbor','-an','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',str(out/'doctor-closeup.mp4')])
print(json.dumps(audit,ensure_ascii=False))
