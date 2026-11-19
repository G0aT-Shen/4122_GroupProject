"""Preserve, inspect and install user-made bishop cutscenes. No model calls."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import shutil
import subprocess
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'gdd/design/art/source/bishop_phase_transitions_2026_11_18'
REVIEW=ROOT/'docs/evidence/current/bishop-phase-transitions-2026-11-18'
SCRATCH=ROOT/'tmp/bishop-phase-transitions-20261118'
FFMPEG=ROOT/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',18)
CLIPS={'p1_to_p2':'jimeng-2026-11-18-8437-','p2_to_p3':'jimeng-2026-11-18-4981-'}

def run(args):
    result=subprocess.run([str(FFMPEG),'-hide_banner',*args],capture_output=True)
    text=result.stderr.decode('utf-8',errors='replace')
    if result.returncode:raise RuntimeError(text)
    return text

def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()

def inspect():
    REVIEW.mkdir(parents=True,exist_ok=True)
    records=[]
    for name,prefix in CLIPS.items():
        originals=list(Path('C:/Users/Lenovo/Desktop').glob(prefix+'*.mp4'))
        assert len(originals)==1
        original=originals[0]
        target=SOURCE/'videos'/f'{name}_original.mp4'
        target.parent.mkdir(parents=True,exist_ok=True)
        if target.exists():assert digest(target)==digest(original)
        else:shutil.copy2(original,target)
        raw=SCRATCH/name
        raw.mkdir(parents=True,exist_ok=True)
        log=run(['-v','info','-i',str(target),'-an','-vf','showinfo','-f','null','-'])
        (REVIEW/f'{name}-decode.txt').write_text(log,encoding='utf-8')
        match=re.search(r'Video:.*?, (\d+)x(\d+).*?, (\d+(?:\.\d+)?) fps',log)
        assert match
        width,height,fps=int(match[1]),int(match[2]),float(match[3])
        pts=[float(x) for x in re.findall(r'\bn:\s*\d+\s+pts:.*?pts_time:([\d.]+)',log)]
        run(['-v','error','-y','-i',str(target),'-an','-fps_mode','passthrough','-start_number','0',str(raw/'%04d.png')])
        frames=sorted(raw.glob('*.png'))
        assert len(frames)==len(pts)
        indices=list(range(0,len(frames),6))
        if indices[-1]!=len(frames)-1:indices.append(len(frames)-1)
        sheet=Image.new('RGB',(5*384,((len(indices)+4)//5)*244+32),'#17222c')
        draw=ImageDraw.Draw(sheet)
        draw.text((10,4),f'{name} | full video sampling',font=FONT,fill='white')
        for j,i in enumerate(indices):
            im=Image.open(frames[i]).convert('RGB');im.thumbnail((384,216),Image.Resampling.NEAREST)
            x,y=j%5*384,j//5*244+32
            sheet.paste(im,(x,y+28))
            draw.text((x+6,y+3),f'{i:03d} | {pts[i]:.3f}s',font=FONT,fill='white')
        sheet.save(REVIEW/f'{name}-contact.jpg',quality=94)
        records.append({'id':name,'original_path':str(original),'source_path':str(target.relative_to(ROOT)),
                        'sha256':digest(target),'bytes':target.stat().st_size,'width':width,'height':height,
                        'average_fps':fps,'decoded_frames':len(frames),'pts_seconds':pts,'last_pts_seconds':pts[-1],
                        'source_audio':'Audio:' in log,'game_audio':False,'full_decode_passed':True})
        print(json.dumps({k:v for k,v in records[-1].items() if k not in ['original_path','pts_seconds']},ensure_ascii=False),flush=True)
    (SOURCE/'video-ingest.json').write_text(json.dumps(records,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def install():
    records=json.loads((SOURCE/'video-ingest.json').read_text(encoding='utf-8'))
    for record in records:
        target=ROOT/'Assets/_Project/Resources/BishopPhaseTransitions'/f'{record["id"]}.mp4'
        target.parent.mkdir(parents=True,exist_ok=True)
        run(['-v','error','-y','-i',str(ROOT/record['source_path']),'-map','0:v:0','-c:v','copy','-an','-movflags','+faststart',str(target)])
        # Compare the elementary video streams: remux only; original pictures and timing retained.
        for path in [ROOT/record['source_path'],target]:
            check=subprocess.run([str(FFMPEG),'-v','error','-i',str(path),'-map','0:v:0','-c:v','copy','-f','hash','-hash','sha256','-'],capture_output=True,check=True)
            if path==target:assert check.stdout==original_hash
            else:original_hash=check.stdout
        record.update({'runtime_asset':str(target.relative_to(ROOT)),'runtime_sha256':digest(target),'video_stream_unchanged':True,'audio_removed':True})
    (SOURCE/'video-ingest.json').write_text(json.dumps(records,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print('Installed 2 silent remuxes; compressed video streams verified identical',flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('stage',choices=['inspect','install'])
    globals()[parser.parse_args().stage]()
