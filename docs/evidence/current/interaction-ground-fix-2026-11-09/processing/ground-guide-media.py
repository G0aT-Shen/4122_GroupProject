from pathlib import Path
import json
import subprocess
from PIL import Image, ImageDraw, ImageFont

root = Path('E:/4122Game/4122_GroupProject')
out = root / 'docs/evidence/current/interaction-ground-fix-2026-11-09'
ffmpeg = root / 'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
subprocess.run([str(ffmpeg), '-y', '-framerate', '15', '-i', str(out/'study-frames/frame_%04d.jpg'),
    '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2', '-c:v', 'libx264', '-crf', '19',
    '-pix_fmt', 'yuv420p', '-movflags', '+faststart', str(out/'study-runtime.mp4')], check=True, capture_output=True)

font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 23)
small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 17)
sheet = Image.new('RGB', (1260, 570), '#0c151d')
draw = ImageDraw.Draw(sheet)
draw.text((24, 16), '医生交互点 / 出口地面引导 · 实机截图', font=font, fill='#f1dfb5')
clinic = Image.open(out/'clinic-after.png').crop((360, 110, 730, 320)).resize((592, 336), Image.Resampling.NEAREST)
guide = Image.open(out/'exit-open-ground-clear.png').crop((865, 155, 1210, 351)).resize((592, 336), Image.Resampling.NEAREST)
sheet.paste(clinic, (24, 74)); sheet.paste(guide, (644, 74))
draw.text((24, 428), '医生：新交互点与截图脚点对齐', font=font, fill='#f1dfb5')
draw.text((644, 428), '庭院出口：环固定在门前地面', font=font, fill='#f1dfb5')
draw.text((24, 472), '实际触发与医生对白已验证。', font=small, fill='#aebdca')
draw.text((644, 472), '角色可自然遮住标识；不随人移动。', font=small, fill='#aebdca')
draw.text((24, 531), 'Shen Hanyang · 2026-11-09 · 近景由原始 GameView 裁切，最近邻放大', font=small, fill='#7f92a1')
sheet.save(out/'interaction-result.jpg', quality=94)

frames = sorted((out/'study-frames').glob('frame_*.jpg'))
contact = Image.new('RGB', (1260, 674), '#0c151d')
d = ImageDraw.Draw(contact)
d.text((24, 15), '调查桌：实际自然播放 → 档案', font=font, fill='#f1dfb5')
for i, index in enumerate([5, 16, 28]):
    img = Image.open(frames[index]); img.thumbnail((600, 268))
    x = 24 + (i%2)*620; y = 64 + (i//2)*300
    contact.paste(img, (x,y)); d.text((x,y+272), f'GameView frame {index:04}', font=small, fill='#aebdca')
img=Image.open(out/'study-archive-after.png'); img.thumbnail((600, 268)); contact.paste(img,(644,364))
d.text((644,636),'自然结束后显示档案',font=small,fill='#aebdca')
contact.save(out/'study-contact.jpg',quality=94)

audit=json.loads((out/'runtime-audit.json').read_text(encoding='utf-8-sig'))
for item in audit:
    if 'rows' in item:
        rows=item.pop('rows')
        item['movieFramesObserved']=sorted(set(x['frame'] for x in rows))
        item['archivesDuringMovie']=any(x['sequence'] and x['archives'] for x in rows)
        item['observations']=len(rows)
(out/'runtime-summary.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'frames':len(frames),'duration':len(frames)/15,'outputs':['study-runtime.mp4','interaction-result.jpg','study-contact.jpg','runtime-summary.json']}))
