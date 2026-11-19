"""Preserve the user's latest visual feedback without expanding its scope. Shen Hanyang."""
from pathlib import Path
H=Path(__file__).resolve().parent;R=H.parents[5]
note='用户最新反馈（2026-11-09）：认可当前展示的移动效果“效果很好”，并转入过场审阅；此反馈不等于逐项批准全部AP材质细节。'
for path in [H/'README.md',H.parent/'README.md',R/'docs/current-baseline.md']:
    text=path.read_text(encoding='utf-8')
    if note not in text:
        first,rest=text.split('\n',1);path.write_text(first+'\n\n'+note+'\n'+rest,encoding='utf-8')
path=R/'docs/evidence/current/movement-cohesion-fix-2026-11-09/review.html'
text=path.read_text(encoding='utf-8').replace('沿用完成的八条剪辑。下列链接打开独立影片。','<a href="cutscenes.html">打开八段过场播放器</a>，支持逐段切换、连续播放与慢放。下列链接打开独立影片。')
path.write_text(text,encoding='utf-8')
print('Movement acceptance recorded; cutscene player linked.')
