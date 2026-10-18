"""Current original native-grid combat effects for the PixelVfxTrial resource library.

Every shape is drawn directly to its final pixel grid. Directions are evaluated
geometrically before rasterization; no image rotations, scaling, blur, gradients,
additive halos, downloaded art, or translucent pixels enter the runtime sheets.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"Assets/_Project/Resources/PixelVfxTrial"
PREVIEW=ROOT/"docs/evidence/current/pixel-vfx-trial-2026-10-18"
PALETTE={
    "ink":"#0E1420","night":"#1C2637","stone":"#2E3B4E","mist":"#4A6070",
    "teal":"#3E6B5E","bone":"#D9D2C0","brass":"#C9A86A","ember":"#E8933C",
    "gold":"#F2C879","rust":"#8C3B3B","purple":"#6B4A78","magenta":"#C4306B",
}


def clamp(value,lo=0.,hi=1.):return min(hi,max(lo,value))


class Pixel:
    def __init__(self,width,height,sector=0):
        self.width,self.height=width,height
        self.image=Image.new("RGBA",(width,height))
        self.draw=ImageDraw.Draw(self.image)
        self.angle=math.radians(sector*45)

    def xy(self,p):
        x,y=p;c,s=math.cos(self.angle),math.sin(self.angle)
        return round(self.width/2+x*c-y*s),round(self.height/2-x*s-y*c)

    def poly(self,points,color):
        self.draw.polygon([self.xy(p) for p in points],fill=PALETTE.get(color,color))

    def line(self,points,color,width=1):
        self.draw.line([self.xy(p) for p in points],fill=PALETTE.get(color,color),width=width,joint="curve")

    def clear(self,points):self.draw.polygon([self.xy(p) for p in points],fill=(0,0,0,0))

    def diamond(self,x,y,rx,ry,color):self.poly([(x-rx,y),(x,y+ry),(x+rx,y),(x,y-ry)],color)

    def ribbon(self,points,widths,color):
        sides=[[],[]]
        for i,(x,y) in enumerate(points):
            left=points[max(0,i-1)];right=points[min(len(points)-1,i+1)]
            dx,dy=right[0]-left[0],right[1]-left[1];length=max(.01,math.hypot(dx,dy))
            nx,ny=-dy/length,dx/length
            half=widths[i]/2
            sides[0].append((x+nx*half,y+ny*half));sides[1].append((x-nx*half,y-ny*half))
        self.poly(sides[0]+list(reversed(sides[1])),color)

    def arc(self,r,a0,a1,width,color,cx=0,cy=0,ys=.68,taper=True):
        n=max(4,round(abs(a1-a0)/5))
        points=[];widths=[]
        for i in range(n+1):
            t=i/n;a=math.radians(a0+(a1-a0)*t)
            points.append((cx+r*math.cos(a),cy+r*ys*math.sin(a)))
            widths.append(max(.6,width*(math.sin(math.pi*t)**.55 if taper else 1)))
        self.ribbon(points,widths,color)

    def spark(self,x,y,angle,length,width,color):
        a=math.radians(angle);dx,dy=math.cos(a),math.sin(a);nx,ny=-dy,dx
        self.poly([(x-dx*length*.22,y-dy*length*.22),(x+nx*width,y+ny*width),
                   (x+dx*length,y+dy*length),(x-nx*width*.5,y-ny*width*.5)],color)

    def finish(self):
        alpha=self.image.getchannel("A")
        border=alpha.filter(ImageFilter.MaxFilter(3))
        under=Image.new("RGBA",self.image.size,PALETTE["ink"]);under.putalpha(border)
        under.alpha_composite(self.image)
        box=under.getbbox()
        assert box and min(box[:2])>=1 and box[2]<self.width and box[3]<self.height,(self.image.size,box)
        assert set(np.unique(np.asarray(under)[:,:,3]))<={0,255}
        return under


def slash(kind,index,count,sector):
    p=Pixel(144,144,sector);t=index/(count-1)
    if kind==1:
        starts=[-112,-112,-98,-74,-43,-9,20,44]
        ends=[-64,-18,42,91,111,116,120,122]
        width=[3,8,13,15,12,8,5,2][index]
        r=48
        p.arc(r,starts[index],ends[index],width,"ember",ys=.76)
        p.arc(r+1,starts[index]+4,ends[index],width*.65,"brass",ys=.76)
        p.arc(r+2,starts[index]+9,ends[index]-1,max(1,width*.24),"gold",ys=.76)
        if index<6:p.arc(r+3,starts[index]+14,ends[index]-5,max(1,width*.105),"bone",ys=.76)
        if 1<=index<=5:p.arc(r-9,starts[index]+18,ends[index]-20,2,"teal",ys=.76)
        if index>=4:
            for k in range(2):
                a=ends[index]-16-k*35
                x=(r+7+3*(index-4))*math.cos(math.radians(a));y=(r+7)*.76*math.sin(math.radians(a))
                p.spark(x,y,a+85,max(2,9-(index-4)*2),1.5,"gold" if k==0 else "brass")
    elif kind==2:
        starts=[55,92,135,171,204,226,238,248]
        ends=[-16,-30,-43,-56,-68,-73,-78,-82]
        width=[3,7,10,11,9,6,4,2][index]
        p.arc(39,starts[index],ends[index],width,"mist",cx=6,ys=.76)
        p.arc(39,starts[index]-5,ends[index]+2,width*.7,"teal",cx=6,ys=.76)
        p.arc(41,starts[index]-12,ends[index]+6,max(1,width*.22),"bone",cx=6,ys=.76)
        if 2<=index<=5:
            a=math.radians(ends[index]);x=6+39*math.cos(a);y=39*.76*math.sin(a)
            p.ribbon([(x,y),(x-10,y+4),(x-15,y+12)],[6,4,.6],"brass")
            p.line([(x-1,y+1),(x-10,y+5)],"gold",1)
        if index>=4:
            p.arc(50,starts[index]-10,starts[index]-43,max(1,7-index),"purple",cx=6,ys=.76)
            p.spark(-34-(index-4)*3,-8,145,8-index*.6,1.3,"teal")
    else:
        # A tall, falling cleave with a second inward edge, not a rotated sweep.
        height=[25,39,51,58,59,55,48,42][index]
        widths=[3,7,12,16,13,9,5,2][index]
        points=[(-7,height),(10,height-9),(29,height-28),(41,8),(35,-22),(21,-42)]
        if index==0:points=points[:3]
        p.ribbon(points,[max(.7,widths*math.sin(math.pi*(i+1)/(len(points)+1))) for i in range(len(points))],"teal")
        p.ribbon([(x+2,y) for x,y in points],[max(.6,widths*.60*math.sin(math.pi*(i+1)/(len(points)+1))) for i in range(len(points))],"brass")
        p.ribbon([(x+3,y) for x,y in points],[max(.6,widths*.20) for _ in points],"gold")
        if index<5:p.line([(x+4,y) for x,y in points[1:-1]],"bone",1)
        if 2<=index<=5:
            p.ribbon([(13,39),(24,22),(25,-4),(13,-24)],[1,3,4,.6],"mist")
        if index>=3:
            for a in (15,60,145):
                length=max(2,12-(index-3)*2)
                p.spark(23+(index-3)*2,-40,a,length,2,"brass" if a!=60 else "teal")
    return p.finish()


def rings(p,index,count,kind="tidal"):
    t=index/(count-1);radius=12+52*t
    segments=[(8,64),(78,140),(157,207),(224,277),(294,345)]
    for band,offset in enumerate((0,-10)):
        r=max(4,radius+offset);width=max(1,7*(1-t)-band*1.5)
        for k,(a,b) in enumerate(segments):
            drift=index*3*(1 if band==0 else -1)
            p.arc(r,a+drift,b+drift,width,"teal" if band==0 else "mist",cy=-13,ys=.48,taper=False)
            if index<6 and band==0:p.arc(r+1,a+drift+5,b+drift-8,1,"bone" if k%2==0 else "brass",cy=-13,ys=.48,taper=False)
    if index<=4:
        h=[29,45,39,28,12][index]
        p.poly([(-14,-10),(-9,7),(-11,h*.6),(-3,h*.45),(0,h),(5,h*.48),(12,h*.73),(10,8),(18,-10)],"mist")
        p.poly([(-8,-9),(-4,12),(0,h-4),(4,14),(10,-9)],"teal")
        p.ribbon([(0,-7),(1,h*.44),(0,h-6)],[4,3,.6],"bone")
        p.clear([(-2,2),(2,6),(0,14),(-3,10)])
    for k,a in enumerate((15,55,128,169,218,283,327)):
        rad=math.radians(a);r=18+index*5
        x=r*math.cos(rad);y=-12+r*.45*math.sin(rad)+math.sin(t*math.pi)*(10+k%3*4)
        size=max(1.5,4.5-t*3)
        p.poly([(x-size,y),(x-size*.4,y+size),(x+size,y+size*.5),(x+size*.5,y-size)],"stone")
        p.line([(x-size*.4,y+size),(x+size,y+size*.5)],"brass" if k%2==0 else "mist",1)


def skill(index,count):
    p=Pixel(160,128);rings(p,index,count)
    return p.finish()


def impact(index,count,hurt=False):
    p=Pixel(96,96);t=index/(count-1)
    colors=("purple","magenta","rust") if hurt else ("brass","gold","teal")
    length=[11,27,34,35,35,36][index]
    for k,a in enumerate((12,69,144,201,260,325)):
        if index>=4 and k%2==1:continue
        r=3+index*2.5
        x=r*math.cos(math.radians(a));y=r*math.sin(math.radians(a))
        p.spark(x,y,a,max(2,length-r-(k%2)*5),max(.9,4.8*(1-t)),colors[k%3])
        if index<4:p.spark(x,y,a,max(1,length-r-4),max(.6,1.6*(1-t)),"bone")
    if index<3:
        size=[4,8,4][index]
        p.diamond(0,0,size,size,"bone" if not hurt else "rust")
        if index==2:p.diamond(0,0,2,2,"ink")
    elif hurt:p.arc(13+index*3,25,145,2,"purple",ys=.85)
    return p.finish()


def dash(index,count,sector):
    p=Pixel(128,128,sector);t=index/(count-1)
    for k,(y,length) in enumerate(((15,45),(0,59),(-14,39))):
        x=-7-index*3
        if index<2:x+=14
        points=[(x-length*.55,y-4),(x-length*.2,y),(x+length*.30,y+3),(x+length*.52,y+1)]
        w=max(.8,7*(1-t))
        p.ribbon(points,[.6,w,w*.65,.6],"mist" if k!=1 else "teal")
        if index<5:p.line(points[1:],"bone" if k==1 else "brass",1)
    if index<=3:
        p.spark(13,0,0,12-index*2,2,"teal")
    return p.finish()


def dust(index,count):
    p=Pixel(112,80);t=index/(count-1)
    for k in range(7):
        a=math.pi*(.12+k*.135);r=8+index*4
        x=r*math.cos(a)*1.25;y=-12+math.sin(a)*(8+index*2)+math.sin(math.pi*t)*8
        s=max(1.2,(7-k%3)*(1-t*.75))
        p.poly([(x-s,y-s*.35),(x-s*.5,y+s*.5),(x+s*.4,y+s),(x+s,y),(x+s*.25,y-s*.7)],"stone" if k%2 else "mist")
        if index<5:p.line([(x-s*.5,y+s*.5),(x+s*.4,y+s)],"teal" if k%2 else "brass",1)
    if index<4:p.arc(17+index*5,195,345,max(1,4-index),"teal",cy=-12,ys=.30)
    return p.finish()


def flame(p,index,count,small=False):
    t=index/(count-1)
    heights=([27,42,47,48,40,33,23,12] if not small else [19,31,37,35,29,22,15,8])
    h=heights[index];base=-33 if not small else -27
    outer=[(-21,base),(-29,base+14),(-25,base+27),(-19,base+22),(-17,base+43),
           (-9,base+35),(-5,base+h+18),(2,base+h+33),(5,base+h+10),(16,base+h+21),
           (14,base+34),(24,base+41),(21,base+22),(27,base+12),(18,base),(3,base-6)]
    # Late flame collapses into isolated ascending tongues, using fresh shapes.
    if index>=5:
        outer=[(x*.75,y+(index-5)*4) for x,y in outer]
    p.poly(outer,"ember")
    p.poly([(-16,base+4),(-17,base+22),(-10,base+17),(-8,base+h+3),(-2,base+h+14),(3,base+24),(11,base+33),(13,base+12),(18,base+3),(3,base-2)],"brass")
    p.poly([(-8,base+3),(-9,base+17),(-3,base+13),(0,base+h-3),(5,base+22),(9,base+11),(7,base+1)],"gold")
    p.ribbon([(-2,base+3),(0,base+16),(1,base+29)],[4,3,.6],"bone")
    p.clear([(-17,base+9),(-12,base+14),(-12,base+21),(-17,base+18)])
    if index in (2,3,4):
        p.spark(-29,base+h-3,112,8,2,"brass");p.spark(27,base+h+7,78,6,1.5,"gold")


def occult(p,index,count,stealth=False):
    t=index/(count-1);r=19+index*3
    width=max(1,7-index*.7)
    for k in range(3 if stealth else 4):
        a=k*(120 if stealth else 90)+index*6
        p.arc(r,a+8,a+69,width,"purple" if not stealth else "night",ys=.86)
        p.arc(r+2,a+15,a+63,max(1,width*.30),"magenta" if not stealth else "mist",ys=.86)
        if not stealth and index<5:p.arc(r+3,a+30,a+50,1,"bone",ys=.86)
    if index<5:
        p.diamond(0,0,7+index*2,11+index*2,"purple" if not stealth else "mist")
        p.clear([(-4-index,-1),(0,7+index),(4+index,0),(0,-7-index)])
    else:
        p.spark(-17-index,7,130,7-index*.4,1.4,"purple" if not stealth else "mist")


def maw(p,index,count,healing=False):
    t=index/(count-1);gap=[28,23,17,11,7,10,16,22][index]
    base="teal" if healing else "purple";tip="bone" if healing else "rust"
    for sign in (-1,1):
        points=[(-40,sign*gap),(-30,sign*(gap+15)),(-10,sign*(gap+22)),(13,sign*(gap+18)),(35,sign*(gap+6)),(41,sign*(gap-3))]
        p.ribbon(points,[1,5,7,7,4,.7],base)
        p.line(points[1:-1],"mist" if healing else "magenta",1)
        for k,x in enumerate((-24,-9,7,22)):
            y=sign*(gap+10+(8 if k in (1,2) else 0))
            p.poly([(x-4,y),(x+4,y-sign*2),(x+1,y-sign*(10 if k%2 else 8))],tip)
            p.line([(x-2,y),(x+2,y-sign*2)],"bone" if not healing else "brass",1)
    if healing:
        for k in range(4):
            a=math.radians(k*90+30);r=18+index*2
            p.diamond(math.cos(a)*r,math.sin(a)*r+index*2,2,4,"teal")
    elif index in (2,3,4):p.diamond(0,0,3,8,"magenta")


def shield(p,index,count,kind="shield",state=False):
    t=index/max(1,count-1)
    r=41 if state else 33+min(index,3)*3
    sy=.98
    points=[(-r,25),(-r*.55,r),(.0,r+2),(r*.55,r),(r,25),(r*.82,-12),(r*.48,-31),(0,-45),(-r*.48,-31),(-r*.82,-12),(-r,25)]
    colors={"shield":("teal","mist"),"sun_shield":("brass","gold"),"night_shield":("purple","magenta"),"maw_shield":("teal","rust")}
    primary,secondary=colors[kind]
    p.ribbon(points,[3 if state else max(1,6-t*3)]*len(points),primary)
    p.line([(x*.94,y*.94) for x,y in points[:5]],secondary,1)
    # Deliberate contour gaps and rivets preserve a large fully transparent core.
    p.clear([(-r-3,7),(-r+4,10),(-r+4,17),(-r-3,14)])
    p.clear([(r-5,-10),(r+2,-14),(r+2,-20),(r-5,-15)])
    for x,y in ((-r*.55,r),(r*.55,r),(0,-43)):
        p.diamond(x,y,2,3,"bone")
    if kind=="sun_shield":
        p.arc(13,15,165,3,"gold",cy=23,ys=.8,taper=False)
        for a in (35,90,145):p.spark(12*math.cos(math.radians(a)),24+9*math.sin(math.radians(a)),a,6,1.2,"brass")
    elif kind=="night_shield":
        p.arc(12,45,302,3,"purple",cy=22,ys=1)
        p.diamond(8,28,2,3,"magenta")
    elif kind=="maw_shield":
        for x in (-19,-7,7,19):
            p.poly([(x-3,31),(x+3,31),(x,24)],"bone")
    if not state and index>=4:
        for k,a in enumerate((25,147,258)):
            x=(r+7)*math.cos(math.radians(a));y=(r+7)*math.sin(math.radians(a))
            p.spark(x,y,a,max(2,9-index),1,secondary)


def heal(p,index,count,maw_heal=False):
    for k in range(6):
        a=math.radians(k*60+20);r=21+(k%2)*9
        x=math.cos(a)*r;y=math.sin(a)*r*.6-14+index*5
        s=[2,3,4,4,3,3,2,1][index]
        p.diamond(x,y,s,s+2,"teal")
        p.poly([(x,y+s+2),(x+s,y),(x,y+1)],"bone" if k%2==0 else "brass")
        if index<5:p.line([(x,y-s-2),(x-1,y-s-7)],"mist",1)
    if maw_heal:
        p.arc(31,193,344,max(1,4-index*.4),"purple",cy=-19,ys=.5)
        for x in (-17,0,17):p.poly([(x-3,-30),(x+3,-30),(x,-23)],"brass")


def lifesteal(p,index,count):
    for k in range(4):
        a=math.radians(k*90+35);r=43-index*4.5
        x=r*math.cos(a);y=r*.75*math.sin(a)
        p.diamond(x,y,max(1,4-index*.3),6-index*.45,"rust")
        p.line([(x,y+3),(x+1,y)],"magenta",1)
        p.arc(r+6,k*90+14,k*90+34,max(1,4-index*.4),"purple",ys=.75)
    p.arc(11+index,40,300,max(1,4-index*.35),"teal",ys=.9)
    if index>=4:p.diamond(0,0,2,4,"bone")


def sacrifice(p,index,count):
    t=index/(count-1);r=13+index*2
    pts=[(-r,0),(-r*.5,r*.85),(r*.5,r*.85),(r,0),(r*.5,-r*.85),(-r*.5,-r*.85),(-r,0)]
    p.line(pts,"rust",max(1,3-round(t*2)))
    for sign in (-1,1):
        p.spark(sign*(9+index*2),sign*(8+index*2),45 if sign>0 else 225,max(3,26-index*2),2,"purple")
        p.spark(sign*(8+index*2),-sign*(7+index*2),-45 if sign>0 else 135,max(3,20-index*1.5),1.5,"magenta")
    p.diamond(0,0,3,7,"rust")
    p.clear([(-1,0),(0,3),(1,0),(0,-3)])


def reveal(p,index,count):
    spread=1+index*.06
    top=[(-33,0),(-20,13),(0,20),(20,13),(33,0)]
    bottom=[(-33,0),(-19,-10),(0,-17),(19,-10),(33,0)]
    p.ribbon([(x*spread,y) for x,y in top],[1,3,4,3,1],"brass")
    p.ribbon([(x*spread,y) for x,y in bottom],[1,3,3,3,1],"teal")
    if index<6:
        p.diamond(0,0,8,14,"gold");p.diamond(0,0,3,9,"ink")
        p.line([(-3,8),(-1,11)],"bone",1)
    for a in (55,90,125,235,270,305):
        r=26+index*2
        p.spark(r*math.cos(math.radians(a)),r*.7*math.sin(math.radians(a)),a,max(2,8-index*.7),1,"mist" if a>180 else "brass")


def blessing(name,index,count):
    p=Pixel(128 if "shield" in name or name=="maw" else 112,128 if "shield" in name or name=="maw" else 112)
    if name in ("sun","burn"):flame(p,index,count,small=name=="burn")
    elif name in ("night","stealth"):occult(p,index,count,stealth=name=="stealth")
    elif name=="maw":maw(p,index,count)
    elif "shield" in name:shield(p,index,count,name)
    elif name in ("heal","maw_heal"):heal(p,index,count,maw_heal=name=="maw_heal")
    elif name=="lifesteal":lifesteal(p,index,count)
    elif name=="sacrifice":sacrifice(p,index,count)
    elif name=="reveal":reveal(p,index,count)
    else:raise KeyError(name)
    return p.finish()


def state(name):
    if "shield" in name:
        p=Pixel(112,112);shield(p,0,1,name.replace("_state",""),state=True)
    else:
        p=Pixel(48,48)
        if name=="night_state":
            p.arc(13,43,312,3,"purple",ys=1);p.arc(14,72,165,1,"mist",ys=1)
            p.diamond(6,6,2,3,"magenta")
        else:
            p.poly([(-13,0),(-4,14),(0,8),(5,14),(13,0),(6,-10),(0,-5),(-6,-10)],"rust")
            p.clear([(-7,0),(0,8),(7,0),(0,-5)])
            p.line([(-11,0),(-4,10)],"magenta",1)
            p.diamond(0,0,2,3,"purple")
    return p.finish()


def frame_preview(name,frames):
    cols=4;w,h=frames[0].size
    sheet=Image.new("RGB",(w*cols,(h+22)*math.ceil(len(frames)/cols)),"#1C2637");d=ImageDraw.Draw(sheet)
    for i,f in enumerate(frames):
        x=(i%cols)*w;y=(i//cols)*(h+22)
        sheet.paste(f,(x,y+22),f);d.text((x+5,y+5),f"{name} #{i}",fill="#D9D2C0")
    sheet.save(PREVIEW/(name+"-frames.png"))


def export_clip(name,frames,duration,sector=None,static=False):
    w,h=frames[0].size;cols=4
    atlas=Image.new("RGBA",(w*cols,h*math.ceil(len(frames)/cols)))
    for i,frame in enumerate(frames):atlas.alpha_composite(frame,((i%cols)*w,(i//cols)*h))
    atlas.save(OUT/(name+".png"))
    colors={tuple(v) for v in np.asarray(atlas).reshape(-1,4) if v[3]}
    allowed={tuple(bytes.fromhex(v[1:]))+(255,) for v in PALETTE.values()}
    assert colors<=allowed,(name,colors-allowed)
    frame_preview(name,frames)
    c=dict(name=name,resource="PixelVfxTrial/"+name,frameCount=len(frames),count=len(frames),width=w,height=h,columns=cols,
           ppu=48,pivotX=.5,pivotY=.5,fps=len(frames)/duration,loop=False,duration=duration,static=static,
           binaryAlpha=True,nativeGrid=True)
    if sector is not None:c.update(direction=sector,sectorAngle=sector*45)
    return c


def previews(allframes,clips,sample):
    featured=[c for c in clips if "direction" not in c or c["direction"]==0]
    columns=4;cellw,cellh=176,178
    overview=Image.new("RGB",(columns*cellw,math.ceil(len(featured)/columns)*cellh),"#1C2637");d=ImageDraw.Draw(overview)
    for i,c in enumerate(featured):
        frames=allframes[c["name"]];f=frames[min(3,len(frames)-1)]
        x=i%columns*cellw;y=i//columns*cellh
        d.text((x+7,y+7),c["name"],fill="#D9D2C0")
        overview.paste(f,(x+(cellw-f.width)//2,y+25+(144-f.height)//2),f)
    overview.save(PREVIEW/("sample-overview.png" if sample else "overview.png"))
    gif=[]
    for index in range(12):
        page=Image.new("RGB",overview.size,"#1C2637");gd=ImageDraw.Draw(page)
        for i,c in enumerate(featured):
            frames=allframes[c["name"]]
            fi=min(len(frames)-1,index) if index<8 else 0
            f=frames[fi];x=i%columns*cellw;y=i//columns*cellh
            gd.text((x+7,y+7),c["name"],fill="#D9D2C0")
            page.paste(f,(x+(cellw-f.width)//2,y+25+(144-f.height)//2),f)
        gif.append(page.resize((page.width*2,page.height*2),Image.Resampling.NEAREST))
    gif[0].save(PREVIEW/("sample-preview.gif" if sample else "preview.gif"),save_all=True,append_images=gif[1:],duration=[45]*8+[160]*4,loop=0,disposal=2)


def build(sample=False):
    OUT.mkdir(parents=True,exist_ok=True);PREVIEW.mkdir(parents=True,exist_ok=True)
    clips=[];allframes={}
    def add(name,frames,duration,sector=None,static=False):
        allframes[name]=frames;clips.append(export_clip(name,frames,duration,sector,static));print(name,flush=True)
    for kind in (1,2,3):
        for sector in ([0] if sample else range(8)):
            add(f"slash_{kind}_{sector}",[slash(kind,i,8,sector) for i in range(8)],.32 if kind==3 else .24,sector)
    add("skill",[skill(i,8) for i in range(8)],.44)
    if not sample:
        add("impact",[impact(i,6) for i in range(6)],.22)
        add("hurt",[impact(i,6,True) for i in range(6)],.24)
        for sector in range(8):add(f"dash_{sector}",[dash(i,6,sector) for i in range(6)],.21,sector)
        add("dust",[dust(i,8) for i in range(8)],.28)
        for name in ("sun","night","maw","burn","shield","stealth","lifesteal","sacrifice","reveal","heal","sun_shield","night_shield","maw_shield","maw_heal"):
            add(name,[blessing(name,i,8) for i in range(8)],.48 if "shield" not in name else .36)
        for name in ("sun_shield_state","night_shield_state","maw_shield_state","night_state","sacrifice_state"):
            add(name,[state(name)],1,static=True)
    manifest=dict(version=1,ppu=48,palette=PALETTE,columns=4,sheetOrder="row-major from TOP LEFT; unused cells transparent",
                  directionOrder="0 E, 1 NE, 2 N, 3 NW, 4 W, 5 SW, 6 S, 7 SE",
                  render="Point, uncompressed, no mipmaps, standard alpha; transform scale 1 and rotation 0; Color.white",
                  provenance="Original authored native-grid vector masks and pixel clusters, generated locally by tools/prepare_pixel_vfx.py. No third-party or AI image assets.",
                  clips=clips)
    filename="sample-manifest.json" if sample else "manifest.json"
    (OUT/filename).write_text(json.dumps(manifest,indent=2),encoding="utf-8")
    (PREVIEW/filename).write_text(json.dumps(manifest,indent=2),encoding="utf-8")
    previews(allframes,clips,sample)
    report=dict(clips=len(clips),frames=sum(c["count"] for c in clips),paletteColors=len(PALETTE),
                binaryAlpha=True,nativeGrid=True,unclipped=True,ppu=48,directionsPrerasterized=True,
                runtimeRotation=False,runtimeScaling=False,glow=False,externalAssets=False)
    (PREVIEW/("sample-qa.json" if sample else "qa.json")).write_text(json.dumps(report,indent=2),encoding="utf-8")
    print(json.dumps(report),flush=True)


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("--sample",action="store_true");args=parser.parse_args();build(args.sample)
