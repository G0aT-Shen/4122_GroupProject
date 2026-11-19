"""Decode the complete source, key the actual pink plate and apply one fixed registration.
Run from the Unity project root. This never rewrites the approved NE source.
"""
from pathlib import Path
import argparse, hashlib, json, subprocess
import numpy as np
from PIL import Image, ImageDraw

p = argparse.ArgumentParser()
p.add_argument('attempt', help='Production-relative attempt folder')
p.add_argument('--action', choices=['dash', 'run', 'walk'], required=True)
p.add_argument('--direction', required=True)
p.add_argument('--select', default='', help='Comma-separated native source indices; empty means review only')
p.add_argument('--fps', type=float, default=24)
args = p.parse_args()
root = Path.cwd()
production = root / 'gdd/design/art/source/movement_ferry_redo_2026_11_09'
attempt = production / args.attempt
ffmpeg = root / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
frames = attempt / 'frames'; frames.mkdir(exist_ok=True)
for old in frames.glob('[0-9][0-9][0-9][0-9].png'):
    old.unlink()
subprocess.run([str(ffmpeg), '-hide_banner', '-loglevel', 'error', '-y', '-i', str(attempt/'source.mp4'), '-start_number', '0', str(frames/'%04d.png')], check=True)
paths = sorted(frames.glob('*.png'))
keyed = []
for path in paths:
    rgb = np.array(Image.open(path).convert('RGB'))
    r, g, b = [rgb[:, :, k].astype(np.float32) for k in range(3)]
    bg = (r > 140) & ((r-g) > 75) & ((b-g) > 30)
    alpha = np.where(bg, 0, 255).astype(np.uint8)
    rgb[bg] = 0
    spill = ((r-g) > 30) & ((b-g) > 8) & ~bg
    rgb[:, :, 0][spill] = np.minimum(rgb[:, :, 0][spill], rgb[:, :, 1][spill]+12)
    keyed.append(Image.fromarray(np.dstack((rgb, alpha))))
bbox = keyed[0].getbbox()
if not bbox: raise ValueError('Empty first frame')
scale = 100/(bbox[3]-bbox[1])
anchor = ((bbox[0]+bbox[2])/2, bbox[3]-10)
normalized = attempt/'normalized'; normalized.mkdir(exist_ok=True)
stats = []
for i, im in enumerate(keyed):
    scaled = im.resize((round(im.width*scale), round(im.height*scale)), Image.Resampling.NEAREST)
    canvas = Image.new('RGBA', (256,160))
    canvas.alpha_composite(scaled, (round(128-anchor[0]*scale), round(132-anchor[1]*scale)))
    canvas.save(normalized/f'{i:04d}.png')
    box = canvas.getbbox()
    stats.append({'frame':i,'bbox':box,'visiblePixels':int(np.count_nonzero(np.array(canvas)[:,:,3]))})
indices = np.linspace(0,len(keyed)-1,24).round().astype(int).tolist()
sheet = Image.new('RGB', (6*256,4*181), (22,31,38)); d=ImageDraw.Draw(sheet)
for j,i in enumerate(indices):
    im=Image.open(normalized/f'{i:04d}.png'); x=j%6*256; y=j//6*181
    sheet.paste(im,(x,y+20),im); d.text((x+6,y+3),f'{args.action}_{args.direction} native {i}',fill='white')
sheet.save(attempt/'review.jpg',quality=94)
selected=[int(x) for x in args.select.split(',') if x]
if any(i < 0 or i >= len(keyed) for i in selected):
    raise ValueError('Source index out of range')
metadata={'sourceSha256':hashlib.sha256((attempt/'source.mp4').read_bytes()).hexdigest(),
          'nativeFrameCount':len(keyed),'selectedSourceFrames':selected,'sourceFirstBbox':bbox,
          'fixedScale':scale,'sourceAnchor':anchor,'targetPivot':[.5,.175],'pixelsPerUnit':48,
          'frameSize':[256,160],'synthesizedPoses':False,'frames':stats}
(attempt/'processing.json').write_text(json.dumps(metadata,indent=2)+'\n',encoding='utf-8')
if selected:
    import shutil
    resource=root/f'Assets/_Project/Resources/MovementFerry/{args.action}_{args.direction}'
    resource.mkdir(parents=True,exist_ok=True)
    for j,i in enumerate(selected):
        if i>=len(keyed): raise ValueError('Source index out of range')
        shutil.copy2(normalized/f'{i:04d}.png', resource/f'frame_{j:04d}.png')
    manifest_path=resource.parent/'movement-manifest.json'
    manifest=json.loads(manifest_path.read_text(encoding='utf-8'))
    manifest['clips']=[c for c in manifest['clips'] if (c['action'],c['direction'])!=(args.action,args.direction)]
    manifest['clips'].append({'action':args.action,'direction':args.direction,'resource':f'MovementFerry/{args.action}_{args.direction}',
       'source':str(attempt.relative_to(root)).replace('\\','/'),'count':len(selected),'fps':len(selected)/.21 if args.action=='dash' else args.fps,'loop':args.action!='dash'})
    manifest_path.write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in metadata.items() if k!='frames'}))
