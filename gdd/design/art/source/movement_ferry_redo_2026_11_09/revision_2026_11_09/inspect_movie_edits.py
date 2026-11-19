"""Inspect all current local movies without modifying the source files."""
from pathlib import Path
import json
import re
import subprocess
import numpy as np
from PIL import Image, ImageDraw

root = Path.cwd()
revision = root / 'gdd/design/art/source/movement_ferry_redo_2026_11_09/revision_2026_11_09'
ffmpeg = root / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
reports = []
for source in sorted((revision / 'before-runtime/Movies').glob('*.mp4')):
    probe = subprocess.run([str(ffmpeg), '-hide_banner', '-i', str(source)], capture_output=True).stderr.decode(errors='replace')
    fps = float(re.search(r'([\d.]+) fps', probe).group(1))
    # Explicit CFR sampling: the first five VFR files advertise 60 tbr but average
    # about 24 fps. Default raw output duplicates to 60; never divide that by avg fps.
    fps = 24.0
    decoded = subprocess.run([str(ffmpeg), '-hide_banner', '-loglevel', 'error', '-i', str(source),
                              '-vf', 'fps=24,scale=320:180', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True, check=True).stdout
    frames = np.frombuffer(decoded, dtype=np.uint8).reshape((-1, 180, 320, 3))
    folder = revision / 'movie-edit' / source.stem
    folder.mkdir(exist_ok=True)
    sheet = Image.new('RGB', (1920, 808), (20, 27, 34))
    draw = ImageDraw.Draw(sheet)
    indices = np.linspace(0, len(frames)-1, 24).round().astype(int)
    for j, index in enumerate(indices):
        x, y = (j % 6)*320, (j // 6)*202
        im = Image.fromarray(frames[index])
        sheet.paste(im, (x,y+22))
        draw.text((x+4,y+4), f'{source.stem} {index} / {index/fps:.2f}s', fill='white')
    sheet.save(folder / 'before-contact.jpg', quality=94)
    motion = [0] + [round(float(np.abs(frames[i].astype(float)-frames[i-1]).mean()), 4) for i in range(1,len(frames))]
    report = dict(id=source.stem, fps=fps, count=len(frames), seconds=len(frames)/fps, frameMotion=motion)
    (folder / 'analysis.json').write_text(json.dumps(report, indent=2)+'\n')
    reports.append({k:v for k,v in report.items() if k!='frameMotion'})
(revision/'movie-edit/before-summary.json').write_text(json.dumps(reports, indent=2)+'\n')
print(json.dumps(reports, indent=2))
