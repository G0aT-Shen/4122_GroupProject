"""Contact sheets and small animated previews at fixed camera/anchor."""
from pathlib import Path
import json,shutil
from PIL import Image,ImageDraw,ImageFont
from package_webbed_delivery import ROOT,SOURCE,OUT,RAW,normalize,FONT,DIRS
P=OUT/'previews';P.mkdir(parents=True,exist_ok=True)
BG='#26333e'

def sheet(action,style='clay',raw=False):
    base=(RAW if raw else OUT)/style/action;files=sorted(base.glob('*.png'));cols=7 if action.startswith('attack') else 4
    rows=(len(files)+cols-1)//cols;board=Image.new('RGB',(cols*188,rows*224+32),BG);draw=ImageDraw.Draw(board)
    draw.text((10,5),action+' / '+style+' / 每一帧',font=FONT,fill='white')
    for i,file in enumerate(files):
        im=normalize(file,False) if raw else Image.open(file).convert('RGBA')
        crop=im.crop((46,48,210,224)).resize((164,176),Image.Resampling.NEAREST);x=i%cols*188+12;y=i//cols*224+60
        board.paste(crop,(x,y),crop);draw.text((x,y-24),file.stem,font=FONT,fill='#c0d0d8')
    dest=P/style/(action+'-all-frames.png');dest.parent.mkdir(exist_ok=True);board.save(dest)

def motion(kind,dirs,frames,cols):
    images=[];rows=(len(dirs)+cols-1)//cols
    box=(48,48,208,224) if kind=='attack' else (64,104,192,224)
    cw=(box[2]-box[0])*2;ch=(box[3]-box[1])*2+32
    for f in range(frames):
        board=Image.new('RGB',(cw*cols,ch*rows),BG);draw=ImageDraw.Draw(board)
        for i,k in enumerate(dirs):
            im=Image.open(OUT/'skin'/f'{kind}_{k}'/f'{f:03d}.png').convert('RGBA').crop(box).resize((cw,ch-32),Image.Resampling.NEAREST)
            x=i%cols*cw;y=i//cols*ch;board.paste(im,(x,y+32),im);draw.text((x+10,y+6),k.upper()+f' · {f:02d}',font=FONT,fill='white')
        images.append(board)
    name='attack-four-directions' if kind=='attack' else 'walk-eight-directions'
    images[0].save(P/(name+'.gif'),save_all=True,append_images=images[1:],duration=85 if kind=='attack' else 95,loop=0,disposal=2)
    images[14 if kind=='attack' else 0].save(P/(name+'.png'))

def context():
    board=Image.new('RGB',(960,320),'#283740');draw=ImageDraw.Draw(board)
    draw.text((20,15),'相同 PPU 48 · 原生显示尺寸 · 左为当前主角，右为原小怪与三渲二候选',font=FONT,fill='white')
    hero=Image.open(ROOT/'Assets/_Project/Resources/CA01VideoTrial/idle_f.png').crop((0,0,256,160)).convert('RGBA')
    old=Image.open(ROOT/'Assets/_Project/Resources/WebbedJuvenileMotion/idle_s.png').convert('RGBA')
    for i,(label,im,anchor) in enumerate([('当前主角',hero,132),('原小怪',old,208),('新候选 S',Image.open(OUT/'skin/idle_s.png').convert('RGBA'),208),('新候选 E',Image.open(OUT/'skin/idle_e.png').convert('RGBA'),208)]):
        x=120+i*240;board.paste(im,(x-128,250-anchor),im);draw.text((x-50,277),label,font=FONT,fill='#d6e3e8')
    draw.line((20,250,940,250),fill='#576a75');board.save(P/'player-native-scale.png')
    board.resize((1920,640),Image.Resampling.NEAREST).save(P/'player-native-scale-2x.png')
    hero.save(OUT/'current-player.png');old.save(OUT/'original-enemy.png')
    for d in DIRS:shutil.copy2(SOURCE/f'textures/reference_{d}.png',OUT/f'reference_{d}.png')

def main(raw=False):
    for d in DIRS:sheet('walk_'+d,'clay',raw)
    for d in ['s','e','n','w']:sheet('attack_'+d,'clay',raw)
    if raw:return
    for d in DIRS:sheet('walk_'+d,'skin')
    for d in ['s','e','n','w']:sheet('attack_'+d,'skin')
    motion('attack',['s','e','n','w'],28,4);motion('walk',DIRS,16,4)
    frames=[]
    for f in range(48):
        im=Image.open(OUT/'skin/turntable'/f'{f:03d}.png').convert('RGBA').crop((64,104,192,224)).resize((512,480),Image.Resampling.NEAREST)
        b=Image.new('RGB',im.size,BG);b.paste(im,(0,0),im);frames.append(b)
    frames[0].save(P/'turntable.gif',save_all=True,append_images=frames[1:],duration=85,loop=0,disposal=2)
    context()
    print('Created fixed-scale review sheets and animated previews.')
if __name__=='__main__':
    import sys
    main('--raw-clay' in sys.argv)
