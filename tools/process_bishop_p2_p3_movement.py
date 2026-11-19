"""Ingest and prepare user-generated P2/P3 bishop movement. No model calls."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import shutil
import subprocess

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_p2_p3_movement_2026_11_17'
REVIEW = ROOT / 'docs/evidence/current/bishop-p2-p3-movement-2026-11-18'
SCRATCH = ROOT / 'tmp/bishop-p2-p3-movement-20261118'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 16)


def run(args):
    result = subprocess.run([str(FFMPEG), '-hide_banner', *args], capture_output=True)
    if result.returncode:
        raise RuntimeError(result.stderr.decode('utf-8', errors='replace'))
    return result.stderr.decode('utf-8', errors='replace')


def write_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def contact(frames, indices, path, title, fps=24, region=None, columns=5, size=240):
    cell_height = size + 28
    sheet = Image.new('RGB', (columns*size, ((len(indices)+columns-1)//columns)*cell_height+32), '#17222c')
    draw = ImageDraw.Draw(sheet)
    draw.text((8, 5), title, font=FONT, fill='white')
    for j, idx in enumerate(indices):
        im = Image.open(frames[idx]).convert('RGBA')
        if region:
            im = im.crop(region)
        im.thumbnail((size, size), Image.Resampling.NEAREST)
        x, y = j % columns*size, j//columns*cell_height+32
        sheet.paste(im, (x+(size-im.width)//2, y+26), im)
        draw.text((x+6, y+2), f'{idx:03d} {idx/fps:.3f}s', font=FONT, fill='#e4d7ab')
    sheet.save(path)


def inspect():
    REVIEW.mkdir(parents=True, exist_ok=True)
    records = []
    for index, prefix in enumerate(['jimeng-2026-11-17-6316-', 'jimeng-2026-11-18-2152-']):
        originals = list(Path('C:/Users/Lenovo/Desktop').glob(prefix+'*.mp4'))
        assert len(originals) == 1, originals
        original = originals[0]
        dst = SOURCE / 'videos' / f'user_clip_{index:02d}.mp4'
        dst.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(original.read_bytes()).hexdigest()
        if dst.exists():
            assert hashlib.sha256(dst.read_bytes()).hexdigest() == digest
        else:
            shutil.copy2(original, dst)
        folder = SCRATCH / f'clip_{index:02d}'
        folder.mkdir(parents=True, exist_ok=True)
        log = run(['-v', 'info', '-i', str(dst), '-an', '-vf', 'showinfo', '-f', 'null', '-'])
        (REVIEW/f'clip_{index:02d}-decode.txt').write_text(log, encoding='utf-8')
        match = re.search(r'Video:.*?, (\d+)x(\d+).*?, (\d+(?:\.\d+)?) fps', log)
        assert match, log
        width, height, fps = int(match[1]), int(match[2]), float(match[3])
        run(['-v', 'error', '-y', '-i', str(dst), '-an', '-fps_mode', 'passthrough', '-start_number', '0', str(folder/'%04d.png')])
        frames = sorted(folder.glob('*.png'))
        contact(frames, list(range(0, len(frames), round(fps/4))), REVIEW/f'clip_{index:02d}-overview.png', f'Clip {index} | {len(frames)} frames | {fps} fps', fps=fps)
        timestamps = [float(x) for x in re.findall(r'\bn:\s*\d+\s+pts:.*?pts_time:([\d.]+)', log)]
        assert len(timestamps) == len(frames)
        records.append({'clip':index, 'original_path':str(original), 'stored_path':str(dst.relative_to(ROOT)), 'sha256':digest,
                        'bytes':dst.stat().st_size, 'width':width, 'height':height, 'fps':fps, 'decoded_frames':len(frames),
                        'last_frame_pts_seconds':timestamps[-1], 'frame_pts_seconds':timestamps,
                        'playback_fps':24, 'full_decode_passed':True, 'phase':index+2,
                        'audio_in_source':'Audio:' in log, 'audio_for_game':False})
        print(json.dumps({k:v for k,v in records[-1].items() if k not in ['frame_pts_seconds','original_path']}, ensure_ascii=False), flush=True)
    write_json(SOURCE/'video-ingest.json', records)


def clean_frame(path):
    rgb = np.array(Image.open(path).convert('RGB'))
    c = rgb.astype(np.int16)
    background = ((c[:,:,0] > 150) & (c[:,:,2] > 145) &
                  (c[:,:,0]-c[:,:,1] > 90) & (c[:,:,2]-c[:,:,1] > 90))
    alpha = np.where(background, 0, 255).astype(np.uint8)
    # Fixed exterior bounds only; same transform for every phase/direction/frame.
    roi = np.zeros(alpha.shape, dtype=bool)
    roi[220:740, 210:750] = True
    alpha[~roi] = 0
    edge_pink = (alpha > 0) & (c[:,:,0]-c[:,:,1] > 65) & (c[:,:,2]-c[:,:,1] > 65)
    rgb[edge_pink,0] = np.minimum(rgb[edge_pink,0], rgb[edge_pink,1]+45)
    rgb[edge_pink,2] = np.minimum(rgb[edge_pink,2], rgb[edge_pink,1]+55)
    rgb[alpha == 0] = 0
    rgba = Image.fromarray(np.dstack((rgb,alpha))).resize((512,512), Image.Resampling.NEAREST)
    return rgba.crop((128,128,384,384))


# Exclude the actual cuts plus a few settling frames. End indices are exclusive.
SEGMENTS = {2:{'n':(4,49),'s':(56,85),'e':(93,121)},
            3:{'n':(5,72),'s':(87,169),'e':(181,241)}}
LOOPS = {2:{'n':(21,41),'s':(56,76),'e':(97,117)},
         3:{'n':(19,61),'s':(134,163),'e':(192,231)}}


def clean():
    records = json.loads((SOURCE/'video-ingest.json').read_text(encoding='utf-8'))
    diagnostics = {}
    for record in records:
        phase = record['phase']
        output = SOURCE/'processing'/f'p{phase}'/'normalized'
        output.mkdir(parents=True, exist_ok=True)
        raw = sorted((SCRATCH/f'clip_{record["clip"]:02d}').glob('*.png'))
        arrays = []
        stats = []
        for i,path in enumerate(raw):
            im = clean_frame(path)
            im.save(output/path.name)
            a = np.array(im)
            arrays.append(a)
            stats.append({'frame':i, 'bbox':im.getbbox(), 'opaque':int(np.count_nonzero(a[:,:,3]))})
        arr = np.array(arrays).astype(np.float32)
        changes = np.mean(np.abs(arr[1:] - arr[:-1]), axis=(1,2,3))
        cuts = sorted([{'frame':int(i+1), 'mae':round(float(changes[i]),3)} for i in np.argsort(changes)[-15:]], key=lambda x:x['frame'])
        loops = {}
        for direction,(lo,hi) in SEGMENTS[phase].items():
            pairs = []
            for start in range(lo,hi-18):
                for length in range(16, min(49,hi-start-2)):
                    end=start+length
                    window = float(np.mean(np.abs(arr[start:start+3]-arr[end:end+3])))
                    seam = float(np.mean(np.abs(arr[end-1]-arr[start])))
                    speed = float(np.mean(changes[start:end-1]))
                    pairs.append({'start':start,'end_exclusive':end,'length':length,
                                  'window_mae':round(window,3),'seam_mae':round(seam,3),'mean_step_mae':round(speed,3)})
            pairs.sort(key=lambda p:p['window_mae'])
            loops[direction]=pairs[:30]
            frames=sorted(output.glob('*.png'))
            contact(frames,list(range(lo,hi)),REVIEW/f'p{phase}-{direction}-clean.png',f'P{phase} {direction.upper()} | fixed 256 canvas / root (128,236)', columns=8, size=256)
        diagnostics[str(phase)]={'frames':stats,'largest_changes':cuts,'loop_candidates':loops}
        print(json.dumps({'phase':phase,'largest_changes':cuts,'loop_candidates':{d:p[:4] for d,p in loops.items()}},ensure_ascii=False),flush=True)
    write_json(SOURCE/'processing/diagnostics.json',diagnostics)


def export():
    processed = SOURCE/'processed'
    manifest = {'date':'2026-11-18','source':'User-generated Jimeng videos; original uploads preserved with SHA256.',
                'canvas':[256,256],'root_top_left':[128,236],'unity_pivot':[0.5,20/256], 'ppu':96,'fps':24,
                'transform':'Fixed magenta key + conservative local despill; nearest 960 to 512; fixed crop (128,128,384,384); no per-frame fitting or translation.',
                'west':'Runtime flipX of E frames and E idle; no separate W textures.',
                'limitations':'P2 has restrained leg travel, especially E; source detail/shape shimmer retained. Candidate game art awaiting user visual approval.', 'phases':{}}
    preview_frames = []
    for phase,loops in LOOPS.items():
        phase_data = {}
        for direction,(start,end) in loops.items():
            folder=processed/f'p{phase}'/f'walk_{direction}'
            folder.mkdir(parents=True, exist_ok=True)
            source=SOURCE/'processing'/f'p{phase}'/'normalized'
            selected=[]
            for i,frame in enumerate(range(start,end)):
                im=Image.open(source/f'{frame:04d}.png').convert('RGBA')
                im.save(folder/f'frame_{i:03d}.png')
                selected.append(im)
                assert im.getbbox() and im.getbbox()[0]>0 and im.getbbox()[1]>0 and im.getbbox()[2]<256 and im.getbbox()[3]<256
                assert set(np.unique(np.array(im)[:,:,3])).issubset({0,255})
            selected[0].save(processed/f'p{phase}'/f'idle_{direction}.png')
            phase_data[direction]={'source_frames':[start,end],'end_exclusive':True,'frames':end-start,'duration':(end-start)/24,'idle_source_frame':start,
                                   'files':[str(p.relative_to(processed)) for p in sorted(folder.glob('*.png'))]}
            seam_indices=[0,1,len(selected)//4,len(selected)//2,len(selected)*3//4,len(selected)-2,len(selected)-1,0]
            contact(sorted(folder.glob('*.png')), seam_indices, REVIEW/f'p{phase}-{direction}-loop.png', f'P{phase} {direction.upper()} | selected loop incl seam',columns=8,size=256)
        manifest['phases'][str(phase)]=phase_data
    write_json(processed/'manifest.json',manifest)
    # A common native-scale display; W uses the same mirror policy as the game.
    video=SCRATCH/'preview'
    video.mkdir(parents=True, exist_ok=True)
    for i in range(144):
        canvas=Image.new('RGB',(1024,612),'#17222c')
        draw=ImageDraw.Draw(canvas)
        for row,phase in enumerate([2,3]):
            for col,direction in enumerate(['n','s','e','w']):
                d='e' if direction=='w' else direction
                start,end=LOOPS[phase][d]
                im=Image.open(processed/f'p{phase}'/f'walk_{d}'/f'frame_{i%(end-start):03d}.png').convert('RGBA')
                if direction=='w': im=ImageOps.mirror(im)
                x,y=col*256,row*306
                draw.text((x+8,y+5), f'P{phase} {direction.upper()}'+(' (E mirror)' if direction=='w' else ''),font=FONT,fill='white')
                canvas.paste(im,(x,y+30),im)
                draw.line((x+120,y+266,x+136,y+266),fill='#72878a')
        canvas.save(video/f'{i:04d}.png')
    run(['-v','error','-y','-framerate','24','-i',str(video/'%04d.png'),'-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',str(REVIEW/'processed-preview.mp4')])
    shutil.copy2(video/'0000.png',REVIEW/'processed-preview.png')
    print(json.dumps({'phase_frames':{str(p):{d:b-a for d,(a,b) in loops.items()} for p,loops in LOOPS.items()},'preview':str(REVIEW/'processed-preview.mp4')}),flush=True)


def install():
    manifest=json.loads((SOURCE/'processed/manifest.json').read_text(encoding='utf-8'))
    checks=[]
    for phase in [2,3]:
        for p in sorted((SOURCE/'processed'/f'p{phase}').rglob('*.png')):
            dest=ROOT/f'Assets/_Project/Resources/BishopP{phase}Movement'/p.relative_to(SOURCE/'processed'/f'p{phase}')
            dest.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(p,dest)
            digest=hashlib.sha256(p.read_bytes()).hexdigest()
            assert digest==hashlib.sha256(dest.read_bytes()).hexdigest()
            checks.append({'path':str(dest.relative_to(ROOT)),'sha256':digest})
    write_json(REVIEW/'installed-assets.json',checks)
    print(f'Installed and SHA256 verified {len(checks)} PNGs',flush=True)


def runtime_review():
    result=json.loads((REVIEW/'runtime.json').read_text(encoding='utf-8'))
    assert result['succeeded'] and result['capturedFrames']==384 and len(result['reports'])==8, result
    frames=sorted((Path(result['captureDirectory'])/'game').glob('*.png'))
    assert len(frames)==384
    labeled=SCRATCH/'runtime/labeled'
    close=SCRATCH/'runtime/close'
    labeled.mkdir(parents=True,exist_ok=True)
    close.mkdir(parents=True,exist_ok=True)
    for i,path in enumerate(frames):
        report=result['reports'][i//48]
        label=f'P{report["phase"]} {report["direction"].upper()}'+(' (E mirror)' if report['direction']=='w' else '')+' | Unity boss room'
        im=Image.open(path).convert('RGB')
        near=im.crop((192,64,832,424)).resize((1024,576),Image.Resampling.NEAREST)
        for image,folder in [(im,labeled),(near,close)]:
            draw=ImageDraw.Draw(image)
            draw.rectangle((0,0,1024,28),fill='#17222c')
            draw.text((8,3),label,font=FONT,fill='white')
            image.save(folder/path.name)
    for folder,name in [(labeled,'runtime-game.mp4'),(close,'runtime-close.mp4')]:
        run(['-v','error','-y','-framerate','24','-i',str(folder/'%04d.png'),'-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',str(REVIEW/name)])
    sheet=Image.new('RGB',(1024,4*316),'#17222c')
    draw=ImageDraw.Draw(sheet)
    for j,r in enumerate(result['reports']):
        x,y=j%2*512,j//2*316
        im=Image.open(frames[j*48+24]).convert('RGB').resize((512,288),Image.Resampling.NEAREST)
        sheet.paste(im,(x,y+28))
        direction='e' if r['direction']=='w' else r['direction']
        start,end=LOOPS[r['phase']][direction]
        draw.text((x+8,y+4),f'P{r["phase"]} {r["direction"].upper()} | sampled {r["uniqueSprites"]}/{end-start}; {r["travel"]:.2f} units',font=FONT,fill='white')
    sheet.save(REVIEW/'runtime-contact.png')
    result['close_preview']={'method':'Fixed crop of gameplay-camera frames, nearest resize','source_rect':[192,64,832,424],'output':[1024,576]}
    write_json(REVIEW/'runtime.json',result)
    print('Encoded actual-room recordings and contact sheet',flush=True)


def validate():
    rows=[]
    for phase in [2,3]:
        count=0
        for path in sorted((SOURCE/'processed'/f'p{phase}').rglob('*.png')):
            image=Image.open(path).convert('RGBA')
            a=np.array(image)
            box=image.getbbox()
            dest=ROOT/f'Assets/_Project/Resources/BishopP{phase}Movement'/path.relative_to(SOURCE/'processed'/f'p{phase}')
            assert image.size==(256,256) and set(np.unique(a[:,:,3])).issubset({0,255})
            assert box and 0<box[0]<box[2]<256 and 0<box[1]<box[3]<256
            assert np.all(a[a[:,:,3]==0,:3]==0)
            digest=hashlib.sha256(path.read_bytes()).hexdigest()
            assert digest==hashlib.sha256(dest.read_bytes()).hexdigest()
            rows.append({'path':str(dest.relative_to(ROOT)),'sha256':digest,'size':list(image.size),'bbox':box,'binary_alpha':True,'transparent_rgb_zero':True})
            count+=1
        assert count==sum(b-a for a,b in LOOPS[phase].values())+3
    p1=SOURCE.parent/'bishop_p1_movement_2026_11_17/processed'
    p1_count=0
    for path in p1.rglob('*.png'):
        dest=ROOT/'Assets/_Project/Resources/BishopP1Movement'/path.relative_to(p1)
        if dest.exists():
            assert hashlib.sha256(path.read_bytes()).hexdigest()==hashlib.sha256(dest.read_bytes()).hexdigest(),str(dest)
            p1_count+=1
    test=json.loads((REVIEW/'tests.json').read_text(encoding='utf-8'))
    runtime=json.loads((REVIEW/'runtime.json').read_text(encoding='utf-8'))
    restored=json.loads((REVIEW/'restored.json').read_text(encoding='utf-8'))
    assert runtime['succeeded'] and runtime['capturedFrames']==384 and len(runtime['reports'])==8
    assert restored['isPlaying']==False and restored['compilationFailed']==False and restored['sceneDirty']==False and restored['captureDeltaTime']==0
    write_json(REVIEW/'asset-checks.json',{'png_count':len(rows),'p1_source_matches':p1_count,'assets':rows})
    print(json.dumps({'png_count':len(rows),'p1_source_matches':p1_count,'runtime_frames':runtime['capturedFrames'],'restored':True}),flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('stage', choices=['inspect','clean','export','install','runtime_review','validate'])
    args = parser.parse_args()
    globals()[args.stage]()
