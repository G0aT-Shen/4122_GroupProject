from pathlib import Path
import csv,json,subprocess,collections
from PIL import Image,ImageDraw
root=Path.cwd();out=root/'docs/evidence/current/movement-ferry-redo-2026-11-09'
ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
movement=out/'movement-runtime-frames';rows=list(csv.DictReader((movement/'capture.csv').open()));groups=collections.defaultdict(list)
for row in rows:groups[row['phase']].append(row)
def crop(row,folder):
    im=Image.open(folder/f"frame_{int(row['frame']):04d}.jpg");x=float(row.get('screenX') or 0);y=im.height-float(row.get('screenY') or 0)
    return im.crop((round(x-128),round(y-145),round(x+128),round(y+35)))
sheet=Image.new('RGB',(8*256,4*204),(20,29,37));draw=ImageDraw.Draw(sheet)
for column,key in enumerate(k for k in groups if k.startswith('dash')):
    for line,offset in enumerate([12,16,20,24]):
        row=groups[key][offset];sheet.paste(crop(row,movement),(column*256,line*204+24));draw.text((column*256+5,line*204+5),f"{key} nativeGame {row['frame']} / {row['clipFrame']}",fill='white')
sheet.save(out/'movement-dash-game-contact.jpg',quality=95)
sheet=Image.new('RGB',(3*256,4*204),(20,29,37));draw=ImageDraw.Draw(sheet)
for column,key in enumerate(k for k in groups if k.startswith('run')):
    for line,offset in enumerate([16,28,42,60]):
        row=groups[key][offset];sheet.paste(crop(row,movement),(column*256,line*204+24));draw.text((column*256+5,line*204+5),f"{key} / actual sprite {row['clipFrame']}",fill='white')
sheet.save(out/'movement-run-game-contact.jpg',quality=95)
subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-framerate','60','-i',str(movement/'frame_%04d.jpg'),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(out/'movement-runtime-review.mp4')],check=True)
sequence=out/'sequence-runtime-frames';rows=list(csv.DictReader((sequence/'capture.csv').open()));groups=collections.defaultdict(list)
for row in rows:groups[row['movie'] or row['phase']].append(row)
keys=[k for k in groups if k not in ('home',)]
sheet=Image.new('RGB',(4*384,((len(keys)+3)//4)*242),(20,29,37));draw=ImageDraw.Draw(sheet)
for n,key in enumerate(keys):
    row=groups[key][len(groups[key])//2];im=Image.open(sequence/f"frame_{int(row['frame']):04d}.jpg");im.thumbnail((384,216))
    x=n%4*384;y=n//4*242;sheet.paste(im,(x,y+24));draw.text((x+5,y+5),key,fill='white')
sheet.save(out/'sequence-game-contact.jpg',quality=95)
concat=sequence/'timing.ffconcat';lines=['ffconcat version 1.0']
for n,row in enumerate(rows):
    lines.append("file '"+str(sequence/f"frame_{int(row['frame']):04d}.jpg").replace('\\','/')+"'")
    if n+1<len(rows):lines.append(f"duration {max(.001,float(rows[n+1]['realtime'])-float(row['realtime'])):.6f}")
concat.write_text('\n'.join(lines)+'\n')
subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-f','concat','-safe','0','-i',str(concat),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-fps_mode','vfr','-c:v','libx264','-crf','18','-pix_fmt','yuv420p',str(out/'sequence-runtime-review.mp4')],check=True)
summary={k:dict(frames=len(v),first=float(v[0]['realtime']),last=float(v[-1]['realtime']),voiceClips=sorted(set(r['voiceClip'] for r in v if r['voiceClip'])),voicePlayed=any(r['voicePlaying']=='True' for r in v),voiceRmsMax=max(float(r.get('voiceRms') or 0) for r in v),listenerRmsMax=max(float(r.get('listenerRms') or 0) for r in v)) for k,v in groups.items()}
changes=[]
for a,b in zip(rows,rows[1:]):
    if (a['inHome'],a['node'])!=(b['inHome'],b['node']):changes.append(dict(frame=b['frame'],phase=b['phase'],before=[a['inHome'],a['node']],after=[b['inHome'],b['node']],movieCover=b['opaque'],coveredCommits=b['coveredCommits'],debugSetup=b['phase'] in ('exit_icon','home_control') and b['inHome']=='False'))
(out/'sequence-runtime-validation.json').write_text(json.dumps(dict(actualFrameCount=len(rows),silentScreenCapture=True,sourceTiming='logged realtime; VFR review',phases=summary,worldChanges=changes),indent=2)+'\n')
# Native runtime seam samples and one full screenshot of the fixed door sign.
seam=groups['c10_death_home'][-3:]+groups['c01_home_rise'][:3]
sheet=Image.new('RGB',(3*512,2*256),(20,29,37));draw=ImageDraw.Draw(sheet)
for n,row in enumerate(seam):
    im=Image.open(sequence/f"frame_{int(row['frame']):04d}.jpg");im.thumbnail((512,230));x=n%3*512;y=n//3*256
    sheet.paste(im,(x,y+24));draw.text((x+5,y+5),f"{row['movie']} actual GameView {row['frame']}",fill='white')
sheet.save(out/'death-home-runtime-join.jpg',quality=95)
if not (out/'exit-icon-inspection.json').exists():
    icon=groups['exit_icon'][len(groups['exit_icon'])//2]
    Image.open(sequence/f"frame_{int(icon['frame']):04d}.jpg").save(out/'exit-icon-runtime.jpg',quality=95)
for file in ['movement-runtime-review.mp4','sequence-runtime-review.mp4']:
    subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-i',str(out/file),'-f','null','-'],check=True)
print(json.dumps(dict(movementFrames=len(list(movement.glob('*.jpg'))),sequenceFrames=len(rows),worldChanges=changes,phases=summary),indent=2))
