"""Encode the explicitly exported city frames; never invokes browser automation."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
from PIL import Image, ImageDraw, ImageFont, ImageStat

parser = argparse.ArgumentParser()
parser.add_argument('--ffmpeg', required=True)
parser.add_argument('--keep-frames', action='store_true')
args = parser.parse_args()
root = Path(__file__).resolve().parent
frames = (root / '.render-frames' / 'shot-01').resolve()
out = root / 'exports' / 'shot-01'
out.mkdir(parents=True, exist_ok=True)
capture = json.loads((frames / 'capture.json').read_text(encoding='utf-8'))
assert (capture['frameCount'], capture['fps'], capture['width'], capture['height']) == (180, 30, 1920, 1080)
paths = [frames / f'frame-{i:05d}.png' for i in range(180)]
assert all(p.is_file() and p.parent == frames for p in paths)
video = out / 'shot-01-blockout.mp4'

def run(argv):
    result = subprocess.run([args.ffmpeg, '-hide_banner', *argv], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode:
        raise RuntimeError(result.stderr[-6000:])
    return result

run(['-y', '-framerate', '30', '-start_number', '0', '-i', str(frames / 'frame-%05d.png'),
     '-frames:v', '180', '-an', '-c:v', 'libx264', '-preset', 'medium', '-crf', '18',
     '-pix_fmt', 'yuv420p', '-movflags', '+faststart', '-video_track_timescale', '30000', str(video)])
decoded = run(['-i', str(video), '-map', '0:v:0', '-f', 'null', '-'])
log = decoded.stderr
assert 'Duration: 00:00:06.00' in log and '1920x1080' in log and '30 fps' in log
assert re.search(r'frame=\s*180\b', log), log
input_info = log.split('Stream mapping:', 1)[0]
assert len(re.findall(r'Stream #0:\d+.*Video:', input_info)) == 1
assert not re.search(r'Stream #0:\d+.*Audio:', input_info)
(out / 'decode-verification.txt').write_text(log, encoding='utf-8')
run(['-y', '-i', str(video), '-vf', r'select=eq(n\,0)+eq(n\,90)+eq(n\,179)',
     '-fps_mode', 'vfr', str(out / '.decoded-%02d.png')])
names = ['first-frame.png', 'middle-frame.png', 'last-frame.png']
for i, name in enumerate(names, 1):
    sample = out / f'.decoded-{i:02d}.png'
    shutil.copyfile(sample, out / name)
    sample.unlink()

images = [Image.open(out / n).convert('RGB') for n in names]
assert all(im.size == (1920, 1080) and max(ImageStat.Stat(im).stddev) > 8 for im in images)
assert len({hashlib.sha256(im.tobytes()).hexdigest() for im in images}) == 3
sheet = Image.new('RGB', (1500, 346), '#101b22')
draw = ImageDraw.Draw(sheet)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
for i, (im, label) in enumerate(zip(images, ['00:00.000 / first frame', '00:03.000 / middle frame', '00:05.967 / last frame'])):
    sheet.paste(im.resize((484, 272), Image.Resampling.LANCZOS), (8 + i*500, 8))
    draw.text((16 + i*500, 297), label, fill='#d8d6c9', font=font)
sheet.save(out / 'review.jpg', quality=93)
metadata = {**capture, 'container':'MP4', 'codec':'H.264', 'pixelFormat':'yuv420p',
            'bytes':video.stat().st_size, 'sha256':hashlib.sha256(video.read_bytes()).hexdigest(),
            'verification':{'decodedFrames':180, 'durationSeconds':6, 'audioStreams':0,
                            'sampleFrames':[0,90,179], 'distinctNonBlankSamples':True,
                            'fullDecodePassed':True, 'videoModelGenerationPerformed':False}}
(out / 'metadata.json').write_text(json.dumps(metadata, indent=2)+'\n', encoding='utf-8')
shutil.copyfile(frames / 'capture.json', out / 'capture.json')
if not args.keep_frames:
    # Delete only these 180 known, successfully encoded task frames; no recursive deletion.
    for p in paths:
        assert p.resolve().parent == frames and p.name.startswith('frame-')
        p.unlink()
print(json.dumps(metadata, indent=2))
