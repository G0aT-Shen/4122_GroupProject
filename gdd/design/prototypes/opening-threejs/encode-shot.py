"""Encode locally exported shot frames and verify the complete MP4."""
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
parser.add_argument('--shot', choices=['02', '03', '04', '05', '07', '08', '09', '10', '11', '11A', '11B', '11C', '11D', '12'], required=True)
parser.add_argument('--keep-frames', action='store_true')
args = parser.parse_args()
root = Path(__file__).resolve().parent
frames = (root / '.render-frames' / f'shot-{args.shot}').resolve()
out = root / 'exports' / f'shot-{args.shot}'
out.mkdir(parents=True, exist_ok=True)
capture = json.loads((frames / 'capture.json').read_text(encoding='utf-8'))
expected_count = {'02':240, '03':180, '04':240, '05':240, '07':210, '08':240, '09':270, '10':240, '11':300, '11A':180, '11B':180, '11C':180, '11D':180, '12':300}[args.shot]
assert (capture['shot'], capture['frameCount'], capture['fps'], capture['width'], capture['height']) == (args.shot, expected_count, 30, 1280, 720)
count, fps = capture['frameCount'], capture['fps']
duration = count / fps
paths = [frames / f'frame-{i:05d}.png' for i in range(count)]
assert all(p.is_file() and p.parent == frames for p in paths)
video = out / f'shot-{args.shot}-blockout-720p.mp4'

def run(argv):
    result = subprocess.run([args.ffmpeg, '-hide_banner', *argv], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode:
        raise RuntimeError(result.stderr[-5000:])
    return result

run(['-y', '-framerate', str(fps), '-start_number', '0', '-i', str(frames / 'frame-%05d.png'),
     '-frames:v', str(count), '-an', '-c:v', 'libx264', '-preset', 'medium', '-crf', '18',
     '-pix_fmt', 'yuv420p', '-movflags', '+faststart', '-video_track_timescale', '30000', str(video)])
decoded = run(['-i', str(video), '-map', '0:v:0', '-f', 'null', '-'])
log = decoded.stderr
assert f'Duration: 00:00:{duration:05.2f}' in log and '1280x720' in log and '30 fps' in log
assert re.search(rf'frame=\s*{count}\b', log), log
input_info = log.split('Stream mapping:', 1)[0]
assert len(re.findall(r'Stream #0:\d+.*Video:', input_info)) == 1
assert not re.search(r'Stream #0:\d+.*Audio:', input_info)
(out / 'decode-verification.txt').write_text(log, encoding='utf-8')
sample_indices = [0, count // 2, count - 1]
selection = '+'.join(f'eq(n\\,{i})' for i in sample_indices)
run(['-y', '-i', str(video), '-vf', 'select=' + selection, '-fps_mode', 'vfr', str(out / '.decoded-%02d.png')])
names = ['first-frame.png', 'middle-frame.png', 'last-frame.png']
for i, name in enumerate(names, 1):
    sample = out / f'.decoded-{i:02d}.png'
    shutil.copyfile(sample, out / name)
    sample.unlink()
images = [Image.open(out / n).convert('RGB') for n in names]
assert all(im.size == (1280, 720) and max(ImageStat.Stat(im).stddev) > 8 for im in images)
assert len({hashlib.sha256(im.tobytes()).hexdigest() for im in images}) == 3
sheet = Image.new('RGB', (1500, 330), '#101b22')
draw = ImageDraw.Draw(sheet)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
for i, (im, n) in enumerate(zip(images, sample_indices)):
    sheet.paste(im.resize((484, 272), Image.Resampling.LANCZOS), (8 + i * 500, 8))
    draw.text((16 + i * 500, 293), f'{n / fps:0.3f}s / frame {n}', fill='#d8d6c9', font=font)
sheet.save(out / 'review.jpg', quality=93)
metadata = {**capture, 'container':'MP4', 'codec':'H.264', 'pixelFormat':'yuv420p',
            'bytes':video.stat().st_size, 'sha256':hashlib.sha256(video.read_bytes()).hexdigest(),
            'verification':{'decodedFrames':count, 'durationSeconds':duration, 'audioStreams':0,
                            'sampleFrames':sample_indices, 'distinctNonBlankSamples':True,
                            'fullDecodePassed':True, 'videoModelGenerationPerformed':False}}
(out / 'metadata.json').write_text(json.dumps(metadata, indent=2) + '\n', encoding='utf-8')
if not args.keep_frames:
    for p in paths:
        assert p.resolve().parent == frames and p.name.startswith('frame-')
        p.unlink()
print(json.dumps(metadata, indent=2))
