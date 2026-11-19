"""Final artifact integrity, review overlays and portable review archive."""
from pathlib import Path
import json,hashlib,shutil,zipfile,re,subprocess,sys
from PIL import Image,ImageDraw
from package_webbed_delivery import ROOT,SOURCE,OUT,FONT

def bone_board():
    data=json.loads((ROOT/'Temp/WebbedBlender/delivery-audit/projected-bones.json').read_text())
    shutil.copy2(ROOT/'Temp/WebbedBlender/delivery-audit/projected-bones.json',OUT/'projected-bones.json')
    frames=[0,7,11,12,13,14];board=Image.new('RGB',(6*320,2*384),'#26333e');text=ImageDraw.Draw(board)
    for row,d in enumerate(['s','e']):
        for col,f in enumerate(frames):
            im=Image.open(OUT/'clay'/f'attack_{d}'/f'{f:03d}.png').convert('RGBA').resize((512,512),Image.Resampling.NEAREST);draw=ImageDraw.Draw(im)
            for name,p in data['attack_'+d][f].items():
                if name=='root':continue
                color='#efb65e' if name.endswith('.R') else '#5bc4e5' if name.endswith('.L') else '#d6dde2'
                a=tuple(v*2 for v in p);draw.line(a,fill=color,width=1);draw.ellipse((a[0]-2,a[1]-2,a[0]+2,a[1]+2),fill=color)
            crop=im.crop((96,96,416,448));x=col*320;y=row*384;board.paste(crop,(x,y+28),crop);text.text((x+8,y+6),f'{d.upper()} {f:02d} · 实际骨架透视',font=FONT,fill='white')
    board.save(OUT/'previews/bone-overlay-keyframes.png')

def final_checks():
    qa=json.loads((OUT/'qa.json').read_text());manifest=json.loads((OUT/'manifest.json').read_text());checks=[]
    assert qa['files']==592 and qa['all256'] and qa['allBinaryAlpha'] and not qa['clipped']
    assert len(manifest['clips'])==12
    for name,clip in manifest['clips'].items():
        assert len(clip['files'])==clip['frames']
        sheet=Image.open(OUT/clip['sheet'])
        for i,file in enumerate(clip['files']):
            im=Image.open(OUT/file).convert('RGBA');copy=sheet.crop((i%clip['columns']*256,i//clip['columns']*256,(i%clip['columns']+1)*256,(i//clip['columns']+1)*256))
            assert im.tobytes()==copy.tobytes(),(name,i)
        checks.append(dict(clip=name,frames=clip['frames'],sheetMatches=True))
    preservation=json.loads((OUT/'resource-preservation.json').read_text());assert preservation['allPreserved']
    page=json.loads((OUT/'review-page-check.json').read_text());assert page['javascriptSyntaxPassed'] and not page['staticMissingLinks']
    assert hashlib.sha256((OUT/'webbed_juvenile.blend').read_bytes()).hexdigest()==manifest['sourceBlendSHA256']
    result=dict(version='v19',sequenceFrames=592,clips=checks,allImageChecksPassed=True,originalFilesPreserved=461,sourceBlendHashMatches=True,browserPlaybackVerified=False,unityCandidatePlaybackVerified=False,userArtApproval=False)
    (OUT/'delivery-check.json').write_text(json.dumps(result,indent=2)+'\n')
    print(result)

def movies():
    # Preview only; the PNG masters remain lossless.
    sys.path.insert(0,str(ROOT/'.codex/unity-mcp-local/entrance-python'))
    import cv2,numpy as np
    from PIL import ImageSequence
    for name in ['attack-four-directions','walk-eight-directions','turntable']:
        im=Image.open(OUT/'previews'/(name+'.gif'));w,h=im.size;writer=cv2.VideoWriter(str(OUT/'previews'/(name+'.mp4')),cv2.VideoWriter_fourcc(*'mp4v'),12,(w,h))
        assert writer.isOpened()
        frames=[f.convert('RGB').copy() for f in ImageSequence.Iterator(im)]
        for repeat in range(3 if name!='turntable' else 1):
            for f in frames:writer.write(cv2.cvtColor(np.array(f),cv2.COLOR_RGB2BGR))
        writer.release()

def archive():
    files=[p for p in OUT.rglob('*') if p.is_file()]
    hashes={p.relative_to(OUT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(files) if p.name!='SHA256.json'}
    (OUT/'SHA256.json').write_text(json.dumps(hashes,indent=2)+'\n')
    file=SOURCE/'webbed_juvenile_3d_candidate_v19.zip'
    with zipfile.ZipFile(file,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for p in sorted(OUT.rglob('*')):
            if p.is_file():z.write(p,'webbed_juvenile_v19/'+p.relative_to(OUT).as_posix())
    with zipfile.ZipFile(file) as z:assert z.testzip() is None
    print('Portable archive:',file,'bytes:',file.stat().st_size)

if __name__=='__main__':
    bone_board();final_checks();movies();archive()
