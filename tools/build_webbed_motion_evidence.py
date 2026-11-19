"""Build review media from recorded Unity cameras and existing sprite pixels."""
import csv, json, shutil, subprocess
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT=Path(__file__).resolve().parents[1]
EVIDENCE=ROOT/'docs/evidence/current/webbed-directional-motion-2026-11-15'
CAPTURE=ROOT/'Temp/WebbedDirectionalMotion/runtime-final-gait'
NEW=ROOT/'Assets/_Project/Resources/WebbedJuvenileMotion'
OLD=ROOT/'Assets/_Project/Resources/WebbedJuvenilePilot'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',17)
FFMPEG=ROOT/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
DIRS=['n','ne','e','se','s','sw','w','nw']
LABELS=['北','东北','东','东南','南','西南','西','西北']

def sprite(action,d,frame):
    if action=='attack' and d in ['e','w']:
        im=Image.open(OLD/'attack_e'/f'{frame:03d}.png').convert('RGBA')
        return ImageOps.mirror(im) if d=='w' else im
    return Image.open(NEW/f'{action}_{d}'/f'{frame:03d}.png').convert('RGBA')

def overview():
    frames=[]
    for i in range(72):
        board=Image.new('RGB',(896,680),'#26333e');draw=ImageDraw.Draw(board)
        draw.text((12,8),'蹼裔幼体 · 八向移动 / 四向攻击',fill='white',font=FONT)
        for k,d in enumerate(DIRS):
            x=k%4*224;y=38+k//4*210
            im=sprite('walk',d,i%16).crop((48,80,224,240)).resize((220,200),Image.Resampling.NEAREST)
            board.paste(im,(x+2,y+10),im);draw.text((x+10,y+2),'移动 · '+LABELS[k],fill='white',font=FONT)
        for k,d in enumerate(['n','e','s','w']):
            x=k*224;y=458
            im=sprite('attack',d,min(i%36,27)).crop((48,80,224,240)).resize((220,200),Image.Resampling.NEAREST)
            board.paste(im,(x+2,y+10),im)
            draw.text((x+10,y+2),'攻击 · '+{'n':'北','e':'东（原有）','s':'南','w':'西（原有镜像）'}[d],fill='white',font=FONT)
        frames.append(board)
    frames[0].save(EVIDENCE/'overview.gif',save_all=True,append_images=frames[1:],duration=42,loop=0,disposal=2)
    frames[14].save(EVIDENCE/'overview.png')

def runtime():
    assert (CAPTURE/'complete.txt').exists(), 'Only publish a completed final capture.'
    rows=list(csv.DictReader((CAPTURE/'capture.csv').open()))
    assert len(rows)==672
    for kind in ['game','close']:
        subprocess.run([str(FFMPEG),'-y','-loglevel','error','-framerate','24','-i',str(CAPTURE/kind/'%04d.jpg'),
            '-c:v','libx264','-crf','20','-pix_fmt','yuv420p','-movflags','+faststart',str(EVIDENCE/f'runtime-{kind}.mp4')],check=True)
    for name in ['capture.csv','assertions.txt','complete.txt']:
        shutil.copy2(CAPTURE/name,EVIDENCE/('runtime-'+name))
    shots=[('walk_'+d,16) for d in DIRS]+[('hit_'+d,14) for d in ['n','e','s','w']]
    board=Image.new('RGB',(1920,900),'#18252e');draw=ImageDraw.Draw(board)
    for k,(take,frame) in enumerate(shots):
        row=next(r for r in rows if r['take']==take and int(r['localFrame'])==frame)
        image=Image.open(CAPTURE/'close'/f"{int(row['index']):04d}.jpg").resize((480,270))
        x=k%4*480;y=k//4*300+30;board.paste(image,(x,y))
        draw.text((x+8,y-25),f"{take} · clip {row['clipFrame']} · HP {row['playerHP']}",font=FONT,fill='white')
    board.save(EVIDENCE/'runtime-contact.jpg',quality=93)
    row=next(r for r in rows if r['take']=='hit_s' and int(r['localFrame'])==14)
    shutil.copy2(CAPTURE/'game'/f"{int(row['index']):04d}.jpg",EVIDENCE/'runtime-game-scale.jpg')
    result=dict(scene='Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity',actualRoom=True,
        framesPerCamera=672,fixedSimulationFps=24,performanceMeasurement=False,
        productionPilotCount=1,firstWaveEnemyCountBeforeHiding=3,otherEnemiesHiddenForCapture=2,
        temporaryPlayerHP=100,temporaryEnemyHP=100,originalDashAndWeaponMethods=True,
        gameplayOrthographicSize=json.loads((CAPTURE/'runtime-result.json').read_text())['z'],
        assertions=(CAPTURE/'assertions.txt').read_text().splitlines())
    (EVIDENCE/'runtime-result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

if __name__=='__main__':
    overview();runtime()
