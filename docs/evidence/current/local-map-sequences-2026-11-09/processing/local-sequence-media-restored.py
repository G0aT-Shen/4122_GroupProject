import csv, json, subprocess, wave
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

root=Path('E:/4122Game/4122_GroupProject')
p=root/'docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored'
ff=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
rows=list(csv.DictReader((p/'capture.csv').open()))
state=json.loads((p/'runtime-state.json').read_text(encoding='utf-8-sig'))
t0=float(rows[0]['realtime']); rate=48000
end=float(rows[-1]['realtime'])-t0+1/15
mix=np.zeros((round(end*rate),2),dtype=np.float32)
cache={}
def source(path):
    if path not in cache:
        proc=subprocess.run([str(ff),'-loglevel','error','-i',str(path),'-f','f32le','-ac','2','-ar',str(rate),'pipe:1'],stdout=subprocess.PIPE,check=True)
        cache[path]=np.frombuffer(proc.stdout,dtype='<f4').reshape(-1,2)
    return cache[path]

concat=[]
for i,r in enumerate(rows):
    start=float(r['realtime'])-t0
    finish=float(rows[i+1]['realtime'])-t0 if i+1<len(rows) else end
    path=p/'frames'/('frame_%04d.jpg'%int(r['frame']))
    concat.extend(["file '%s'"%path.as_posix(),'duration %.6f'%(finish-start)])
    lo=round(start*rate);hi=min(len(mix),round(finish*rate))
    for kind,folder,gain in [('music','Music',float(r['musicVolume'])),('voice','Dialogue',10**(-3/20)*state['voiceVolume'])]:
        if r[kind+'Playing']!='True' or not r[kind+'Clip']:continue
        audio=source(root/'Assets/_Project/Resources/Audio'/folder/(r[kind+'Clip']+'.wav'))
        idx=round(float(r[kind+'Time'])*rate)+np.arange(hi-lo)
        valid=idx<len(audio)
        mix[lo:hi][valid]+=audio[idx[valid]]*gain*state['masterVolume']
concat.append("file '%s'"%path.as_posix())
(p/'frames.ffconcat').write_text('\n'.join(concat)+'\n',encoding='utf-8')
peak=float(np.max(np.abs(mix)));normalization=min(1,.98/max(peak,.001))
with wave.open(str(p/'preview-mix.wav'),'wb') as out:
    out.setnchannels(2);out.setsampwidth(2);out.setframerate(rate)
    out.writeframes((mix*normalization*32767).astype('<i2').tobytes())
subprocess.run([str(ff),'-y','-loglevel','error','-safe','0','-f','concat','-i',str(p/'frames.ffconcat'),'-i',str(p/'preview-mix.wav'),'-map','0:v','-map','1:a','-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-c:v','libx264','-crf','19','-preset','fast','-pix_fmt','yuv420p','-fps_mode','vfr','-c:a','aac','-b:a','160k','-shortest','-movflags','+faststart',str(p/'restored-sequences.mp4')],check=True)
home=next(float(r['realtime'])-t0 for r in rows if r['phase']=='homecoming_in_map')
subprocess.run([str(ff),'-y','-loglevel','error','-ss',str(home),'-i',str(p/'restored-sequences.mp4'),'-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-c:a','aac','-movflags','+faststart',str(p/'homecoming-sample.mp4')],check=True)
phases={s:dict(frames=len(rs),voiceFrames=sum(r['voicePlaying']=='True' for r in rs),musicFrames=sum(r['musicPlaying']=='True' for r in rs),musicPeakRms=max(float(r['musicRms']) for r in rs),listenerPeakRms=max(float(r['listenerRms']) for r in rs),fromSeconds=float(rs[0]['realtime'])-t0,toSeconds=float(rs[-1]['realtime'])-t0) for s in dict.fromkeys(r['phase'] for r in rows) for rs in [[r for r in rows if r['phase']==s]]}
assert phases['boarding_no_voice']['voiceFrames']==phases['sailing_with_music']['voiceFrames']==0
assert all(r['conversation']=='True' for r in rows if r['voicePlaying']=='True')
movies=list(dict.fromkeys(r['movie'] for r in rows if r['movie'] and r['movie']!='map_homecoming'))
assert movies==['c03_board','c04_sit','c05_depart','c06_arrive'],movies
assert phases['sailing_with_music']['musicFrames']>90 and phases['sailing_with_music']['musicPeakRms']>0
assert all(r['musicCue']=='Exploration' for r in rows if r['phase'] in ['boarding_no_voice','dialogue_voice','sailing_with_music'])
audit=dict(author='Shen Hanyang',frameCount=len(rows),seconds=end,movies=movies,phases=phases,voiceOnlyWithVisibleDialogue=True,musicCueDuringFerry='Exploration',previewAudio='Original BGM and NPC WAVs reconstructed from logged playback times and source gains; not a live AudioListener recording; ambience omitted.',previewNormalization=normalization,homecomingStart=home)
(p/'runtime-audit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf-8')
selected=[]
for movie in ['c03_board','c04_sit',None,'c05_depart','c06_arrive','home']:
    candidates=[r for r in rows if (r['conversation']=='True' if movie is None else r['phase']=='homecoming_in_map' if movie=='home' else r['movie']==movie)]
    selected.append((movie or 'dialogue',candidates[len(candidates)//2]))
contact=Image.new('RGB',(1440,620),(16,27,34));draw=ImageDraw.Draw(contact)
for i,(label,r) in enumerate(selected):
    image=Image.open(p/'frames'/('frame_%04d.jpg'%int(r['frame']))).convert('RGB');image.thumbnail((480,270))
    x=(i%3)*480;y=(i//3)*310
    draw.text((x+12,y+7),label,fill='#e8d29d');contact.paste(image,(x,y+32))
contact.save(p/'contact.jpg')
r=selected[1][1]
Image.open(p/'frames'/('frame_%04d.jpg'%int(r['frame']))).save(p/'poster.jpg')
print(json.dumps(audit,ensure_ascii=False))
