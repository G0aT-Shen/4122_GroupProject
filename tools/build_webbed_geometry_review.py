"""Same-scale, uncropped eight-direction geometry comparison; no texture QA."""
from pathlib import Path
import sys,json
from PIL import Image,ImageDraw,ImageFont
import numpy as np
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
import cv2
VERSION=sys.argv[1] if len(sys.argv)>1 else 'v4'
OUT=ROOT/sys.argv[2] if len(sys.argv)>2 else ROOT/f'Temp/WebbedBlender/anatomy-{VERSION}'
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15/textures'
VIEWS=['s','sw','w','nw','n','ne','e','se']
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)

def main():
    board=Image.new('RGB',(1664,584),'#26333e');draw=ImageDraw.Draw(board)
    records=[]
    for j,k in enumerate(VIEWS):
        x=j%4*416;y=j//4*292
        draw.text((x+12,y+8),k.upper()+' 原八向图 / 新灰模（未贴图）',font=FONT,fill='white')
        ref=Image.open(SOURCE/f'reference_{k}.png').convert('RGBA')
        clay=Image.open(OUT/f'clay_{k}.png').convert('RGBA')
        a=ref.crop((78,110,178,222)).resize((200,224),Image.Resampling.NEAREST)
        b=clay.crop((156,220,356,444))
        board.paste(a,(x+4,y+40),a);board.paste(b,(x+212,y+40),b)
        rmask=np.array(ref)[:,:,3]>128
        cmask=np.array(clay.resize((256,256),Image.Resampling.BOX))[:,:,3]>128
        rb=ref.getbbox();cb=Image.fromarray(cmask).getbbox()
        score=float((rmask&cmask).sum()/(rmask|cmask).sum())
        rec=dict(direction=k,referenceBBox=rb,modelBBox=cb,referenceWH=(rb[2]-rb[0])/(rb[3]-rb[1]),modelWH=(cb[2]-cb[0])/(cb[3]-cb[1]),silhouetteIoU=score)
        records.append(rec)
        draw.text((x+12,y+269),f'固定镜头 / 尺度；轮廓重合 {score:.0%}（仅诊断）',font=FONT,fill='#a8bbc6')
        single=Image.new('RGB',(880,540),'#26333e');sd=ImageDraw.Draw(single);sd.text((16,10),k.upper()+' · 原参考 / 同尺度新灰模 · 尚未贴图',font=FONT,fill='white')
        aa=ref.crop((74,106,182,226)).resize((432,480),Image.Resampling.NEAREST)
        bb=clay.crop((148,212,364,452)).resize((432,480),Image.Resampling.LANCZOS)
        single.paste(aa,(4,48),aa);single.paste(bb,(444,48),bb);single.save(OUT/f'compare_{k}.png')
    board.save(OUT/'eight-view-compare.png')
    (OUT/'silhouette-report.json').write_text(json.dumps(dict(version=VERSION,texture=False,rig=False,warning='Silhouette scores do not validate facial anatomy, palm structure, or deformation topology.',views=records),indent=2)+'\n')
    print(json.dumps(records))
if __name__=='__main__':main()
