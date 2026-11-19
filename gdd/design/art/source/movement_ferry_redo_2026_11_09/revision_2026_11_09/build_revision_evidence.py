"""Export current resources and actual runtime captures, without substituting old footage."""
from pathlib import Path
import csv,collections,hashlib,json,math,subprocess,shutil
from PIL import Image,ImageDraw,ImageFont
root=Path.cwd();rev=Path(__file__).resolve().parent
out=root/'docs/evidence/current/movement-ferry-revision-2026-11-09';out.mkdir(exist_ok=True)
ff=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',22)
def command(args):subprocess.run([str(ff),'-hide_banner','-loglevel','error',*args],check=True)
def validate(path):command(['-i',str(path),'-f','null','-'])
manifest=json.loads((root/'Assets/_Project/Resources/MovementFerry/movement-manifest.json').read_text())
actions=out/'actions';actions.mkdir(exist_ok=True)
for name,label in [('run-ne','右上跑步'),('run-se','右下跑步'),('dash-se','右下冲刺'),('run-sw','左下跑步'),('dash-sw','左下冲刺'),('dash-nw','左上冲刺')]:
    action,direction=name.split('-');spec=next(x for x in manifest['clips'] if x['action']==action and x['direction']==direction)
    frames=[Image.open(x).convert('RGBA') for x in sorted((root/'Assets/_Project/Resources'/spec['resource']).glob('*.png'))]
    video=actions/f'{name}.mp4';animation=[]
    proc=subprocess.Popen([str(ff),'-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','512x392','-r','50','-i','pipe:0','-an','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',str(video)],stdin=subprocess.PIPE)
    for n in range(180):
        t=n/50;canvas=Image.new('RGB',(512,392),(22,32,41));d=ImageDraw.Draw(canvas);d.text((18,12),label,font=font,fill=(238,218,175))
        if action=='dash':
            phase=max(0,min(1,(t-(.3 if t<1.8 else 1.95))/(.21 if t<1.8 else .84)))
            index=min(len(frames)-1,math.floor(phase*len(frames)))
            note='原速 0.21秒' if t<1.8 else '0.25倍慢放'
        else:index=math.floor(t*spec['fps'])%len(frames);note='当前跑步循环'
        d.text((18,350),note,font=font,fill=(164,194,201));im=frames[index].resize((512,320),Image.Resampling.NEAREST);canvas.paste(im,(0,40),im)
        proc.stdin.write(canvas.tobytes());animation.append(canvas.quantize(colors=192,method=Image.Quantize.FASTOCTREE))
    proc.stdin.close();assert proc.wait()==0
    animation[0].save(actions/f'{name}.gif',save_all=True,append_images=animation[1:],duration=20,loop=0,disposal=2,optimize=False)
    validate(video)

movement=out/'movement-runtime-frames'
if (movement/'capture.csv').exists():
    rows=list(csv.DictReader((movement/'capture.csv').open()));groups=collections.defaultdict(list)
    for r in rows:groups[r['phase']].append(r)
    def crop(row):
        im=Image.open(movement/f"frame_{int(row['frame']):04d}.jpg");x=float(row['screenX']);y=im.height-float(row['screenY'])
        return im.crop((round(x-128),round(y-145),round(x+128),round(y+35)))
    for action,offsets in [('dash',[12,16,20,24]),('run',[16,28,42,60])]:
        keys=[k for k in groups if k.startswith(action+'_')];sheet=Image.new('RGB',(len(keys)*256,4*204),(20,29,37));draw=ImageDraw.Draw(sheet)
        for col,key in enumerate(keys):
            for line,offset in enumerate(offsets):
                row=groups[key][offset];sheet.paste(crop(row),(col*256,line*204+24));draw.text((col*256+4,line*204+4),f"{key} / sprite {row['clipFrame']}",fill='white')
        sheet.save(out/f'movement-{action}-game-contact.jpg',quality=95)
    command(['-y','-framerate','60','-i',str(movement/'frame_%04d.jpg'),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-an','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(out/'movement-runtime-review.mp4')]);validate(out/'movement-runtime-review.mp4')
    summary={k:dict(frames=len(v),clips=sorted(set(r['clip'] for r in v)),peakEchoes=max(int(r['echoes']) for r in v),start=[float(v[0]['x']),float(v[0]['y'])],end=[float(v[-1]['x']),float(v[-1]['y'])]) for k,v in groups.items()}
    for key,values in groups.items():
        if key.startswith('dash_'):
            before=values[11];after=values[-1];summary[key]['actualDisplacement']=math.hypot(float(after['x'])-float(before['x']),float(after['y'])-float(before['y']))
    (out/'movement-runtime-validation.json').write_text(json.dumps(dict(actualFrames=len(rows),fixedSimulationRate=60,performanceFpsMeasured=False,phases=summary),indent=2)+'\n')

