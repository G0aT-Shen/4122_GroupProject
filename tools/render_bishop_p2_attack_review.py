"""Build review media from captured Unity frames, without synthesizing gameplay."""
from collections import Counter
from pathlib import Path
import json
import subprocess

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
EVIDENCE = ROOT / 'docs/evidence/current/bishop-p2-attacks-2026-11-19'
RAW = ROOT / 'tmp/bishop-p2-attacks-runtime-20261119'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 19)
LABELS = {'sweep_double': '双扫', 'tentacle_cast': '触手穿刺', 'tide_call': '潮线', 'bell_chant': '钟声'}
DIRECTIONS = {'n': '上', 's': '下', 'e': '右', 'w': '左镜像'}


def main():
    report = json.loads((EVIDENCE / 'runtime-review.json').read_text(encoding='utf-8'))
    assert report['complete'] and not report['errors'], report['errors']
    frames = report['frames']
    board = Image.new('RGB', (1440, 880), '#17222c')
    draw = ImageDraw.Draw(board)
    draw.text((12, 5), 'P2四招四向：正式房受控实录，生命临时提高', font=FONT, fill='#e0cda4')
    selected = []
    for row, attack in enumerate(LABELS):
        for col, direction in enumerate(DIRECTIONS):
            stage = attack + '_' + direction
            target = {'sweep_double': .77, 'tentacle_cast': 1.13, 'tide_call': 1.8, 'bell_chant': 1.8}[attack]
            frame = min([f for f in frames if f['stage'] == stage], key=lambda f: abs(f['elapsed'] - target))
            selected.append(frame)
            im = Image.open(RAW / frame['file']).convert('RGB')
            im.thumbnail((360, 165), Image.Resampling.NEAREST)
            x, y = col * 360, row * 210 + 30
            draw.text((x + 8, y + 3), LABELS[attack] + '·' + DIRECTIONS[direction], font=FONT, fill='white')
            board.paste(im, (x, y + 30))
    board.save(EVIDENCE / 'runtime-all-attacks.jpg', quality=95)
    detail = Image.new('RGB', (1440, 1260), '#17222c')
    draw = ImageDraw.Draw(detail)
    draw.text((12, 5), '同一正式房实录局部：本体、玩家、独立落点特效', font=FONT, fill='#e0cda4')
    for index, frame in enumerate(selected):
        im = Image.open(RAW / frame['file']).convert('RGB')
        # Fixed central crop for every frame, preserving actual relative positions.
        w, h = im.size
        im = im.crop((int(w * .28), int(h * .10), int(w * .78), int(h * .83)))
        im.thumbnail((356, 265), Image.Resampling.NEAREST)
        x, y = index % 4 * 360, index // 4 * 305 + 30
        draw.text((x + 5, y), frame['stage'], font=FONT, fill='white')
        detail.paste(im, (x, y + 28))
    detail.save(EVIDENCE / 'runtime-detail.jpg', quality=95)
    captured = [f for f in frames if f['phase'] == 2]
    lines = []
    for index, frame in enumerate(captured):
        duration = captured[index + 1]['realtime'] - frame['realtime'] if index + 1 < len(captured) else 1 / 24
        lines.extend([f"file '{(RAW / frame['file']).as_posix()}'", f'duration {max(1 / 60, min(.5, duration)):.6f}'])
    lines.append(f"file '{(RAW / captured[-1]['file']).as_posix()}'")
    concat = RAW / 'capture-timeline.txt'
    concat.write_text('\n'.join(lines) + '\n', encoding='utf-8')
    result = subprocess.run([str(FFMPEG), '-hide_banner', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', str(concat),
                             '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2,fps=24', '-c:v', 'libx264', '-crf', '20',
                             '-preset', 'veryfast', '-pix_fmt', 'yuv420p', '-an', '-movflags', '+faststart',
                             str(EVIDENCE / 'p2-attacks-runtime.mp4')], capture_output=True)
    assert result.returncode == 0, result.stderr.decode('utf-8', errors='replace')
    summary = {k: v for k, v in report.items() if k not in ['frames']}
    summary.update({'renderedFrames': len(frames), 'nativeCaptureSize': [frames[0]['width'], frames[0]['height']],
                    'stages': dict(Counter(f['stage'] for f in frames)),
                    'allActiveBodyPixelsInsideCamera': all(f['actualPixelsInsideCamera'] for f in frames),
                    'scope': 'Controlled formal Boss room, high-health player, 16 directed attacks, actual dash/walk, pillar cover, water movement, 12-second automatic loop and skipped phase films.',
                    'notVerified': ['Full manual combat balance', 'Aesthetic approval', 'Audio listening review', 'Standalone build']})
    (EVIDENCE / 'runtime-summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({k: v for k, v in summary.items() if k not in ['stages']}, ensure_ascii=False))


if __name__ == '__main__':
    main()
