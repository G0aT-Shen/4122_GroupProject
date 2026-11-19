"""Portable local review page from current exported mappings. Shen Hanyang."""
from pathlib import Path
import json
here=Path(__file__).resolve().parent;root=here.parents[5]
out=root/'docs/evidence/current/movement-identity-correction-2026-11-09'
mapping=json.loads((out/'eight-directions/mapping.json').read_text(encoding='utf-8'))
directions=mapping['directions']
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>主角八向移动审片</title>
<style>body{margin:0;background:#101b22;color:#e4eeed;font:16px/1.6 "Microsoft YaHei",sans-serif}main{max-width:1250px;margin:auto;padding:28px}h1{margin:0;font-size:30px;color:#dfc898}p{color:#aec0c3}nav{display:flex;gap:8px;flex-wrap:wrap;margin:24px 0}button{border:1px solid #41565d;background:#1a2d36;border-radius:8px;color:#d9e9e7;padding:10px 20px;cursor:pointer;font:inherit}button.active{background:#547a78;border-color:#b7d8cc;color:white}video{width:100%;max-height:570px;background:#101b22;border-radius:10px}#preview{max-width:768px;display:block;margin:auto;image-rendering:pixelated}article{padding:18px;background:#182830;border:1px solid #34484f;border-radius:14px;margin-bottom:22px}h2{margin:0 0 8px;font-size:21px}a{color:#aecfc4}.twocol{display:grid;grid-template-columns:1fr 1fr;gap:18px}@media(max-width:800px){.twocol{grid-template-columns:1fr}}small{color:#9fb0b2}.movies{display:flex;gap:14px;flex-wrap:wrap}</style>
<main><h1>主角 · 八向移动</h1><p>逐向查看行走、跑步、冲刺与实际游戏画面。方向按钮可独立切换，键盘 ← → 也可切换。</p><nav id="directions"></nav>
<article><h2 id="heading"></h2><video id="preview" controls loop muted playsinline></video><p>左：行走　中：跑步　右：冲刺。冲刺先以 0.21 秒原速展示，再放慢四倍。</p></article>
<div class="twocol"><article><h2>实际游戏 · 冲刺</h2><video id="gameplay" controls loop muted playsinline></video><p>原速连续展示三次，包含游戏位移和短残影。</p></article><article><h2>本次修正</h2><p>左下、右下跑步及冲刺，左上冲刺按真正旧主角重做。右上跑步沿用原片修正固定尺度。向下跑步保留旧版，右上冲刺保留已认可版。</p><p>斜向行走及左上跑步仍沿用旧正面／背面素材。</p><a href="eight-directions/README.md">逐向资源索引</a> · <a href="../../../development/movement-identity-correction-2026-11-09.md">完整报告</a></article></div>
<article><h2>实际游戏 · 八向与走跑切换</h2><video controls muted playsinline preload="metadata" src="movement-runtime-review.mp4"></video></article>
<article><h2>右上／左上 · 空地切换补录</h2><video controls muted playsinline preload="metadata" src="northern-runtime-review.mp4"></video></article>
<article><h2>已剪辑过场</h2><p>沿用完成的八条剪辑。下列链接打开独立影片。</p><div class="movies">MOVIES</div></article><small>Shen Hanyang · 2026-11-09 · 本轮内部复核及游戏验证，最终人物观感由用户审阅。</small></main>
<script>const data=DATA;let selected=0;const nav=document.querySelector('nav');const preview=document.querySelector('#preview');const gameplay=document.querySelector('#gameplay');data.forEach((d,i)=>{let b=document.createElement('button');b.textContent=d.label+' '+d.direction.toUpperCase();b.onclick=()=>choose(i,true);nav.append(b)});function choose(i,play){selected=(i+data.length)%data.length;const d=data[selected];const folder='eight-directions/'+String(d.number).padStart(2,'0')+'-'+d.direction+'/';preview.src=folder+'preview.mp4';gameplay.src=folder+'dash-gameplay-repeat3.mp4';document.querySelector('#heading').textContent=d.label+' / '+d.direction.toUpperCase();[...nav.children].forEach((b,n)=>b.classList.toggle('active',n===selected));if(play){preview.play().catch(()=>{});gameplay.pause()}}document.addEventListener('keydown',e=>{if(e.key==='ArrowRight')choose(selected+1,true);if(e.key==='ArrowLeft')choose(selected-1,true)});choose(5,false);</script></html>'''
movies=[('c01_home_rise','归家起身'),('c02_investigate','调查'),('c03_board','登船'),('c04_sit','落座'),('c05_depart','离港'),('c06_arrive','抵达'),('t02_room_tide','换房'),('c10_death_home','死亡归家')]
# Use actual exported filenames; mismatches must fail rather than create broken links.
movie_dir=out.parent/'movement-ferry-revision-2026-11-09/movies'
actual=list(movie_dir.glob('*.mp4'))
links=[]
for prefix,label in movies:
 matches=[p for p in actual if p.stem.startswith(prefix.split('_')[0])]
 assert len(matches)==1,(prefix,[p.name for p in matches])
 links.append(f'<a href="../movement-ferry-revision-2026-11-09/movies/{matches[0].name}">{label}</a>')
html=html.replace('DATA',json.dumps(directions,ensure_ascii=False)).replace('MOVIES',''.join(links))
(out/'review.html').write_text(html,encoding='utf-8')
print(out/'review.html')
