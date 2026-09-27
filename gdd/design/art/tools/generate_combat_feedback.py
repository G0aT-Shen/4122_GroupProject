"""Original restrained pixel combat VFX and synthesized preview SFX; no external assets."""
from pathlib import Path
from PIL import Image,ImageDraw
import math,random,wave,struct
ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Assets/_Project/Art/CombatEffects'
OUT.mkdir(parents=True,exist_ok=True)
INK='#0E1420'; BONE='#D9D2C0'; PAPER='#C9A86A'; FOG='#4A6070'; GREY='#2E3B4E'
def atlas(name,size,count,draw):
    sheet=Image.new('RGBA',(size[0]*count,size[1]))
    for i in range(count):
        im=Image.new('RGBA',size); draw(im,i,count);sheet.paste(im,(size[0]*i,0))
    sheet.save(OUT/(name+'.png'))
def slash(im,i,n):
    d=ImageDraw.Draw(im); t=i/(n-1); start=-100+100*t; end=start+80-25*t
    r=44+8*t
    def arc(rad):
        return [(round(58+math.cos(math.radians(start+(end-start)*j/22))*rad),round(64+math.sin(math.radians(start+(end-start)*j/22))*rad*.8)) for j in range(23)]
    pts=arc(r)+list(reversed(arc(r-5*(1-t)-2)))
    d.polygon(pts,fill=PAPER,outline=INK)
    d.line(arc(r-1),fill=BONE,width=2)
    if i<5:d.line(arc(r-10),fill=FOG,width=1)
def impact(im,i,n):
    d=ImageDraw.Draw(im); t=i/(n-1); r=3+14*t
    for j in range(6):
        a=j*math.pi/3
        x,y=24+math.cos(a)*r,24+math.sin(a)*r*.7
        length=max(1,7-i)
        d.line([(round(x),round(y)),(round(x+math.cos(a)*length),round(y+math.sin(a)*length))],fill=BONE if j%2 else PAPER,width=2 if i<3 else 1)
    if i<3:d.rectangle((22,22,26,26),fill=PAPER)
def skill(im,i,n):
    d=ImageDraw.Draw(im); r=15+i*8
    for j in range(8):
        a=j*45+3
        d.arc((80-r,80-r*.65,80+r,80+r*.65),a,a+32,fill=FOG if i>4 else PAPER,width=max(1,4-i//2))
    if i<5:
        for j in range(5):
            a=j*2*math.pi/5
            x,y=80+math.cos(a)*r,80+math.sin(a)*r*.65
            d.line([(80,80),(round(80+math.cos(a+.12)*r*.65),round(80+math.sin(a+.12)*r*.65)),(round(x),round(y))],fill=GREY,width=2)
        d.arc((80-r+4,80-r*.65+3,80+r-4,80+r*.65-3),200,275,fill=BONE,width=1)
def dust(im,i,n):
    d=ImageDraw.Draw(im)
    for j in range(4):
        x=52-i*3-j*8;y=24+(j%2*2-1)*(3+j*2);l=max(1,13-i*2)
        d.line((x-l,y,x,y),fill=FOG if j%2 else GREY,width=2)
atlas('fx_cane_slash',(128,128),8,slash)
atlas('fx_impact',(48,48),6,impact)
atlas('fx_brass_breaker',(160,160),8,skill)
atlas('fx_dash_dust',(96,48),6,dust)
rng=random.Random(4122)
def sound(name,duration,kind):
    rate=22050;data=[]
    noise=0
    for i in range(int(rate*duration)):
        t=i/rate; u=t/duration
        noise=noise*.65+rng.uniform(-1,1)*.35
        if kind=='swing': val=noise*math.sin(math.pi*u)**2*.5
        elif kind=='dash': val=noise*(1-u)**2*.45
        elif kind=='hit': val=(noise*.6+math.sin(2*math.pi*(130*t-90*t*t))*.4)*math.exp(-u*7)*.65
        else: val=(noise*.45+math.sin(2*math.pi*(95*t-40*t*t))*.55)*math.exp(-u*6)*.65
        val*=min(1,t/.004)
        data.append(struct.pack('<h',int(max(-.8,min(.8,val))*32767)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes(b''.join(data))
sound('sfx_cane_swing',.16,'swing')
sound('sfx_cane_impact',.17,'hit')
sound('sfx_dash',.2,'dash')
sound('sfx_brass_breaker',.32,'skill')
print(OUT)
