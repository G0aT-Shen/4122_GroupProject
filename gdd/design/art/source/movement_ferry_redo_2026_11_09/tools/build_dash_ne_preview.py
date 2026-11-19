from pathlib import Path
import csv, json, math, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

root=Path.cwd()
out=root/'docs/evidence/current/movement-ferry-redo-2026-11-09'
frames=out/'dash-ne-live-frames'
assert (frames/'complete.txt').exists() and (frames/'restored.txt').exists(), 'Capture/restoration incomplete'
paths=sorted(frames.glob('frame_*.png'))
assert len(paths)==216, len(paths)
rows=list(csv.DictReader((frames/'capture.csv').open(encoding='utf-8')))
assert len(rows)==216
take_reports=[]
for take in range(3):
    seq=rows[take*72:(take+1)*72]
    start=[float(seq[17][axis]) for axis in ('x','y')]
    end=[float(seq[-1][axis]) for axis in ('x','y')]
    distance=math.dist(start,end)
    assert abs(distance-2.8)<.003, (take,start,end,distance)
    assert abs((end[0]-start[0])-(end[1]-start[1]))<.001
    take_reports.append({'take':take,'start':start,'end':end,'distance':distance,'peakEchoes':max(int(r['echoes']) for r in seq)})

sys.path.insert(0,str(root/'tmp/movement-ferry-review-20261108/deps'))
import imageio_ffmpeg
ff=imageio_ffmpeg.get_ffmpeg_exe()
subprocess.run([ff,'-y','-framerate','60','-i',str(frames/'frame_%04d.png'),'-c:v','libx264','-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',str(out/'dash-ne-gameplay.mp4')],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',26)
small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',19)
crop=(620,190,1010,510)
writer=imageio_ffmpeg.write_frames(str(out/'dash-ne-review.mp4'),(1280,720),fps=60,codec='libx264',quality=8,output_params=['-pix_fmt','yuv420p','-movflags','+faststart'])
writer.send(None)
for slow in (False,True):
    for idx in range(72 if slow else 216):
        im=Image.open(paths[idx]).convert('RGB')
        canvas=Image.new('RGB',(1280,720),(12,20,25))
        draw=ImageDraw.Draw(canvas)
        draw.text((28,18),'右上冲刺 · 单张参考候选  /  '+('0.25倍慢放' if slow else '游戏原速'),font=font,fill=(225,235,225))
        draw.text((28,60),'Unity 实际位移与短残影 · 本次只预览右上新动作',font=small,fill=(170,195,188))
        full=im.resize((960,round(im.height*960/im.width)),Image.Resampling.LANCZOS)
        canvas.paste(full,(0,120))
        zoom=im.crop(crop).resize((468,384),Image.Resampling.NEAREST)
        canvas.paste(zoom,(800,280))
        draw.text((810,245),'实际画面局部放大',font=small,fill=(190,215,205))
        draw.text((28,670),'朝向与动作效果待审 · 尚未正式接入 · 原有四正向保留',font=small,fill=(170,190,186))
        raw=canvas.tobytes()
        for _ in range(4 if slow else 1):writer.send(raw)
writer.close()

sheet=Image.new('RGB',(4*390,2*350),(12,20,25))
draw=ImageDraw.Draw(sheet)
for j,idx in enumerate((17,20,23,25,28,31,35,40)):
    im=Image.open(paths[idx]).convert('RGB').crop(crop)
    x=j%4*390;y=j//4*350
    draw.text((x+8,y+2),f'游戏帧 {idx} / 源帧 {rows[idx]["sourceFrame"]}',font=small,fill='white')
    sheet.paste(im,(x,y+30))
sheet.save(out/'dash-ne-contact-sheet.jpg',quality=94)
Image.open(paths[25]).convert('RGB').save(out/'dash-ne-poster.jpg',quality=95)
report={'source':'18-H-dash-ne/attempt-2; user-selected single NE reference','actualUnityCapture':True,'fixedSimulationFps':60,'frameCount':216,'dashDuration':.21,'takes':take_reports,'temporaryPreviewOnly':True,'originalComponentsRestored':True,'runtimeIntegrated':False,'userApproved':False,'artReview':'Direction steadier; anticipation/forward lean remains light; review actual speed before expanding.'}
validation_path=out/'dash-ne-validation.json'
if validation_path.exists():
    previous=json.loads(validation_path.read_text(encoding='utf-8'))
    for key in ('userApproved','userApprovalDate','userApprovalNote','priorArtReviewBeforeUserAcceptance','artReview'):
        if key in previous:report[key]=previous[key]
validation_path.write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(report,ensure_ascii=False))
