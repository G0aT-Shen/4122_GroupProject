"""Composite the exact English ending title over the clean Shot 12 export."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
from PIL import Image, ImageDraw, ImageFont

parser = argparse.ArgumentParser()
parser.add_argument('--ffmpeg', required=True)
args = parser.parse_args()
root = Path(__file__).resolve().parent
out = root / 'exports' / 'shot-12'
source = out / 'shot-12-blockout-720p.mp4'
capture = json.loads((out / 'metadata.json').read_text(encoding='utf-8'))
assert (capture['width'], capture['height'], capture['fps'], capture['frameCount']) == (1280, 720, 30, 300)

scale = 2
card = Image.new('RGBA', (1280 * scale, 720 * scale), (0, 0, 0, 0))
draw = ImageDraw.Draw(card)
font_path = Path('C:/Windows/Fonts/georgia.ttf')
def text(line, y, size, color):
    font = ImageFont.truetype(str(font_path), size * scale)
    draw.text((640 * scale, y * scale), line, font=font, anchor='mm', fill=color)

draw.line((546 * scale, 216 * scale, 734 * scale, 216 * scale), fill='#aa9365', width=scale)
text('PROLOGUE', 246, 15, '#bba77f')
text('Whisper of the', 310, 52, '#e1dccd')
text('Drowned Port', 380, 68, '#e1dccd')
text('Following the Journal', 452, 23, '#b9b7aa')
draw.line((546 * scale, 493 * scale, 734 * scale, 493 * scale), fill='#aa9365', width=scale)
card = card.resize((1280, 720), Image.Resampling.LANCZOS)
card.save(out / '04-ending-title.png')

def run(argv):
    result = subprocess.run([args.ffmpeg, '-hide_banner', *argv], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode:
        raise RuntimeError(result.stderr[-5000:])
    return result

video = out / 'shot-12-ending-720p.mp4'
filters = '[0:v]fade=t=out:st=6:d=2.2:color=0x071018[scene];[1:v]format=rgba,fade=t=in:st=6.35:d=1.1:alpha=1[title];[scene][title]overlay=0:0:shortest=1,format=yuv420p[v]'
run(['-y', '-i', str(source), '-loop', '1', '-framerate', '30', '-i', str(out / '04-ending-title.png'),
     '-filter_complex', filters, '-map', '[v]', '-frames:v', '300', '-an', '-c:v', 'libx264',
     '-preset', 'medium', '-crf', '18', '-pix_fmt', 'yuv420p', '-movflags', '+faststart',
     '-video_track_timescale', '30000', str(video)])
log = run(['-i', str(video), '-map', '0:v:0', '-f', 'null', '-']).stderr
assert 'Duration: 00:00:10.00' in log and '1280x720' in log and '30 fps' in log
assert re.search(r'frame=\s*300\b', log)
assert not re.search(r'Stream #0:\d+.*Audio:', log.split('Stream mapping:', 1)[0])
(out / 'ending-decode-verification.txt').write_text(log, encoding='utf-8')
run(['-y', '-i', str(video), '-vf', r'select=eq(n\,0)+eq(n\,150)+eq(n\,299)',
     '-fps_mode', 'vfr', str(out / 'ending-%02d.png')])
sheet = Image.new('RGB', (1500, 330), '#101b22')
label = ImageDraw.Draw(sheet)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 18)
for i, frame in enumerate([0, 150, 299], 1):
    with Image.open(out / f'ending-{i:02d}.png') as image:
        sheet.paste(image.convert('RGB').resize((484, 272), Image.Resampling.LANCZOS), (8 + (i-1)*500, 8))
    label.text((16 + (i-1)*500, 293), f'{frame / 30:.3f}s / frame {frame}', fill='#d8d6c9', font=font)
sheet.save(out / 'ending-review.jpg', quality=93)
metadata = {'shot':'12', 'type':'Local title composite', 'width':1280, 'height':720, 'fps':30,
            'frameCount':300, 'durationSeconds':10, 'audio':False,
            'sourceVideo':source.name, 'titleOverlay':'04-ending-title.png',
            'fadeStartsSeconds':6, 'titleStartsSeconds':6.35, 'titleFullyVisibleSeconds':7.45,
            'titleText':['PROLOGUE', 'Whisper of the', 'Drowned Port', 'Following the Journal'],
            'font':'Georgia', 'bytes':video.stat().st_size,
            'sha256':hashlib.sha256(video.read_bytes()).hexdigest(),
            'verification':{'decodedFrames':300, 'fullDecodePassed':True, 'audioStreams':0,
                            'videoModelGenerationPerformed':False}}
(out / 'ending-metadata.json').write_text(json.dumps(metadata, indent=2) + '\n', encoding='utf-8')
print(json.dumps(metadata, indent=2))