sequence=out/'sequence-runtime-frames'
if (sequence/'capture.csv').exists():
    rows=list(csv.DictReader((sequence/'capture.csv').open()));groups=collections.defaultdict(list)
    for r in rows:groups[r['movie'] or r['phase']].append(r)
    lines=['ffconcat version 1.0']
    for i,row in enumerate(rows):
        lines.append(f"file '{(sequence / ('frame_'+str(int(row['frame'])).zfill(4)+'.jpg')).as_posix()}'")
        if i+1<len(rows):lines.append(f"duration {max(.001,float(rows[i+1]['realtime'])-float(row['realtime'])):.6f}")
    concat=sequence/'timing.ffconcat';concat.write_text('\n'.join(lines)+'\n')
    command(['-y','-f','concat','-safe','0','-i',str(concat),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-fps_mode','vfr','-an','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(out/'sequence-runtime-review.mp4')]);validate(out/'sequence-runtime-review.mp4')
    keys=list(groups);sheet=Image.new('RGB',(4*384,((len(keys)+3)//4)*242),(20,29,37));draw=ImageDraw.Draw(sheet)
    for n,key in enumerate(keys):
        row=groups[key][len(groups[key])//2];im=Image.open(sequence/f"frame_{int(row['frame']):04d}.jpg");im.thumbnail((384,216));x=n%4*384;y=n//4*242;sheet.paste(im,(x,y+24));draw.text((x+4,y+4),key,fill='white')
    sheet.save(out/'sequence-game-contact.jpg',quality=95)
    summary={k:dict(frames=len(v),first=float(v[0]['realtime']),last=float(v[-1]['realtime']),voiceClips=sorted(set(r['voiceClip'] for r in v if r['voiceClip'])),voiceRmsMax=max(float(r['voiceRms']) for r in v),listenerRmsMax=max(float(r['listenerRms']) for r in v)) for k,v in groups.items()}
    changes=[]
    for a,b in zip(rows,rows[1:]):
        if (a['inHome'],a['node'])!=(b['inHome'],b['node']):changes.append(dict(frame=b['frame'],phase=b['phase'],movie=b['movie'],opaque=b['opaque'],before=[a['inHome'],a['node']],after=[b['inHome'],b['node']],debugSetup=b['phase'] in ('exit_icon','home_control')))
    (out/'sequence-runtime-validation.json').write_text(json.dumps(dict(actualFrames=len(rows),silentScreenCapture=True,sourceTiming='logged realtime VFR',phases=summary,worldChanges=changes),indent=2)+'\n')

movies=out/'movies';movies.mkdir(exist_ok=True)
decisions=json.loads((rev/'movie-edit/edit-decisions.json').read_text())
for item in decisions['clips']:
    name=item['id'];shutil.copy2(rev/f'movie-edit/{name}/edited.mp4',movies/f'{name}.mp4')
    shutil.copy2(rev/f'movie-edit/{name}/after-contact.jpg',movies/f'{name}-contact.jpg')
    validate(movies/f'{name}.mp4')
shutil.copy2(rev/'results/generation-ui-proof.png',out/'generation-ui-proof.png')
print(json.dumps(dict(actions=6,editedMovies=8,movementCaptured=(movement/'capture.csv').exists(),sequencesCaptured=(sequence/'capture.csv').exists())))
