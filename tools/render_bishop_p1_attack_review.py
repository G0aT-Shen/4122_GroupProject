"""Summarize the controlled Unity capture; no rendered or generated gameplay frames.

Developer record: Shen Hanyang, 2026-11-19.
"""
from collections import Counter
from pathlib import Path
import json
import subprocess

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
EVIDENCE = ROOT / 'docs/evidence/current/bishop-p1-attacks-2026-11-19'
RAW = ROOT / 'tmp/bishop-p1-attacks-runtime-20261119'
FFMPEG = ROOT / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
FONT = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 19)
LABELS = {'sweep': '潮蚀横扫', 'thrust': '贝骨突刺', 'brine_cast': '溺祷判词'}
DIRECTIONS = {'n': '上', 's': '下', 'e': '右', 'w': '左镜像'}


def select(frames, stage, elapsed):
    return min([frame for frame in frames if frame['stage'] == stage], key=lambda frame: abs(frame['elapsed'] - elapsed))


def main():
    report = json.loads((EVIDENCE / 'runtime-review.json').read_text(encoding='utf-8'))
    assert report['complete'] and not report['errors']
    frames = report['frames']
    board = Image.new('RGB', (1440, 630), '#17222c')
    draw = ImageDraw.Draw(board)
    draw.text((12, 5), 'P1三招四向：正式房受控实录，生命临时提高', font=FONT, fill='#e0cda4')
    for row, attack in enumerate(LABELS):
        for col, direction in enumerate(DIRECTIONS):
            active = {'sweep': .72, 'thrust': .61, 'brine_cast': .92}[attack]
            frame = select(frames, attack + '_' + direction, active)
            image = Image.open(RAW / frame['file']).convert('RGB')
            image.thumbnail((360, 160), Image.Resampling.NEAREST)
            x, y = col * 360, row * 200 + 30
            draw.text((x + 8, y + 3), LABELS[attack] + '·' + DIRECTIONS[direction], font=FONT, fill='white')
            board.paste(image, (x, y + 30))
    board.save(EVIDENCE / 'runtime-all-attacks.jpg', quality=95)
    detail = Image.new('RGB', (1440, 1248), '#17222c')
    draw = ImageDraw.Draw(detail)
    draw.text((12, 5), '同一实录的局部放大：保留原片刀光', font=FONT, fill='#e0cda4')
    entries = [('sweep_n', .74), ('sweep_s', .74), ('sweep_e', .74), ('sweep_w', .74),
               ('thrust_n', .61), ('thrust_s', .61), ('thrust_e', .61), ('brine_cast_s', .85), ('brine_cast_e', 1.18)]
    for index, (stage, elapsed) in enumerate(entries):
        frame = select(frames, stage, elapsed)
        image = Image.open(RAW / frame['file']).convert('RGB').crop((425, 90, 805, 400)).resize((456, 372), Image.Resampling.NEAREST)
        x, y = index % 3 * 480, index // 3 * 406 + 30
        attack, direction = stage.rsplit('_', 1)
        draw.text((x + 8, y + 3), LABELS[attack] + '·' + DIRECTIONS[direction] + f'  {frame["elapsed"]:.2f}s', font=FONT, fill='white')
        detail.paste(image, (x, y + 29))
    detail.save(EVIDENCE / 'runtime-attack-detail.jpg', quality=95)
    captured = [frame for frame in frames if frame['phase'] == 1]
    concat = RAW / 'capture-timeline.txt'
    lines = []
    for index, frame in enumerate(captured):
        image_path = (RAW / frame['file']).as_posix()
        duration = captured[index + 1]['realtime'] - frame['realtime'] if index + 1 < len(captured) else 1 / 24
        lines.extend([f"file '{image_path}'", f'duration {max(1 / 60, min(.5, duration)):.6f}'])
    lines.append(f"file '{(RAW / captured[-1]['file']).as_posix()}'")
    concat.write_text('\n'.join(lines) + '\n', encoding='utf-8')
    result = subprocess.run([str(FFMPEG), '-hide_banner', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', str(concat),
                             '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2,fps=24', '-c:v', 'libx264', '-crf', '20',
                             '-preset', 'veryfast', '-pix_fmt', 'yuv420p', '-an', '-movflags', '+faststart',
                             str(EVIDENCE / 'p1-attacks-runtime.mp4')], capture_output=True)
    assert result.returncode == 0, result.stderr.decode('utf-8', errors='replace')
    summary = {'complete': True, 'rendered_frames': len(frames), 'native_capture_size': [frames[0]['width'], frames[0]['height']],
               'attack_directions': sorted({frame['stage'] for frame in frames if frame['attacking'] and frame['stage'] not in ['actual_dash', 'automatic_loop']}),
               'all_active_sprite_pixels_inside_camera': all(frame['actualPixelsInsideCamera'] for frame in frames),
               'actual_dash_accepted': report['dashAccepted'], 'actual_dash_avoided_damage': report['dashAvoidedDamage'],
               'phase_two_cleared_attacks': report['phaseTwoClearedAttacks'], 'phase_three_music_at_start': report['phaseThreeMusicAtStart'],
               'stages': dict(Counter(frame['stage'] for frame in frames)),
               'scope': 'Controlled high-health player, disabled live input, 12 directed attacks, real dash, 8-second automatic loop, two skipped phase movies.',
               'not_verified': ['Full manual combat balance', 'Aesthetic approval', 'Standalone Windows build', 'Audio listening review']}
    (EVIDENCE / 'runtime-summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({key: summary[key] for key in ['rendered_frames', 'all_active_sprite_pixels_inside_camera', 'actual_dash_accepted', 'actual_dash_avoided_damage', 'phase_two_cleared_attacks', 'phase_three_music_at_start']}, ensure_ascii=False))
    print(str(EVIDENCE / 'p1-attacks-runtime.mp4'))


if __name__ == '__main__':
    main()
