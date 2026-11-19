"""Preserve and inspect user-generated P1 walking clips. No model calls.

Developer record: Shen Hanyang, 2026-11-17.
Raw full-resolution decoded frames are reproducible scratch data outside Assets.
"""
from pathlib import Path
import hashlib
import json
import re
import shutil
import subprocess
import sys
import argparse
import zipfile

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_p1_movement_2026_11_17'
REVIEW = ROOT / 'docs/evidence/current/bishop-p1-movement-2026-11-17'
SCRATCH = ROOT / 'tmp/bishop-p1-movement-20261117'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FILES = ['zenmux-video.mp4', 'zenmux-video (1).mp4', 'zenmux-video (2).mp4']
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 16)


def run(args):
    result = subprocess.run([str(FFMPEG), '-hide_banner', *args], capture_output=True)
    if result.returncode:
        raise RuntimeError(result.stderr.decode('utf-8', errors='replace'))
    return result.stderr.decode('utf-8', errors='replace')


def contact(frames, indices, path, title, region=None, columns=5, size=240):
    height = size + 28
    sheet = Image.new('RGB', (columns * size, ((len(indices)+columns-1)//columns) * height + 32), '#17222c')
    draw = ImageDraw.Draw(sheet)
    draw.text((8, 5), title, font=FONT, fill='white')
    for j, idx in enumerate(indices):
        im = Image.open(frames[idx]).convert('RGB')
        if region:
            im = im.crop(region)
        im = im.resize((size, size), Image.Resampling.NEAREST)
        x, y = j % columns * size, j // columns * height + 32
        sheet.paste(im, (x, y + 26))
        draw.text((x+6, y+2), f'{idx:03d}  {idx/24:.3f}s', font=FONT, fill='#e4d7ab')
    sheet.save(path)


def inspect():
    REVIEW.mkdir(parents=True, exist_ok=True)
    videos = SOURCE / 'videos'
    videos.mkdir(parents=True, exist_ok=True)
    records = []
    for index, filename in enumerate(FILES):
        original = Path('C:/Users/Lenovo/Desktop') / filename
        dst = videos / f'user_clip_{index:02d}.mp4'
        digest = hashlib.sha256(original.read_bytes()).hexdigest()
        if dst.exists():
            assert hashlib.sha256(dst.read_bytes()).hexdigest() == digest
        else:
            shutil.copy2(original, dst)
        folder = SCRATCH / f'clip_{index:02d}'
        folder.mkdir(parents=True, exist_ok=True)
        log = run(['-v', 'info', '-i', str(dst), '-an', '-f', 'null', '-'])
        (REVIEW / f'clip_{index:02d}-decode.txt').write_text(log, encoding='utf-8')
        match = re.search(r'Video:.*?, (\d+)x(\d+).*?, (\d+(?:\.\d+)?) fps', log)
        assert match, log
        width, height, fps = int(match[1]), int(match[2]), float(match[3])
        run(['-v', 'error', '-y', '-i', str(dst), '-an', '-fps_mode', 'passthrough',
             '-start_number', '0', str(folder / '%04d.png')])
        frames = sorted(folder.glob('*.png'))
        assert width == height == 960 and fps == 24 and len(frames) == 121
        contact(frames, list(range(0, len(frames), 5)), REVIEW / f'clip_{index:02d}-overview.png', filename)
        # Fixed ROI shared by every clip: no per-frame fitting/centering.
        for start in range(0, len(frames), 30):
            contact(frames, list(range(start, min(start+30, len(frames)))),
                    REVIEW / f'clip_{index:02d}-detail-{start:03d}.png', filename,
                    region=(270, 240, 690, 750), columns=6, size=230)
        records.append({'clip': index, 'original_path': str(original), 'stored_path': str(dst.relative_to(ROOT)),
                        'sha256': digest, 'bytes': dst.stat().st_size, 'width': width, 'height': height,
                        'fps': fps, 'decoded_frames': len(frames), 'video_duration_seconds': len(frames)/fps,
                        'audio_in_source': 'Audio:' in log, 'audio_for_game': False,
                        'full_decode_passed': True, 'direction': 'pending_visual_inspection',
                        'art_approved': False, 'runtime_integrated': False})
        print(json.dumps(records[-1], ensure_ascii=False), flush=True)
    (SOURCE / 'video-ingest.json').write_text(json.dumps(records, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def clean_frame(path):
    """High-brightness magenta only: preserve dark violet costume pixels.

    A fixed exterior ROI excludes the disconnected coordinate text. No frame
    fitting, per-frame translation, invented inpainting, or pose modification.
    """
    rgb = np.array(Image.open(path).convert('RGB'))
    c = rgb.astype(np.int16)
    background = ((c[:,:,0] > 150) & (c[:,:,2] > 145) &
                  (c[:,:,0]-c[:,:,1] > 90) & (c[:,:,2]-c[:,:,1] > 90))
    alpha = np.where(background, 0, 255).astype(np.uint8)
    roi = np.zeros(alpha.shape, dtype=bool)
    roi[220:705, 240:720] = True
    alpha[~roi] = 0
    # Saturated pink edge contamination only. Original violet cloth has much
    # lower channel difference and must not be globally desaturated.
    edge_pink = (alpha > 0) & (c[:,:,0]-c[:,:,1] > 65) & (c[:,:,2]-c[:,:,1] > 65)
    rgb[edge_pink, 0] = np.minimum(rgb[edge_pink, 0], rgb[edge_pink, 1]+45)
    rgb[edge_pink, 2] = np.minimum(rgb[edge_pink, 2], rgb[edge_pink, 1]+55)
    rgb[alpha == 0] = 0
    rgba = Image.fromarray(np.dstack((rgb, alpha))).resize((512,512), Image.Resampling.NEAREST)
    a = np.array(rgba)
    grown = Image.fromarray(a[:,:,3]).filter(ImageFilter.MaxFilter(3))
    # Keep the body and attached staff, including one-pixel interruptions. The
    # disconnected coordinate text stays more than one pixel below the feet.
    row = 180 + int(np.argmax(np.count_nonzero(a[180:280,:,3], axis=1)))
    cols = np.flatnonzero(a[row,:,3])
    ImageDraw.floodfill(grown, (int(cols[len(cols)//2]),row),128)
    a[np.array(grown) != 128] = 0
    return Image.fromarray(a)


def clean():
    directions = ['n','s','e']
    records = json.loads((SOURCE / 'video-ingest.json').read_text(encoding='utf-8'))
    diagnostics = {}
    for index, direction in enumerate(directions):
        output = SOURCE / 'processing' / direction / 'normalized'
        output.mkdir(parents=True, exist_ok=True)
        raw = sorted((SCRATCH / f'clip_{index:02d}').glob('*.png'))
        frames = []
        stats = []
        for i, p in enumerate(raw):
            image = clean_frame(p)
            image.save(output / p.name)
            a = np.array(image)
            frames.append(a)
            stats.append({'frame':i, 'bbox':image.getbbox(), 'opaque':int(np.count_nonzero(a[:,:,3]))})
        arr = np.array(frames).astype(np.float32)
        pairs = []
        # Compare a closed pose and the following motion; a single pair can
        # accidentally match opposite support legs. Rank several-frame windows.
        for start in range(12, 62):
            for length in range(24, 65):
                end = start + length
                if end+3 > 109:
                    continue
                region = arr[:,125:375,170:340]
                delta = np.mean(np.abs(region[start:start+3]-region[end:end+3]))
                seam = np.mean(np.abs(region[end-1]-region[start]))
                pairs.append({'start':start, 'end_exclusive':end, 'length':length,
                              'window_mae':round(float(delta),3), 'seam_mae':round(float(seam),3)})
        pairs.sort(key=lambda p:p['window_mae'])
        diagnostics[direction] = {'frames':stats,'loop_candidates':pairs[:25]}
        records[index]['direction'] = direction.upper()
        records[index]['cleaning'] = 'fixed ROI excludes disconnected text; bright-magenta key; local pink despill; fixed nearest 960 to 512'
        records[index]['canvas'] = [512,512]
        records[index]['root_top_left'] = [256,364]
        # Native-scale sheet on a dark checker, fixed 280x280 shared crop.
        for start in range(0,121,30):
            sheet = Image.new('RGB',(6*280,5*306+32),'#17222c')
            draw = ImageDraw.Draw(sheet)
            draw.text((8,4),f'{direction.upper()} | 512 canvas, fixed scale, native 224px body',font=FONT,fill='white')
            for j,i in enumerate(range(start,min(start+30,121))):
                x,y=j%6*280,j//6*306+32
                draw.text((x+6,y+3),f'{i:03d} {i/24:.3f}s',font=FONT,fill='white')
                im=Image.fromarray(frames[i]).crop((116,106,396,386))
                sheet.paste(im,(x,y+26),im)
            sheet.save(REVIEW / f'{direction}-clean-{start:03d}.png')
        print(json.dumps({'direction':direction,'opaque_range':[min(x['opaque'] for x in stats),max(x['opaque'] for x in stats)],
                          'top_loops':pairs[:8]},ensure_ascii=False),flush=True)
    (SOURCE / 'video-ingest.json').write_text(json.dumps(records,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (SOURCE / 'processing/diagnostics.json').write_text(json.dumps(diagnostics,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')


LOOPS = {'n':(46,74), 's':(47,75), 'e':(54,86)}


def export():
    output = SOURCE / 'processed'
    output.mkdir(parents=True,exist_ok=True)
    manifest = {'developer_record':'Shen Hanyang', 'date':'2026-11-17',
                'status':'processed_candidate_pending_runtime_review',
                'canvas':[256,256], 'ppu':96, 'root_top_left':[128,236],
                'pixel_transform':'960->512 nearest, then constant crop (128,128,384,384)',
                'per_frame_fitting':False, 'frame_rate':24, 'directions':{},
                'art_approved':False, 'runtime_integrated':False}
    previews = {}
    for direction,(start,end) in LOOPS.items():
        folder=output/f'walk_{direction}'
        folder.mkdir(exist_ok=True)
        frames=[]
        for j,i in enumerate(range(start,end)):
            mother=Image.open(SOURCE/f'processing/{direction}/normalized/{i:04d}.png').convert('RGBA')
            frame=mother.crop((128,128,384,384))
            a=np.array(frame)
            assert not np.any(a[[0,-1],:,3]) and not np.any(a[:,[0,-1],3]), (direction,i,'clipped')
            assert set(np.unique(a[:,:,3])) <= {0,255}
            frame.save(folder/f'{j:03d}.png')
            frames.append(frame)
        # Matching first held video pose, same fixed transform as the walk.
        idle=Image.open(SOURCE/f'processing/{direction}/normalized/0000.png').crop((128,128,384,384))
        idle.save(output/f'idle_{direction}.png')
        atlas=Image.new('RGBA',(8*256,4*256))
        for j,frame in enumerate(frames):
            atlas.paste(frame,(j%8*256,j//8*256))
        atlas.save(output/f'walk_{direction}_sheet.png')
        # Opaque review GIFs avoid viewer-specific transparent-frame disposal.
        review=[]
        for frame in frames:
            bg=Image.new('RGB',(256,256),'#17222c')
            bg.paste(frame,(0,0),frame)
            review.append(bg)
        review[0].save(REVIEW/f'walk_{direction}.gif',save_all=True,append_images=review[1:],duration=1000/24,loop=0,disposal=2)
        diffs=[float(np.mean(np.abs(np.array(frames[j]).astype(float)-np.array(frames[j-1]).astype(float)))) for j in range(1,len(frames))]
        seam=float(np.mean(np.abs(np.array(frames[0]).astype(float)-np.array(frames[-1]).astype(float))))
        manifest['directions'][direction]={'source_clip':{'n':0,'s':1,'e':2}[direction],
            'source_start_frame':start,'source_end_frame_exclusive':end,'frame_count':len(frames),
            'source_duration_seconds':len(frames)/24,'seam_rgba_mae':seam,
            'internal_step_rgba_mae_max':max(diffs),'body_pixel_height_range':[
                min(f.getbbox()[3]-f.getbbox()[1] for f in frames),max(f.getbbox()[3]-f.getbbox()[1] for f in frames)]}
        previews[direction]=frames
    # Native-size three-direction loop preview at a common 96-frame period.
    combined=[]
    for i in range(96):
        im=Image.new('RGB',(768,296),'#17222c')
        draw=ImageDraw.Draw(im)
        for col,(direction,label) in enumerate([('n','上 / N'),('s','下 / S'),('e','右 / E')]):
            draw.text((col*256+12,8),label,font=FONT,fill='#e5ce9c')
            frame=previews[direction][i%len(previews[direction])]
            im.paste(frame,(col*256,40),frame)
        combined.append(im)
    combined[0].save(REVIEW/'three-direction-loops.gif',save_all=True,append_images=combined[1:],duration=1000/24,loop=0,disposal=2)
    (output/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(manifest,ensure_ascii=False),flush=True)


def install():
    processed = SOURCE/'processed'
    image=ImageOps.mirror(Image.open(processed/'idle_e.png').convert('RGBA'))
    assert image.size == (256,256)
    image.save(processed/'idle_w.png')
    target = ROOT/'Assets/_Project/Resources/BishopP1Movement'
    target.mkdir(parents=True,exist_ok=True)
    for direction in ['n','s','e']:
        folder=target/f'walk_{direction}'
        folder.mkdir(exist_ok=True)
        for frame in sorted((processed/f'walk_{direction}').glob('*.png')):
            shutil.copy2(frame,folder/frame.name)
    for direction in ['n','s','e','w']:
        shutil.copy2(processed/f'idle_{direction}.png',target/f'idle_{direction}.png')
    manifest=json.loads((processed/'manifest.json').read_text(encoding='utf-8'))
    manifest['ppu']=96
    manifest['ppu_reason']='Matches legacy 56px/24PPU boss height with 224px/96PPU, preserving root scale and colliders.'
    manifest.pop('west_fallback',None)
    manifest.pop('west_source_sha256',None)
    manifest['west_policy']='W reuses E idle and all 32 walk frames with SpriteRenderer.flipX; explicit user instruction 2026-11-17 supersedes prior authored-W fallback.'
    manifest['installed_path']=str(target.relative_to(ROOT))
    (processed/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'installed_frames':len(list(target.rglob('*.png'))),'target':str(target)},ensure_ascii=False))


def runtime_review():
    record=json.loads((REVIEW/'runtime.json').read_text(encoding='utf-8'))
    assert record['succeeded'] and record['capturedFrames']==144
    # One fixed crop from the normal-camera recording keeps all three travel
    # extents in view. The earlier separate close camera clipped the N mitre.
    close=SCRATCH/'runtime/review-close'
    close.mkdir(parents=True,exist_ok=True)
    for p in sorted((SCRATCH/'runtime/game').glob('*.png')):
        Image.open(p).crop((192,64,832,424)).resize((1024,576),Image.Resampling.NEAREST).save(close/p.name)
    record['close_preview']={'method':'constant crop of gameplay-camera frames; nearest resize',
                             'source_rect':[192,64,832,424],'output':[1024,576]}
    (REVIEW/'runtime.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    for camera in ['game','close']:
        frames=sorted((close if camera=='close' else SCRATCH/'runtime/game').glob('*.png'))
        assert len(frames)==144
        run(['-v','error','-y','-framerate','24','-i',str(frames[0].parent/'%04d.png'),
             '-an','-c:v','libx264','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',
             str(REVIEW/f'runtime-{camera}.mp4')])
        sheet=Image.new('RGB',(3*512,3*308),'#17222c')
        draw=ImageDraw.Draw(sheet)
        for d,direction in enumerate(['n','s','e']):
            for j,offset in enumerate([6,24,42]):
                x,y=j*512,d*308
                draw.text((x+8,y+4),f'{direction.upper()} | {camera} | frame {d*48+offset}',font=FONT,fill='white')
                image=Image.open(frames[d*48+offset]).resize((512,288),Image.Resampling.NEAREST)
                sheet.paste(image,(x,y+20))
        sheet.save(REVIEW/f'runtime-{camera}-contact.png')
    print(json.dumps(record,ensure_ascii=False))


def package():
    processed=SOURCE/'processed'
    runtime=json.loads((REVIEW/'runtime.json').read_text(encoding='utf-8'))
    tests_path=REVIEW/'tests-west-mirror.json'
    if not tests_path.exists():tests_path=REVIEW/'tests.json'
    tests=json.loads(tests_path.read_text(encoding='utf-8'))
    assert runtime['succeeded'] and tests['data']['passed']==6 and tests['data']['failed']==0
    target=ROOT/'Assets/_Project/Resources/BishopP1Movement'
    paths=sorted(target.rglob('*.png'))
    assert len(paths)==92
    checks=[]
    for p in paths:
        source=processed/p.relative_to(target)
        assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256(p.read_bytes()).digest()
        im=Image.open(p).convert('RGBA')
        a=np.array(im)
        assert im.size==(256,256) and set(np.unique(a[:,:,3]))<={0,255}
        assert not np.any(a[[0,-1],:,3]) and not np.any(a[:,[0,-1],3])
        checks.append({'path':str(p.relative_to(ROOT)),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
    manifest=json.loads((processed/'manifest.json').read_text(encoding='utf-8'))
    manifest.update(status='integrated_p1_candidate_user_art_review_pending',runtime_integrated=True,
                    runtime_evidence=str(REVIEW.relative_to(ROOT)),playmode_tests_passed=6,
                    latest_playmode_test_record=tests_path.name,
                    provenance='User-generated Zenmux clips; original reference from user-supplied Bishop archive; no model calls in processing.')
    (processed/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    ingest=json.loads((SOURCE/'video-ingest.json').read_text(encoding='utf-8'))
    for item,direction in zip(ingest,['n','s','e']):
        item['runtime_integrated']=True
        item['used_source_frames']=list(LOOPS[direction])
        item['used_source_frame_end_is_exclusive']=True
        item['review_status']='usable_candidate_final_art_review_pending'
    (SOURCE/'video-ingest.json').write_text(json.dumps(ingest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (REVIEW/'asset-checks.json').write_text(json.dumps({'files':checks,'png_count':92,'walk_frames':88,
        'canvas':[256,256],'alpha':'binary','all_frames_unclipped':True,'source_and_runtime_bytes_match':True},indent=2)+'\n',encoding='utf-8')
    # GIF stores centiseconds, so distribute 40/50ms delays to retain 24fps
    # average rather than silently rounding every source frame to 40ms.
    for filename in ['walk_n.gif','walk_s.gif','walk_e.gif','three-direction-loops.gif']:
        with Image.open(REVIEW/filename) as gif:
            frames=[]
            for i in range(gif.n_frames):
                gif.seek(i);frames.append(gif.convert('RGB').copy())
        delays=[10*(round((i+1)*100/24)-round(i*100/24)) for i in range(len(frames))]
        frames[0].save(REVIEW/filename,save_all=True,append_images=frames[1:],duration=delays,loop=0,disposal=2)
    archive=SOURCE/'bishop_p1_movement_processed.zip'
    with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED) as z:
        for p in sorted(processed.rglob('*')):
            if p.is_file():z.write(p,p.relative_to(processed).as_posix())
        z.write(REVIEW/'three-direction-loops.gif','three-direction-loops.gif')
    with zipfile.ZipFile(archive) as z:assert z.testzip() is None
    print(json.dumps({'archive':str(archive),'bytes':archive.stat().st_size,'checks':len(checks),'runtime':runtime['succeeded']},ensure_ascii=False))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser()
    parser.add_argument('stage',choices=['inspect','clean','export','install','runtime-review','package'],nargs='?',default='inspect')
    args=parser.parse_args()
    {'inspect':inspect,'clean':clean,'export':export,'install':install,'runtime-review':runtime_review,'package':package}[args.stage]()
