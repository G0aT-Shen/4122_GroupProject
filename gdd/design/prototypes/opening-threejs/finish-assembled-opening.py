"""Apply the user's opening lettering and remove the brief corner watermark."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from repair_opening_sky import make_repairs

parser = argparse.ArgumentParser()
parser.add_argument('--source', type=Path, required=True)
parser.add_argument('--out', type=Path, required=True)
parser.add_argument('--ffmpeg', type=Path, required=True)
parser.add_argument('--preview', action='store_true')
args = parser.parse_args()
args.out.mkdir(parents=True, exist_ok=True)
assert args.source.is_file()

def run(arguments, binary=False):
    result = subprocess.run([str(args.ffmpeg), '-hide_banner', *map(str, arguments)],
                            capture_output=True, text=not binary,
                            **({} if binary else {'encoding':'utf-8', 'errors':'replace'}))
    if result.returncode:
        raise RuntimeError(result.stderr[-6000:])
    return result

# The moving sky texture is colour-matched and feathered around the watermark.
repair_root, repair_frames = make_repairs(args.source, args.out, args.ffmpeg)
assert repair_frames == 120

# Reproduce the supplied reference's serif lettering, tracking and short rule.
scale = 2
size = (1920 * scale, 1080 * scale)
letters = Image.new('RGBA', size, (0, 0, 0, 0))
shadow = Image.new('RGBA', size, (0, 0, 0, 0))
draw, shade = ImageDraw.Draw(letters), ImageDraw.Draw(shadow)
font_path = Path('C:/Windows/Fonts/georgiab.ttf')
country_font = ImageFont.truetype(str(font_path), 24 * scale)
era_font = ImageFont.truetype(str(font_path), 52 * scale)
country = 'BRITAIN \u00b7 LONDON'
left, top, tracking = 192 * scale, 270 * scale, 10 * scale
cursor = left
for character in country:
    draw.text((cursor, top), character, font=country_font, anchor='lt', fill='#cbc3aa')
    shade.text((cursor+2*scale, top+3*scale), character, font=country_font, anchor='lt', fill=(0,0,0,180))
    cursor += draw.textlength(character, font=country_font) + tracking
draw.text((left, 328*scale), 'The Victorian Era', font=era_font, anchor='lt', fill='#dbd5c2')
shade.text((left+2*scale, 331*scale), 'The Victorian Era', font=era_font, anchor='lt', fill=(0,0,0,180))
draw.line((left, 421*scale, left+116*scale, 421*scale), fill='#998354', width=2*scale)
shadow = shadow.filter(ImageFilter.GaussianBlur(3*scale))
overlay = Image.alpha_composite(shadow, letters).resize((1920,1080), Image.Resampling.LANCZOS)
overlay_path = args.out / 'opening-britain-london-victorian.png'
overlay.save(overlay_path)

name = 'opening-preview-1080p.mp4' if args.preview else 'opening-britain-london-clean-1080p.mp4'
target = args.out / name
filters = (
    "[0:v][2:v]overlay=40:30:eof_action=pass:repeatlast=0:enable='lt(t,2)'[clean];"
    '[1:v]format=rgba,fade=t=in:st=0.6:d=0.65:alpha=1,'
    'fade=t=out:st=4.6:d=0.7:alpha=1[lettering];'
    "[clean][lettering]overlay=0:0:enable='between(t,0.6,5.3)':shortest=1,format=yuv420p[v]"
)
command = [str(args.ffmpeg), '-y', '-hide_banner', '-i', str(args.source),
           '-loop', '1', '-framerate', '60000/1001', '-i', str(overlay_path),
           '-framerate', '60000/1001', '-i', str(repair_root / 'repair-%04d.png'),
           '-filter_complex', filters, '-map', '[v]', '-map', '0:a:0?',
           '-map_metadata', '0', '-c:v', 'libx264', '-preset', 'medium', '-crf', '17',
           '-profile:v', 'main', '-level:v', '4.2', '-pix_fmt', 'yuv420p',
           '-fps_mode', 'passthrough', '-color_primaries', 'bt709', '-color_trc', 'bt709',
           '-colorspace', 'bt709', '-c:a', 'copy', '-movflags', '+faststart']
if args.preview:
    command += ['-t', '6']
command += [str(target)]
result = subprocess.run(command, cwd=args.out, capture_output=True, text=True, encoding='utf-8', errors='replace')
if result.returncode:
    raise RuntimeError(result.stderr[-6000:])
(args.out / ('preview-encode-log.txt' if args.preview else 'encode-log.txt')).write_text(result.stderr, encoding='utf-8')

if not args.preview:
    decoded = run(['-i', target, '-map', '0:v:0', '-map', '0:a:0', '-f', 'null', '-']).stderr
    assert '1920x1080' in decoded and '59.94 fps' in decoded
    assert re.search(r'frame=\s*6954\b', decoded), decoded[-2000:]
    assert 'Duration: 00:01:56.02' in decoded
    (args.out / 'decode-verification.txt').write_text(decoded, encoding='utf-8')
    audio_hashes = []
    for path in [args.source, target]:
        audio_hashes.append(run(['-i', path, '-map', '0:a:0', '-c', 'copy', '-f', 'hash', '-hash', 'sha256', '-']).stdout.strip())
    assert audio_hashes[0] == audio_hashes[1], audio_hashes
    metadata = {
        'sourcePath': str(args.source), 'sourceSha256': hashlib.sha256(args.source.read_bytes()).hexdigest(),
        'outputPath': str(target), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest(),
        'bytes': target.stat().st_size, 'width':1920, 'height':1080, 'fps':'60000/1001',
        'durationSeconds':116.02, 'decodedFrames':6954,
        'openingText':['BRITAIN \u00b7 LONDON','The Victorian Era'],
        'font':'Georgia Bold', 'openingTextTimeline':{'fadeInStart':0.6,'fullyVisible':1.25,'fadeOutStart':4.6,'end':5.3},
        'watermarkRepair':{'method':'Same-frame sky texture, robust colour matching, feathered alpha and moving-roof protection','start':0,'end':2,'region':[40,30,320,140],'repairFrames':repair_frames},
        'verification':{'fullVideoAndAudioDecodePassed':True,'audioPacketsIdentical':True,'audioPayloadHash':audio_hashes[0]},
        'endingFlow':'Menu fades in over the black tail; clicking Start leads to black-screen subtitle and voice, then gameplay',
        'endingFlowStatus':'User-confirmed design; this file edit only changes the opening image'
    }
    (args.out / 'metadata.json').write_text(json.dumps(metadata, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
print(json.dumps({'video':str(target),'bytes':target.stat().st_size,'preview':args.preview}))
