"""Frame-by-frame shoulder/elbow/wrist annotation of the existing attack video.

Manual landmarks use a fixed 256-coordinate frame (native video is 768 square).
Intermediate native frames interpolate the inspected neighbouring annotations;
these are 2D image observations, not a solved or measured 3D skeleton.
"""
from pathlib import Path
import hashlib,json,math,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageOps
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
import cv2
SOURCE=ROOT/'gdd/design/art/source/webbed_arm_reference_2026_11_15'
EVIDENCE=ROOT/'docs/evidence/current/webbed-shoulder-arc-2026-11-15'
VIDEO=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09/reviews/2026-11-13-user-e-attack/source.mp4'
EDIT=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09/cleaned_e_attack_2026_11_13/processing.json'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',12)
COLORS={'shoulder':'#ffae48','elbow':'#fff069','wrist':'#50e0d6','palm':'#79eb79','tip':'#eeeeee','hip':'#ac8aff'}

def annotate(im,points,mirror=False):
    im=ImageOps.mirror(im) if mirror else im.copy();draw=ImageDraw.Draw(im)
    p={k:[255-v[0],v[1]] if mirror else v for k,v in points.items()}
    draw.line([tuple(p[k]) for k in ['shoulder','elbow','wrist','palm','tip']],fill='#fff069',width=1)
    draw.line([tuple(p[k]) for k in ['hip','shoulder']],fill='#ac8aff',width=1)
    for name,color in COLORS.items():
        x,y=p[name];draw.ellipse((x-1.5,y-1.5,x+1.5,y+1.5),fill=color)
    return im

def main():
    spec=json.loads((SOURCE/'reference-bones.json').read_text(encoding='utf-8'))
    anchors=spec['manualAnchors'];times=[x['sourceFrame'] for x in anchors]
    cap=cv2.VideoCapture(str(VIDEO));frames=[]
    while True:
        ok,rgb=cap.read()
        if not ok:break
        frames.append(Image.fromarray(cv2.cvtColor(rgb,cv2.COLOR_BGR2RGB)).resize((256,256),Image.Resampling.NEAREST))
    cap.release();assert len(frames)==124
    EVIDENCE.mkdir(parents=True,exist_ok=True);records=[];annotated=[]
    for i,im in enumerate(frames):
        p={name:[float(np.interp(i,times,[a[name][c] for a in anchors])) for c in (0,1)] for name in COLORS}
        records.append(dict(sourceFrame=i,time=i/24,method='manual anchor' if i in times else 'between inspected anchors',east=p,
                            west={k:[255-v[0],v[1]] for k,v in p.items()},clawPartiallyObscuredByOriginalVFX=39<=i<=57))
        pair=Image.new('RGB',(512,284),'#26333e');pair.paste(annotate(im,p),(0,28));pair.paste(annotate(im,p,True),(256,28));d=ImageDraw.Draw(pair)
        d.text((6,4),f'E source {i:03d}',font=FONT,fill='white');d.text((262,4),'W = mirrored source E',font=FONT,fill='white');annotated.append(pair)
    for page in range(4):
        sheet=Image.new('RGB',(8*192,4*210),'#26333e');draw=ImageDraw.Draw(sheet)
        for k,i in enumerate(range(page*32,min(len(frames),(page+1)*32))):
            x=k%8*192;y=k//8*210;p=records[i]['east'];im=annotate(frames[i],p).crop((48,64,224,224));sheet.paste(im,(x+8,y+30));draw.text((x+4,y+5),f'source {i:03d}',font=FONT,fill='white')
        sheet.save(EVIDENCE/f'reference-all-{page}.jpg',quality=96)
    annotated[0].save(EVIDENCE/'reference-ew-bones.gif',save_all=True,append_images=annotated[1:],duration=42,loop=0,disposal=2)
    selected=json.loads(EDIT.read_text())['source_frames'];edit=[]
    for clip,source in enumerate(selected):
        record=records[source].copy();record['clipFrame']=clip
        p=record['east'];a=np.array(p['elbow'])-p['shoulder'];b=np.array(p['wrist'])-p['elbow']
        record['imageUpperAngle']=math.degrees(math.atan2(a[1],a[0]));record['imageForearmAngle']=math.degrees(math.atan2(b[1],b[0]))
        record['imageElbowBend']=math.degrees(math.acos(float(np.clip(a@b/(np.linalg.norm(a)*np.linalg.norm(b)),-1,1))))
        edit.append(record)
    output=dict(source=VIDEO.relative_to(ROOT).as_posix(),sourceSha256=hashlib.sha256(VIDEO.read_bytes()).hexdigest(),nativeSize=[768,768],coordinateSize=[256,256],fps=24,
                frameCount=len(frames),west='exact horizontal mirror of east; no separate west video',annotation='2D manual visual landmarks plus between-anchor interpolation; occluded claw marked uncertain; not 3D motion capture',
                frames=records,edited28=edit)
    (SOURCE/'annotated-motion.json').write_text(json.dumps(output,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (EVIDENCE/'reference-annotation-summary.json').write_text(json.dumps({k:v for k,v in output.items() if k!='frames'},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    for start in [0,14]:
        board=Image.new('RGB',(7*240,2*250),'#26333e');draw=ImageDraw.Draw(board)
        for k,record in enumerate(edit[start:start+14]):
            im=annotate(frames[record['sourceFrame']],record['east']).crop((48,64,224,224)).resize((220,200),Image.Resampling.NEAREST)
            x=k%7*240;y=k//7*250;board.paste(im,(x+10,y+40));draw.text((x+5,y+5),f"clip {record['clipFrame']} / src {record['sourceFrame']}",font=FONT,fill='white')
        board.save(EVIDENCE/f'reference-edit-{start:02d}.png')
    print(json.dumps(dict(nativeFrames=len(frames),manualAnchors=len(anchors),editedFrames=len(edit),westIsMirror=True)))

if __name__=='__main__':main()
