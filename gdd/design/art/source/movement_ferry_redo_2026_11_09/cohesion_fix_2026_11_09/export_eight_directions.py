"""List current runtime mappings and export eight independent walk/run/dash previews."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import csv, json, math, os, re, subprocess
from PIL import Image, ImageDraw, ImageFont, ImageOps

root=Path.cwd()
evidence=root/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
out=evidence/'eight-directions'
out.mkdir(exist_ok=True)
resources=root/'Assets/_Project/Resources'
legacy={c['name']:c for c in json.loads((resources/'CA01VideoTrial/manifest.json').read_text(encoding='utf-8-sig'))['clips']}
new={c['action']+'_'+c['direction']:c for c in json.loads((resources/'MovementFerry/movement-manifest.json').read_text())['clips']}
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',19)
small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',13)
bold=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',21)
directions=[('n','上',0,1),('ne','右上',1,1),('e','右',1,0),('se','右下',1,-1),('s','下',0,-1),('sw','左下',-1,-1),('w','左',-1,0),('nw','左上',-1,1)]
recorded=list(csv.DictReader((evidence/'movement-runtime-frames/capture.csv').open()))

def load(action,direction,x,y):
    key=action+'_'+direction
    if key in new:
        spec=new[key];folder=resources/spec['resource']
        frames=[Image.open(f).convert('RGBA') for f in sorted(folder.glob('*.png'))]
        return frames,dict(action=action,resource=spec['resource'],projectPath=folder.relative_to(root).as_posix(),frames=len(frames),fps=spec['fps'],flipX=False,independentDirection=True)
    # Exact CA01VideoMotionTrial.GetDirection rule: equal diagonals use front/back.
    facing='s' if abs(x)>abs(y) else 'b' if y>0 else 'f'
    spec=legacy[action+'_'+facing];file=resources/(spec['resource']+'.png');sheet=Image.open(file).convert('RGBA')
    meta=(Path(str(file)+'.meta')).read_text()
    blocks=re.findall(r'      name: ([^\n]+)\n      rect:\n        serializedVersion: \d+\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)',meta)
    assert len(blocks)==spec['count'],(file,len(blocks),spec['count'])
    frames=[]
    for _,px,py,w,h in sorted(blocks):
        px,py,w,h=map(int,(px,py,w,h))
        frame=sheet.crop((px,sheet.height-py-h,px+w,sheet.height-py))
        frames.append(ImageOps.mirror(frame) if facing=='s' and x<0 else frame)
    return frames,dict(action=action,resource=spec['resource'],projectPath=file.relative_to(root).as_posix(),frames=len(frames),fps=spec['fps'],flipX=facing=='s' and x<0,independentDirection=abs(x)!=abs(y),fallbackFacing={'s':'侧面','b':'正背','f':'正面'}[facing])

def encode(number,item):
    direction,label,x,y=item
    folder=out/f'{number:02d}-{direction}'
    folder.mkdir(exist_ok=True)
    clips=[load(action,direction,x,y) for action in ['walk','run','dash']]
    base=Image.new('RGB',(768,248),(17,26,34));draw=ImageDraw.Draw(base)
    draw.text((12,4),f'{number:02d} · {label} {direction.upper()}     当前资源原地预览',font=bold,fill=(234,217,174))
    for col,((frames,info),action) in enumerate(zip(clips,['行走','跑步','冲刺'])):
        cx=col*256
        draw.rectangle((cx+1,37,cx+254,215),fill=(24,35,43),outline=(51,69,77))
        draw.text((cx+12,39),action,font=font,fill=(230,236,233))
        note='独立斜向' if info['independentDirection'] and direction in ['ne','nw','sw','se'] else '旧版保留' if info['independentDirection'] else '复用'+info['fallbackFacing']
        if direction=='s' and info['resource'].startswith('MovementFerry/'):note='本次补制'
        if info['flipX']:note+=' · 镜像'
        draw.text((cx+12,66),note,font=small,fill=(143,178,184))
        draw.text((cx+12,221),info['resource'].split('/')[-1],font=small,fill=(184,199,201))
    animation=[]
    proc=subprocess.Popen([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','768x248','-r','50','-i','pipe:0','-an','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',str(folder/'preview.mp4')],stdin=subprocess.PIPE,stderr=subprocess.PIPE)
    for n in range(160):
        t=n/50;im=base.copy();d=ImageDraw.Draw(im)
        for col,(frames,info) in enumerate(clips):
            if info['action']=='dash':
                start,duration=(.3,.21) if t<1.6 else (1.9,.84)
                phase=max(0,min(1,(t-start)/duration));index=min(len(frames)-1,math.floor(phase*len(frames)))
                d.text((col*256+108,221),'原速0.21s' if t<1.6 else '0.25倍慢放',font=small,fill=(230,194,113))
            else:index=math.floor(t*info['fps'])%len(frames)
            # Every frame keeps its original canvas and foot anchor; no frame-wise recentering.
            im.paste(frames[index],(col*256,83),frames[index])
        proc.stdin.write(im.tobytes())
        animation.append(im.quantize(colors=192,method=Image.Quantize.FASTOCTREE))
    proc.stdin.close();error=proc.stderr.read();assert proc.wait()==0,error
    animation[0].save(folder/'preview.gif',save_all=True,append_images=animation[1:],duration=20,loop=0,disposal=2,optimize=False)
    assert Image.open(folder/'preview.gif').n_frames>30
    subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-i',str(folder/'preview.mp4'),'-f','null','-'],check=True)
    # Keep a separate original-speed excerpt from the previously captured actual game.
    group=[r for r in recorded if r['phase']=='dash_'+direction]
    concat=folder/'gameplay.ffconcat'
    lines=['ffconcat version 1.0']
    for repeat in range(3):
        for row in group:
            path=(evidence/'movement-runtime-frames'/f"frame_{int(row['frame']):04d}.jpg").as_posix()
            lines.extend([f"file '{path}'",'duration 0.016666667'])
    concat.write_text('\n'.join(lines)+'\n')
    subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-f','concat','-safe','0','-i',str(concat),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-fps_mode','vfr','-an','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(folder/'dash-gameplay-repeat3.mp4')],check=True)
    mapping=dict(number=number,direction=direction,label=label,clips=[info for _,info in clips],preview='preview.gif',video='preview.mp4',actualGameplay='dash-gameplay-repeat3.mp4',actualGameplayNote='Original-speed actual GameView dash excerpt repeated three times; no new gameplay simulation.')
    (folder/'mapping.json').write_text(json.dumps(mapping,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    rows=['# '+label+'方向 '+direction.upper(),'','> 开发记录署名：Shen Hanyang','','[独立动画预览](preview.gif) · [MP4](preview.mp4) · [实际冲刺录像，原速重复3次](dash-gameplay-repeat3.mp4)','','预览左到右：行走／跑步／冲刺。原地展示正式资源，冲刺先0.21秒原速，再0.25倍慢放；世界位移和残影请看独立实机录像。','','| 动作 | 当前原资源 | 说明 |','| --- | --- | --- |']
    for action,(_,info) in zip(['行走','跑步','冲刺'],clips):
        link=Path(os.path.relpath(root/info['projectPath'],folder)).as_posix()
        note=('独立该方向' if info['independentDirection'] else '复用'+info['fallbackFacing'])+('，旧版镜像' if info['flipX'] else '')
        rows.append(f"| {action} | [{info['resource']}]({link}) | {note} |")
    (folder/'README.md').write_text('\n'.join(rows)+'\n',encoding='utf-8')
    return mapping

with ThreadPoolExecutor(max_workers=2) as pool:
    mappings=list(pool.map(lambda pair:encode(*pair),enumerate(directions,1)))
(out/'mapping.json').write_text(json.dumps(dict(author='Shen Hanyang',description='Exact current runtime mapping, not eight newly authored versions of every action.',directions=mappings),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
text=['# 八方向移动：逐个预览','','> 开发记录署名：Shen Hanyang','','按当前游戏实际映射整理，未改变资源或游戏代码。每个预览左到右为行走／跑步／冲刺；另附该方向真实GameView冲刺原速重复3次。','','四斜向跑步和冲刺均有独立素材。NE跑步／冲刺重新以旧主角纹理母版生成；NW补独立跑步。SW／SE沿用重做动作并固定校色；S跑步保留旧版。斜向行走仍复用旧正面／背面，左右沿用旧侧向与镜像。','','| 方向 | 独立动画预览 | 实机冲刺 | 资源映射 |','| --- | --- | --- | --- |']
for m in mappings:
    name=f"{m['number']:02d}-{m['direction']}"
    text.append(f"| {m['label']} {m['direction'].upper()} | [GIF]({name}/preview.gif) · [MP4]({name}/preview.mp4) | [原速×3]({name}/dash-gameplay-repeat3.mp4) | [原资源位置]({name}/README.md) |")
(out/'README.md').write_text('\n'.join(text)+'\n',encoding='utf-8')
print(json.dumps({'output':str(out),'directions':len(mappings),'validatedPreviewMovies':8,'gameplayExcerpts':8},ensure_ascii=False))
