"""Rebuild the small sky patch using clean sky texture from the same frame."""
from pathlib import Path
import argparse
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

def make_repairs(source, out, ffmpeg):
    root = out / '.sky-repair-frames'
    root.mkdir(exist_ok=True)
    result = subprocess.run([str(ffmpeg), '-hide_banner', '-loglevel', 'error',
        '-i', str(source), '-t', '2', '-vf', 'crop=1000:190:0:0,format=rgb24',
        '-an', '-f', 'rawvideo', '-pix_fmt', 'rgb24', 'pipe:1'], capture_output=True, check=True)
    frames = np.frombuffer(result.stdout, np.uint8).reshape(-1, 190, 1000, 3)
    yy, xx = np.mgrid[30:170, 40:360]
    design = np.stack([np.ones_like(xx), (xx-200)/160, (yy-100)/70], axis=-1).astype(float)
    valid = (yy < 55) | (xx < 66) | ((xx < 270) & (yy > 138))
    coefficients = []
    for frame in frames:
        target = frame[30:170, 40:360].astype(float)
        select = valid & (target.mean(axis=2) < 116)
        for _ in range(3):
            coef = np.linalg.lstsq(design[select], target[select], rcond=None)[0]
            predicted = design @ coef
            select = valid & (np.abs(target-predicted).mean(axis=2) < 10)
        coefficients.append(coef)
    core = Image.new('L', (320,140))
    ImageDraw.Draw(core).polygon([(30,33),(281,33),(281,82),(262,100),(30,100)], fill=255)
    soft = core.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(7))
    alpha = np.clip(np.array(soft, dtype=float)*2, 0, 255)
    for i, frame in enumerate(frames):
        coef = np.mean(coefficients[max(0,i-3):min(len(frames),i+4)], axis=0)
        sky = design @ coef
        donor = Image.fromarray(frame[20:160,660:980])
        detail = np.array(donor, dtype=float)-np.array(donor.filter(ImageFilter.GaussianBlur(8)), dtype=float)
        texture = np.clip(sky+detail, 0, 255).astype(np.uint8)
        target = frame[30:170,40:360].astype(float)
        roof = ((sky-target).mean(axis=2)>17) & (xx>270) & (yy>103)
        protected = np.array(Image.fromarray((roof*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)),dtype=float)/255
        local_alpha = (alpha*(1-protected)).astype(np.uint8)
        patch = Image.fromarray(np.dstack([texture,local_alpha]), 'RGBA')
        patch.save(root/f'repair-{i:04d}.png')
    return root, len(frames)

if __name__ == '__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--source', type=Path, required=True)
    p.add_argument('--out', type=Path, required=True)
    p.add_argument('--ffmpeg', type=Path, required=True)
    args=p.parse_args()
    root,count=make_repairs(args.source,args.out,args.ffmpeg)
    print(f'{count} patches: {root}')
